using System.Text.Json;
using Spire.Core;

internal static class CharacterChecks
{
    internal static IEnumerable<(string Name, Action Check)> Cases(string scratch)
    {
        yield return ("all-solo-card-variants-dispatch-and-resolve-choices", () =>
        {
            foreach (var definition in Catalog.Cards.Values)
            foreach (bool upgraded in definition.CanUpgrade ? new[] { false, true } : new[] { false })
            {
                string hero = Characters.All.ContainsKey(definition.CharacterId) ? definition.CharacterId : "regent";
                var g = Fixture(hero, [definition.Id, "strike", "defend", "shiv", "soul"], ["strike", "defend", "defile", "slice", "soul", "zap"]);
                var b = g.State.Battle!; b.Hand[0].Upgraded = upgraded; b.Energy = 100;
                b.Character!.Stars = 100; b.Character.OstyHp = b.Character.OstyMaxHp = 10;
                b.Character.Orbs = [new() { Kind = OrbKind.Lightning }, new() { Kind = OrbKind.Frost }];
                b.Exhaust = [new("shiv") { ExtraKeywords = CardKeyword.Ethereal }, new("soul") { ExtraKeywords = CardKeyword.Ethereal }];
                b.Discard = [new("strike"), new("defend")]; Enemy(g).Hp = Enemy(g).MaxHp = 100000;
                if (definition.Id == "grand_finale") b.DrawPile.Clear();
                string before = Snapshot(g); ActionResult action = g.PlayCard(0, 0);
                bool blocked = definition.Cost >= 99 || Catalog.Keywords(new(definition.Id, upgraded)).HasFlag(CardKeyword.Unplayable) || definition.Keywords.HasFlag(CardKeyword.MultiplayerOnly);
                if (blocked)
                {
                    Require(!action.Success, definition.Id + " must reject unsupported solo/unplayable action");
                    Equal(before, Snapshot(g), definition.Id + " rejection preserves state"); continue;
                }
                Require(action.Success, definition.Id + (upgraded ? "+" : "") + ": " + action.Message);
                int choices = 0;
                while (g.State.Battle?.Choice is { } choice)
                {
                    Require(++choices < 30, definition.Id + " choice chain must terminate");
                    Success(g.ChooseCards(choice.AllowedIndices.Take(choice.Minimum).ToArray()));
                }
                Require(g.State.Hp >= 0 && (g.State.Battle is not { } final || final.Energy >= 0 && (final.Character?.Stars ?? 0) >= 0), definition.Id + " resource bounds");
            }
        });
        yield return ("character-starters-and-combat-resources", () =>
        {
            foreach (string id in new[] { "silent", "regent", "necrobinder", "defect" })
            {
                var g = GameSession.New(42, id); var character = Characters.Get(id);
                Equal(character.StartingHp, g.State.Hp, id + " starting HP");
                Equal(character.StartingDeck.Count, g.State.Deck.Count, id + " starting deck");
                Require(g.State.Relics.Contains(character.StartingRelic), id + " starting relic");
                Success(g.SelectNode(g.State.Nodes.First(g.IsNodeAvailable).Id));
                var b = g.State.Battle!;
                Equal(id == "silent" ? 7 : 5, b.Hand.Count, id + " opening draw");
                Equal(id == "regent" ? 3 : 0, b.Character!.Stars, id + " Stars");
                Equal(id == "necrobinder" ? 1 : 0, b.Character.OstyHp, id + " Osty");
                Equal(id == "defect" ? 1 : 0, b.Character.Orbs.Count, id + " Orbs");
            }
        });
        yield return ("stars-validate-both-resources-before-mutating", () =>
        {
            var g = Fixture("regent", ["falling_star"]); g.State.Battle!.Energy = 0;
            string before = Snapshot(g);
            Require(!g.PlayCard(0, 0).Success, "missing Stars rejected");
            Equal(before, Snapshot(g), "Star rejection preserves full state");
            g.State.Battle.Character!.Stars = 2; Success(g.PlayCard(0, 0));
            Equal(92, Enemy(g).Hp, "Falling Star damage"); Equal(0, g.State.Battle.Character.Stars, "Stars spent");
            Equal(1, Enemy(g).Weak, "Weak applied"); Equal(1, Enemy(g).Vulnerable, "Vulnerable applied");
        });
        yield return ("osty-intercepts-after-block-and-does-not-auto-attack", () =>
        {
            var g = Fixture("necrobinder", []); var b = g.State.Battle!;
            b.Block = 3; b.Character!.OstyHp = b.Character.OstyMaxHp = 6; Enemy(g).IntentDamage = 12;
            Success(g.EndTurn()); Equal(77, g.State.Hp, "3 Block, 6 Osty, 3 overflow HP loss");
            Equal(0, b.Character.OstyHp, "Osty depleted"); Equal(100, Enemy(g).Hp, "Osty has no automatic attack");
        });
        yield return ("dualcast-repeats-the-front-orb-with-block-and-focus", () =>
        {
            var g = Fixture("defect", ["dualcast"]); var r = g.State.Battle!.Character!;
            r.Focus = 2; r.Orbs = [new() { Kind = OrbKind.Lightning }, new() { Kind = OrbKind.Frost }]; Enemy(g).Block = 5;
            Success(g.PlayCard(0)); Equal(85, Enemy(g).Hp, "two ten-damage evokes consume five Block");
            Equal(1, r.Orbs.Count, "only front removed"); Equal(OrbKind.Frost, r.Orbs[0].Kind, "second orb retained");
        });
        yield return ("negative-focus-glass-and-dark-preserve-per-orb-state", () =>
        {
            var g = Fixture("defect", []); var r = g.State.Battle!.Character!;
            r.Focus = -10; r.Orbs = [new() { Kind = OrbKind.Dark, Charge = 6 }, new() { Kind = OrbKind.Glass, Charge = 4 }];
            Success(g.EndTurn()); Equal(6, r.Orbs[0].Charge, "Dark growth floored at zero");
            Equal(4, r.Orbs[1].Charge, "zero-damage Glass does not decay"); Equal(100, Enemy(g).Hp, "negative focus cannot deal negative damage");
        });
        yield return ("card-choice-checkpoints-resume-without-replaying-effects", () =>
        {
            var g = Fixture("silent", ["survivor", "silent_strike", "silent_defend"]); Success(g.PlayCard(0));
            Equal(8, g.State.Battle!.Block, "Block before choice");
            Require(g.State.Battle.Choice is { Minimum: 1, Maximum: 1 }, "discard choice required");
            Require(!g.PlayCard(0, 0).Success && !g.EndTurn().Success, "pending choice blocks unrelated actions");
            string path = Path.Combine(scratch, "pending-survivor.json"); g.Save(path); var loaded = GameSession.Load(path);
            Equal(Snapshot(g), Snapshot(loaded), "mid-choice roundtrip");
            string before = Snapshot(loaded); Require(!loaded.ChooseCards([99]).Success, "invalid choice rejected");
            Equal(before, Snapshot(loaded), "invalid choice preserves state");
            Success(g.ChooseCards([0])); Success(loaded.ChooseCards([0]));
            Equal(Snapshot(g), Snapshot(loaded), "choice continuation and RNG match");
            Equal(8, loaded.State.Battle!.Block, "Block not replayed on resume");
            Require(loaded.State.Battle.Choice is null && loaded.State.Battle.Character!.InFlight.Count == 0, "choice fully resolves");
        });
        yield return ("nested-shuffle-choice-resumes-draw-and-original-selector", () =>
        {
            var g = Fixture("silent", ["acrobatics", "silent_strike", "silent_defend"]);
            g.State.Battle!.Powers["stratagem"] = 1;
            g.State.Battle.Discard = [new("slice"), new("backflip"), new("deflect"), new("poisoned_stab")];
            Success(g.PlayCard(0));
            Require(g.State.Battle!.Choice?.SourceId == "colorless_stratagem", "shuffle selector must interrupt the draw first");
            Equal(9, g.State.Battle.Energy, "initial payment");
            string file = Path.Combine(scratch, "nested-stratagem.json"); g.Save(file); g = GameSession.Load(file);
            int slice = g.State.Battle!.DrawPile.FindIndex(c => c.Id == "slice"); Success(g.ChooseCards([slice]));
            Require(g.State.Battle!.Choice?.SourceId == "acrobatics", "Acrobatics discard selector must follow its completed draw");
            Equal(3, g.State.Battle.Character!.CardsDrawn, "selected pile move is distinct from three draws");
            Equal(9, g.State.Battle.Energy, "payment is not repeated");
            g.Save(file); var loaded = GameSession.Load(file);
            Success(g.ChooseCards([0])); Success(loaded.ChooseCards([0]));
            Equal(Snapshot(g), Snapshot(loaded), "nested continuation survives both save points");
            Require(g.State.PendingDecision is null && g.State.Battle!.Choice is null, "complete decision journal must clear");
            Equal(9, g.State.Battle!.Energy, "final payment remains once");
            Equal(1, g.State.Battle.Discard.Count(c => c.Id == "acrobatics"), "played card enters Discard once");
        });
        yield return ("sly-batch-discards-draw-before-free-autoplay", () =>
        {
            var g = Fixture("silent", ["calculated_gamble", "reflex", "slice"], ["silent_defend", "silent_strike", "backflip", "neutralize"]);
            int energy = g.State.Battle!.Energy; Success(g.PlayCard(0));
            Equal(4, g.State.Battle.Hand.Count, "draw discarded count then Reflex's two cards");
            Equal(energy, g.State.Battle.Energy, "Reflex auto-play spends no Energy");
            Equal(2, g.State.Battle.Character!.CardsDiscarded, "only active discards counted");
            Require(g.State.Battle.Exhaust.Any(c => c.Id == "calculated_gamble"), "Gamble exhausts");
            Equal(2, g.State.Battle.CardsPlayed, "Gamble plus automatic Reflex");
        });
        yield return ("ordinary-hand-flush-does-not-trigger-sly-or-discard-relics", () =>
        {
            var g = Fixture("silent", ["flick_flack", "reflex"]); g.State.Relics = ["tingsha", "tough_bandages"];
            Success(g.EndTurn()); Equal(100, Enemy(g).Hp, "no Sly attack or Tingsha on flush");
            Equal(0, g.State.Battle!.Character!.CardsDiscarded, "flush not active-discard history");
            Equal(0, g.State.Battle.Block, "no Tough Bandages on flush");
        });
        yield return ("burst-replays-skill-effects-without-duplicating-owned-card", () =>
        {
            var g = Fixture("silent", ["burst", "backflip"], ["slice", "slice", "slice", "slice"]);
            Success(g.PlayCard(0)); Success(g.PlayCard(0));
            Equal(10, g.State.Battle!.Block, "Backflip's five Block twice"); Equal(4, g.State.Battle.Hand.Count, "four draws");
            Equal(1, g.State.Battle.Discard.Count(c => c.Id == "backflip"), "one owned Backflip");
        });
        yield return ("accelerant-poison-damage-and-decrements-ignore-block", () =>
        {
            var g = Fixture("silent", ["outbreak"]); g.State.Battle!.Powers["accelerant"] = 1; Enemy(g).Block = 40;
            Success(g.PlayCard(0)); Equal(83, Enemy(g).Hp, "nine plus eight Poison damage");
            Equal(7, Enemy(g).Poison, "two Poison decrements"); Equal(40, Enemy(g).Block, "Poison bypasses Block");
        });
        yield return ("afterimage-reapplication-captures-pre-play-stack", () =>
        {
            var g = Fixture("silent", ["afterimage", "afterimage", "slice"]);
            Success(g.PlayCard(0)); Equal(0, g.State.Battle!.Block, "first application does not trigger itself");
            Success(g.PlayCard(0)); Equal(1, g.State.Battle.Block, "reapplication triggers only old stack");
            Success(g.PlayCard(0, 0)); Equal(3, g.State.Battle.Block, "later play triggers both stacks");
        });
        yield return ("regent-forge-blades-retains-exhaust-history-and-creates-a-fresh-blade", () =>
        {
            var g = Fixture("regent", ["wrought_in_war", "wrought_in_war", "sovereign_blade"]);
            var b = g.State.Battle!; b.Exhaust = [new("sovereign_blade") { PersistentBonus = 13 }];
            Success(g.PlayCard(0, 0)); Equal(7, b.Hand.Single(c => c.Id == "sovereign_blade").PersistentBonus, "available Blade Forge");
            Equal(20, b.Exhaust[0].PersistentBonus, "exhausted Blade also forged");
            b.Exhaust.Add(b.Hand.Single(c => c.Id == "sovereign_blade")); b.Hand.RemoveAt(1);
            Success(g.PlayCard(0, 0)); Equal(7, b.Hand.Single(c => c.Id == "sovereign_blade").PersistentBonus, "fresh Blade does not inherit historical Forge");
            Equal(27, b.Exhaust[0].PersistentBonus, "older exhausted Blade keeps individual history");
        });
        yield return ("necrobinder-doom-summon-and-removal-reward", () =>
        {
            var g = Fixture("necrobinder", ["bodyguard", "bodyguard", "forbidden_grimoire", "silent_strike"]);
            var b = g.State.Battle!; Success(g.PlayCard(0)); Equal(5, b.Character!.OstyHp, "new Osty");
            b.Character.OstyHp = 2; Success(g.PlayCard(0)); Equal(10, b.Character.OstyMaxHp, "living Osty maximum grows"); Equal(7, b.Character.OstyHp, "living Osty heals added amount");
            Success(g.PlayCard(0)); Enemy(g).Hp = 1; Success(g.PlayCard(0, 0));
            Equal(1, g.State.Reward!.RemovalChoices, "Grimoire reward after combat");
            string before = Snapshot(g); Require(!g.RemoveDeckCard(2).Success, "Eternal Grimoire cannot remove itself"); Equal(before, Snapshot(g), "invalid removal preserves reward");
            Success(g.RemoveDeckCard(0)); Equal(0, g.State.Reward.RemovalChoices, "removal consumed once");
            Require(!g.SkipRemovalReward().Success, "cannot spend removal again");
            var doom = Fixture("necrobinder", []); doom.State.Battle!.Enemies[0].Doom = 100;
            Success(doom.EndTurn()); Equal(GameScreen.Reward, doom.State.Screen, "Doom executes after afflicted side completes its turn");
        });
        yield return ("intangible-caps-card-hp-loss-and-pot-preserves-targeting", () =>
        {
            var g = Fixture("silent", ["hemokinesis"]); g.State.Battle!.Powers["intangible"] = 1;
            Success(g.PlayCard(0, 0)); Equal(79, g.State.Hp, "Intangible caps self HP loss");
            var necro = Fixture("necrobinder", []); necro.State.Potions = ["potion_of_doom"];
            string before = Snapshot(necro); Require(!necro.UsePotion(0).Success, "Doom potion needs a target"); Equal(before, Snapshot(necro), "invalid potion target preserves state");
            Success(necro.UsePotion(0, 0)); Equal(33, Enemy(necro).Doom, "potion's researched Doom amount"); Equal(0, necro.State.Potions.Count, "potion used once");
        });
        yield return ("potion-kills-trigger-creature-death-card-cost-changes", () =>
        {
            var g = Fixture("necrobinder", ["melancholy"]); var b = g.State.Battle!;
            b.Enemies.Add(new() { Id = "survivor", Hp = 100, MaxHp = 100 });
            b.Enemies[0].Hp = 10; b.Enemies[0].Block = 50; g.State.Potions = ["fire"];
            Success(g.UsePotion(0, 0)); Equal(0, b.Enemies[0].Hp, "flask lethal damage ignores Block");
            Equal(2, g.GetCardCost(b.Hand[0]), "Melancholy discounts after any creature death, including potion kills");
            Equal(50, b.Enemies[0].Block, "unblockable potion preserves enemy Block");
        });
        yield return ("all-character-campaigns-progress-with-checkpointed-decisions", () =>
        {
            var outcomes = new List<object>();
            foreach (string character in new[] { "silent", "regent", "necrobinder", "defect" })
            foreach (uint seed in new uint[] { 1, 42, 4242 })
            {
                var g = GameSession.New(seed, character); int decisions = 0;
                while (g.State.Screen is not (GameScreen.Victory or GameScreen.Defeat) && decisions++ < 3000)
                {
                    switch (g.State.Screen)
                    {
                        case GameScreen.Map: Success(g.SelectNode(g.State.Nodes.First(g.IsNodeAvailable).Id)); break;
                        case GameScreen.Combat:
                            var b = g.State.Battle!;
                            if (b.Choice is { } choice) { Success(g.ChooseCards(choice.AllowedIndices.Take(choice.Minimum).ToArray())); break; }
                            int playable = b.Hand.FindIndex(card => g.CardPlayProblem(card).Length == 0);
                            if (playable < 0) Success(g.EndTurn());
                            else Success(g.PlayCard(playable, b.Enemies.FindIndex(e => e.Hp > 0)));
                            break;
                        case GameScreen.Reward:
                            if (!g.State.Reward!.CardClaimed) Success(g.TakeRewardCard(0));
                            else if (g.State.Reward.RemovalChoices > 0) Success(g.SkipRemovalReward());
                            else Success(g.ContinueRewards());
                            break;
                        case GameScreen.Rest: Success(g.RestHeal()); break;
                        case GameScreen.Shop: Success(g.LeaveShop()); break;
                        case GameScreen.Event: Success(g.ChooseEventOption(g.State.Event!.Id == "relic" ? 2 : g.State.Event.Id == "character_ancient" ? 0 : 1)); break;
                    }
                    if (decisions % 9 == 0)
                    {
                        string path = Path.Combine(scratch, "character-policy.json"); g.Save(path);
                        var resumed = GameSession.Load(path); Equal(Snapshot(g), Snapshot(resumed), "policy checkpoint continuation"); g = resumed;
                    }
                }
                Require(decisions < 3000, character + " policy stalled");
                outcomes.Add(new { Character = character, Seed = seed, Outcome = g.State.Screen.ToString(), g.State.Act, g.State.Floor, Decisions = decisions });
            }
            File.WriteAllText(Path.Combine(scratch, "character-campaigns.json"), JsonSerializer.Serialize(outcomes, new JsonSerializerOptions { WriteIndented = true }));
        });
        yield return ("burn-damage-uses-block-without-triggering-osty-interception", () =>
        {
            var g = Fixture("necrobinder", ["burn"]); var b = g.State.Battle!;
            b.Block = 2; b.Character!.OstyHp = b.Character.OstyMaxHp = 5;
            Success(g.EndTurn()); Equal(80, g.State.Hp, "Block absorbs Burn damage"); Equal(5, b.Character.OstyHp, "non-attack damage does not hit Osty");
            var unblocked = Fixture("necrobinder", ["burn"]); unblocked.State.Battle!.Character!.OstyHp = 5;
            Success(unblocked.EndTurn()); Equal(78, unblocked.State.Hp, "unblocked Burn damages the owner"); Equal(5, unblocked.State.Battle.Character.OstyHp, "Osty does not intercept Burn");
        });
        yield return ("emotion-chip-honors-cables-and-resolves-after-the-hand-draw", () =>
        {
            var g = Fixture("defect", [], ["void", "defect_strike", "defect_strike", "defect_strike", "defect_strike"]);
            var b = g.State.Battle!; g.State.Relics = ["emotion_chip", "gold_plated_cables"];
            b.Character!.DamagedSinceLastTurnStart = true;
            b.Character.Orbs = [new() { Kind = OrbKind.Plasma }];
            Success(g.EndTurn()); Equal(6, b.Energy, "start passive2, Void draw-1, Emotion passive2 after draw: 3+2-1+2");
        });
        yield return ("rocket-punch-until-played-discounts-stack-with-combat-overrides", () =>
        {
            var g = Fixture("defect", ["rocket_punch", "wild_strike", "defend"]);
            var b = g.State.Battle!; b.Hand[0].CombatCost = 3; Success(g.PlayCard(1, 0));
            Equal(2, g.GetCardCost(b.Hand[0]), "any owned generated Status discounts Rocket Punch");
            Equal(3, b.Hand[0].CombatCost, "combat override remains intact");
            Success(g.PlayCard(0, 0));
            var rocket = b.Discard.Single(c => c.Id == "rocket_punch"); Equal(3, g.GetCardCost(rocket), "only until-played discount clears after use");
        });
        yield return ("seance-transforms-into-base-souls-even-when-both-cards-are-upgraded", () =>
        {
            var g = Fixture("necrobinder", ["seance"], ["silent_strike", "silent_defend"]);
            g.State.Battle!.Hand[0].Upgraded = true;
            foreach (var card in g.State.Battle.DrawPile) card.Upgraded = true;
            Success(g.PlayCard(0)); var choice = g.State.Battle.Choice!;
            Success(g.ChooseCards(choice.AllowedIndices.Take(choice.Minimum).ToArray()));
            Require(g.State.Battle!.DrawPile.Where(c => c.Id == "soul").All(c => !c.Upgraded), "transformed Soul is a fresh base card");
            Equal(1, g.State.Battle.DrawPile.Count(c => c.Id == "soul"), "Seance still transforms one card; its upgrade changes only cost");
        });
        yield return ("lethal-hailstorm-stops-before-natural-orb-effects", () =>
        {
            var g = Fixture("defect", []); var b = g.State.Battle!;
            Enemy(g).Hp = 6; b.Powers["hailstorm"] = 6;
            b.Character!.Orbs = [new() { Kind = OrbKind.Frost }, new() { Kind = OrbKind.Glass, Charge = 4 }];
            Success(g.EndTurn()); Equal(GameScreen.Reward, g.State.Screen, "Hailstorm finishes combat");
            Equal(0, b.Block, "Frost does not activate after victory"); Equal(4, b.Character.Orbs[1].Charge, "Glass does not decay after victory");
        });
        yield return ("misery-copies-debuffs-and-compensates-temporary-strength", () =>
        {
            foreach (var sample in new[] { (Original: -9, Immediate: -9, Final: -3), (Original: 9, Immediate: -6, Final: 0), (Original: -3, Immediate: -3, Final: 3) })
            {
                var g = Fixture("necrobinder", ["misery"]); var b = g.State.Battle!;
                b.Enemies[0].Strength = sample.Original;
                b.Enemies[0].Powers = new() { ["restore_strength"] = 6, ["artifact"] = 2, ["oblivion"] = 3 };
                b.Enemies.Add(new() { Id = "recipient", Hp = 100, MaxHp = 100 });
                Success(g.PlayCard(0, 0));
                Require(!b.Enemies[1].Powers!.ContainsKey("artifact"), "Misery must not copy beneficial Artifact");
                Equal(sample.Immediate, b.Enemies[1].Strength, "copied immediate Strength");
                Equal(6, b.Enemies[1].Powers!["restore_strength"], "temporary wrapper retained");
                Equal(3, b.Enemies[1].Powers!["oblivion"], "ordinary Debuff copied");
                Success(g.EndTurn()); Equal(sample.Final, b.Enemies[1].Strength, "underlying Strength after wrapper expires");
            }
        });
        yield return ("combat-generation-excludes-source-forbidden-cards-without-removing-rewards", () =>
        {
            foreach (string id in new[] { "the_hunt", "eidolon", "transfigure", "royalties", "nightmare" })
            {
                var definition = Catalog.GetCard(id);
                Require(Catalog.RewardCards(definition.CharacterId).Any(c => c.Id == id), id + " remains a normal reward");
            }
            foreach (string character in new[] { "silent", "regent", "necrobinder" })
            for (uint seed = 1; seed <= 100; seed++)
            {
                var g = Fixture(character, ["colorless_discovery"]); g.State.RngState = seed;
                Success(g.PlayCard(0)); var offer = g.State.Battle!.Choice!;
                Require(offer.Offered.All(c => c.Id is not ("the_hunt" or "eidolon" or "transfigure" or "royalties" or "nightmare")), "Discovery respects source combat-only exclusions");
            }
        });
        yield return ("sleight-of-flesh-is-blockable-and-counts-underlying-debuff-changes", () =>
        {
            var g = Fixture("necrobinder", ["putrefy", "enfeebling_touch"]); var b = g.State.Battle!;
            b.Powers["sleight_of_flesh"] = 3; Enemy(g).Block = 100;
            Success(g.PlayCard(0, 0)); Equal(94, Enemy(g).Block, "Weak and Vulnerable trigger two blockable unpowered events");
            Success(g.PlayCard(0, 0)); Equal(91, Enemy(g).Block, "temporary Strength changes its underlying debuff once"); Equal(100, Enemy(g).Hp, "Block absorbs Sleight damage");
            var spread = Fixture("necrobinder", ["misery"]); var combat = spread.State.Battle!;
            combat.Powers["sleight_of_flesh"] = 3; combat.Enemies[0].Strength = -9;
            combat.Enemies[0].Powers = new() { ["restore_strength"] = 6 };
            combat.Enemies.Add(new() { Id = "recipient", Hp = 100, MaxHp = 100, Block = 100 });
            Success(spread.PlayCard(0, 0)); Equal(94, combat.Enemies[1].Block, "Misery copies permanent and temporary negative Strength as separate underlying changes");
        });
        yield return ("delayed-block-stacks-and-waits-for-an-actual-block-clear", () =>
        {
            var g = Fixture("silent", ["dodge_and_roll", "colorless_prolong"]); var b = g.State.Battle!;
            b.Powers["barricade"] = 1;
            Success(g.PlayCard(0)); Success(g.PlayCard(0)); Success(g.EndTurn());
            Equal(4, b.Block, "Barricade delays the shared BlockNextTurn trigger");
            b.Powers.Remove("barricade"); Success(g.EndTurn());
            Equal(8, b.Block, "Dodge and Roll and Prolong stack into one delayed grant");
            Require(!b.Powers.ContainsKey("block_next_turn") && !b.Powers.ContainsKey("prolong"), "pending grant consumed once after clear");
        });
        yield return ("seeking-edge-reapplication-forges-with-a-single-power", () =>
        {
            var g = Fixture("regent", ["seeking_edge", "seeking_edge"]); var b = g.State.Battle!;
            Success(g.PlayCard(0)); Success(g.PlayCard(0));
            Equal(1, b.Powers["seeking_edge"], "single-stack targeting power");
            Equal(14, b.Hand.Single(c => c.Id == "sovereign_blade").PersistentBonus, "both applications Forge");
            b.Enemies.Add(new() { Id = "second", Hp = 100, MaxHp = 100 });
            Success(g.PlayCard(0)); Equal(76, b.Enemies[0].Hp, "first enemy hit"); Equal(76, b.Enemies[1].Hp, "second enemy hit");
        });
        foreach (var (id, damage) in new (string, int)[] {
            ("deadly_poison", 9), ("neutralize", 12), ("assassinate", 19),
            ("haze", 18), ("malaise", 18), ("piercing_wail", 9),
            ("beam_cell", 12), ("comet", 51), ("debilitate", 19),
            ("hang", 19), ("oblivion", 9), ("strangle", 17), ("shared_fate", 9) })
        {
            yield return ("sleight-of-flesh-shared-application-" + id, () =>
            {
                var g = Fixture("necrobinder", [id]); var b = g.State.Battle!;
                b.Character!.Stars = 20;
                b.Powers["sleight_of_flesh"] = 9;
                Success(g.PlayCard(0, 0)); Equal(100 - damage, Enemy(g).Hp, "each nonzero player-applied debuff triggers once");
            });
        }
        yield return ("sleight-of-flesh-zero-and-dead-target-guards", () =>
        {
            var g = Fixture("necrobinder", ["malaise"]); var b = g.State.Battle!;
            b.Energy = 0; b.Powers["sleight_of_flesh"] = 9;
            Success(g.PlayCard(0, 0)); Equal(100, Enemy(g).Hp, "zero changes do not trigger");
            g = Fixture("necrobinder", ["poisoned_stab"]); b = g.State.Battle!;
            b.Powers["sleight_of_flesh"] = 9; Enemy(g).Hp = 3;
            b.Enemies.Add(new() { Id = "second", Hp = 100, MaxHp = 100 });
            Success(g.PlayCard(0, 0)); Equal(0, b.Enemies[0].Poison, "dead targets cannot receive Poison");
            Equal(100, b.Enemies[1].Hp, "no retargeted hook after lethal attack");
        });
        yield return ("oblivion-snapshots-old-stacks-and-expires-after-player-turn", () =>
        {
            var g = Fixture("necrobinder", ["oblivion", "oblivion", "necrobinder_defend"]); var b = g.State.Battle!;
            Success(g.PlayCard(0, 0)); Equal(0, Enemy(g).Doom, "initial Oblivion does not trigger itself");
            Success(g.PlayCard(0, 0)); Equal(3, Enemy(g).Doom, "reapplication triggers only the previous amount");
            Success(g.PlayCard(0)); Equal(9, Enemy(g).Doom, "next card triggers both stacks");
            Success(g.EndTurn()); Require(!Enemy(g).Powers!.ContainsKey("oblivion"), "Oblivion ends with the player side");
            int doom = Enemy(g).Doom; Success(g.PlayCard(0, 0)); Equal(doom, Enemy(g).Doom, "next-turn cards do not trigger expired Oblivion");
        });
        yield return ("oblivion-choice-checkpoint-triggers-once-after-resolution", () =>
        {
            var g = Fixture("necrobinder", ["oblivion", "survivor", "necrobinder_defend"]);
            Success(g.PlayCard(0, 0)); Success(g.PlayCard(0)); Equal(0, Enemy(g).Doom, "pending choice has not finished the card");
            string file = Path.Combine(scratch, "oblivion-choice.json"); g.Save(file); var loaded = GameSession.Load(file);
            Success(g.ChooseCards([0])); Success(loaded.ChooseCards([0]));
            Equal(Snapshot(g), Snapshot(loaded), "pending Oblivion snapshot survives replay"); Equal(3, Enemy(loaded).Doom, "one finished card, one trigger");
        });
        yield return ("conqueror-stacks-duration-and-decrements-on-enemy-turn", () =>
        {
            var g = Fixture("regent", ["conqueror", "conqueror"]); var b = g.State.Battle!;
            Success(g.PlayCard(0, 0)); Success(g.PlayCard(0, 0));
            Equal(2, Enemy(g).Powers!["conqueror"], "two applications add duration");
            Success(g.EndTurn()); Equal(1, Enemy(g).Powers!["conqueror"], "one duration remains after first enemy turn");
            int blade = b.Hand.FindIndex(c => c.Id == "sovereign_blade"); Success(g.PlayCard(blade, 0));
            Equal(68, Enemy(g).Hp, "six Forge plus ten base is doubled while debuffed");
            Success(g.EndTurn()); Require(!Enemy(g).Powers!.ContainsKey("conqueror"), "second enemy turn expires Conqueror");
        });
        yield return ("legacy-checkpoint-omits-uninitialized-character-fields", () =>
        {
            var g = GameSession.New(1); string path = Path.Combine(scratch, "legacy-hero-shape.json"); g.Save(path);
            string json = File.ReadAllText(path); Require(!json.Contains("CharacterId") && !json.Contains("TurnKeywords") && !json.Contains("PersistentBonus"), "new fields should not alter legacy checkpoint shape");
            Equal("ironclad", GameSession.Load(path).Character.Id, "legacy character identity");
        });
    }

    private static GameSession Fixture(string character, string[] hand, string[]? draw = null)
    {
        return new GameSession(new GameState { CharacterId = character, Seed = 777, RngState = 777,
            Hp = 80, MaxHp = 80, Screen = GameScreen.Combat, Deck = hand.Select(id => new CardInstance(id)).ToList(),
            Battle = new BattleState { Energy = 10, Hand = hand.Select(id => new CardInstance(id)).ToList(),
                DrawPile = (draw ?? []).Reverse().Select(id => new CardInstance(id)).ToList(),
                Character = new CharacterCombatState { OrbSlots = character == "defect" ? 3 : 0 },
                Enemies = [new() { Id = "fixture", Hp = 100, MaxHp = 100, IntentDamage = 0 }] } });
    }
    private static EnemyState Enemy(GameSession g) => g.State.Battle!.Enemies[0];
    private static string Snapshot(GameSession g) => JsonSerializer.Serialize(g.State);
    private static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Success(ActionResult result) => Require(result.Success, result.Message);
    private static void Equal<T>(T expected, T actual, string message) => Require(EqualityComparer<T>.Default.Equals(expected, actual), $"{message}: expected {expected}, actual {actual}");
}
