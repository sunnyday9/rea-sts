using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using Spire.Core;

namespace Spire.App;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Contains("--self-check", StringComparer.Ordinal)) return SelfCheck(args);
        if (args.Contains("--ui-self-check", StringComparer.Ordinal)) return UiChecks.Run(args);
        if (args.Contains("--profile-performance", StringComparer.Ordinal)) return PlayPerformance.Run(args);
        if (args.Contains("--render-previews", StringComparer.Ordinal)) return RenderPreviews(args);
        ApplicationConfiguration.Initialize();
        Application.Run(new GameForm());
        return 0;
    }

    private static int RenderPreviews(string[] args)
    {
        string? outputDirectory = null;
        try
        {
            int argument = Array.IndexOf(args, "--render-previews");
            if (argument < 0 || argument + 1 >= args.Length || args[argument + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException("Expected --render-previews <outputDirectory>.");
            outputDirectory = Path.GetFullPath(args[argument + 1]);
            Directory.CreateDirectory(outputDirectory);
            ApplicationConfiguration.Initialize();
            using var form = new GameForm(previewMode: true);
            var fixtures = new[]
            {
                (Name: "menu", Game: GameSession.New(1), Menu: true, Note: "Fresh seed-1 session; menu view."),
                (Name: "map", Game: GameSession.New(1), Menu: false, Note: "Fresh seed-1 route map."),
                (Name: "combat", Game: GameForm.CombatFixture(), Menu: false, Note: "First combat entered through game action; hand arranged for renderer coverage."),
                (Name: "reward", Game: GameForm.RewardFixture(), Menu: false, Note: "Controlled one-HP enemy fixture resolved through PlayCard; renderer coverage only."),
                (Name: "shop", Game: GameForm.RoomFixture(NodeKind.Shop), Menu: false, Note: "Controlled map position enters a shop; presentation coverage only."),
                (Name: "rest", Game: GameForm.RoomFixture(NodeKind.Rest), Menu: false, Note: "Controlled map position enters a rest site; presentation coverage only."),
                (Name: "event", Game: GameForm.RoomFixture(NodeKind.Event), Menu: false, Note: "Controlled map position enters an event; presentation coverage only.")
            };
            var scenes = new List<object>();
            foreach (string language in new[] { "en", "zh-CN" })
            {
                foreach (var fixture in fixtures)
                {
                    using Bitmap bitmap = form.RenderFixture(fixture.Game, fixture.Menu, language);
                    AddScene(fixture.Name + "-" + language, bitmap, fixture.Note);
                }
                foreach (uint seed in new uint[] { 42, 2026 })
                foreach (int act in new[] { 1, 2, 3 })
                {
                    using Bitmap bitmap = form.RenderFixture(GameForm.RouteFixture(seed, act), false, language);
                    AddScene($"route-{seed}-act-{act}-{language}", bitmap,
                        "Controlled seeded act-map presentation fixture; not an earned campaign transition.");
                }
                foreach (string overlay in new[] { "settings", "glossary" })
                {
                    using Bitmap bitmap = form.RenderFixture(GameSession.New(1), true, language, overlay);
                    AddScene(overlay + "-" + language, bitmap, "Presentation fixture; no desktop interaction.");
                }
                using (Bitmap bitmap = form.RenderFixture(GameSession.New(1), true, language, "characters"))
                    AddScene("characters-" + language, bitmap, "Independent character selection; presentation fixture only.");
                foreach (string character in new[] { "silent", "regent", "necrobinder", "defect" })
                {
                    using Bitmap bitmap = form.RenderFixture(GameForm.CharacterFixture(character), false, language);
                    AddScene("character-" + character + "-" + language, bitmap, "Character resource and starter hand fixture; not live play.");
                }
                using (Bitmap bitmap = form.RenderFixture(GameForm.CharacterFixture("silent", choice: true), false, language))
                    AddScene("character-choice-" + language, bitmap, "Pending Survivor choice; presentation fixture only.");
                foreach (string overlay in new[] { "library", "library-status", "upgrade", "upgrade-cost" })
                {
                    bool camp = overlay.StartsWith("upgrade");
                    using Bitmap bitmap = form.RenderFixture(camp ? GameForm.RoomFixture(NodeKind.Rest) : GameSession.New(1), !camp, language, overlay);
                    AddScene(overlay + "-" + language, bitmap, "Read-only card library or camp comparison fixture; no desktop interaction.");
                }
                foreach (int act in new[] { 1, 2, 3 })
                foreach (NodeKind kind in new[] { NodeKind.Combat, NodeKind.Elite, NodeKind.Boss })
                {
                    string overlay = "enemies-" + act + "-" + kind;
                    using Bitmap bitmap = form.RenderFixture(GameSession.New(1), true, language, overlay);
                    AddScene(overlay + "-" + language, bitmap, "Shared encounter-table library fixture; no desktop interaction.");
                }
                foreach (string overlay in new[] { "potions", "potions-fire", "relics", "relics-last" })
                {
                    using Bitmap bitmap = form.RenderFixture(GameSession.New(1), true, language, overlay);
                    AddScene(overlay + "-" + language, bitmap, "Read-only potion/relic library fixture; no desktop interaction.");
                }
                for (int page = 0; page < (Catalog.Cards.Count + 9) / 10; page++)
                {
                    using Bitmap bitmap = form.RenderCardAtlas(page, language);
                    AddScene("cards-" + language + "-" + (page + 1), bitmap, "Card catalog illustration and wrapping fixture.");
                }
                using Bitmap atlas = form.RenderEnemyAtlas();
                AddScene("enemies-" + language, atlas, "Enemy identity gallery; renderer fixture only.");
            }
            void AddScene(string name, Bitmap bitmap, string note)
            {
                string path = Path.Combine(outputDirectory, name + ".png");
                bitmap.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                scenes.Add(new { Name = name, Path = path, Width = bitmap.Width, Height = bitmap.Height,
                    Sha256 = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), Fixture = note });
            }
            File.WriteAllText(Path.Combine(outputDirectory, "render-manifest.json"), JsonSerializer.Serialize(new
            {
                Success = true, EvidenceType = "offscreen-renderer-fixtures", FixtureSeed = 1,
                DesktopCaptured = false, InteractiveGameplayValidated = false,
                ApplicationBaseDirectory = AppContext.BaseDirectory, Scenes = scenes
            }, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception error)
        {
            if (outputDirectory is not null)
                File.WriteAllText(Path.Combine(outputDirectory, "render-manifest.json"), JsonSerializer.Serialize(new
                { Success = false, EvidenceType = "offscreen-renderer-fixtures", Error = error.ToString() }));
            return 1;
        }
    }

    private static int SelfCheck(string[] args)
    {
        string dataDirectory = Path.Combine(AppContext.BaseDirectory, "userdata");
        Directory.CreateDirectory(dataDirectory);
        int outputArg = Array.IndexOf(args, "--self-check-output");
        string output = outputArg >= 0 && outputArg + 1 < args.Length
            ? Path.GetFullPath(args[outputArg + 1]) : Path.Combine(dataDirectory, "self-check.json");
        string checkPath = Path.Combine(dataDirectory, "check-run-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            GameSession game = GameSession.New(4242);
            if (game.State.Hp != 80 || game.State.Gold != 99 || game.State.Deck.Count != 10)
                throw new InvalidOperationException("Fresh run does not match the expected starting state.");
            game.Save(checkPath);
            GameSession restored = GameSession.Load(checkPath);
            if (restored.State.Seed != game.State.Seed || restored.State.Deck.Count != game.State.Deck.Count)
                throw new InvalidOperationException("Run save/load did not preserve seed and deck.");
            var report = new
            {
                Success = true, restored.State.Seed, DeckCount = restored.State.Deck.Count,
                AppBaseDirectory = AppContext.BaseDirectory,
                RuntimeDirectory = RuntimeEnvironment.GetRuntimeDirectory(),
                RuntimeCoreLocation = typeof(object).Assembly.Location,
                GameCoreLocation = typeof(GameSession).Assembly.Location,
                StartingHp = restored.State.Hp, StartingGold = restored.State.Gold
            };
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.WriteAllText(output, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
            return 0;
        }
        catch (Exception error)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.WriteAllText(output, JsonSerializer.Serialize(new { Success = false, Error = error.ToString(), AppBaseDirectory = AppContext.BaseDirectory }));
            return 1;
        }
        finally
        {
            if (File.Exists(checkPath)) File.Delete(checkPath);
        }
    }
}
