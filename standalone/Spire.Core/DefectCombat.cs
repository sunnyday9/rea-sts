namespace Spire.Core;

public sealed partial class GameSession
{
    private bool ExecuteDefectCard(CardInstance card, EnemyState? target, int spent)
    {
        var b = State.Battle!; bool up = card.Upgraded;
        int V(int normal, int upgraded) => up ? upgraded : normal;
        switch (card.Id)
        {
            case "adaptive_strike": Attack(target!, V(18, 23)); var clone = card.Copy(); clone.CombatCost = 0; clone.DeckIndex = null; b.Discard.Add(clone); GeneratedCard(clone); break;
            case "all_for_one":
                Attack(target!, V(10, 14));
                foreach (var other in b.Discard.Where(c => Catalog.GetCard(c.Id).Cost >= 0 && Catalog.GetCard(c.Id).Kind is not CardKind.Status && GetCardCost(c) == 0).ToArray())
                    if (b.Hand.Count < 10) { b.Discard.Remove(other); b.Hand.Add(other); }
                break;
            case "ball_lightning": Attack(target!, V(7, 10)); ChannelOrb(OrbKind.Lightning); break;
            case "barrage": Attack(target!, V(5, 7), Resources.Orbs.Count); break;
            case "beam_cell": Attack(target!, V(3, 4)); ApplyVulnerable(target!, V(1, 2)); break;
            case "biased_cognition": Resources.Focus += V(5, 6); AddPower("biased_cognition", 1); break;
            case "boost_away": GainBlock(V(6, 9)); GenerateStatus("dazed"); break;
            case "boot_sequence": GainBlock(V(10, 13)); break;
            case "buffer": AddPower("buffer", V(1, 2)); break;
            case "bulk_up": ChangeOrbSlots(-1); b.Strength += V(2, 3); b.Dexterity += V(2, 3); break;
            case "capacitor": ChangeOrbSlots(V(2, 3)); break;
            case "chaos": for (int i = 0; i < V(1, 2); i++) ChannelOrb((OrbKind)Next(5)); break;
            case "charge_battery": GainBlock(V(7, 10)); AddPower("energy_next_turn", 1); break;
            case "chill": ChannelOrb(OrbKind.Frost, Living().Count); break;
            case "claw":
                Attack(target!, V(3, 4) + card.PersistentBonus);
                foreach (var claw in AllCombatCards().Where(c => c.Id == "claw")) claw.PersistentBonus += V(2, 3);
                break;
            case "cold_snap": Attack(target!, V(6, 9)); ChannelOrb(OrbKind.Frost); break;
            case "compact":
                GainBlock(V(6, 7));
                foreach (var status in b.Hand.Where(IsStatus).ToArray())
                {
                    int index = b.Hand.IndexOf(status); b.Hand.RemoveAt(index); b.Hand.Insert(index, new("fuel", up));
                }
                break;
            case "compile_driver": Attack(target!, V(7, 10)); Draw(Resources.Orbs.Select(o => o.Kind).Distinct().Count()); break;
            case "consuming_shadow": ChannelOrb(OrbKind.Dark, V(2, 3)); AddPower("consuming_shadow", 1); break;
            case "coolant": AddPower("coolant", V(2, 3)); break;
            case "coolheaded": ChannelOrb(OrbKind.Frost); Draw(V(1, 2)); break;
            case "creative_ai": AddPower("creative_ai", 1); break;
            case "darkness":
                ChannelOrb(OrbKind.Dark);
                foreach (var orb in Resources.Orbs.Where(o => o.Kind == OrbKind.Dark).ToArray())
                    for (int i = 0; i < V(1, 2); i++) OrbPassive(orb);
                break;
            case "defragment": Resources.Focus += V(1, 2); break;
            case "double_energy": b.Energy *= 2; break;
            case "echo_form": AddPower("echo_form", 1); break;
            case "feral": AddPower("feral", 1); break;
            case "fight_through": GainBlock(V(13, 17)); GenerateStatus("wound", 2); break;
            case "flak_cannon":
                var statuses = AllCombatCards().Where(c => !b.Exhaust.Contains(c) && IsStatus(c)).ToArray();
                foreach (var status in statuses) ExhaustCombatCard(status);
                for (int i = 0; i < statuses.Length && Living().Count > 0; i++) { var alive = Living(); Attack(alive[Next(alive.Count)], V(8, 11)); }
                break;
            case "focused_strike": Attack(target!, V(9, 11)); TemporaryFocus(V(1, 2)); break;
            case "ftl": Attack(target!, V(5, 6)); if (FinishedCardsThisTurn() < V(3, 4)) Draw(1); break;
            case "fusion": ChannelOrb(OrbKind.Plasma); break;
            case "genetic_algorithm": GainBlock(1 + card.PersistentBonus); BuffPermanentCard(card, V(3, 4)); break;
            case "glacier": GainBlock(V(6, 9)); ChannelOrb(OrbKind.Frost, 2); break;
            case "glasswork": GainBlock(V(5, 8)); ChannelOrb(OrbKind.Glass); break;
            case "go_for_the_eyes": bool attacking = target!.IntentKind == "attack"; Attack(target, V(3, 4)); if (attacking) ApplyWeak(target, V(1, 2)); break;
            case "gunk_up": Attack(target!, V(4, 5), 3); GenerateStatus("slimed"); break;
            case "hailstorm": AddPower("hailstorm", V(6, 8)); break;
            case "helix_drill": Attack(target!, V(3, 5), Resources.EnergySpentThisTurn); break;
            case "hologram": GainBlock(V(3, 5)); SelectCards(card, CardChoiceZone.Discard, CardChoiceAction.ReturnToHand, 1); break;
            case "hotfix": TemporaryFocus(2); break;
            case "hyperbeam": AttackAll(V(24, 30)); TemporaryFocus(-3); break;
            case "ice_lance": Attack(target!, V(19, 24)); ChannelOrb(OrbKind.Frost, 3); break;
            case "iteration": AddPower("iteration", V(2, 3)); break;
            case "leap": GainBlock(V(9, 12)); break;
            case "lightning_rod": GainBlock(V(4, 7)); AddPower("lightning_rod", 2); break;
            case "loop": AddPower("loop", V(1, 2)); break;
            case "machine_learning": AddPower("machine_learning", 1); break;
            case "meteor_strike": Attack(target!, V(24, 30)); ChannelOrb(OrbKind.Plasma, 3); break;
            case "modded": ChangeOrbSlots(1); Draw(V(1, 2)); card.CombatCost = (card.CombatCost ?? Catalog.PrintedCost(card)) + 1; break;
            case "momentum_strike": Attack(target!, V(11, 15)); card.CombatCost = 0; break;
            case "multi_cast": EvokeOrb(0, spent + V(0, 1)); break;
            case "null": Attack(target!, V(10, 13)); ApplyWeak(target!, V(1, 2)); ChannelOrb(OrbKind.Dark); break;
            case "overclock": Draw(V(2, 3)); GenerateStatus("burn"); break;
            case "quadcast": EvokeOrb(0, 4); break;
            case "rainbow": ChannelOrb(OrbKind.Lightning); ChannelOrb(OrbKind.Frost); ChannelOrb(OrbKind.Dark); break;
            case "reboot": b.DrawPile.AddRange(b.Hand); b.Hand.Clear(); ShuffleDrawPile(); Draw(V(4, 6)); break;
            case "refract": Attack(target!, V(10, 13), 2); ChannelOrb(OrbKind.Glass, 2); break;
            case "rocket_punch": Attack(target!, V(13, 14)); Draw(V(1, 2)); break;
            case "scavenge": SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Exhaust, 1); AddPower("energy_next_turn", V(2, 3)); break;
            case "scrape":
                Attack(target!, V(7, 10)); var old = b.Hand.ToHashSet(); Draw(V(4, 5));
                ActiveDiscard(b.Hand.Where(c => !old.Contains(c) && (Catalog.GetCard(c.Id).Cost < 0 || GetCardCost(c) != 0)).ToArray());
                break;
            case "shadow_shield": GainBlock(V(11, 15)); ChannelOrb(OrbKind.Dark); break;
            case "shatter":
                AttackAll(V(7, 11)); foreach (var orb in Resources.Orbs.ToArray()) EvokeOrb(Resources.Orbs.IndexOf(orb), 2);
                break;
            case "signal_boost": AddPower("signal_boost", 1); break;
            case "skim": Draw(V(3, 4)); break;
            case "smokestack": AddPower("smokestack", V(5, 7)); break;
            case "spinner": AddPower("spinner", 1); if (up) ChannelOrb(OrbKind.Glass); break;
            case "storm": AddPower("storm", V(1, 2)); break;
            case "subroutine": AddPower("subroutine", 1); break;
            case "sunder": Attack(target!, V(26, 34)); if (target!.Hp == 0) b.Energy += 3; break;
            case "supercritical": b.Energy += V(4, 6); break;
            case "sweeping_beam": AttackAll(V(6, 9)); Draw(1); break;
            case "synchronize": TemporaryFocus(Resources.Orbs.Select(o => o.Kind).Distinct().Count() * V(1, 2)); break;
            case "synthesis": Attack(target!, V(14, 20)); AddPower("free_power", 1); break;
            case "tempest": ChannelOrb(OrbKind.Lightning, spent + V(0, 1)); break;
            case "tesla_coil":
                Attack(target!, V(3, 4));
                foreach (var orb in Resources.Orbs.Where(o => o.Kind == OrbKind.Lightning).ToArray())
                    for (int i = 0; i < V(1, 2); i++) OrbPassive(orb, target);
                break;
            case "thunder": AddPower("thunder", V(8, 11)); break;
            case "trash_to_treasure": AddPower("trash_to_treasure", 1); break;
            case "turbo": b.Energy += V(2, 3); GenerateStatus("void"); break;
            case "uproar":
                Attack(target!, V(6, 8), 2);
                var attacks = b.DrawPile.Where(c => Catalog.GetCard(c.Id).Kind == CardKind.Attack).ToArray();
                if (attacks.Length > 0) { var attack = attacks[Next(attacks.Length)]; b.DrawPile.Remove(attack); var alive = Living(); if (alive.Count > 0) ResolvePlayedCard(attack, alive[Next(alive.Count)], 0); }
                break;
            case "voltaic": int channels = Resources.LightningChannels; ChannelOrb(OrbKind.Lightning, channels); break;
            case "white_noise": GenerateRandomPower(freeThisTurn: true); break;
            case "fuel": b.Energy += V(1, 2); break;
            case "slimed": Draw(1); break;
            default: return false;
        }
        return true;
    }

    private static bool IsStatus(CardInstance card) => Catalog.GetCard(card.Id).Kind == CardKind.Status || card.Id is "wound" or "burn" or "dazed";
    private int FinishedCardsThisTurn() => Resources.AttacksThisTurn + Resources.SkillsThisTurn + Resources.PowersThisTurn;
    private void TemporaryFocus(int amount) { Resources.Focus += amount; AddPower("temporary_focus", amount); }
    private void BuffPermanentCard(CardInstance card, int amount)
    {
        card.PersistentBonus += amount;
        if (card.DeckIndex is int index && index >= 0 && index < State.Deck.Count && State.Deck[index].Id == card.Id)
            State.Deck[index].PersistentBonus += amount;
    }
    private void ExhaustCombatCard(CardInstance card)
    {
        var b = State.Battle!;
        b.Hand.Remove(card); b.DrawPile.Remove(card); b.Discard.Remove(card);
        if (!b.Exhaust.Contains(card)) b.Exhaust.Add(card);
    }
    private void GenerateStatus(string id, int count = 1)
    {
        var b = State.Battle!;
        for (int i = 0; i < count; i++)
        {
            var status = new CardInstance(id); b.Discard.Add(status); GeneratedCard(status);
        }
    }
    private void GenerateRandomPower(bool freeThisTurn = false)
    {
        var pool = Catalog.RewardCards(Character.Id).Where(c => c.Kind == CardKind.Power && Catalog.CanGenerateInCombat(c)).ToArray();
        if (pool.Length == 0) return;
        var card = new CardInstance(pool[Next(pool.Length)].Id);
        if (freeThisTurn) card.TurnCost = 0;
        var b = State.Battle!;
        if (b.Hand.Count < 10) b.Hand.Add(card); else b.Discard.Add(card);
        GeneratedCard(card);
    }
}
