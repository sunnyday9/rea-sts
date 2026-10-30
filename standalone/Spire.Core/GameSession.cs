using System.Text.Json;
using System.Text.Json.Serialization;

namespace Spire.Core;

public sealed partial class GameSession
{
    private static readonly JsonSerializerOptions SaveOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public CharacterDefinition Character => Characters.Get(State.CharacterId);

    public static GameSession New(uint seed, string characterId = "ironclad")
    {
        CharacterDefinition character = Characters.Get(characterId);
        var state = new GameState { Seed = seed, RngState = seed == 0 ? 0x9e3779b9u : seed,
            CharacterId = character.Id == "ironclad" ? null : character.Id, Hp = character.StartingHp, MaxHp = character.StartingHp };
        state.Deck.AddRange(character.StartingDeck.Select(id => new CardInstance(id)));
        state.Relics.Add(character.StartingRelic);
        var game = new GameSession(state);
        game.CreateMap();
        game.WriteLog("A new expedition begins. Choose a connected room on the map.");
        return game;
    }

    public static GameSession Load(string path)
    {
        var state = JsonSerializer.Deserialize<GameState>(File.ReadAllText(path), SaveOptions)
            ?? throw new InvalidDataException("The save does not contain a game.");
        if (state.Version != 1 || !Enum.IsDefined(state.Screen) || state.Act is < 1 or > 3 ||
            state.MaxHp < 1 || state.MaxHp > 10000 || state.Hp < 0 || state.Hp > state.MaxHp || state.Gold < 0 ||
            state.Deck is null || state.Deck.Count is < 1 or > 500 || state.Nodes is null || state.Relics is null || state.Potions is null || state.Log is null)
            throw new InvalidDataException("The save has an unsupported or invalid game state.");
        bool ValidCards(IEnumerable<CardInstance> cards) => cards.All(c => c is not null && Catalog.Cards.ContainsKey(c.Id));
        if (!ValidCards(state.Deck) || state.Relics.Any(id => !Catalog.Relics.ContainsKey(id)) || state.Potions.Count > 3)
            throw new InvalidDataException("The save references unknown content.");
        if (state.Screen == GameScreen.Combat && state.Battle is null || state.Screen == GameScreen.Reward && state.Reward is null ||
            state.Screen == GameScreen.Shop && state.Shop is null || state.Screen == GameScreen.Event && state.Event is null)
            throw new InvalidDataException("The save is missing the current room.");
        if (state.Battle is { } battle && (battle.Enemies is null || battle.Hand is null || battle.DrawPile is null ||
            battle.Discard is null || battle.Exhaust is null || battle.Powers is null ||
            !ValidCards(battle.Hand.Concat(battle.DrawPile).Concat(battle.Discard).Concat(battle.Exhaust)) ||
            battle.Enemies.Any(e => e is null || e.MaxHp < 1 || e.Hp < 0 || e.Hp > e.MaxHp)))
            throw new InvalidDataException("The saved combat is invalid.");
        if (state.RngState == 0) state.RngState = 0x9e3779b9u;
        _ = Characters.Get(state.CharacterId);
        return new GameSession(state);
    }

    public ExpeditionCheckpoint CaptureCheckpoint() => new(JsonSerializer.SerializeToUtf8Bytes(State, SaveOptions));

    public void Save(string path) => CaptureCheckpoint().WriteTo(path);

    private int Next(int count)
    {
        if (count <= 0) throw new ArgumentOutOfRangeException(nameof(count));
        uint x = State.RngState == 0 ? 0x9e3779b9u : State.RngState;
        x ^= x << 13; x ^= x >> 17; x ^= x << 5;
        State.RngState = x;
        return (int)(x % (uint)count);
    }

    private void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int other = Next(i + 1);
            (list[i], list[other]) = (list[other], list[i]);
        }
    }

    private bool HasRelic(string id) => State.Relics.Contains(id);
    private void WriteLog(string message)
    {
        State.Log.Add(message);
        if (State.Log.Count > 80) State.Log.RemoveRange(0, State.Log.Count - 80);
    }
    private ActionResult Done(string message = "")
    {
        if (message.Length > 0) WriteLog(message);
        Notify();
        return ActionResult.Ok(message);
    }
    private void Heal(int amount) => State.Hp = Math.Min(State.MaxHp, State.Hp + Math.Max(0, amount));
    private void ReturnToMap()
    {
        State.Screen = GameScreen.Map;
        State.Battle = null; State.Shop = null; State.Event = null; State.Reward = null;
    }

    private void CreateMap()
    {
        State.CurrentRow = -1; State.CurrentColumn = 1;
        State.Nodes = ExpeditionMap.Generate(State.Seed, State.Act);
    }

    public bool IsNodeAvailable(MapNode node)
    {
        MapNode? stored = State.Nodes.FirstOrDefault(n => n.Id == node.Id);
        return State.Screen == GameScreen.Map && stored is { Visited: false } && stored.Row == State.CurrentRow + 1 &&
            (State.CurrentRow < 0 || State.Nodes.Any(previous => previous.Row == State.CurrentRow &&
                previous.Column == State.CurrentColumn && ExpeditionMap.Connects(previous, stored)));
    }

    private ActionResult SelectNodeCore(string id)
    {
        var node = State.Nodes.FirstOrDefault(n => n.Id == id);
        if (node is null || !IsNodeAvailable(node)) return ActionResult.Fail("Choose a highlighted connected room.");
        State.CurrentRow = node.Row; State.CurrentColumn = node.Column; node.Visited = true; State.Floor++;
        State.Reward = null; State.Shop = null; State.Event = null; State.Battle = null;
        switch (node.Kind)
        {
            case NodeKind.Combat: case NodeKind.Elite: case NodeKind.Boss: StartBattle(node.Kind); break;
            case NodeKind.Shop: CreateShop(); break;
            case NodeKind.Rest: State.Screen = GameScreen.Rest; break;
            case NodeKind.Event: CreateEvent(); break;
        }
        return Done($"Floor {State.Floor}: {node.Kind}.");
    }

    private CardInstance RandomRewardCard(bool rareOnly = false)
    {
        CardRarity rarity = rareOnly ? CardRarity.Rare : Next(100) switch
        { < 12 => CardRarity.Rare, < 46 => CardRarity.Uncommon, _ => CardRarity.Common };
        var cards = Catalog.RewardCards(Character.Id).Where(c => c.Rarity == rarity).ToArray();
        var card = cards[Next(cards.Length)];
        return new CardInstance(card.Id, HasRelic("frozen_egg") && card.Kind == CardKind.Power);
    }
    private string RandomRelic()
    {
        var candidates = Catalog.Relics.Keys.Where(id => !Characters.IsStarterRelic(id) && id != "cinder_core" &&
            Catalog.RelicAvailable(id, Character.Id) && Catalog.Relics[id].Rarity != "Starter" && !HasRelic(id)).ToArray();
        return candidates.Length == 0 ? "old_coin" : candidates[Next(candidates.Length)];
    }
    private IReadOnlyList<string> PotionIds => Catalog.PotionIds.Where(id => Catalog.PotionAvailable(id, Character.Id)).ToArray();

    private void AddRelic(string id)
    {
        if (HasRelic(id)) { State.Gold += 40; WriteLog("Duplicate relic converted to 40 Gold."); return; }
        State.Relics.Add(id);
        if (id == "old_coin") State.Gold += 150;
        if (id == "strawberry") { State.MaxHp += 7; Heal(7); }
        WriteLog($"Relic acquired: {Catalog.Relics[id].Name}.");
    }

    private void WinCombat()
    {
        var battle = State.Battle!;
        State.BattlesWon++;
        int heal = HasRelic("black_blood") ? 12 : HasRelic("burning_blood") ? 6 : 0;
        if (HasRelic("meat") && State.Hp <= State.MaxHp / 2) heal += 12;
        int oldHp = State.Hp; Heal(heal);
        WriteLog($"Victory! Recovered {State.Hp - oldHp} HP.");
        var reward = new RewardState
        {
            Gold = (battle.IsBoss ? 75 : battle.IsElite ? 34 : 14) + Next(12) + (State.Act - 1) * 5,
            AfterBoss = battle.IsBoss,
            RelicId = battle.IsBoss ? State.Act == 1 && !HasRelic("cinder_core") ? "cinder_core" : RandomRelic()
                : battle.IsElite ? RandomRelic() : null,
            PotionId = Next(100) < 45 ? PotionIds[Next(PotionIds.Count)] : null
        };
        if (HasRelic("golden_idol")) reward.Gold = reward.Gold * 5 / 4;
        reward.Gold += Power("royalties");
        reward.RemovalChoices = Power("removal_rewards");
        while (reward.Cards.Count < 3)
        {
            var card = RandomRewardCard(battle.IsBoss);
            if (reward.Cards.All(c => c.Id != card.Id)) reward.Cards.Add(card);
        }
        if (battle.Character is { ExtraCardRewards: > 0 } resources)
        {
            reward.BonusCardChoices = [];
            for (int i = 0; i < resources.ExtraCardRewards; i++)
            {
                var choices = new List<CardInstance>();
                while (choices.Count < 3)
                {
                    var card = RandomRewardCard();
                    if (choices.All(c => c.Id != card.Id)) choices.Add(card);
                }
                reward.BonusCardChoices.Add(choices);
            }
        }
        reward.RelicClaimed = reward.RelicId is null;
        reward.PotionClaimed = reward.PotionId is null;
        State.Reward = reward; State.Battle = null; State.Screen = GameScreen.Reward;
    }

    public ActionResult ClaimGold()
    {
        if (State.Screen != GameScreen.Reward || State.Reward is not { } reward || reward.GoldClaimed)
            return ActionResult.Fail("No Gold reward remains.");
        State.Gold += reward.Gold; reward.GoldClaimed = true;
        return Done($"Collected {reward.Gold} Gold.");
    }
    public ActionResult TakeRewardCard(int index)
    {
        if (State.Screen != GameScreen.Reward || State.Reward is not { } reward || reward.CardClaimed || index < 0 || index >= reward.Cards.Count)
            return ActionResult.Fail("Choose one available reward card.");
        var card = reward.Cards[index].Copy(); State.Deck.Add(card); AdvanceCardReward(reward);
        return Done($"Added {Catalog.CardName(card)} to the deck.");
    }
    public ActionResult SkipCardReward()
    {
        if (State.Screen != GameScreen.Reward || State.Reward is not { } reward || reward.CardClaimed)
            return ActionResult.Fail("No card reward remains.");
        AdvanceCardReward(reward); return Done("Skipped the card reward.");
    }
    private static void AdvanceCardReward(RewardState reward)
    {
        if (reward.BonusCardChoices is { Count: > 0 } choices)
        {
            reward.Cards = choices[0]; choices.RemoveAt(0); reward.CardClaimed = false;
        }
        else reward.CardClaimed = true;
    }
    public ActionResult ClaimRelic()
    {
        if (State.Screen != GameScreen.Reward || State.Reward is not { RelicId: { } id } reward || reward.RelicClaimed)
            return ActionResult.Fail("No relic reward remains.");
        reward.RelicClaimed = true; AddRelic(id); return Done();
    }
    public ActionResult ClaimPotion()
    {
        if (State.Screen != GameScreen.Reward || State.Reward is not { PotionId: { } id } reward || reward.PotionClaimed)
            return ActionResult.Fail("No potion reward remains.");
        if (State.Potions.Count >= 3) return ActionResult.Fail("Your three potion slots are full. Use a potion first or leave it.");
        State.Potions.Add(id); reward.PotionClaimed = true; return Done($"Collected {Catalog.PotionName(id)}.");
    }
    public ActionResult ContinueRewards()
    {
        if (State.Screen != GameScreen.Reward || State.Reward is not { } reward)
            return ActionResult.Fail("There are no rewards to continue from.");
        if (!reward.CardClaimed && reward.Cards.Count > 0) return ActionResult.Fail("Choose a card or skip the card reward first.");
        if (reward.RemovalChoices > 0) return ActionResult.Fail("Remove a card or skip the removal reward first.");
        if (!reward.GoldClaimed) { State.Gold += reward.Gold; reward.GoldClaimed = true; }
        if (!reward.RelicClaimed && reward.RelicId is { } relic) { AddRelic(relic); reward.RelicClaimed = true; }
        if (!reward.PotionClaimed && reward.PotionId is { } potion && State.Potions.Count < 3) State.Potions.Add(potion);
        if (reward.AfterBoss)
        {
            if (State.Act >= 3)
            {
                State.Screen = GameScreen.Victory; State.Reward = null;
                return Done("The final guardian falls. You have conquered the three acts!");
            }
            State.Act++; Heal(State.MaxHp / 5); CreateMap(); ReturnToMap();
            return Done($"Act {State.Act} begins. Recovered 20% Max HP for the climb ahead.");
        }
        ReturnToMap(); return Done("Choose your next room.");
    }

    private void CreateShop()
    {
        State.Screen = GameScreen.Shop;
        var shop = new ShopState { RemoveCost = 65 + (State.Act - 1) * 15 };
        while (shop.Offers.Count < 4)
        {
            var card = RandomRewardCard();
            if (shop.Offers.Any(o => o.Card?.Id == card.Id)) continue;
            int price = Catalog.GetCard(card.Id).Rarity switch { CardRarity.Rare => 120, CardRarity.Uncommon => 68, _ => 42 };
            shop.Offers.Add(new ShopOffer { Card = card, Price = price + Next(16) });
        }
        shop.Offers.Add(new ShopOffer { RelicId = RandomRelic(), Price = 135 });
        shop.Offers.Add(new ShopOffer { PotionId = PotionIds[Next(PotionIds.Count)], Price = 32 });
        State.Shop = shop;
    }
    public ActionResult BuyShopOffer(int index)
    {
        if (State.Screen != GameScreen.Shop || State.Shop is not { } shop || index < 0 || index >= shop.Offers.Count)
            return ActionResult.Fail("Choose an item in this shop.");
        var offer = shop.Offers[index];
        if (offer.Sold) return ActionResult.Fail("That item has been sold.");
        if (State.Gold < offer.Price) return ActionResult.Fail("Not enough Gold.");
        if (offer.PotionId is not null && State.Potions.Count >= 3) return ActionResult.Fail("All potion slots are full.");
        State.Gold -= offer.Price; offer.Sold = true;
        if (offer.Card is { } card) State.Deck.Add(card.Copy());
        if (offer.RelicId is { } relic) AddRelic(relic);
        if (offer.PotionId is { } potion) State.Potions.Add(potion);
        return Done("Purchase complete.");
    }
    public ActionResult SkipRemovalReward()
    {
        if (State.Screen != GameScreen.Reward || State.Reward is not { RemovalChoices: > 0 } reward) return ActionResult.Fail("No removal reward remains.");
        reward.RemovalChoices--; return Done("Skipped the removal reward.");
    }
    public ActionResult RemoveDeckCard(int deckIndex)
    {
        if (State.Screen == GameScreen.Reward && State.Reward is { RemovalChoices: > 0 } reward)
        {
            if (deckIndex < 0 || deckIndex >= State.Deck.Count || State.Deck.Count <= 1) return ActionResult.Fail("Choose a card in your deck.");
            if (Catalog.Keywords(State.Deck[deckIndex]).HasFlag(CardKeyword.Eternal)) return ActionResult.Fail("Eternal cards cannot be removed.");
            string removed = Catalog.CardName(State.Deck[deckIndex]); State.Deck.RemoveAt(deckIndex); reward.RemovalChoices--;
            return Done($"Removed {removed} from the deck.");
        }
        if (State.Screen != GameScreen.Shop || State.Shop is not { } shop || shop.RemoveUsed)
            return ActionResult.Fail("Card removal is not available.");
        if (deckIndex < 0 || deckIndex >= State.Deck.Count) return ActionResult.Fail("Choose a card in your deck.");
        if (Catalog.Keywords(State.Deck[deckIndex]).HasFlag(CardKeyword.Eternal)) return ActionResult.Fail("Eternal cards cannot be removed.");
        if (State.Deck.Count <= 5) return ActionResult.Fail("Keep at least five cards in your deck.");
        if (State.Gold < shop.RemoveCost) return ActionResult.Fail($"Removing a card costs {shop.RemoveCost} Gold.");
        string name = Catalog.CardName(State.Deck[deckIndex]); State.Gold -= shop.RemoveCost;
        State.Deck.RemoveAt(deckIndex); shop.RemoveUsed = true;
        return Done($"Removed {name} from the deck.");
    }
    public ActionResult LeaveShop()
    {
        if (State.Screen != GameScreen.Shop) return ActionResult.Fail("You are not in a shop.");
        ReturnToMap(); return Done("Left the merchant.");
    }
    public ActionResult RestHeal()
    {
        if (State.Screen != GameScreen.Rest) return ActionResult.Fail("You can rest only at a campfire.");
        int before = State.Hp; Heal(Math.Max(1, State.MaxHp * 3 / 10)); ReturnToMap();
        return Done($"Rested and recovered {State.Hp - before} HP.");
    }
    public ActionResult RestUpgrade(int deckIndex)
    {
        if (State.Screen != GameScreen.Rest || deckIndex < 0 || deckIndex >= State.Deck.Count)
            return ActionResult.Fail("Choose a card to upgrade at this campfire.");
        var card = State.Deck[deckIndex];
        if (!Catalog.CanUpgrade(card)) return ActionResult.Fail("That card cannot be upgraded.");
        card.Upgraded = true; ReturnToMap(); return Done($"Upgraded {Catalog.CardName(card)}.");
    }

    private void CreateEvent()
    {
        State.Screen = GameScreen.Event;
        int which = Next(Character.Id == "ironclad" ? 6 : 8);
        if (which >= 6)
        {
            var ancients = Catalog.Cards.Values.Where(c => c.CharacterId == Character.Id && c.Rarity == CardRarity.Ancient).ToArray();
            State.Event = Event("character_ancient", "The Forgotten Cache", "Two ancient techniques wait in the dust. Choose one to carry onward.",
                ancients.Select(c => (c.Name, c.Description)).Concat(Character.Id == "defect" && HasRelic("cracked_core")
                    ? new[] { ("Infused Core", "Replace Cracked Core with Infused Core.") } : []).ToArray());
            return;
        }
        State.Event = which switch
        {
            0 => Event("shrine", "The Ember Shrine", "A quiet flame burns inside a stone blade. It asks for an offering, not a prayer.",
                ("Temper a weapon", "Pay 35 Gold. Upgrade two random cards."), ("Warm your hands", "Heal 10 HP.")),
            1 => Event("spring", "The Crimson Spring", "Red water rises through a crack in the old tower. Its heat is strangely comforting.",
                ("Drink deeply", "Lose 8 HP. Gain 10 Max HP."), ("Wash your wounds", "Heal 16 HP.")),
            2 => Event("purse", "A Fallen Expedition", "An abandoned pack hangs above the ravine. Coins glimmer beside a fraying rope.",
                ("Reach for the pack", "Gain 55 Gold. Lose 6 HP."), ("Move on", "Leave unharmed.")),
            3 => Event("library", "The Wandering Library", "A bookkeeper made of paper offers you an unfinished combat manual.",
                ("Exchange a basic technique", "Transform your first Strike or Defend into an Uncommon card."), ("Sell a field report", "Gain 25 Gold.")),
            4 => Event("relic", "The Brass Collector", "A hooded collector reveals a relic beneath a velvet cloth. Everything has a price.",
                ("Pay in coin", "Pay 60 Gold. Obtain a random relic."), ("Pay in blood", "Lose 12 HP. Obtain a random relic."), ("Refuse", "Leave unharmed.")),
            _ => Event("forge", "An Echo at the Forge", "A hammer still moves in the empty forge. A bell sounds whenever the steel remembers a name.",
                ("Keep the rhythm", "Gain an upgraded Uncommon card. Lose 5 HP."), ("Take the tools", "Gain a random potion, if a slot is free."))
        };
    }
    private static EventState Event(string id, string title, string body, params (string Label, string Description)[] options)
        => new() { Id = id, Title = title, Body = body, Options = options.Select(o => new EventOption { Label = o.Label, Description = o.Description }).ToList() };
    public ActionResult ChooseEventOption(int index)
    {
        if (State.Screen != GameScreen.Event || State.Event is not { } room || index < 0 || index >= room.Options.Count)
            return ActionResult.Fail("Choose an option from this event.");
        switch (room.Id)
        {
            case "character_ancient":
                var ancients = Catalog.Cards.Values.Where(c => c.CharacterId == Character.Id && c.Rarity == CardRarity.Ancient).ToArray();
                if (index < ancients.Length) State.Deck.Add(new(ancients[index].Id));
                else if (Character.Id == "defect" && HasRelic("cracked_core")) { State.Relics.Remove("cracked_core"); AddRelic("infused_core"); }
                else return ActionResult.Fail("Choose an available ancient technique.");
                break;
            case "shrine":
                if (index == 0)
                {
                    if (State.Gold < 35) return ActionResult.Fail("The shrine asks for 35 Gold.");
                    State.Gold -= 35; UpgradeRandom(2);
                }
                else Heal(10);
                break;
            case "spring":
                if (index == 0) { State.Hp = Math.Max(0, State.Hp - 8); State.MaxHp += 10; }
                else Heal(16);
                break;
            case "purse": if (index == 0) { State.Gold += 55; State.Hp = Math.Max(0, State.Hp - 6); } break;
            case "library":
                if (index == 0)
                {
                    int old = State.Deck.FindIndex(c => c.Id is "strike" or "defend" || c.Id.EndsWith("_strike") || c.Id.EndsWith("_defend"));
                    if (old < 0) return ActionResult.Fail("You have no basic Strike or Defend to exchange.");
                    var cards = Catalog.RewardCards(Character.Id).Where(c => c.Rarity == CardRarity.Uncommon).ToArray();
                    State.Deck[old] = new CardInstance(cards[Next(cards.Length)].Id);
                }
                else State.Gold += 25;
                break;
            case "relic":
                if (index == 0)
                {
                    if (State.Gold < 60) return ActionResult.Fail("The collector asks for 60 Gold.");
                    State.Gold -= 60; AddRelic(RandomRelic());
                }
                else if (index == 1) { State.Hp = Math.Max(0, State.Hp - 12); AddRelic(RandomRelic()); }
                break;
            case "forge":
                if (index == 0)
                {
                    var cards = Catalog.RewardCards(Character.Id).Where(c => c.Rarity == CardRarity.Uncommon).ToArray();
                    State.Deck.Add(new CardInstance(cards[Next(cards.Length)].Id, true)); State.Hp = Math.Max(0, State.Hp - 5);
                }
                else
                {
                    if (State.Potions.Count >= 3) return ActionResult.Fail("Your potion slots are full.");
                    State.Potions.Add(PotionIds[Next(PotionIds.Count)]);
                }
                break;
        }
        string choice = room.Options[index].Label;
        ReturnToMap();
        if (State.Hp == 0) State.Screen = GameScreen.Defeat;
        return Done(choice + ".");
    }
    private void UpgradeRandom(int count)
    {
        var candidates = State.Deck.Where(Catalog.CanUpgrade).ToList();
        Shuffle(candidates);
        foreach (var card in candidates.Take(count)) card.Upgraded = true;
    }

    private ActionResult UsePotionCore(int potionIndex, int targetIndex = -1)
    {
        if (potionIndex < 0 || potionIndex >= State.Potions.Count || State.Screen is GameScreen.Victory or GameScreen.Defeat)
            return ActionResult.Fail("That potion is not available.");
        string id = State.Potions[potionIndex];
        if (id != "heal" && State.Screen != GameScreen.Combat) return ActionResult.Fail("Use this potion in combat.");
        var battle = State.Battle;
        if (Catalog.PotionTarget(id) == CardTarget.Enemy && (battle is null || targetIndex < 0 || targetIndex >= battle.Enemies.Count || battle.Enemies[targetIndex].Hp <= 0))
            return ActionResult.Fail("Choose a living enemy to target.");
        switch (id)
        {
            case "heal": Heal(15); break;
            case "fire": HurtEnemy(battle!.Enemies[targetIndex], 20, ignoreBlock: true); break;
            case "strength": battle!.Strength += 2; break;
            case "block": GainBlock(12); break;
            case "energy": battle!.Energy += 2; break;
            case "draw": Draw(3); break;
            case "poison_potion": ApplyPoison(battle!.Enemies[targetIndex], 6); break;
            case "ghost_in_a_jar": AddPower("intangible", 1); break;
            case "cunning_potion": GenerateCards("shiv", 3, true); break;
            case "focus_potion": Resources.Focus += 2; break;
            case "essence_of_darkness": ChannelOrb(OrbKind.Dark, Resources.OrbSlots); break;
            case "potion_of_capacity": ChangeOrbSlots(2); break;
            case "star_potion": GainStars(3); break;
            case "cosmic_concoction": GenerateColorless(3, true); break;
            case "kings_courage": ForgeBlade(15); break;
            case "potion_of_doom": ApplyDoom(battle!.Enemies[targetIndex], 33); break;
            case "pot_of_ghouls": GenerateCards("soul", 2); break;
            case "bone_brew": SummonOsty(15); break;
            default: return ActionResult.Fail("Unknown potion.");
        }
        State.Potions.RemoveAt(potionIndex);
        CheckBattleEnd();
        return Done($"Used {Catalog.PotionName(id)}.");
    }
}
