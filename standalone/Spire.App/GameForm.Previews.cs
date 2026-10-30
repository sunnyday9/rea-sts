using Spire.Core;

namespace Spire.App;

public sealed partial class GameForm
{
    internal static void CheckMapRouteInput()
    {
        using var form = new GameForm(previewMode: true);
        GameSession game = RouteFixture(42, 2);
        MapNode current = game.State.Nodes.First(n => n.Row < 6 && game.State.Nodes.Any(next =>
            next.Row == n.Row + 1 && Math.Abs(next.Column - n.Column) <= 1 && !ExpeditionMap.Connects(n, next)));
        game.State.CurrentRow = current.Row; game.State.CurrentColumn = current.Column;
        using Bitmap bitmap = form.RenderFixture(game, false, "zh-CN");
        var hits = form._hits.Where(h => h.Tag.StartsWith("map:")).ToArray();
        foreach (var hit in hits)
            if (hit.Enabled != game.IsNodeAvailable(game.State.Nodes.Single(n => "map:" + n.Id == hit.Tag)))
                throw new InvalidOperationException("Map input highlight diverged from the stored route.");
        var blocked = hits.First(h => !h.Enabled && game.State.Nodes.Single(n => "map:" + n.Id == h.Tag).Row == current.Row + 1);
        string before = System.Text.Json.JsonSerializer.Serialize(game.State);
        void Click(RectangleF rect) => form.OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1,
            (int)(rect.X + rect.Width / 2), (int)(rect.Y + rect.Height / 2), 0));
        Click(blocked.Rect);
        if (System.Text.Json.JsonSerializer.Serialize(game.State) != before)
            throw new InvalidOperationException("A disabled route room accepted input.");
        using var graphics = Graphics.FromImage(bitmap);
        form.PaintScene(graphics);
        var available = form._hits.First(h => h.Tag.StartsWith("map:") && h.Enabled);
        string nextId = available.Tag[4..]; Click(available.Rect);
        if (!game.State.Nodes.Single(n => n.Id == nextId).Visited || game.State.CurrentRow != current.Row + 1)
            throw new InvalidOperationException("A connected route room did not enter through native form input.");
    }

    internal static void CheckRandomSeedInput()
    {
        using var form = new GameForm(previewMode: true);
        for (int i = 0; i < 100; i++)
        {
            string previous = form._seed.Text; form.RandomizeSeed();
            if (!uint.TryParse(form._seed.Text, out _) || form._seed.Text == previous || form._game is not null)
                throw new InvalidOperationException("Random seed must prepare a distinct valid next expedition without creating a run.");
        }
    }

    internal static GameSession RouteFixture(uint seed, int act)
    {
        GameSession game = GameSession.New(seed);
        game.State.Act = act; game.State.Nodes = ExpeditionMap.Generate(seed, act);
        return game;
    }

    internal static void CheckReferenceLibraryInput()
    {
        using var form = new GameForm(previewMode: true);
        using var bitmap = new Bitmap(1280, 800); using var graphics = Graphics.FromImage(bitmap);
        void Paint() { graphics.ResetTransform(); form.PaintScene(graphics); }
        void Click(string tag)
        {
            RectangleF rect = form._hits.Single(h => h.Tag == tag).Rect;
            form.OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, (int)(rect.X + rect.Width / 2), (int)(rect.Y + rect.Height / 2), 0));
            Paint();
        }
        form.OnKeyDown(new KeyEventArgs(Keys.L)); Paint();
        Click("library-tab:Enemies"); Click("enemy-act:2"); Click("enemy-kind:Boss");
        if (form._reference.SelectedId != "root_heart" || form._reference.Count != 1)
            throw new InvalidOperationException("Enemy act/tier input did not select the Act 2 boss.");
        Click("library-tab:Potions"); Click("reference:fire");
        if (form._reference.Count != Catalog.PotionIds.Count || form._reference.SelectedId != "fire")
            throw new InvalidOperationException("Potion tab or selection failed.");
        Click("library-tab:Relics"); Click("reference-next"); Click("reference-next"); Click("reference:golden_idol");
        if (form._reference.Count != Catalog.Relics.Count || form._reference.Page != 2 || form._reference.SelectedId != "golden_idol" || form._game is not null)
            throw new InvalidOperationException("Relic pagination failed or browsing created an expedition.");
        form.OnKeyDown(new KeyEventArgs(Keys.Escape));
        if (form._interaction.Top is not null) throw new InvalidOperationException("Library close did not return to the title.");
    }

    internal static void CheckCardPreviewInput()
    {
        using var form = new GameForm(previewMode: true);
        using var bitmap = new Bitmap(1280, 800); using var graphics = Graphics.FromImage(bitmap);
        void Paint() { graphics.ResetTransform(); form.PaintScene(graphics); }
        void Click(string tag)
        {
            RectangleF rect = form._hits.Single(h => h.Tag == tag).Rect;
            form.OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, (int)(rect.X + rect.Width / 2), (int)(rect.Y + rect.Height / 2), 0));
        }
        form.OnKeyDown(new KeyEventArgs(Keys.L)); Paint();
        if (form._game is not null || form._interaction.Top != PlayOverlay.Library || form._hits.Count(h => h.Tag.StartsWith("library:")) != 8)
            throw new InvalidOperationException("Title library requires an expedition or omitted its first page.");
        form.OnKeyDown(new KeyEventArgs(Keys.Escape));
        GameSession game = RoomFixture(NodeKind.Rest);
        using Bitmap initial = form.RenderFixture(game, false);
        string before = System.Text.Json.JsonSerializer.Serialize(game.State);
        form._deckMode = "upgrade"; Paint(); Click("deck:0"); Paint();
        if (form._interaction.Top != PlayOverlay.UpgradePreview || System.Text.Json.JsonSerializer.Serialize(game.State) != before)
            throw new InvalidOperationException("Selecting a camp card consumed its upgrade before confirmation.");
        form.OnKeyDown(new KeyEventArgs(Keys.Escape)); Paint();
        if (form._deckMode != "upgrade" || System.Text.Json.JsonSerializer.Serialize(game.State) != before)
            throw new InvalidOperationException("Cancelling the comparison failed to preserve the camp choice.");
        Click("deck:0"); Paint(); Click("confirm-upgrade");
        if (game.State.Screen != GameScreen.Map || !game.State.Deck[0].Upgraded || form._interaction.Top is not null)
            throw new InvalidOperationException("Upgrade confirmation did not return to the route with the chosen card upgraded.");
    }

    internal object MeasureScene(string language, string scene)
    {
        if (!_previewMode) throw new InvalidOperationException("Performance fixtures require preview mode.");
        using Bitmap bitmap = RenderFixture(scene == "combat" ? CombatFixture() : GameSession.New(1), scene != "combat", language, scene == "glossary" ? "glossary" : "");
        using Graphics graphics = Graphics.FromImage(bitmap);
        for (int i = 0; i < 15; i++) { graphics.ResetTransform(); PaintScene(graphics); }
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        double[] samples = new double[80];
        for (int i = 0; i < samples.Length; i++)
        {
            graphics.ResetTransform();
            var clock = System.Diagnostics.Stopwatch.StartNew(); PaintScene(graphics); clock.Stop();
            samples[i] = clock.Elapsed.TotalMilliseconds;
        }
        long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        Array.Sort(samples);
        return new { Scene = scene, Language = language, Frames = samples.Length, MedianMs = samples[samples.Length / 2], P95Ms = samples[(int)(samples.Length * .95)], MaxMs = samples[^1], ManagedBytesPerFrame = bytes / samples.Length };
    }

    internal static void CheckQueuedInputFrames()
    {
        using var form = new GameForm(previewMode: true);
        GameSession game = CombatFixture();
        using Bitmap bitmap = form.RenderFixture(game, false);
        using Graphics graphics = Graphics.FromImage(bitmap);
        void Paint() { graphics.ResetTransform(); form.PaintScene(graphics); }
        void Click(RectangleF rect) => form.OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, (int)(rect.X + rect.Width / 2), (int)(rect.Y + rect.Height / 2), 0));
        RectangleF defend = form._hits.Single(h => h.Tag == "card:1").Rect;
        form.OnKeyDown(new KeyEventArgs(Keys.Escape));
        Click(defend);
        if (game.State.Battle!.Energy != 3 || form._interaction.Top != PlayOverlay.Pause)
            throw new InvalidOperationException("Queued click crossed into combat underneath Pause.");
        form.OnKeyDown(new KeyEventArgs(Keys.Escape)); Paint();
        defend = form._hits.Single(h => h.Tag == "card:1").Rect;
        Click(defend);
        int remaining = game.State.Battle.Energy;
        Click(defend); // No intervening paint: this belongs to the previous hand.
        if (remaining != 2 || game.State.Battle.Energy != remaining || form._selectedCard >= 0)
            throw new InvalidOperationException("Queued click dispatched a previous hand's card index.");
        Paint();
        form._waitingToClose = true;
        form.OnKeyDown(new KeyEventArgs(Keys.E));
        Click(form._hits.First(h => h.Tag.StartsWith("card:")).Rect);
        if (game.State.Battle.Energy != remaining || game.State.Battle.Turn != 1)
            throw new InvalidOperationException("Closing accepted a decision after its final checkpoint.");
    }

    // Renders this application's own draw routine into a memory bitmap. The
    // preview form is never shown, activated, or used to capture any desktop.
    internal Bitmap RenderFixture(GameSession game, bool menu, string language = "en", string overlay = "")
    {
        if (!_previewMode) throw new InvalidOperationException("Fixture rendering requires preview mode.");
        Attach(game);
        _menu = menu;
        _loc.Set(language);
        _settings = overlay == "settings";
        _glossary = overlay == "glossary";
        _pause = false;
        _help = false;
        _deckMode = null;
        _potion = -1;
        _selectedCard = -1;
        _mouse = new(-100, -100);
        _toastTime = 0;
        _saveError = "";
        _clock = 1;
        _scale = 1;
        _offsetX = _offsetY = 0;
        _seed.Text = game.State.Seed.ToString();
        if (overlay.StartsWith("library"))
        {
            _reference.SetSection(LibrarySection.Cards);
            _library.SetCharacter("all");
            _library.SetFilter(overlay == "library-status" ? CardLibraryFilter.Status : CardLibraryFilter.All);
            OpenLibrary();
        }
        if (overlay.StartsWith("enemies-"))
        {
            string[] parts = overlay.Split('-');
            _reference.SetSection(LibrarySection.Enemies); _reference.SetAct(int.Parse(parts[1]));
            _reference.SetKind(Enum.Parse<NodeKind>(parts[2])); OpenLibrary();
        }
        if (overlay.StartsWith("potions"))
        {
            _reference.SetSection(LibrarySection.Potions);
            if (overlay == "potions-fire") _reference.Select("fire");
            OpenLibrary();
        }
        if (overlay.StartsWith("relics"))
        {
            _reference.SetSection(LibrarySection.Relics);
            if (overlay == "relics-last") { _reference.TurnPage(2); _reference.Select("golden_idol"); }
            OpenLibrary();
        }
        if (overlay.StartsWith("upgrade"))
        {
            _deckMode = "upgrade";
            if (overlay == "upgrade-cost") game.State.Deck.Add(new("body_slam"));
            PreviewCampUpgrade(overlay == "upgrade-cost" ? game.State.Deck.Count - 1 : 9);
        }
        if (overlay == "characters") _interaction.Show(PlayOverlay.CharacterSelect);
        var bitmap = new Bitmap(1280, 800);
        using (Graphics graphics = Graphics.FromImage(bitmap)) PaintScene(graphics);
        return bitmap;
    }

    internal static GameSession CharacterFixture(string id, bool choice = false)
    {
        GameSession game = GameSession.New(17, id);
        game.SelectNode(game.State.Nodes.First(n => n.Kind == NodeKind.Combat && game.IsNodeAvailable(n)).Id);
        BattleState battle = game.State.Battle!;
        battle.Hand = id switch
        {
            "silent" => [new("survivor"), new("silent_strike"), new("deflect"), new("reflex")],
            "regent" => [new("venerate"), new("falling_star"), new("sovereign_blade")],
            "necrobinder" => [new("bodyguard"), new("unleash"), new("soul")],
            _ => [new("zap"), new("dualcast"), new("cold_snap"), new("defragment")]
        };
        if (choice) game.PlayCard(0);
        return game;
    }

    internal static void CheckCharacterSelectionInput()
    {
        using var form = new GameForm(previewMode: true);
        using var bitmap = new Bitmap(1280, 800); using var g = Graphics.FromImage(bitmap);
        void Paint() { g.ResetTransform(); form.PaintScene(g); }
        void Click(string tag) { var r = form._hits.Single(h => h.Tag == tag).Rect; form.OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, (int)(r.X + r.Width / 2), (int)(r.Y + r.Height / 2), 0)); Paint(); }
        form.NewRun(); Paint(); Click("character:regent");
        if (form._game is not null) throw new InvalidOperationException("Character preview began an expedition before confirmation.");
        form.OnKeyDown(new KeyEventArgs(Keys.Escape)); Paint();
        if (form._interaction.Top is not null || form._game is not null) throw new InvalidOperationException("Character cancellation changed the expedition.");
        form.NewRun(); Paint(); Click("character:defect"); Click("begin-character");
        if (form._menu || form._game?.Character.Id != "defect" || form.State.Hp != 75) throw new InvalidOperationException("Selected character did not start from confirmation.");
        form.OpenLibrary(); Paint(); Click("library-owner:silent");
        if (form._library.Count != Catalog.Cards.Values.Count(c => c.CharacterId == "silent")) throw new InvalidOperationException("Character library filter is incomplete.");
    }

    internal static void CheckCombatChoiceInput()
    {
        using var form = new GameForm(previewMode: true);
        GameSession game = CharacterFixture("silent", choice: true);
        using var bitmap = form.RenderFixture(game, false);
        using var g = Graphics.FromImage(bitmap);
        void Paint() { g.ResetTransform(); form.PaintScene(g); }
        if (game.State.Battle?.Choice is null || form._hits.Any(h => h.Tag.StartsWith("card:"))) throw new InvalidOperationException("Choice allowed input to the hand below it.");
        int turn = game.State.Battle.Turn;
        form.OnKeyDown(new KeyEventArgs(Keys.E)); Paint();
        if (game.State.Battle.Turn != turn) throw new InvalidOperationException("End Turn bypassed a pending choice.");
        form.OnKeyDown(new KeyEventArgs(Keys.Escape)); Paint();
        if (form._interaction.Top != PlayOverlay.Pause || game.State.Battle.Choice is null) throw new InvalidOperationException("Pending choice could not pause safely.");
        form.OnKeyDown(new KeyEventArgs(Keys.Escape)); Paint();
        form.OnKeyDown(new KeyEventArgs(Keys.D1)); Paint();
        form.OnKeyDown(new KeyEventArgs(Keys.Enter)); Paint();
        if (game.State.PendingDecision is not null || game.State.Battle.Choice is not null || game.State.Battle.Energy != 2 || !game.State.Battle.Discard.Any(c => c.Id == "silent_strike")) throw new InvalidOperationException("Choice confirmation did not resume Survivor exactly once.");
    }

    internal static void CheckExpandedRuleLayouts()
    {
        using var form = new GameForm(previewMode: true);
        using var bitmap = new Bitmap(1280, 800); using var g = Graphics.FromImage(bitmap);
        foreach (string language in new[] { "en", "zh-CN" })
        {
            form._loc.Set(language);
            foreach (var definition in Catalog.Cards.Values)
            foreach (bool upgraded in new[] { false, true })
            {
                var card = new CardInstance(definition.Id, upgraded);
                form.DrawCard(g, card, new(20, 20, 158, 214), printed: true);
                form.RichAt(g, form.CardTip(card), new(175, 181, 930, 467), 20);
            }
        }
    }

    internal Bitmap RenderCardAtlas(int page, string language)
    {
        _loc.Set(language); _menu = true; _hits.Clear();
        var bitmap = new Bitmap(1280, 800);
        using var g = Graphics.FromImage(bitmap);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Art.Ink);
        Label(g, "REA / SPIRE · " + language + " · CARD STUDY " + (page + 1), 35, 12, 1200, 35, 18, Art.Gold, true);
        var cards = Catalog.Cards.Values.Skip(page * 10).Take(10).ToArray();
        for (int i = 0; i < cards.Length; i++)
        {
            var card = new CardInstance(cards[i].Id, page % 2 == 1);
            DrawCard(g, card, new(49 + i % 5 * 244, 62 + i / 5 * 360, 208, 314));
        }
        return bitmap;
    }

    internal Bitmap RenderEnemyAtlas()
    {
        var bitmap = new Bitmap(1280, 800);
        using var g = Graphics.FromImage(bitmap); g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.Clear(Art.Ink);
        (string Id, string Name)[] enemies = [("mossjaw", "Mossjaw"), ("sprout", "Thorn Sprout"), ("crawler", "Cinder Crawler"), ("brigand", "Ash Brigand"), ("spore", "Spore Lantern"), ("slime", "Glass Slime"), ("cultist", "Hollow Acolyte"), ("sentinel", "Ruined Sentinel"), ("ember", "Living Ember"), ("moth", "Veil Moth"), ("revenant", "Iron Revenant"), ("lancer", "Dusk Lancer"), ("leech", "Gilded Leech"), ("prism", "Prism Watcher"), ("stoneguard", "Stoneguard"), ("iron_warden", "THE IRON WARDEN"), ("root_heart", "HEART OF THE GROVE"), ("clockwork_king", "THE CLOCKWORK KING")];
        string[] families = ["beast", "plant", "insect", "raider", "plant", "slime", "cultist", "golem", "flame", "insect", "knight", "knight", "beast", "crystal", "golem", "boss", "tree", "king"];
        for (int i = 0; i < enemies.Length; i++)
        {
            float x = 20 + i % 6 * 210, y = 12 + i / 6 * 258;
            Art.Monster(g, new(x + 23, y + 12, 160, 190), families[i] + " " + enemies[i].Id, 0, false);
            Label(g, enemies[i].Name, x, y + 209, 204, 37, 14, Art.Paper, true, align: StringAlignment.Center);
        }
        return bitmap;
    }

    internal static GameSession CombatFixture()
    {
        GameSession game = GameSession.New(1);
        MapNode firstCombat = game.State.Nodes.First(n => n.Kind == NodeKind.Combat && game.IsNodeAvailable(n));
        ActionResult result = game.SelectNode(firstCombat.Id);
        if (!result.Success || game.State.Battle is null) throw new InvalidOperationException("Unable to prepare renderer combat fixture.");
        game.State.Battle.Hand = [new("strike"), new("defend"), new("bash"), new("cleave"), new("shrug")];
        game.State.Battle.Enemies[0].Vulnerable = 2;
        game.State.Battle.Strength = 2;
        return game;
    }

    internal static GameSession RoomFixture(NodeKind kind)
    {
        GameSession game = GameSession.New(9);
        MapNode room = game.State.Nodes.First(n => n.Kind == kind);
        game.State.CurrentRow = room.Row - 1;
        if (room.Row > 0) game.State.CurrentColumn = game.State.Nodes.First(n => ExpeditionMap.Connects(n, room)).Column;
        ActionResult result = game.SelectNode(room.Id);
        if (!result.Success) throw new InvalidOperationException("Cannot prepare room fixture: " + kind);
        game.State.Gold = 500;
        return game;
    }

    internal static GameSession RewardFixture()
    {
        GameSession game = CombatFixture();
        // This is an explicit renderer fixture, not a recorded live victory.
        game.State.Battle!.Enemies[0].Hp = 1;
        ActionResult result = game.PlayCard(0, 0);
        if (!result.Success || game.State.Screen != GameScreen.Reward) throw new InvalidOperationException("Unable to prepare renderer reward fixture.");
        return game;
    }
}
