namespace Spire.Core;

public sealed partial class GameSession
{
    private bool ExecuteRegentCard(CardInstance card, EnemyState? target, int spent)
    {
        var b = State.Battle!; bool up = card.Upgraded;
        int V(int normal, int upgraded) => up ? upgraded : normal;
        void WeakenAll(int amount)
        {
            foreach (var enemy in Living())
            {
                TemporaryEnemyStrength(enemy, -amount);
            }
        }
        switch (card.Id)
        {
            case "alignment": b.Energy += V(2, 3); break;
            case "arsenal": AddPower("arsenal", 1); break;
            case "astral_pulse": AttackAll(V(6, 8), 2); break;
            case "beat_into_shape":
                int earlier = Resources.HitsToEnemyThisTurn.GetValueOrDefault(b.Enemies.IndexOf(target!));
                Attack(target!, V(5, 7)); ForgeBlade(V(5, 7) * (1 + earlier)); break;
            case "begone": SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Transform, 1, continuation: "minion_strike"); break;
            case "big_bang": Draw(1); GainStars(1); b.Energy++; ForgeBlade(5); break;
            case "black_hole": AddPower("black_hole", V(3, 4)); break;
            case "bombardment": Attack(target!, V(18, 24)); break;
            case "bulwark": GainBlock(V(12, 15)); ForgeBlade(V(10, 13)); break;
            case "bundle_of_joy": GenerateColorless(V(3, 4)); break;
            case "celestial_might": Attack(target!, 6, V(3, 4)); break;
            case "charge": SelectCards(card, CardChoiceZone.Draw, CardChoiceAction.Transform, 2, continuation: "minion_dive_bomb"); break;
            case "child_of_the_stars": AddPower("child_of_the_stars", V(2, 3)); break;
            case "cloak_of_stars": GainBlock(V(7, 10)); break;
            case "collision_course": Attack(target!, V(10, 14)); GenerateCards("debris", 1); break;
            case "comet": Attack(target!, V(33, 44)); ApplyWeak(target!, 3); ApplyVulnerable(target!, 3); break;
            case "conqueror": ForgeBlade(V(3, 5)); ApplyEnemyDebuff(target!, "conqueror", 1); break;
            case "convergence": AddPower("retain_hand_once", 1); AddPower("energy_next_turn", 1); AddPower("stars_next_turn", V(1, 2)); break;
            case "cosmic_indifference": GainBlock(V(6, 9)); SelectCards(card, CardChoiceZone.Discard, CardChoiceAction.PutOnTop, 1); break;
            case "crash_landing": AttackAll(V(21, 26)); GenerateCards("debris", 10 - b.Hand.Count); break;
            case "crescent_spear": Attack(target!, 8 + V(2, 3) * AllCombatCards().Count(c => Catalog.GetCard(c.Id).StarCost != 0)); break;
            case "crush_under": AttackAll(V(8, 9)); WeakenAll(V(1, 2)); break;
            case "decisions_decisions":
                Draw(V(3, 5)); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.AutoPlay, 1, continuation: "triple",
                    filter: c => Catalog.GetCard(c.Id).Kind == CardKind.Skill && !Catalog.Keywords(c).HasFlag(CardKeyword.Unplayable));
                break;
            case "devastate": Attack(target!, V(35, 45)); break;
            case "dying_star": AttackAll(V(9, 11)); WeakenAll(V(9, 11)); break;
            case "foregone_conclusion": AddPower("foregone_conclusion", V(2, 3)); break;
            case "furnace": AddPower("furnace", V(5, 7)); break;
            case "gamma_blast": Attack(target!, V(13, 18)); ApplyWeak(target!, 2); ApplyVulnerable(target!, 2); break;
            case "gather_light": GainBlock(V(8, 11)); GainStars(1); break;
            case "genesis": AddPower("genesis", V(2, 3)); break;
            case "glimmer": Draw(V(3, 4)); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.PutOnTop, 1); break;
            case "glitterstream":
                GainBlock(V(11, 13)); int before = b.Block; GainBlock(V(5, 7)); int later = b.Block - before; b.Block = before;
                AddPower("block_next_turn", later); break;
            case "glow": GainStars(V(1, 2)); Draw(1); AddPower("draw_next_turn", 1); break;
            case "guards": SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Transform, b.Hand.Count, optional: true, continuation: "minion_sacrifice"); break;
            case "guiding_star": Attack(target!, V(12, 13)); AddPower("draw_next_turn", V(2, 3)); break;
            case "heavenly_drill": Attack(target!, V(8, 10), spent * (spent >= 4 ? 2 : 1)); break;
            case "hegemony": Attack(target!, V(15, 18)); AddPower("energy_next_turn", V(2, 3)); break;
            case "heirloom_hammer": Attack(target!, V(20, 25)); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.Duplicate, 1, filter: c => Catalog.GetCard(c.Id).CharacterId == "colorless"); break;
            case "hidden_cache": GainStars(1); AddPower("stars_next_turn", V(3, 4)); break;
            case "i_am_invincible": GainBlock(V(10, 13)); break;
            case "kingly_kick": Attack(target!, V(27, 35)); break;
            case "kingly_punch": Attack(target!, V(8, 10) + card.PersistentBonus); break;
            case "knockout_blow": Attack(target!, V(30, 38)); if (target!.Hp == 0) GainStars(5); break;
            case "know_thy_place": ApplyWeak(target!, 1); ApplyVulnerable(target!, 1); break;
            case "lunar_blast": Attack(target!, V(4, 5), Resources.SkillsThisTurn); break;
            case "make_it_so": Attack(target!, V(6, 9)); break;
            case "manifest_authority": GainBlock(V(7, 8)); GenerateColorless(1, up); break;
            case "meteor_shower": AttackAll(V(14, 21)); foreach (var enemy in Living()) { ApplyWeak(enemy, 2); ApplyVulnerable(enemy, 2); } break;
            case "monarchs_gaze": AddPower("monarchs_gaze", 1); break;
            case "monologue": AddPower("monologue", 1); break;
            case "neutron_aegis": AddPower("plating", V(8, 11)); break;
            case "orbit": AddPower("orbit", 1); break;
            case "pale_blue_dot": AddPower("pale_blue_dot", V(1, 2)); break;
            case "parry": AddPower("parry", V(10, 14)); break;
            case "particle_wall": GainBlock(V(9, 12)); break;
            case "patter": GainBlock(V(8, 10)); AddPower("vigor", V(2, 3)); break;
            case "photon_cut": Attack(target!, V(10, 13)); Draw(V(1, 2)); SelectCards(card, CardChoiceZone.Hand, CardChoiceAction.PutOnTop, 1); break;
            case "pillar_of_creation": AddPower("pillar_of_creation", V(2, 3)); break;
            case "prophesize": Draw(V(6, 9)); break;
            case "quasar": OfferColorless(card); break;
            case "radiate": AttackAll(V(3, 4), Resources.StarsGainedThisTurn); break;
            case "refine_blade": ForgeBlade(V(8, 12)); AddPower("energy_next_turn", 1); break;
            case "reflect": GainBlock(V(15, 20)); AddPower("reflect", 1); break;
            case "resonance": b.Strength += V(1, 2); foreach (var enemy in Living()) ApplyEnemyStrength(enemy, -1); break;
            case "royal_gamble": GainStars(9); break;
            case "royalties": AddPower("royalties", V(30, 40)); break;
            case "seeking_edge": b.Powers["seeking_edge"] = 1; ForgeBlade(V(7, 11)); break;
            case "seven_stars": AttackAll(7, 7); break;
            case "shining_strike": Attack(target!, V(8, 11)); GainStars(2); break;
            case "solar_strike": Attack(target!, V(9, 10)); GainStars(V(1, 2)); break;
            case "spectrum_shift": AddPower("spectrum_shift", 1); break;
            case "spoils_of_battle": ForgeBlade(V(6, 9)); Draw(2); break;
            case "stardust":
                int stars = b.Character?.InFlight.LastOrDefault()?.StarValue ?? 0;
                for (int i = 0; i < stars && Living().Count > 0; i++) { var alive = Living(); Attack(alive[Next(alive.Count)], V(5, 7)); }
                break;
            case "summon_forth":
                foreach (var blade in AllCombatCards().Where(c => c.Id == "sovereign_blade" && !b.Hand.Contains(c)).ToArray())
                    if (b.Hand.Count < 10) { b.DrawPile.Remove(blade); b.Discard.Remove(blade); b.Exhaust.Remove(blade); b.Hand.Add(blade); }
                ForgeBlade(V(8, 11)); break;
            case "supermassive": Attack(target!, 5 + V(3, 4) * Resources.GeneratedCards); break;
            case "sword_sage": AddPower("sword_sage", 1); break;
            case "terraforming": AddPower("vigor", V(7, 10)); break;
            case "the_sealed_throne": AddPower("the_sealed_throne", 1); break;
            case "the_smith": ForgeBlade(V(30, 40)); break;
            case "tyranny": AddPower("tyranny", 1); break;
            case "void_form": AddPower("void_form", 2); Resources.EndTurnAfterResolution = true; break;
            case "wrought_in_war": Attack(target!, V(7, 9)); ForgeBlade(V(7, 9)); break;
            case "sovereign_blade":
                if (Power("seeking_edge") > 0) AttackAll(10 + card.PersistentBonus); else Attack(target!, 10 + card.PersistentBonus);
                if (Power("parry") > 0) GainBlock(Power("parry")); break;
            case "minion_strike": Attack(target!, V(6, 9)); Draw(1); break;
            case "minion_sacrifice": GainBlock(V(7, 10)); break;
            case "minion_dive_bomb": Attack(target!, V(13, 16)); break;
            case "debris": break; // Intentionally playable Status: its effect is to Exhaust itself.
            default: return false;
        }
        return true;
    }

    private void GainStars(int amount)
    {
        if (amount <= 0) return;
        Resources.Stars += amount; Resources.StarsGainedThisTurn += amount;
        if (Power("black_hole") > 0) foreach (var enemy in Living()) HurtEnemy(enemy, Power("black_hole"));
    }
    private void ForgeBlade(int amount)
    {
        var b = State.Battle!;
        if (!AllCombatCards().Any(c => c.Id == "sovereign_blade" && !b.Exhaust.Contains(c))) GenerateCards("sovereign_blade", 1);
        foreach (var blade in AllCombatCards().Where(c => c.Id == "sovereign_blade")) blade.PersistentBonus += amount;
        Resources.ForgedDamage += amount;
    }
    private CardDefinition[] ColorlessPool() => Catalog.RewardCards("colorless").Where(c => c.Id is not
        ("colorless_alchemize" or "colorless_hand_of_greed" or "colorless_hidden_gem")).ToArray();
    private void GenerateColorless(int count, bool upgraded = false, string excluded = "")
    {
        var pool = ColorlessPool().Where(c => c.Id != excluded).ToList();
        for (int i = 0; i < count && pool.Count > 0; i++)
        {
            int index = Next(pool.Count); GenerateCards(pool[index].Id, 1, upgraded); pool.RemoveAt(index);
        }
    }
    private void OfferColorless(CardInstance source)
    {
        var pool = ColorlessPool().ToList(); var choice = new CardChoice { SourceId = source.Id, Upgraded = source.Upgraded,
            Zone = CardChoiceZone.Offered, Action = CardChoiceAction.ReturnToHand, Minimum = 0, Maximum = 1 };
        while (choice.Offered.Count < 3 && pool.Count > 0)
        {
            int at = Next(pool.Count); choice.Offered.Add(new(pool[at].Id, source.Upgraded)); pool.RemoveAt(at);
        }
        choice.AllowedIndices = Enumerable.Range(0, choice.Offered.Count).ToList();
        if (choice.Offered.Count > 0) PublishChoice(choice);
    }
}
