namespace Spire.Core;

public sealed partial class GameSession
{
    private bool ExecuteNecrobinderCard(CardInstance card, EnemyState? target, int spent)
    {
        var b = State.Battle!; bool up = card.Upgraded;
        int V(int normal, int upgraded) => up ? upgraded : normal;
        switch (card.Id)
        {
            case "afterlife": SummonOsty(V(6, 9)); break;
            case "banshees_cry": AttackAll(33); break;
            case "blight_strike": int dealt = Attack(target!, V(8, 10)); ApplyDoom(target!, dealt); break;
            case "bone_shards":
                if (Resources.OstyHp > 0) { foreach (var enemy in Living()) OstyAttack(enemy, V(9, 12)); GainBlock(V(9, 12)); LoseOstyHp(Resources.OstyHp); }
                break;
            case "borrowed_time": b.Energy += V(4, 6); AddPower("borrowed_time", 1); break;
            case "bury": Attack(target!, V(52, 63)); break;
            case "calcify": AddPower("calcify", V(4, 6)); break;
            case "call_of_the_void": AddPower("call_of_the_void", 1); break;
            case "capture_spirit": HurtEnemy(target!, V(3, 4), true); GenerateSouls(V(3, 4)); break;
            case "cleanse": SummonOsty(V(3, 5)); SelectCards(card, CardChoiceZone.Draw, CardChoiceAction.Exhaust, 1); break;
            case "countdown": AddPower("countdown", V(6, 9)); break;
            case "danse_macabre": AddPower("danse_macabre", V(4, 6)); break;
            case "death_march": Attack(target!, V(8, 9) + V(4, 6) * Resources.ExtraDrawsThisTurn); break;
            case "deathbringer": foreach (var enemy in Living()) { ApplyDoom(enemy, V(21, 26)); ApplyWeak(enemy, 1); } break;
            case "deaths_door": for (int i = 0; i < (Resources.AppliedDoomThisTurn ? 3 : 1); i++) GainBlock(V(6, 7)); break;
            case "debilitate": Attack(target!, V(10, 12)); ApplyEnemyDebuff(target!, "debilitate", V(2, 3)); break;
            case "defile": Attack(target!, V(13, 17)); break;
            case "defy": GainBlock(V(6, 9)); ApplyWeak(target!, 1); break;
            case "delay": GainBlock(V(11, 13)); AddPower("energy_next_turn", V(1, 2)); break;
            case "demesne": AddPower("max_energy", 1); AddPower("demesne", 1); break;
            case "devour_life": AddPower("devour_life", V(1, 2)); break;
            case "dirge": for (int i = 0; i < spent; i++) SummonOsty(V(3, 4)); GenerateSouls(spent, up); break;
            case "drain_power":
                Attack(target!, V(10, 12));
                var upgrades = b.Discard.Where(c => !c.Upgraded && Catalog.GetCard(c.Id).Cost < 99).ToList(); Shuffle(upgrades);
                foreach (var other in upgrades.Take(V(2, 3))) other.Upgraded = true;
                break;
            case "dredge": SelectCards(card, CardChoiceZone.Discard, CardChoiceAction.ReturnToHand, Math.Min(3, 10 - b.Hand.Count)); break;
            case "eidolon":
                foreach (var other in b.Exhaust.Where(c => Catalog.Keywords(c).HasFlag(CardKeyword.Ethereal) && !Catalog.Keywords(c).HasFlag(CardKeyword.Unplayable)).ToArray())
                    Resources.DeferredPlays.Add(new() { Card = other, ParentDepth = Resources.InFlight.Count });
                ResolveDeferredPlays(Resources.InFlight.Count); break;
            case "end_of_days": foreach (var enemy in Living()) ApplyDoom(enemy, V(29, 37)); ExecuteDoom(); break;
            case "enfeebling_touch": TemporaryEnemyStrength(target!, -V(8, 11)); break;
            case "eradicate": Attack(target!, V(11, 14), spent); break;
            case "fear": Attack(target!, V(7, 8)); ApplyVulnerable(target!, V(1, 2)); break;
            case "fetch": if (Resources.OstyHp > 0) { OstyAttack(target!, V(3, 6)); if (!card.PlayedThisTurn) Draw(1); } break;
            case "flatten": OstyAttack(target!, V(12, 16)); break;
            case "forbidden_grimoire": AddPower("removal_rewards", 1); break;
            case "friendship": b.Strength -= V(2, 1); AddPower("max_energy", 1); break;
            case "grave_warden": GainBlock(V(8, 11)); GenerateSouls(1); break;
            case "graveblast": Attack(target!, V(4, 6)); SelectCards(card, CardChoiceZone.Discard, CardChoiceAction.ReturnToHand, 1); break;
            case "hang":
                int hang = EnemyPower(target!, "hang"); Attack(target!, (int)Math.Min(int.MaxValue, (long)V(10, 13) * Math.Max(1, hang)));
                ApplyEnemyDebuff(target!, "hang", (int)Math.Min(999999999L, Math.Max(2L, (long)hang * 2)) - hang); break;
            case "haunt": AddPower("haunt", V(7, 9)); break;
            case "high_five": if (Resources.OstyHp > 0) foreach (var enemy in Living()) { OstyAttack(enemy, V(11, 13)); ApplyVulnerable(enemy, V(2, 3)); } break;
            case "invoke": AddPower("summon_next_turn", V(2, 3)); AddPower("energy_next_turn", V(2, 3)); break;
            case "lethality": AddPower("lethality", V(50, 75)); break;
            case "melancholy": GainBlock(V(13, 17)); break;
            case "misery":
                var victim = target!; int weak = victim.Weak, vulnerable = victim.Vulnerable, poison = victim.Poison, doom = victim.Doom;
                int restore = Math.Max(0, EnemyPower(victim, "restore_strength"));
                // Select by the original Strength sign before compensating its
                // temporary wrapper. A positive underlying amount can survive
                // after a copied temporary reduction expires.
                int underlyingStrength = victim.Strength < 0 ? victim.Strength + restore : 0;
                var debuffs = victim.Powers?.Where(p => p.Value > 0 && p.Key is "hang" or "oblivion" or "debilitate" or "sic_em" or "conqueror" or "strangle").ToArray() ?? [];
                Attack(victim, V(7, 9));
                foreach (var enemy in Living().Where(e => e != victim))
                {
                    if (weak > 0) ApplyWeak(enemy, weak); if (vulnerable > 0) ApplyVulnerable(enemy, vulnerable);
                    if (poison > 0) ApplyPoison(enemy, poison); if (doom > 0) ApplyDoom(enemy, doom);
                    enemy.Powers ??= [];
                    foreach (var (key, amount) in debuffs)
                        if (enemy.Hp > 0) { enemy.Powers[key] = EnemyPower(enemy, key) + amount; DebuffChanged(enemy); }
                    if (underlyingStrength != 0 && enemy.Hp > 0)
                    { enemy.Strength += underlyingStrength; if (underlyingStrength < 0) DebuffChanged(enemy); }
                    if (restore > 0 && enemy.Hp > 0)
                    { enemy.Strength -= restore; enemy.Powers["restore_strength"] = EnemyPower(enemy, "restore_strength") + restore; DebuffChanged(enemy); }
                }
                break;
            case "necro_mastery": SummonOsty(V(5, 8)); AddPower("necro_mastery", 1); break;
            case "negative_pulse": GainBlock(V(5, 6)); foreach (var enemy in Living()) ApplyDoom(enemy, V(7, 11)); break;
            case "neurosurge": b.Energy += V(3, 4); Draw(2); AddPower("neurosurge", 3); break;
            case "no_escape": ApplyDoom(target!, V(10, 15) + 5 * (target!.Doom / 10)); break;
            case "oblivion": ApplyEnemyDebuff(target!, "oblivion", V(3, 4)); break;
            case "pagestorm": AddPower("pagestorm", 1); break;
            case "parse": Draw(V(3, 4)); break;
            case "poke": OstyAttack(target!, V(6, 9)); break;
            case "protector": OstyAttack(target!, V(10, 15) + Resources.OstyMaxHp); break;
            case "pull_aggro": SummonOsty(V(4, 5)); GainBlock(V(7, 9)); break;
            case "pull_from_below": Attack(target!, V(5, 7), Resources.EtherealPlayed); break;
            case "putrefy": ApplyWeak(target!, V(2, 3)); ApplyVulnerable(target!, V(2, 3)); break;
            case "rattle": int hits = 1 + Resources.OstyAttacksThisTurn; OstyAttack(target!, V(7, 9), hits); break;
            case "reanimate": SummonOsty(V(20, 25)); break;
            case "reap": Attack(target!, V(27, 33)); break;
            case "reaper_form": AddPower("reaper_form", 1); break;
            case "reave": Attack(target!, V(10, 13)); GenerateSouls(1, up); break;
            case "right_hand_hand": OstyAttack(target!, V(4, 6)); break;
            case "sacrifice": if (Resources.OstyHp > 0) { int block = 3 * Resources.OstyMaxHp; LoseOstyHp(Resources.OstyHp); GainBlock(block); } break;
            case "scourge": ApplyDoom(target!, V(13, 16)); Draw(V(1, 2)); break;
            case "sculpting_strike": Attack(target!, V(9, 12)); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.GiveEthereal, 1, filter: c => !Catalog.Keywords(c).HasFlag(CardKeyword.Ethereal)); break;
            case "seance": SelectCards(card, CardChoiceZone.Draw, CardChoiceAction.Transform, 1, continuation: "soul"); break;
            case "sentry_mode": AddPower("sentry_mode", 1); break;
            case "severance": Attack(target!, V(13, 18)); GenerateSouls(1); var severedSoul = new CardInstance("soul"); b.Discard.Add(severedSoul); GeneratedCard(severedSoul); GenerateCards("soul", 1); break;
            case "shared_fate": b.Strength -= 2; ApplyEnemyStrength(target!, -V(2, 3)); break;
            case "shroud": AddPower("shroud", V(3, 4)); break;
            case "sic_em": OstyAttack(target!, V(5, 6)); ApplyEnemyDebuff(target!, "sic_em", V(3, 4)); break;
            case "sleight_of_flesh": AddPower("sleight_of_flesh", V(9, 13)); break;
            case "snap": OstyAttack(target!, V(7, 10)); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Retain, 1, continuation: "permanent", filter: c => !Catalog.Keywords(c).HasFlag(CardKeyword.Retain)); break;
            case "soul_storm": Attack(target!, 9 + V(4, 6) * b.Exhaust.Count(c => c.Id == "soul")); break;
            case "sow": AttackAll(V(8, 11)); break;
            case "spirit_of_ash": AddPower("spirit_of_ash", V(4, 5)); break;
            case "spur": SummonOsty(V(3, 5)); Resources.OstyHp = Math.Min(Resources.OstyMaxHp, Resources.OstyHp + V(5, 7)); break;
            case "squeeze": OstyAttack(target!, V(25, 30) + V(5, 6) * AllCombatCards().Count(c => c != card && IsOstyAttack(c.Id))); break;
            case "the_scythe": Attack(target!, 13 + card.PersistentBonus); BuffPermanentCard(card, V(5, 7)); break;
            case "times_up": Attack(target!, target!.Doom); break;
            case "transfigure": SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Transfigure, 1); break;
            case "undeath": GainBlock(V(7, 9)); var clone = card.Copy(); clone.DeckIndex = null; b.Discard.Add(clone); GeneratedCard(clone); break;
            case "veilpiercer": Attack(target!, V(10, 13)); AddPower("free_ethereal", 1); break;
            case "wisp": b.Energy++; break;
            case "soul": Draw(V(2, 3)); break;
            case "sweeping_gaze": var living = Living(); if (living.Count > 0) OstyAttack(living[Next(living.Count)], V(10, 15)); break;
            default: return false;
        }
        return true;
    }

    private void ApplyDoom(EnemyState enemy, int amount)
    {
        if (amount <= 0 || enemy.Hp <= 0) return;
        enemy.Doom += amount; Resources.AppliedDoomThisTurn = true;
        if (Power("shroud") > 0) State.Battle!.Block += Power("shroud");
        DebuffChanged(enemy);
    }
    private void ApplyWeak(EnemyState enemy, int amount) { if (amount <= 0 || enemy.Hp <= 0) return; enemy.Weak += amount; DebuffChanged(enemy); }
    private void ApplyVulnerable(EnemyState enemy, int amount) { if (amount <= 0 || enemy.Hp <= 0) return; enemy.Vulnerable += amount; DebuffChanged(enemy); }
    private void ApplyEnemyStrength(EnemyState enemy, int amount)
    {
        if (amount == 0 || enemy.Hp <= 0) return;
        enemy.Strength += amount;
        if (amount < 0) DebuffChanged(enemy);
    }
    private void ApplyEnemyDebuff(EnemyState enemy, string id, int amount)
    {
        if (amount <= 0 || enemy.Hp <= 0) return;
        int old = EnemyPower(enemy, id), next = old + amount;
        enemy.Powers ??= []; enemy.Powers[id] = next;
        if (next != old) DebuffChanged(enemy);
    }
    // These helpers represent player-applied changes. Enemy duration ticks and
    // temporary Strength restoration must not be reported as player debuffs.
    private void DebuffChanged(EnemyState enemy) { if (enemy.Hp > 0 && Power("sleight_of_flesh") > 0) HurtEnemy(enemy, Power("sleight_of_flesh")); }
    private void TemporaryEnemyStrength(EnemyState enemy, int amount)
    {
        if (amount == 0 || enemy.Hp <= 0) return;
        ApplyEnemyStrength(enemy, amount); enemy.Powers ??= [];
        enemy.Powers["restore_strength"] = EnemyPower(enemy, "restore_strength") - amount;
    }
    private void GenerateSouls(int count, bool upgraded = false)
    {
        var b = State.Battle!;
        for (int i = 0; i < count; i++)
        {
            var soul = new CardInstance("soul", upgraded); b.DrawPile.Insert(Next(b.DrawPile.Count + 1), soul); GeneratedCard(soul);
        }
    }
    private void LoseOstyHp(int amount)
    {
        var r = Resources; int lost = Math.Min(r.OstyHp, Math.Max(0, amount)); r.OstyHp -= lost;
        if (lost > 0 && Power("necro_mastery") > 0) foreach (var enemy in Living()) HurtEnemy(enemy, lost, true);
        if (lost > 0 && r.OstyHp == 0) CreatureDied();
    }
    private void ExecuteDoom()
    {
        var executed = Living().Where(e => e.Doom >= e.Hp).ToArray();
        foreach (var enemy in executed) { enemy.Hp = 0; CreatureDied(); }
        if (executed.Length > 0 && HasRelic("book_repair_knife")) Heal(3 * executed.Length);
    }
    private void CreatureDied()
    {
        foreach (var card in AllCombatCards().Where(c => c.Id == "melancholy")) card.CombatCost = Math.Max(0, (card.CombatCost ?? Catalog.PrintedCost(card)) - 1);
    }
    private static bool IsOstyAttack(string id) => id is "unleash" or "bone_shards" or "fetch" or "flatten" or "high_five" or "poke" or "protector" or "rattle" or "right_hand_hand" or "sic_em" or "snap" or "squeeze" or "sweeping_gaze";
}
