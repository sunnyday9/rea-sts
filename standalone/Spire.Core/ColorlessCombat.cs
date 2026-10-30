namespace Spire.Core;

public sealed partial class GameSession
{
    private bool ExecuteColorlessCard(CardInstance card, EnemyState? target, int spent)
    {
        var b = State.Battle!; bool up = card.Upgraded;
        int V(int normal, int upgraded) => up ? upgraded : normal;
        switch (card.Id)
        {
            case "colorless_alchemize": if (State.Potions.Count < 3) State.Potions.Add(PotionIds[Next(PotionIds.Count)]); break;
            case "colorless_anointed":
                var rares = b.DrawPile.Where(c => Catalog.GetCard(c.Id).Rarity == CardRarity.Rare).ToList(); Shuffle(rares);
                foreach (var rare in rares.Take(10 - b.Hand.Count)) { b.DrawPile.Remove(rare); b.Hand.Add(rare); }
                break;
            case "colorless_automation": AddPower("automation", 1); break;
            case "colorless_beat_down":
                var attacks = b.Discard.Where(c => Catalog.GetCard(c.Id).Kind == CardKind.Attack && !Catalog.Keywords(c).HasFlag(CardKeyword.Unplayable)).ToList(); Shuffle(attacks);
                foreach (var attack in attacks.Take(V(3, 4))) Resources.DeferredPlays.Add(new() { Card = attack, ParentDepth = Resources.InFlight.Count });
                ResolveDeferredPlays(Resources.InFlight.Count); break;
            case "colorless_bolas": Attack(target!, V(3, 4)); break;
            case "colorless_calamity": AddPower("calamity", 1); break;
            case "colorless_catastrophe":
                for (int i = 0; i < V(2, 3) && b.DrawPile.Count > 0; i++)
                {
                    var playable = b.DrawPile.Where(c => !Catalog.Keywords(c).HasFlag(CardKeyword.Unplayable)).ToArray();
                    if (playable.Length == 0) playable = b.DrawPile.ToArray();
                    var other = playable[Next(playable.Length)]; Resources.DeferredPlays.Add(new() { Card = other, ParentDepth = Resources.InFlight.Count });
                    ResolveDeferredPlays(Resources.InFlight.Count); if (b.Choice is not null) break;
                }
                break;
            case "colorless_dark_shackles": TemporaryEnemyStrength(target!, -V(9, 15)); break;
            case "colorless_discovery": OfferGeneratedCards(card, Catalog.RewardCards(Character.Id).Where(Catalog.CanGenerateInCombat).ToArray(), free: true); break;
            case "colorless_dramatic_entrance": AttackAll(V(11, 15)); break;
            case "colorless_entropy": AddPower("entropy", 1); break;
            case "colorless_equilibrium": GainBlock(V(13, 16)); AddPower("retain_hand_once", 1); break;
            case "colorless_eternal_armor": AddPower("plating", V(9, 12)); break;
            case "colorless_fasten": AddPower("fasten", V(4, 6)); break;
            case "colorless_finesse": GainBlock(V(4, 7)); Draw(1); break;
            case "colorless_fisticuffs": int damage = PlayerAttackDamage(V(7, 9), target!); Attack(target!, V(7, 9)); GainBlock(damage); break;
            case "colorless_flash_of_steel": Attack(target!, V(5, 8)); Draw(1); break;
            case "colorless_gold_axe": Attack(target!, Resources.CardsFinishedThisCombat); break;
            case "colorless_hand_of_greed": Attack(target!, V(20, 25)); if (target!.Hp == 0) State.Gold += V(20, 25); break;
            case "colorless_hidden_gem":
                var eligible = b.DrawPile.Where(c => c.BonusReplays == 0 && !Catalog.Keywords(c).HasFlag(CardKeyword.Unplayable)).ToArray();
                var preferred = eligible.Where(c => Catalog.GetCard(c.Id).Kind != CardKind.Status).ToArray(); if (preferred.Length > 0) eligible = preferred;
                if (eligible.Length > 0) eligible[Next(eligible.Length)].BonusReplays += V(2, 3);
                break;
            case "colorless_impatience": if (!b.Hand.Any(c => Catalog.GetCard(c.Id).Kind == CardKind.Attack)) Draw(V(2, 3)); break;
            case "colorless_jack_of_all_trades": GenerateColorless(V(1, 2), excluded: "colorless_jack_of_all_trades"); break;
            case "colorless_jackpot":
                Attack(target!, V(25, 30)); var zeros = Catalog.RewardCards(Character.Id).Where(c => c.Cost == 0).ToArray();
                if (zeros.Length > 0) for (int i = 0; i < 3; i++) GenerateCards(zeros[Next(zeros.Length)].Id, 1, up);
                break;
            case "colorless_master_of_strategy": Draw(V(3, 4)); break;
            case "colorless_mayhem": AddPower("mayhem", 1); break;
            case "colorless_mind_blast": Attack(target!, b.DrawPile.Count); break;
            case "colorless_nostalgia": AddPower("nostalgia", 1); break;
            case "colorless_omnislice":
                int splash = PlayerAttackDamage(V(8, 11), target!); Attack(target!, V(8, 11));
                foreach (var enemy in Living().Where(e => e != target)) HurtEnemy(enemy, splash);
                break;
            case "colorless_panache": AddPower("panache", V(10, 14)); break;
            case "colorless_panic_button": GainBlock(V(30, 40)); AddPower("no_card_block", 2); break;
            case "colorless_prep_time": AddPower("prep_time", V(4, 6)); break;
            case "colorless_production": b.Energy += V(2, 3); break;
            case "colorless_prolong": AddPower("block_next_turn", b.Block); break;
            case "colorless_prowess": b.Strength += V(1, 2); b.Dexterity += V(1, 2); break;
            case "colorless_purity": SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Exhaust, V(3, 5), optional: true); break;
            case "colorless_rend": Attack(target!, V(10, 12) + V(5, 8) * DebuffKinds(target!)); break;
            case "colorless_restlessness": if (b.Hand.Count == 0) { Draw(V(2, 3)); b.Energy += V(2, 3); } break;
            case "colorless_rolling_boulder": AddPower("rolling_boulder", V(5, 10)); break;
            case "colorless_salvo": Attack(target!, V(12, 16)); AddPower("retain_hand_once", 1); break;
            case "colorless_scrawl": Draw(10 - b.Hand.Count); break;
            case "colorless_secret_technique": SelectCards(card, CardChoiceZone.Draw, CardChoiceAction.ReturnToHand, 1, filter: c => Catalog.GetCard(c.Id).Kind == CardKind.Skill); break;
            case "colorless_secret_weapon": SelectCards(card, CardChoiceZone.Draw, CardChoiceAction.ReturnToHand, 1, filter: c => Catalog.GetCard(c.Id).Kind == CardKind.Attack); break;
            case "colorless_seeker_strike":
                Attack(target!, V(9, 12)); SelectCards(card, CardChoiceZone.Draw, CardChoiceAction.ReturnToHand, 1, sample: 3);
                break;
            case "colorless_shockwave": foreach (var enemy in Living()) { ApplyWeak(enemy, V(3, 5)); ApplyVulnerable(enemy, V(3, 5)); } break;
            case "colorless_splash":
                var pool = Catalog.Cards.Values.Where(c => c.CharacterId != Character.Id && c.CharacterId != "colorless" && c.Kind == CardKind.Attack &&
                    c.Rarity is CardRarity.Common or CardRarity.Uncommon or CardRarity.Rare && !c.Keywords.HasFlag(CardKeyword.MultiplayerOnly) && Catalog.CanGenerateInCombat(c)).ToArray();
                OfferGeneratedCards(card, pool, free: true); break;
            case "colorless_stratagem": AddPower("stratagem", 1); break;
            case "colorless_the_bomb": Resources.Bombs.Add(new() { Damage = V(40, 50) }); break;
            case "colorless_the_gambit": GainBlock(V(50, 75)); AddPower("the_gambit", 1); break;
            case "colorless_thinking_ahead": Draw(2); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.PutOnTop, 1); break;
            case "colorless_thrumming_hatchet": Attack(target!, V(11, 14)); break;
            case "colorless_ultimate_defend": GainBlock(V(11, 15)); break;
            case "colorless_ultimate_strike": Attack(target!, V(14, 20)); break;
            case "colorless_volley":
                for (int i = 0; i < spent && Living().Count > 0; i++) { var alive = Living(); Attack(alive[Next(alive.Count)], V(10, 14)); }
                break;
            default: return false;
        }
        return true;
    }

    private static int DebuffKinds(EnemyState enemy) => (enemy.Weak > 0 ? 1 : 0) + (enemy.Vulnerable > 0 ? 1 : 0) +
        (enemy.Poison > 0 ? 1 : 0) + (enemy.Doom > 0 ? 1 : 0) + (enemy.Strength < 0 ? 1 : 0) +
        (enemy.Powers?.Count(p => p.Value > 0 && p.Key is not "restore_strength") ?? 0);

    private void OfferGeneratedCards(CardInstance source, IReadOnlyList<CardDefinition> candidates, bool free)
    {
        var pool = candidates.ToList(); var choice = new CardChoice { SourceId = source.Id, Upgraded = source.Upgraded,
            Zone = CardChoiceZone.Offered, Action = CardChoiceAction.ReturnToHand, Minimum = 0, Maximum = 1 };
        while (choice.Offered.Count < 3 && pool.Count > 0)
        {
            int index = Next(pool.Count); var card = new CardInstance(pool[index].Id, source.Id == "colorless_splash" && source.Upgraded);
            if (free) { card.TurnCost = 0; card.ClearTurnCostOnPlay = true; card.TurnStarCost = 0; }
            choice.Offered.Add(card); pool.RemoveAt(index);
        }
        choice.AllowedIndices = Enumerable.Range(0, choice.Offered.Count).ToList();
        if (choice.Offered.Count > 0) PublishChoice(choice);
    }
}
