namespace Spire.Core;

public sealed partial class GameSession
{
    private bool ExecuteSilentCard(CardInstance card, EnemyState? target, int spent)
    {
        // Explicit single-player rules from the pinned source research. Allied
        // effects remain separate multiplayer obligations, never self-target aliases.
        var b = State.Battle!; bool up = card.Upgraded;
        int V(int normal, int upgraded) => up ? upgraded : normal;
        void Debuff(string id, int value) => ApplyEnemyDebuff(target!, id, value);
        switch (card.Id)
        {
            case "abrasive": b.Dexterity++; AddPower("thorns", V(4, 6)); break;
            case "accelerant": AddPower("accelerant", V(1, 2)); break;
            case "accuracy": AddPower("accuracy", V(4, 6)); break;
            case "acrobatics": Draw(V(3, 4)); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Discard, 1); break;
            case "adrenaline": b.Energy += V(1, 2); Draw(2); break;
            case "afterimage": AddPower("afterimage", 1); break;
            case "anticipate": b.Dexterity += V(2, 4); AddPower("temporary_dexterity", V(2, 4)); break;
            case "assassinate": Attack(target!, V(10, 13)); ApplyVulnerable(target!, V(1, 2)); break;
            case "backflip": GainBlock(V(5, 8)); Draw(2); break;
            case "backstab": Attack(target!, V(11, 15)); break;
            case "blade_of_ink": GenerateCards("shiv", V(2, 3), inky: true); break;
            case "blade_dance": GenerateCards("shiv", V(3, 4)); break;
            case "blur": GainBlock(V(5, 8)); AddPower("blur", 1); break;
            case "bouncing_flask":
                for (int i = 0; i < V(3, 4); i++) { var alive = Living(); if (alive.Count == 0) break; ApplyPoison(alive[Next(alive.Count)], 3); }
                break;
            case "bubble_bubble": if (target!.Poison > 0) ApplyPoison(target, V(9, 12)); break;
            case "bullet_time": foreach (var other in b.Hand.Where(c => Catalog.GetCard(c.Id).Cost >= 0)) other.TurnCost = 0; AddPower("no_draw", 1); break;
            case "burst": AddPower("burst", V(1, 2)); break;
            case "calculated_gamble": ActiveDiscard(b.Hand.ToArray(), b.Hand.Count); break;
            case "cloak_and_dagger": GainBlock(6); GenerateCards("shiv", V(1, 2)); break;
            case "corrosive_wave": AddPower("corrosive_wave", V(2, 3)); break;
            case "dagger_spray": AttackAll(V(4, 6), 2); break;
            case "dagger_throw": Attack(target!, V(9, 12)); Draw(1); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Discard, 1); break;
            case "dash": GainBlock(V(10, 13)); Attack(target!, V(10, 13)); break;
            case "deadly_poison": ApplyPoison(target!, V(5, 7)); break;
            case "deflect": GainBlock(V(4, 7)); break;
            case "dodge_and_roll":
                int before = b.Block; GainBlock(V(4, 6)); AddPower("block_next_turn", b.Block - before); break;
            case "echoing_slash":
                int queued = 1;
                while (queued-- > 0 && Living().Count > 0)
                {
                    int living = Living().Count; AttackAll(V(10, 13)); queued += living - Living().Count;
                }
                break;
            case "envenom": AddPower("envenom", V(1, 2)); break;
            case "escape_plan":
                var oldHand = b.Hand.ToHashSet(); Draw(1);
                if (b.Hand.Any(c => !oldHand.Contains(c) && Catalog.GetCard(c.Id).Kind == CardKind.Skill)) GainBlock(V(3, 5));
                break;
            case "expertise":
                var existing = b.Hand.ToHashSet(); Draw(V(2, 3));
                foreach (var drawn in b.Hand.Where(c => !existing.Contains(c))) drawn.TurnKeywords |= CardKeyword.Retain;
                break;
            case "expose": target!.Block = 0; target.Powers?.Remove("artifact"); ApplyVulnerable(target, V(2, 3)); break;
            case "fan_of_knives": AddPower("fan_of_knives", 1); GenerateCards("shiv", V(4, 5)); break;
            case "finisher": Attack(target!, V(6, 8), Resources.AttacksThisTurn); break;
            case "flechettes": Attack(target!, V(5, 7), b.Hand.Count(c => Catalog.GetCard(c.Id).Kind == CardKind.Skill)); break;
            case "flick_flack": AttackAll(V(7, 9)); break;
            case "sidestep": AddPower("energy_next_turn", V(1, 2)); break;
            case "footwork": b.Dexterity += V(2, 3); break;
            case "grand_finale": AttackAll(V(60, 75)); break;
            case "hand_trick":
                GainBlock(V(7, 10)); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.GiveSly, 1,
                    filter: c => Catalog.GetCard(c.Id).Kind == CardKind.Skill && !Catalog.Keywords(c).HasFlag(CardKeyword.Sly));
                break;
            case "haze": foreach (var e in Living()) { ApplyPoison(e, V(4, 6)); ApplyWeak(e, V(1, 2)); } break;
            case "hidden_daggers": SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Discard, 2); GenerateCards("shiv", 2, up); break;
            case "infinite_blades": AddPower("infinite_blades", 1); break;
            case "knife_trap":
                foreach (var shiv in b.Exhaust.Where(c => c.Id == "shiv").ToArray())
                {
                    b.Exhaust.Remove(shiv); if (up) shiv.Upgraded = true;
                    if (target is { Hp: > 0 }) ResolvePlayedCard(shiv, target, 0);
                }
                break;
            case "leading_strike": Attack(target!, V(3, 6)); GenerateCards("shiv", 2); break;
            case "leg_sweep": GainBlock(V(11, 14)); ApplyWeak(target!, V(2, 3)); break;
            case "malaise": ApplyEnemyStrength(target!, -(spent + V(0, 1))); ApplyWeak(target!, spent + V(0, 1)); break;
            case "master_planner": AddPower("master_planner", 1); break;
            case "memento_mori": Attack(target!, V(9, 11) + V(4, 5) * Resources.CardsDiscardedThisTurn); break;
            case "mirage": GainBlock(Living().Sum(e => e.Poison)); break;
            case "murder": Attack(target!, 1 + Resources.CardsDrawn); break;
            case "nightmare": SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Nightmare, 1); break;
            case "noxious_fumes": AddPower("noxious_fumes", V(2, 3)); break;
            case "outbreak": foreach (var e in Living()) { ApplyPoison(e, V(9, 12)); TriggerPoison(e); } break;
            case "phantom_blades":
                AddPower("phantom_blades", V(9, 12));
                foreach (var shiv in AllCombatCards().Where(c => c.Id == "shiv")) shiv.ExtraKeywords |= CardKeyword.Retain;
                break;
            case "piercing_wail":
                foreach (var e in Living()) TemporaryEnemyStrength(e, -V(6, 8));
                break;
            case "pinpoint": Attack(target!, V(15, 19)); break;
            case "poisoned_stab": Attack(target!, V(6, 8)); ApplyPoison(target!, V(3, 4)); break;
            case "pounce": Attack(target!, V(14, 20)); AddPower("free_skill", 1); break;
            case "precise_cut": Attack(target!, Math.Max(0, V(13, 16) - 2 * b.Hand.Count)); break;
            case "predator": Attack(target!, V(15, 20)); AddPower("draw_next_turn", 2); break;
            case "prepared": Draw(V(1, 2)); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Discard, V(1, 2)); break;
            case "reflex": Draw(V(2, 3)); break;
            case "ricochet":
                for (int i = 0; i < V(4, 5); i++) { var alive = Living(); if (alive.Count == 0) break; Attack(alive[Next(alive.Count)], 3); }
                break;
            case "serpent_form": AddPower("serpent_form", V(4, 6)); break;
            case "shadow_step": ActiveDiscard(b.Hand.ToArray()); AddPower("double_damage_next_turn", 1); break;
            case "shadowmeld": AddPower("shadowmeld", 1); break;
            case "skewer": Attack(target!, V(8, 11), spent); break;
            case "slice": Attack(target!, V(6, 9)); break;
            case "snakebite": ApplyPoison(target!, V(7, 10)); break;
            case "speedster": AddPower("speedster", 2); break;
            case "storm_of_steel": int count = b.Hand.Count; ActiveDiscard(b.Hand.ToArray(), flushDeferred: false); GenerateCards("shiv", count, up); ResolveDeferredPlays(); break;
            case "strangle": Attack(target!, V(8, 10)); Debuff("strangle", V(2, 3)); break;
            case "sucker_punch": Attack(target!, V(8, 10)); ApplyWeak(target!, V(1, 2)); break;
            case "suppress": Attack(target!, V(11, 17)); ApplyWeak(target!, V(3, 5)); break;
            case "tactician": b.Energy += V(1, 2); break;
            case "the_hunt": Attack(target!, V(10, 15)); if (target!.Hp == 0) Resources.ExtraCardRewards++; break;
            case "tools_of_the_trade": AddPower("tools_of_the_trade", 1); break;
            case "tracking": AddPower("tracking", 50); break;
            case "untouchable": GainBlock(V(6, 9)); break;
            case "up_my_sleeve": GenerateCards("shiv", V(3, 4)); card.CombatCost = Math.Max(0, (card.CombatCost ?? Catalog.PrintedCost(card)) - 1); break;
            case "well_laid_plans": AddPower("well_laid_plans", 1); break;
            case "wraith_form": AddPower("intangible", V(2, 3)); AddPower("wraith_form", 1); break;
            default: return false;
        }
        return true;
    }

    private static int EnemyPower(EnemyState enemy, string id) => enemy.Powers?.GetValueOrDefault(id) ?? 0;
    private IEnumerable<CardInstance> AllCombatCards()
    {
        var b = State.Battle!;
        return b.Hand.Concat(b.DrawPile).Concat(b.Discard).Concat(b.Exhaust)
            .Concat(b.Character?.InFlight.Select(p => p.Card) ?? []);
    }
    private void ApplyPoison(EnemyState enemy, int amount)
    {
        if (amount <= 0 || enemy.Hp <= 0) return;
        enemy.Poison += amount + (HasRelic("snecko_skull") ? 1 : 0);
        DebuffChanged(enemy);
    }
    private void TriggerPoison(EnemyState enemy)
    {
        for (int i = 0; i <= Power("accelerant") && enemy.Poison > 0 && enemy.Hp > 0; i++)
        {
            HurtEnemy(enemy, enemy.Poison, true); if (enemy.Hp > 0) enemy.Poison--;
        }
    }
}
