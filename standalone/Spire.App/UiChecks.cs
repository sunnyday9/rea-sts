using System.Text.Json;
using Spire.Core;

namespace Spire.App;

internal static class UiChecks
{
    internal static int Run(string[] args)
    {
        int reportArg = Array.IndexOf(args, "--report");
        if (reportArg < 0 || reportArg + 1 >= args.Length) return 2;
        string output = Path.GetFullPath(args[reportArg + 1]);
        var results = new List<object>();
        string temporary = Path.Combine(AppContext.BaseDirectory, "userdata", "ui-check-" + Guid.NewGuid().ToString("N") + ".json");
        bool success = true;
        void Check(string name, Action test)
        {
            try { test(); results.Add(new { Name = name, Passed = true, Error = (string?)null }); }
            catch (Exception error) { success = false; results.Add(new { Name = name, Passed = false, Error = error.Message }); }
        }
        void Expect(bool condition, string error) { if (!condition) throw new InvalidOperationException(error); }
        Check("map-route-native-input-and-highlights", GameForm.CheckMapRouteInput);
        Check("distinct-random-seed-preparation", GameForm.CheckRandomSeedInput);
        Check("character-selection-confirmation-and-filtered-library", GameForm.CheckCharacterSelectionInput);
        Check("combat-choice-keyboard-pause-and-modal-input", GameForm.CheckCombatChoiceInput);
        Check("all-base-upgraded-card-faces-and-full-rules-fit-both-languages", GameForm.CheckExpandedRuleLayouts);
        Check("character-interface-strings-localized", () =>
        {
            var locale = new Localization();
            foreach (string text in new[] { "PAUSE", "CHOOSE YOUR CHARACTER", "VIEW CHARACTER CARDS", "BEGIN EXPEDITION", "STARTING RELIC", "SELECT", "SELECTED", "CONFIRM SELECTION  [ENTER]", "READ FULL RULES", "FULL RULES", "Random enemy", "Allies", "Orb slots", "FREE CARD REMOVAL", "SKIP REMOVAL" })
                Expect(locale.Has(text), "Missing character interface translation: " + text);
            foreach (var character in Characters.All.Values) Expect(locale.Has(character.Name) && locale.Has(character.Description), "Missing character profile translation: " + character.Id);
        });
        Check("character-potion-targets-and-card-availability", () =>
        {
            var game = GameForm.CharacterFixture("regent");
            game.State.Battle!.Character!.Stars = 0;
            Expect(game.CardPlayProblem(new("falling_star")).Contains("Stars"), "Missing Star availability feedback.");
            var necro = GameForm.CharacterFixture("necrobinder"); necro.State.Potions.Add("doom_potion");
            foreach (string id in Catalog.PotionIds.Where(id => Catalog.PotionTarget(id) == CardTarget.Enemy))
                Expect(PlayInteraction.PotionTargets(id, necro.State).SequenceEqual(new[] { 0 }), "Potion lost its enemy targeting: " + id);
            game.State.Battle.Powers["seeking_edge"] = 1;
            Expect(game.GetCardTarget(new("sovereign_blade")) == CardTarget.AllEnemies, "Seeking Edge still requires one enemy.");
        });
        Check("full-card-catalog-and-upgrades", () =>
        {
            var locale = new Localization(); locale.Set("zh-CN");
            foreach (CardDefinition card in Catalog.Cards.Values)
            {
                Expect(locale.Has(card.Name) && locale.Has(card.Description) && locale.Has(card.UpgradedDescription), "Missing translation: " + card.Id);
                Expect(locale.T(card.Description).Any(c => c > 0x3000), "No Chinese description: " + card.Id);
                Expect(locale.T(card.Name + "+") == locale.T(card.Name) + "+", "Upgrade suffix changed: " + card.Id);
            }
        });
        Check("all-items-and-mechanics", () =>
        {
            var locale = new Localization();
            foreach (var relic in Catalog.Relics.Values) Expect(locale.Has(relic.Name) && locale.Has(relic.Description), "Missing relic: " + relic.Id);
            foreach (string potion in Catalog.PotionIds)
                Expect(locale.Has(Catalog.PotionName(potion)) && locale.Has(Catalog.PotionDescription(potion)), "Missing potion: " + potion);
            foreach (var term in CombatTerms.All) Expect(locale.Has(term.Key) && locale.Has(term.Help), "Missing term: " + term.Key);
        });
        Check("dynamic-messages-and-composed-tooltips", () =>
        {
            var locale = new Localization(); locale.Set("zh-CN");
            Expect(locale.T("Added Shrug It Off+ to the deck.") == "已将耸肩无视+加入卡组。", "Card-name interpolation failed.");
            Expect(locale.T("Collected 21 Gold.") == "获得 21 金币。", "Gold interpolation failed.");
            Expect(locale.T("Mossjaw\nVulnerable: attack damage increased by 50%.") == "苔颚兽\n易伤：受到的攻击伤害增加 50%。", "Tooltip composition failed.");
            Expect(locale.T("ACT 2  /  FLOOR 9") == "第 2 幕 / 第 9 层", "HUD interpolation failed.");
            locale.Set("en"); Expect(locale.T("Added Shrug It Off+ to the deck.") == "Added Shrug It Off+ to the deck.", "English fallback changed.");
        });
        Check("enemy-intents-events-and-settings", () =>
        {
            var locale = new Localization();
            string[] strings = ["Mossjaw", "Thorn Sprout", "Cinder Crawler", "Ash Brigand", "Spore Lantern", "Glass Slime", "Hollow Acolyte", "Ruined Sentinel", "Living Ember", "Veil Moth", "Iron Revenant", "Dusk Lancer", "Gilded Leech", "Prism Watcher", "Stoneguard", "THE IRON WARDEN", "HEART OF THE GROVE", "THE CLOCKWORK KING", "Chomp", "Bash & guard", "+2 Strength", "Briar lash", "Overgrow", "Twin mandibles", "Guard & sharpen", "Cutlass", "Apply 2 Weak", "Spore burst", "Splat", "Coalesce", "Dark feather", "Arc pulse", "Apply 2 Vulnerable", "Scorch", "Flare up", "Wing blades", "Vulnerable + Dazed", "Grave strike", "Charged thrust", "Spear thrust", "Brace & sharpen", "Golden bite", "Harden", "Split beam", "Stone hammer", "Granite stance", "Crushing blows", "Greatsword", "Iron bastion", "Threefold judgment", "Root lashes", "Summon Thorn Sprout", "Ancient bark", "Forest's wrath", "Clockwork barrage", "Wind up: +3 Strength", "Royal execution", "Gilded armor", "Pendulum blades", "The Ember Shrine", "The Crimson Spring", "A Fallen Expedition", "The Wandering Library", "The Brass Collector", "An Echo at the Forge", "SETTINGS", "LANGUAGE"];
            foreach (string value in strings) Expect(locale.Has(value), "Missing interface/content term: " + value);
        });
        Check("language-setting-roundtrip-and-run-invariance", () =>
        {
            GameSession game = GameSession.New(7919);
            string before = JsonSerializer.Serialize(game.State);
            var locale = new Localization(); locale.Set("zh-CN"); locale.Save(temporary);
            var loaded = new Localization(); loaded.Load(temporary); Expect(loaded.Language == "zh-CN", "Chinese did not persist.");
            loaded.Set("en"); loaded.Save(temporary); locale.Load(temporary); Expect(locale.Language == "en", "English did not persist.");
            Expect(JsonSerializer.Serialize(game.State) == before, "Presentation setting modified the run.");
            locale.Set("unsupported"); Expect(locale.Language == "en", "Unsupported locale must use English.");
        });
        Check("bilingual-layout-reuse-and-invalidation", () =>
        {
            using var text = new BilingualText(); var locale = new Localization();
            using var bitmap = new Bitmap(500, 220); using var graphics = Graphics.FromImage(bitmap);
            text.Draw(graphics, locale, "Apply 2 Vulnerable", new(0, 0, 250, 70));
            int first = text.PreparedLayouts;
            text.Draw(graphics, locale, "Apply 2 Vulnerable", new(15, 80, 250, 70), color: Color.White);
            Expect(text.PreparedLayouts == first, "Repeated layout was rebuilt for position/color only.");
            locale.Set("zh-CN"); text.Draw(graphics, locale, "Apply 2 Vulnerable", new(0, 0, 250, 70), requireFit: true);
            text.Draw(graphics, locale, "Apply 2 Vulnerable", new(0, 0, 180, 70), requireFit: true);
            Expect(text.PreparedLayouts == first + 2, "Language or width did not invalidate layout.");
            using var highDpi = new Bitmap(500, 220); highDpi.SetResolution(144, 144); using var scaled = Graphics.FromImage(highDpi);
            text.Draw(scaled, locale, "Apply 2 Vulnerable", new(0, 0, 180, 70));
            Expect(text.PreparedLayouts == first + 3, "DPI metrics were incorrectly reused.");
            for (int i = 0; i < 300; i++) text.Draw(graphics, locale, "Strength " + i, new(0, 0, 250, 70));
            Expect(text.CachedLayouts <= 256, "Text reuse is unbounded.");
            Expect(text.CachedPixels <= 8_000_000, "Raster reuse exceeded its native-memory budget.");
        });
        Check("card-preview-native-input-adapter", GameForm.CheckCardPreviewInput);
        Check("reference-library-native-input-adapter", GameForm.CheckReferenceLibraryInput);
        Check("enemy-library-act-and-tier-completeness", () =>
        {
            var reference = new ReferenceLibrary(); reference.SetSection(LibrarySection.Enemies);
            int[,] expected = { { 6, 2, 1 }, { 8, 4, 1 }, { 9, 3, 1 } };
            var seen = new HashSet<string>(); NodeKind[] kinds = [NodeKind.Combat, NodeKind.Elite, NodeKind.Boss];
            for (int act = 1; act <= 3; act++)
            for (int k = 0; k < kinds.Length; k++)
            {
                reference.SetAct(act); reference.SetKind(kinds[k]);
                Expect(reference.Count == expected[act - 1, k], "Wrong enemy count for act/tier " + act + "/" + kinds[k]);
                var entries = new HashSet<string>();
                for (int page = 0; page < reference.Pages; page++) { foreach (string id in reference.Visible) entries.Add(id); reference.TurnPage(1); }
                Expect(entries.SetEquals(EncounterCatalog.Encounters(act, kinds[k]).SelectMany(group => group)), "Library diverged from encounter pool.");
                foreach (string id in entries) seen.Add(id);
                if (kinds[k] == NodeKind.Boss) Expect(entries.All(id => EncounterCatalog.Enemies[id].IsBoss), "A summoned minion was classified as a boss.");
            }
            Expect(seen.SetEquals(EncounterCatalog.Enemies.Keys), "An enemy is missing from all act/tier filters.");
            Expect(EncounterCatalog.Enemies["root_heart"].SummonId == "sprout", "Act 2 boss summon missing.");
        });
        Check("enemy-previews-match-base-health-and-move-period", () =>
        {
            var game = GameForm.CombatFixture(); string before = JsonSerializer.Serialize(game.State);
            foreach (EnemyDefinition definition in EncounterCatalog.Enemies.Values)
            for (int act = 1; act <= 3; act++)
            {
                EnemyState first = GameSession.PreviewEnemy(definition.Id, act), repeated = GameSession.PreviewEnemy(definition.Id, act, definition.MoveCycle);
                Expect(first.MaxHp == definition.HealthInAct(act), "Preview HP mismatch: " + definition.Id);
                Expect((first.IntentText, first.IntentKind, first.IntentDamage, first.IntentHits, first.IntentBlock) == (repeated.IntentText, repeated.IntentKind, repeated.IntentDamage, repeated.IntentHits, repeated.IntentBlock), "Wrong move-cycle length: " + definition.Id);
            }
            Expect(GameSession.PreviewEnemy("mossjaw", 3).MaxHp == 64 && GameSession.PreviewEnemy("mossjaw", 3).IntentDamage == 16, "Act scaling changed.");
            Expect(GameSession.PreviewEnemy("clockwork_king", 3).MaxHp == 210, "Boss HP was incorrectly scaled.");
            Expect(JsonSerializer.Serialize(game.State) == before, "Preview mutated the live expedition or RNG.");
        });
        Check("item-libraries-complete-and-read-only", () =>
        {
            var game = GameForm.CombatFixture(); string before = JsonSerializer.Serialize(game.State);
            var reference = new ReferenceLibrary(); var locale = new Localization();
            foreach (var section in new[] { LibrarySection.Potions, LibrarySection.Relics })
            {
                reference.SetSection(section); var seen = new HashSet<string>();
                for (int page = 0; page < reference.Pages; page++)
                {
                    foreach (string id in reference.Visible) { reference.Select(id); seen.Add(id); }
                    reference.TurnPage(1);
                }
                Expect(seen.SetEquals(section == LibrarySection.Potions ? Catalog.PotionIds : Catalog.Relics.Keys), "Missing item library entry: " + section);
            }
            foreach (EnemyDefinition enemy in EncounterCatalog.Enemies.Values) Expect(locale.Has(enemy.Name), "Missing enemy name translation: " + enemy.Id);
            foreach (string text in new[] { "LIBRARIES", "Enemies", "Potions", "Relics", "BASE MOVE CYCLE", "Target: one living enemy", "Reference only. Browsing does not change your expedition." }) Expect(locale.Has(text), "Missing reference-library translation: " + text);
            Expect(JsonSerializer.Serialize(game.State) == before, "Item browsing changed the expedition.");
        });
        Check("card-library-all-pages-filters-and-no-run-mutation", () =>
        {
            var game = GameForm.CombatFixture(); string original = JsonSerializer.Serialize(game.State);
            var library = new CardLibrary(); var seen = new HashSet<string>();
            for (int page = 0; page < library.Pages; page++)
            {
                foreach (var card in library.Visible) { seen.Add(card.Id); library.Select(card.Id); }
                library.TurnPage(1);
            }
            Expect(seen.SetEquals(Catalog.Cards.Keys), "Library omitted or duplicated catalog entries across pages.");
            library.SetFilter(CardLibraryFilter.Status);
            Expect(library.Count == Catalog.Cards.Values.Count(c => c.Kind == CardKind.Status || c.Cost >= 99) && library.Visible.All(c => c.Kind == CardKind.Status || c.Cost >= 99), "Status filter omitted playable Status cards or leaked Skills.");
            foreach (var filter in new[] { CardLibraryFilter.Attack, CardLibraryFilter.Skill, CardLibraryFilter.Power })
            {
                library.SetFilter(filter);
                Expect(library.Count == Catalog.Cards.Values.Count(c => c.Cost < 99 && c.Kind.ToString() == filter.ToString()), "Wrong filtered count: " + filter);
                Expect(library.Page == 0 && library.Visible.All(c => c.Cost < 99), "Filter did not reset pagination or leaked status cards.");
            }
            Expect(JsonSerializer.Serialize(game.State) == original, "Browsing changed the expedition or RNG.");
            foreach (string character in Characters.All.Keys.Concat(new[] { "colorless" }))
            {
                library.SetFilter(CardLibraryFilter.All); library.SetCharacter(character);
                Expect(library.Count == Catalog.Cards.Values.Count(c => c.CharacterId == character) && library.Visible.All(c => c.CharacterId == character), "Character filter leaked another pool: " + character);
            }
            var locale = new Localization();
            foreach (string text in new[] { "CARD LIBRARY", "CURRENT CARD", "AFTER UPGRADE", "CONFIRM UPGRADE", "CHOOSE ANOTHER CARD" }) Expect(locale.Has(text), "Missing preview translation: " + text);
        });
        Check("camp-preview-is-read-only-and-confirms-once", () =>
        {
            var game = GameForm.RoomFixture(NodeKind.Rest); var preview = new CampUpgradePreview();
            string original = JsonSerializer.Serialize(game.State);
            Expect(preview.Choose(game, 9), "Bash should be previewable at the campfire.");
            Expect(preview.Before is { Id: "bash", Upgraded: false } && preview.After is { Id: "bash", Upgraded: true }, "Comparison did not show both states.");
            Expect(JsonSerializer.Serialize(game.State) == original, "Choosing an upgrade mutated the expedition before confirmation.");
            Expect(preview.Choose(game, 0), "Switching the chosen card should be possible before confirmation.");
            Expect(JsonSerializer.Serialize(game.State) == original, "Changing the preview consumed the campfire.");
            uint random = game.State.RngState;
            Expect(preview.Confirm(game).Success && game.State.Screen == GameScreen.Map, "Confirmation did not perform the camp upgrade.");
            Expect(game.State.Deck[0].Upgraded && !game.State.Deck[9].Upgraded && game.State.RngState == random, "Confirmation upgraded another card or changed RNG.");
            Expect(!preview.Confirm(game).Success && game.State.Deck.Count(c => c.Upgraded) == 1, "Upgrade could be claimed twice.");
            var staleGame = GameForm.RoomFixture(NodeKind.Rest); preview.Choose(staleGame, 0); staleGame.State.Deck.Insert(0, new("defend"));
            Expect(!preview.Confirm(staleGame).Success && !staleGame.State.Deck.Any(c => c.Upgraded), "A stale chosen index upgraded the wrong card.");
            staleGame.State.Deck.Add(new("wound"));
            Expect(!preview.Choose(staleGame, staleGame.State.Deck.Count - 1) && !preview.CanConfirm(staleGame), "An unplayable card retained a valid upgrade selection.");
        });
        Check("camp-upgrade-preview-preserves-permanent-card-state", () =>
        {
            var game = GameForm.RoomFixture(NodeKind.Rest);
            game.State.Deck[0] = new("genetic_algorithm") { PersistentBonus = 7 };
            var preview = new CampUpgradePreview();
            Expect(preview.Choose(game, 0), "Mutable card cannot be previewed.");
            Expect(preview.Before!.PersistentBonus == 7 && preview.After!.PersistentBonus == 7, "Upgrade preview dropped the card's permanent bonus.");
            Expect(preview.Confirm(game).Success && game.State.Deck[0].PersistentBonus == 7 && game.State.Deck[0].Upgraded, "Camp upgrade changed persistent card state.");
        });
        Check("printed-upgrade-costs-ignore-combat-modifiers", () =>
        {
            Expect(Catalog.PrintedCost(new("body_slam", true)) == 0, "Body Slam upgrade cost should be zero.");
            Expect(Catalog.PrintedCost(new("barricade", true)) == 2 && Catalog.PrintedCost(new("corruption", true)) == 2, "Power upgrade costs should reduce to two.");
            Expect(Catalog.PrintedCost(new("whirlwind", true)) == -1 && Catalog.PrintedCost(new("wound")) == 99, "X/unplayable costs changed.");
            var game = GameForm.CombatFixture(); game.State.Battle!.Powers["corruption"] = 1;
            Expect(game.GetCardCost(new("shrug")) == 0 && Catalog.PrintedCost(new("shrug")) == 1, "Library costs inherited combat-only modifiers.");
        });
        Check("interaction-target-feedback-and-cancellation", () =>
        {
            var flow = new PlayInteraction { AtTitle = false };
            flow.SelectEnemyCard(2); Expect(flow.SelectedCard == 2 && flow.Message.Contains("Choose an enemy"), "Target prompt missing.");
            flow.ActionFinished(ActionResult.Fail("Choose a living enemy to target."));
            Expect(flow.SelectedCard == 2, "Invalid action lost targeting.");
            flow.ActionFinished(ActionResult.Ok()); Expect(flow.SelectedCard == -1 && flow.Message.Length == 0, "Successful action retained targeting feedback.");
            flow.SelectEnemyCard(1); flow.Cancel(); Expect(flow.SelectedCard == -1 && !flow.BlocksGameplay, "Escape did not cancel selection first.");
            flow.Cancel(); flow.Show(PlayOverlay.Settings); Expect(flow.Top == PlayOverlay.Settings, "Settings did not open over Pause.");
            flow.Cancel(); Expect(flow.Top == PlayOverlay.Pause, "Settings did not return to Pause.");
            flow.Cancel(); flow.Show(PlayOverlay.Help); flow.Show(PlayOverlay.Glossary); flow.Cancel();
            Expect(flow.Top == PlayOverlay.Help, "Glossary lost its Help return path.");
            flow.Cancel(); Expect(!flow.BlocksGameplay, "Overlay cancellation did not return to play.");
            flow.ObserveHover("card:1"); flow.Tick(.2f); Expect(!flow.TooltipReady, "Tooltip appeared before dwell.");
            flow.Tick(.11f); Expect(flow.TooltipReady, "Tooltip did not appear after dwell.");
            flow.ObserveHover("card:2"); Expect(!flow.TooltipReady, "A new hover retained the previous dwell.");
        });
        Check("queued-input-uses-current-painted-frame", GameForm.CheckQueuedInputFrames);
        Check("potion-choices-match-rules", () =>
        {
            var game = GameForm.CombatFixture();
            Expect(PlayInteraction.PotionTargets("fire", game.State).SequenceEqual(new[] { 0 }), "Fire Flask exposes invalid self target.");
            Expect(PlayInteraction.PotionTargets("block", game.State).SequenceEqual(new[] { -1 }), "Self potion exposes enemy targets.");
            game.State.Battle!.Enemies[0].Hp = 0;
            Expect(PlayInteraction.PotionTargets("fire", game.State).Length == 0, "Fire Flask exposes dead targets.");
            game.State.Screen = GameScreen.Map;
            Expect(PlayInteraction.PotionTargets("heal", game.State).SequenceEqual(new[] { -1 }), "Healing should work outside combat.");
            Expect(PlayInteraction.PotionTargets("energy", game.State).Length == 0, "Energy potion offered outside combat.");
        });
        string checkpointDirectory = Path.Combine(Path.GetDirectoryName(temporary)!, "checkpoint-check-" + Guid.NewGuid().ToString("N"));
        Check("checkpoint-capture-is-immutable-and-compatible", () =>
        {
            var game = GameForm.CombatFixture(); string path = Path.Combine(checkpointDirectory, "captured.json");
            uint random = game.State.RngState; ExpeditionCheckpoint capture = game.CaptureCheckpoint();
            game.State.Gold = 999; capture.WriteTo(path);
            GameSession loaded = GameSession.Load(path);
            Expect(loaded.State.Gold == 99 && loaded.State.RngState == random, "Captured state changed with the live expedition.");
            string direct = Path.Combine(checkpointDirectory, "direct.json"); loaded.Save(direct);
            Expect(File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(direct)), "Checkpoint format is incompatible with normal Save.");
        });
        Check("checkpoint-overlap-latest-state-and-flush", () =>
        {
            var game = GameForm.CombatFixture(); string path = Path.Combine(checkpointDirectory, "ordered.json");
            var writer = new ExpeditionCheckpoints(path);
            for (int i = 0; i < 80; i++) { game.State.Gold = 100 + i; writer.Request(game); }
            uint random = game.State.RngState; game.State.Gold = 999;
            writer.FlushAsync().GetAwaiter().GetResult();
            GameSession loaded = GameSession.Load(path);
            Expect(loaded.State.Gold == 179 && loaded.State.RngState == random, "An older or live snapshot overwrote the newest captured decision.");
            Expect(!writer.Status.Pending && writer.Status.Saved == writer.Status.Requested, "Flush returned before the latest revision completed.");
        });
        Check("checkpoint-failure-preserves-save-and-retries", () =>
        {
            var game = GameForm.CombatFixture(); string path = Path.Combine(checkpointDirectory, "retry.json"); game.Save(path);
            var writer = new ExpeditionCheckpoints(path); game.State.Gold = 333;
            using (var held = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                writer.Request(game); bool failed = false;
                try { writer.FlushAsync().GetAwaiter().GetResult(); } catch (IOException) { failed = true; }
                Expect(failed && writer.Status.Pending && writer.Status.Error is not null, "Write failure did not retain pending state and error.");
            }
            Expect(GameSession.Load(path).State.Gold == 99, "Failed replacement destroyed the prior save.");
            writer.Retry(); writer.FlushAsync().GetAwaiter().GetResult();
            Expect(GameSession.Load(path).State.Gold == 333 && !writer.Status.Pending && writer.Status.Error is null, "Retry did not save the retained snapshot.");
        });
        if (Directory.Exists(checkpointDirectory))
        {
            foreach (string file in Directory.GetFiles(checkpointDirectory)) File.Delete(file);
            Directory.Delete(checkpointDirectory);
        }
        if (File.Exists(temporary)) File.Delete(temporary);
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, JsonSerializer.Serialize(new { Success = success, Checks = results.Count, Results = results,
            Content = new { Cards = Catalog.Cards.Count, Relics = Catalog.Relics.Count, Potions = Catalog.PotionIds.Count,
                Characters = Characters.All.Keys, Pools = Characters.All.Keys.Select(id => new { Id = id, RewardCards = Catalog.RewardCards(id).Count(), CatalogueCards = Catalog.Cards.Values.Count(c => c.CharacterId == id) }) },
            Scope = "Localization, prepared layouts, input transitions and real-filesystem checkpoint ordering/failure/retry; not native UI input." }, new JsonSerializerOptions { WriteIndented = true }));
        return success ? 0 : 1;
    }
}
