using System.Collections.ObjectModel;

namespace Spire.Core;

/// <summary>Hand-authored content for the independent rules engine.</summary>
public static partial class Catalog
{
    public static IReadOnlyList<string> PotionIds { get; } = Array.AsReadOnly(new[] { "heal", "fire", "strength", "block", "energy", "draw" }.Concat(CharacterItemData.Potions.Keys).ToArray());
    public static IReadOnlyDictionary<string, PotionDefinition> CharacterPotions => CharacterItemData.Potions;
    private static CardDefinition C(string id, string name, int cost, CardKind kind, CardRarity rarity,
        CardTarget target, string text, string upgrade) => new(id, name, cost,
            id is "wound" or "burn" or "dazed" ? CardKind.Status : kind, rarity, target, text, upgrade,
            Keywords: id switch { "wound" or "burn" => CardKeyword.Unplayable, "dazed" => CardKeyword.Unplayable | CardKeyword.Ethereal, _ => CardKeyword.None });

    public static IReadOnlyDictionary<string, CardDefinition> Cards { get; } =
        new ReadOnlyDictionary<string, CardDefinition>(new[]
        {
            C("strike", "Strike", 1, CardKind.Attack, CardRarity.Basic, CardTarget.Enemy, "Deal 6 damage.", "Deal 9 damage."),
            C("defend", "Defend", 1, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Gain 5 Block.", "Gain 8 Block."),
            C("bash", "Bash", 2, CardKind.Attack, CardRarity.Basic, CardTarget.Enemy, "Deal 8 damage. Apply 2 Vulnerable.", "Deal 10 damage. Apply 3 Vulnerable."),
            C("cleave", "Cleave", 1, CardKind.Attack, CardRarity.Common, CardTarget.AllEnemies, "Deal 8 damage to all enemies.", "Deal 11 damage to all enemies."),
            C("pommel", "Pommel Strike", 1, CardKind.Attack, CardRarity.Common, CardTarget.Enemy, "Deal 9 damage. Draw 1 card.", "Deal 10 damage. Draw 2 cards."),
            C("shrug", "Shrug It Off", 1, CardKind.Skill, CardRarity.Common, CardTarget.Self, "Gain 8 Block. Draw 1 card.", "Gain 11 Block. Draw 1 card."),
            C("iron_wave", "Iron Wave", 1, CardKind.Attack, CardRarity.Common, CardTarget.Enemy, "Gain 5 Block. Deal 5 damage.", "Gain 7 Block. Deal 7 damage."),
            C("twin_strike", "Twin Strike", 1, CardKind.Attack, CardRarity.Common, CardTarget.Enemy, "Deal 5 damage twice.", "Deal 7 damage twice."),
            C("anger", "Anger", 0, CardKind.Attack, CardRarity.Common, CardTarget.Enemy, "Deal 6 damage. Add a copy to your discard pile.", "Deal 8 damage. Add a copy to your discard pile."),
            C("boomerang", "Sword Boomerang", 1, CardKind.Attack, CardRarity.Common, CardTarget.AllEnemies, "Deal 3 damage to a random enemy 3 times.", "Deal 3 damage to a random enemy 4 times."),
            C("thunderclap", "Thunderclap", 1, CardKind.Attack, CardRarity.Common, CardTarget.AllEnemies, "Deal 4 damage and apply 1 Vulnerable to all enemies.", "Deal 7 damage and apply 1 Vulnerable to all enemies."),
            C("heavy_blade", "Heavy Blade", 2, CardKind.Attack, CardRarity.Common, CardTarget.Enemy, "Deal 14 damage. Strength affects this attack 3 times.", "Deal 14 damage. Strength affects this attack 5 times."),
            C("clothesline", "Clothesline", 2, CardKind.Attack, CardRarity.Common, CardTarget.Enemy, "Deal 12 damage. Apply 2 Weak.", "Deal 14 damage. Apply 3 Weak."),
            C("headbutt", "Headbutt", 1, CardKind.Attack, CardRarity.Common, CardTarget.Enemy, "Deal 9 damage. Put the last discarded card on top of your draw pile.", "Deal 12 damage. Put the last discarded card on top of your draw pile."),
            C("body_slam", "Body Slam", 1, CardKind.Attack, CardRarity.Common, CardTarget.Enemy, "Deal damage equal to your Block.", "Costs 0. Deal damage equal to your Block."),
            C("true_grit", "True Grit", 1, CardKind.Skill, CardRarity.Common, CardTarget.Self, "Gain 7 Block. Exhaust the leftmost other card in your hand.", "Gain 10 Block. Exhaust the leftmost other card in your hand."),
            C("armaments", "Armaments", 1, CardKind.Skill, CardRarity.Common, CardTarget.Self, "Gain 5 Block. Upgrade the leftmost unupgraded card in hand for this combat.", "Gain 5 Block. Upgrade every card in hand for this combat."),
            C("flex", "Flex", 0, CardKind.Skill, CardRarity.Common, CardTarget.Self, "Gain 2 Strength this turn.", "Gain 4 Strength this turn."),
            C("wild_strike", "Wild Strike", 1, CardKind.Attack, CardRarity.Common, CardTarget.Enemy, "Deal 12 damage. Shuffle a Wound into your draw pile.", "Deal 17 damage. Shuffle a Wound into your draw pile."),
            C("disarm", "Disarm", 1, CardKind.Skill, CardRarity.Uncommon, CardTarget.Enemy, "Enemy loses 2 Strength. Exhaust.", "Enemy loses 3 Strength. Exhaust."),
            C("battle_trance", "Battle Trance", 0, CardKind.Skill, CardRarity.Uncommon, CardTarget.Self, "Draw 3 cards. You cannot draw more cards this turn.", "Draw 4 cards. You cannot draw more cards this turn."),
            C("inflame", "Inflame", 1, CardKind.Power, CardRarity.Uncommon, CardTarget.Self, "Gain 2 Strength for this combat.", "Gain 3 Strength for this combat."),
            C("metallicize", "Metallicize", 1, CardKind.Power, CardRarity.Uncommon, CardTarget.Self, "At the end of your turn, gain 3 Block.", "At the end of your turn, gain 4 Block."),
            C("rage", "Rage", 0, CardKind.Skill, CardRarity.Uncommon, CardTarget.Self, "Whenever you play an Attack this turn, gain 3 Block.", "Whenever you play an Attack this turn, gain 5 Block."),
            C("rupture", "Rupture", 1, CardKind.Power, CardRarity.Uncommon, CardTarget.Self, "Whenever a card costs you HP, gain 1 Strength.", "Whenever a card costs you HP, gain 2 Strength."),
            C("combust", "Combust", 1, CardKind.Power, CardRarity.Uncommon, CardTarget.Self, "At the end of your turn, lose 1 HP and deal 5 damage to all enemies.", "At the end of your turn, lose 1 HP and deal 7 damage to all enemies."),
            C("hemokinesis", "Hemokinesis", 1, CardKind.Attack, CardRarity.Uncommon, CardTarget.Enemy, "Lose 2 HP. Deal 15 damage.", "Lose 2 HP. Deal 20 damage."),
            C("whirlwind", "Whirlwind", -1, CardKind.Attack, CardRarity.Uncommon, CardTarget.AllEnemies, "Spend all Energy. Deal 5 damage to all enemies for each Energy spent.", "Spend all Energy. Deal 8 damage to all enemies for each Energy spent."),
            C("burning_pact", "Burning Pact", 1, CardKind.Skill, CardRarity.Uncommon, CardTarget.Self, "Exhaust the leftmost other card in hand. Draw 2 cards.", "Exhaust the leftmost other card in hand. Draw 3 cards."),
            C("flame_barrier", "Flame Barrier", 2, CardKind.Skill, CardRarity.Uncommon, CardTarget.Self, "Gain 12 Block. This turn, attackers take 4 damage per hit.", "Gain 16 Block. This turn, attackers take 6 damage per hit."),
            C("sentry_stance", "Sentry Stance", 1, CardKind.Skill, CardRarity.Uncommon, CardTarget.Self, "Gain 10 Block. Gain 1 Dexterity this combat. Exhaust.", "Gain 13 Block. Gain 2 Dexterity this combat. Exhaust."),
            C("offering", "Offering", 0, CardKind.Skill, CardRarity.Rare, CardTarget.Self, "Lose 3 HP. Gain 2 Energy. Draw 3 cards. Exhaust.", "Lose 3 HP. Gain 2 Energy. Draw 5 cards. Exhaust."),
            C("impervious", "Impervious", 2, CardKind.Skill, CardRarity.Rare, CardTarget.Self, "Gain 30 Block. Exhaust.", "Gain 40 Block. Exhaust."),
            C("shockwave", "Shockwave", 2, CardKind.Skill, CardRarity.Rare, CardTarget.AllEnemies, "Apply 3 Weak and Vulnerable to all enemies. Exhaust.", "Apply 5 Weak and Vulnerable to all enemies. Exhaust."),
            C("bludgeon", "Bludgeon", 3, CardKind.Attack, CardRarity.Rare, CardTarget.Enemy, "Deal 32 damage.", "Deal 42 damage."),
            C("immolate", "Immolate", 2, CardKind.Attack, CardRarity.Rare, CardTarget.AllEnemies, "Deal 21 damage to all enemies. Add a Burn to your discard pile.", "Deal 28 damage to all enemies. Add a Burn to your discard pile."),
            C("corruption", "Corruption", 3, CardKind.Power, CardRarity.Rare, CardTarget.Self, "Skills cost 0 Energy. Whenever you play a Skill, Exhaust it.", "Costs 2. Skills cost 0 Energy. Whenever you play a Skill, Exhaust it."),
            C("demon_form", "Demon Form", 3, CardKind.Power, CardRarity.Rare, CardTarget.Self, "At the start of each turn, gain 2 Strength.", "At the start of each turn, gain 3 Strength."),
            C("barricade", "Barricade", 3, CardKind.Power, CardRarity.Rare, CardTarget.Self, "Your Block is no longer removed at the start of your turn.", "Costs 2. Your Block is no longer removed at the start of your turn."),
            C("limit_break", "Limit Break", 1, CardKind.Skill, CardRarity.Rare, CardTarget.Self, "Double your Strength. Exhaust.", "Double your Strength."),
            C("feed", "Feed", 1, CardKind.Attack, CardRarity.Rare, CardTarget.Enemy, "Deal 10 damage. If fatal, gain 3 Max HP. Exhaust.", "Deal 12 damage. If fatal, gain 4 Max HP. Exhaust."),
            C("wound", "Wound", 99, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Unplayable. A dead card for this combat.", "Unplayable. A dead card for this combat."),
            C("burn", "Burn", 99, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Unplayable. At end of turn, take 2 damage if this is in your hand. Block can absorb it.", "Unplayable. At end of turn, take 2 damage if this is in your hand. Block can absorb it."),
            C("dazed", "Dazed", 99, CardKind.Skill, CardRarity.Basic, CardTarget.Self, "Unplayable. Exhausts at the end of your turn.", "Unplayable. Exhausts at the end of your turn.")
        }.Concat(CharacterCards.Definitions).ToDictionary(c => c.Id, StringComparer.Ordinal));

    public static IReadOnlyDictionary<string, RelicDefinition> Relics { get; } =
        new ReadOnlyDictionary<string, RelicDefinition>(new[]
        {
            new RelicDefinition("burning_blood", "Burning Blood", "After winning a combat, heal 6 HP."),
            new RelicDefinition("anchor", "Anchor", "Start each combat with 10 Block."),
            new RelicDefinition("bag", "Bag of Preparation", "Draw 2 extra cards on the first turn."),
            new RelicDefinition("vajra", "Vajra", "Start each combat with 1 Strength."),
            new RelicDefinition("smooth_stone", "Smooth Stone", "Start each combat with 1 Dexterity."),
            new RelicDefinition("lantern", "Lantern", "Gain 1 extra Energy on the first turn."),
            new RelicDefinition("red_skull", "Red Skull", "Your attacks gain 3 Strength while at or below half HP."),
            new RelicDefinition("happy_flower", "Happy Flower", "Gain 1 extra Energy every third turn."),
            new RelicDefinition("fan", "Ornamental Fan", "Every third Attack you play in a combat grants 4 Block."),
            new RelicDefinition("marbles", "Bag of Marbles", "All enemies start combat with 1 Vulnerable."),
            new RelicDefinition("meat", "Meat on the Bone", "Heal 12 after combat if at or below half HP."),
            new RelicDefinition("old_coin", "Old Coin", "Gain 150 Gold when acquired."),
            new RelicDefinition("blood_vial", "Blood Vial", "Heal 2 HP at the start of each combat."),
            new RelicDefinition("strawberry", "Strawberry", "Gain 7 Max HP and heal 7 when acquired."),
            new RelicDefinition("black_blood", "Black Blood", "Your after-combat healing becomes 12 HP."),
            new RelicDefinition("cinder_core", "Cinder Core", "Gain 1 extra Energy each turn."),
            new RelicDefinition("frozen_egg", "Frozen Egg", "New Power cards from rewards arrive upgraded."),
            new RelicDefinition("golden_idol", "Golden Idol", "Combat Gold rewards are increased by 25%."),
            new RelicDefinition("ring_of_the_snake", "Ring of the Snake", "Draw 2 additional cards on the first turn of combat.", "silent"),
            new RelicDefinition("divine_right", "Divine Right", "At the start of combat, gain 3 Stars.", "regent"),
            new RelicDefinition("bound_phylactery", "Bound Phylactery", "Summon 1 at combat start and at the start of each later turn.", "necrobinder"),
            new RelicDefinition("cracked_core", "Cracked Core", "At the start of combat, channel 1 Lightning Orb.", "defect")
        }.Concat(CharacterItemData.Relics).GroupBy(r => r.Id, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Last(), StringComparer.Ordinal));

    public static CardDefinition GetCard(string id) => Cards.TryGetValue(id, out var card)
        ? card : throw new ArgumentException($"Unknown card '{id}'.", nameof(id));
    public static string Describe(CardInstance card) => card.Upgraded ? GetCard(card.Id).UpgradedDescription : GetCard(card.Id).Description;
    public static string CardName(CardInstance card) => GetCard(card.Id).Name + (card.Upgraded ? "+" : "");
    public static bool CanUpgrade(CardInstance card) => !card.Upgraded && GetCard(card.Id).CanUpgrade && GetCard(card.Id).Cost < 99;
    public static CardKeyword Keywords(CardInstance card) => (card.Upgraded ? GetCard(card.Id).UpgradedKeywords ?? GetCard(card.Id).Keywords : GetCard(card.Id).Keywords)
        | card.ExtraKeywords | card.TurnKeywords;
    public static int StarCost(CardInstance card) => card.Upgraded ? GetCard(card.Id).UpgradedStarCost ?? GetCard(card.Id).StarCost : GetCard(card.Id).StarCost;
    public static IEnumerable<CardDefinition> RewardCards(string characterId) => Cards.Values.Where(c => c.CharacterId == characterId &&
        c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare && !c.Keywords.HasFlag(CardKeyword.MultiplayerOnly));
    public static bool CanGenerateInCombat(CardDefinition card) => !card.Keywords.HasFlag(CardKeyword.MultiplayerOnly) &&
        card.Id is not ("the_hunt" or "eidolon" or "transfigure" or "royalties" or "nightmare" or "colorless_alchemize" or "colorless_hand_of_greed" or "colorless_hidden_gem");
    public static bool RelicAvailable(string id, string characterId) => Relics[id].CharacterId is "shared" || Relics[id].CharacterId == characterId;
    public static bool PotionAvailable(string id, string characterId) => !CharacterItemData.Potions.TryGetValue(id, out var potion) || potion.CharacterId == characterId;
    public static CardTarget PotionTarget(string id) => CharacterItemData.Potions.TryGetValue(id, out var potion) ? potion.Target : id == "fire" ? CardTarget.Enemy : CardTarget.Self;
    public static PotionDefinition? CharacterPotion(string id) => CharacterItemData.Potions.GetValueOrDefault(id);
    public static int PrintedCost(CardInstance card) => card.Upgraded ? GetCard(card.Id).UpgradedCost ?? (card.Id switch
    {
        "body_slam" => 0, "corruption" or "barricade" => 2, _ => GetCard(card.Id).Cost
    }) : GetCard(card.Id).Cost;
    public static string PotionName(string id) => id switch
    {
        "heal" => "Healing Draught", "fire" => "Fire Flask", "strength" => "Strength Tonic",
        "block" => "Stone Skin", "energy" => "Liquid Ember", "draw" => "Clarity",
        _ => CharacterItemData.Potions.TryGetValue(id, out var potion) ? potion.Name : "Unknown Potion"
    };
    public static string PotionDescription(string id) => id switch
    {
        "heal" => "Heal 15 HP.", "fire" => "Deal 20 damage to one enemy, ignoring Block.",
        "strength" => "Gain 2 Strength this combat.", "block" => "Gain 12 Block.",
        "energy" => "Gain 2 Energy this turn.", "draw" => "Draw 3 cards.", _ => CharacterItemData.Potions.TryGetValue(id, out var potion) ? potion.Description : ""
    };
}
