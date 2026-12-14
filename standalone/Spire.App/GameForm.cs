using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using Spire.Core;

namespace Spire.App;

public sealed partial class GameForm : Form
{
    private sealed record Hit(RectangleF Rect, Action? Action, bool Enabled, string Tip, string Tag = "");
    private readonly List<Hit> _hits = [];
    private readonly BilingualText _text = new();
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 33 };
    private readonly TextBox _seed = new();
    private readonly string _savePath = Path.Combine(AppContext.BaseDirectory, "userdata", "run.json");
    private readonly bool _previewMode;
    private GameSession? _game;
    private readonly PlayInteraction _interaction = new();
    private bool _menu { get => _interaction.AtTitle; set => _interaction.AtTitle = value; }
    private bool _pause { get => _interaction.Has(PlayOverlay.Pause); set => _interaction.Show(PlayOverlay.Pause, value); }
    private bool _help { get => _interaction.Has(PlayOverlay.Help); set => _interaction.Show(PlayOverlay.Help, value); }
    private string? _deckMode { get => _interaction.Has(PlayOverlay.Deck) ? _interaction.DeckMode : null; set => _interaction.Show(PlayOverlay.Deck, value is not null, value); }
    private int _selectedCard { get => _interaction.SelectedCard; set => _interaction.SelectedCard = value; }
    private int _potion { get => _interaction.Has(PlayOverlay.Potion) ? _interaction.PotionIndex : -1; set => _interaction.Show(PlayOverlay.Potion, value >= 0, index: value); }
    private int _deckPage;
    private PointF _mouse = new(-100, -100);
    private string _toast { get => _interaction.Message; set => _interaction.Message = value; }
    private float _toastTime { get => _interaction.MessageSeconds; set => _interaction.MessageSeconds = value; }
    private string _saveError = "";
    private float _clock, _pulse;
    private float _scale = 1, _offsetX, _offsetY;
    private Bitmap? _backdrop;
    private string _backdropKey = "";
    private bool _fullScreen;
    private Rectangle _oldBounds;
    private GameState State => _game!.State;
    private BattleState? Battle => _game?.State.Battle;

    public GameForm() : this(false) { }

    internal GameForm(bool previewMode)
    {
        _previewMode = previewMode;
        if (!previewMode)
        {
            try { _loc.Load(SettingsPath); }
            catch { _saveError = "Settings could not be loaded. Defaults are in use; your file was kept."; }
        }
        Text = "Rea Spire — Standalone";
        ClientSize = new Size(1280, 800);
        MinimumSize = new Size(1050, 720);
        if (!previewMode)
        {
            Rectangle workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
            int maximumWidth = Math.Max(1, workingArea.Width - 24);
            int maximumHeight = Math.Max(1, workingArea.Height - 24);
            MinimumSize = new Size(Math.Min(1050, maximumWidth), Math.Min(720, maximumHeight));
            Size = new Size(Math.Min(Width, maximumWidth), Math.Min(Height, maximumHeight));
            StartPosition = FormStartPosition.Manual;
            Location = new Point(workingArea.Left + (workingArea.Width - Width) / 2,
                workingArea.Top + (workingArea.Height - Height) / 2);
        }
        BackColor = Art.Ink;
        ImeMode = ImeMode.Disable;
        DoubleBuffered = true;
        KeyPreview = true;
        AutoScaleMode = AutoScaleMode.None;
        _seed.Text = "1";
        if (!previewMode) RandomizeSeed();
        _seed.MaxLength = 10;
        _seed.ImeMode = ImeMode.Disable;
        _seed.BackColor = Color.FromArgb(24, 41, 44);
        _seed.ForeColor = Art.Paper;
        _seed.BorderStyle = BorderStyle.FixedSingle;
        _seed.Font = new Font("Segoe UI", 15);
        _seed.AccessibleName = _loc.T("Expedition seed");
        if (!previewMode) Controls.Add(_seed);
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
        if (!previewMode) CreateWindowIcon();
        if (!previewMode && File.Exists(_savePath))
        {
            try { Attach(GameSession.Load(_savePath)); }
            catch (Exception error) { _saveError = "Your save could not be opened: " + error.Message + ". The file has been kept."; }
        }
        var animationTime = System.Diagnostics.Stopwatch.StartNew();
        double lastTick = animationTime.Elapsed.TotalSeconds;
        CheckpointStatus lastCheckpoint = _checkpoints.Status;
        _timer.Tick += (_, _) =>
        {
            double now = animationTime.Elapsed.TotalSeconds;
            float elapsed = (float)Math.Min(.1, now - lastTick); lastTick = now;
            bool hadTooltip = _interaction.TooltipReady, hadToast = _toastTime > 0;
            _clock += elapsed; _interaction.Tick(elapsed); _pulse = Math.Max(0, _pulse - elapsed);
            CheckpointStatus checkpoint = _checkpoints.Status;
            bool changed = checkpoint != lastCheckpoint || hadTooltip != _interaction.TooltipReady || hadToast != (_toastTime > 0);
            lastCheckpoint = checkpoint;
            // Modal panels are still. Input/resize invalidates them directly;
            // only tooltip, feedback or checkpoint transitions need timer paint.
            if (WindowState != FormWindowState.Minimized && (_interaction.Top is null || changed)) Invalidate();
        };
        if (!previewMode) _timer.Start();
        FormClosing += CloseAfterCheckpoint;
        Resize += (_, _) => { UpdateTransform(); Invalidate(); };
        UpdateTransform();
    }

    private void CreateWindowIcon()
    {
        using var bitmap = new Bitmap(64, 64);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Art.Ink);
            Art.Poly(g, Art.Gold, new(12, 58), new(22, 26), new(28, 26), new(29, 13), new(34, 4), new(39, 14), new(40, 30), new(46, 30), new(56, 58));
            Art.Poly(g, Art.Red, new(14, 58), new(30, 38), new(34, 51), new(47, 37), new(53, 58));
        }
        nint handle = bitmap.GetHicon();
        using (var icon = Icon.FromHandle(handle)) Icon = (Icon)icon.Clone();
        DestroyIcon(handle);
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(nint handle);

    private void Attach(GameSession game)
    {
        if (_game is not null) _game.Changed -= OnGameChanged;
        _game = game;
        _game.Changed += OnGameChanged;
        _selectedCard = -1;
    }

    private void OnGameChanged()
    {
        _hits.Clear();
        _interaction.DecisionCommitted();
        _pulse = .45f;
        Save();
        Invalidate();
    }

    private bool Save()
    {
        if (_game is null || _previewMode) return true;
        try { _checkpoints.Request(_game); _saveError = ""; return true; }
        catch (Exception error) { _saveError = "Save failed: " + error.Message; return false; }
    }

    private void Apply(Func<ActionResult> action)
    {
        try
        {
            ActionResult result = action();
            _interaction.ActionFinished(result);
        }
        catch (Exception error) { Toast(error.Message, 7); }
        Invalidate();
    }

    private void Toast(string message, float seconds = 3) => _interaction.Feedback(message, seconds);

    private void NewRun()
    {
        if (!uint.TryParse(_seed.Text, out _)) { Toast("Enter a seed from 0 to 4294967295.", 5); return; }
        _interaction.Show(PlayOverlay.CharacterSelect);
        Invalidate();
    }

    private void BeginCharacterRun()
    {
        if (_game is not null && MessageBox.Show(this, _loc.T("Begin a new expedition? Your current run will be replaced."), _loc.T("New expedition"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        if (!uint.TryParse(_seed.Text, out uint seed)) { Toast("Enter a seed from 0 to 4294967295.", 5); return; }
        Attach(GameSession.New(seed, _chosenCharacter));
        RandomizeSeed();
        _menu = false; _pause = false; _deckMode = null; _help = false;
        Save(); Focus(); Invalidate();
    }

    private void ContinueRun() { if (_game is null) return; _menu = false; _pause = false; Focus(); Invalidate(); }

    private void RandomizeSeed()
    {
        uint.TryParse(_seed.Text, out uint previous);
        uint next;
        do next = (uint)Random.Shared.NextInt64(0, (long)uint.MaxValue + 1);
        while (next == previous);
        _seed.Text = next.ToString();
    }

    private void MainMenu() { Save(); _menu = true; _pause = false; _deckMode = null; _potion = -1; _selectedCard = -1; Invalidate(); }

    private void UpdateTransform()
    {
        _scale = Math.Min(ClientSize.Width / 1280f, ClientSize.Height / 800f);
        _offsetX = (ClientSize.Width - 1280 * _scale) / 2;
        _offsetY = (ClientSize.Height - 800 * _scale) / 2;
        _seed.SetBounds((int)(_offsetX + 90 * _scale), (int)(_offsetY + 602 * _scale), (int)(224 * _scale), (int)(35 * _scale));
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        _mouse = new((e.X - _offsetX) / _scale, (e.Y - _offsetY) / _scale);
        Hit? hit = _hits.LastOrDefault(h => h.Rect.Contains(_mouse));
        Cursor = hit is { Action: not null, Enabled: true } ? Cursors.Hand : Cursors.Default;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _mouse = new(-100, -100); Cursor = Cursors.Default; Invalidate(); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_waitingToClose) return;
        if (e.Button == MouseButtons.Right)
        {
            _mouse = new((e.X - _offsetX) / _scale, (e.Y - _offsetY) / _scale);
            Hit? detail = _hits.LastOrDefault(h => h.Rect.Contains(_mouse) && h.Tip.Length > 0);
            if (detail is not null) ShowFullRule(detail.Tip);
            Invalidate(); return;
        }
        if (e.Button != MouseButtons.Left) return;
        Focus();
        _mouse = new((e.X - _offsetX) / _scale, (e.Y - _offsetY) / _scale);
        Hit? hit = _hits.LastOrDefault(h => h.Rect.Contains(_mouse));
        // Never dispatch another queued click against geometry/actions from the
        // preceding decision or overlay. A repaint creates the next valid frame.
        _hits.Clear();
        if (hit is { Action: not null, Enabled: true }) hit.Action();
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_waitingToClose) return;
        _hits.Clear();
        Invalidate();
        if (e.KeyCode == Keys.F11)
        {
            if (!_fullScreen) { _oldBounds = Bounds; FormBorderStyle = FormBorderStyle.None; WindowState = FormWindowState.Normal; Bounds = Screen.FromControl(this).Bounds; }
            else { FormBorderStyle = FormBorderStyle.Sizable; Bounds = _oldBounds; }
            _fullScreen = !_fullScreen; e.Handled = true; return;
        }
        if (e.KeyCode == Keys.Escape)
        {
            _interaction.Cancel();
            e.Handled = true; Invalidate(); return;
        }
        if (e.KeyCode == Keys.L && _interaction.Top is null) { OpenLibrary(); e.Handled = true; e.SuppressKeyPress = true; return; }
        if (_interaction.Top == PlayOverlay.CharacterSelect)
        {
            var profiles = Characters.All.Keys.ToArray(); int selected = Array.IndexOf(profiles, _chosenCharacter);
            if (e.KeyCode == Keys.Left) _chosenCharacter = profiles[(selected + profiles.Length - 1) % profiles.Length];
            if (e.KeyCode == Keys.Right) _chosenCharacter = profiles[(selected + 1) % profiles.Length];
            if (e.KeyCode == Keys.Enter) BeginCharacterRun();
            e.Handled = true; return;
        }
        if (e.KeyCode == Keys.I && _interaction.Top is null && Battle is not null && _selectedCard >= 0 && _selectedCard < Battle.Hand.Count)
        { ShowFullRule(CardTip(Battle.Hand[_selectedCard])); e.Handled = true; return; }
        if (_interaction.BlocksGameplay) return;
        if (Battle?.Choice is not null)
        {
            HandleChoiceKey(e);
            return;
        }
        if (e.KeyCode == Keys.D) { _deckMode = "view"; _deckPage = 0; }
        else if (State.Screen == GameScreen.Combat)
        {
            if (e.KeyCode == Keys.E) Apply(() => _game!.EndTurn());
            int index = e.KeyCode is >= Keys.D1 and <= Keys.D9 ? e.KeyCode - Keys.D1
                : e.KeyCode is >= Keys.NumPad1 and <= Keys.NumPad9 ? e.KeyCode - Keys.NumPad1 : -1;
            if (index >= 0) PickCard(index);
        }
        Invalidate();
    }

    private void PickCard(int index)
    {
        if (Battle is null || index >= Battle.Hand.Count) return;
        CardInstance card = Battle.Hand[index];
        string problem = _game!.CardPlayProblem(card);
        if (problem.Length > 0) { Toast(problem); return; }
        if (_game.GetCardTarget(card) == CardTarget.Enemy)
        {
            _interaction.SelectEnemyCard(index);
        }
        else Apply(() => _game.PlayCard(index));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        PaintScene(e.Graphics);
    }

    private void PaintScene(Graphics g)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.TranslateTransform(_offsetX, _offsetY); g.ScaleTransform(_scale, _scale);
        _hits.Clear();
        int act = _game?.State.Act ?? 1;
        string key = act + ":" + _menu;
        if (_backdrop is null || _backdropKey != key)
        {
            _backdrop?.Dispose(); _backdrop = new Bitmap(1280, 800);
            using var bg = Graphics.FromImage(_backdrop); bg.SmoothingMode = SmoothingMode.AntiAlias;
            Art.Background(bg, act, _menu); _backdropKey = key;
        }
        g.DrawImageUnscaled(_backdrop, 0, 0);
        DrawAmbient(g);
        _seed.Visible = !_previewMode && _menu && _interaction.Top is null;
        if (_menu) DrawMenu(g);
        else
        {
            DrawHud(g);
            switch (State.Screen)
            {
                case GameScreen.Map: DrawMap(g); break;
                case GameScreen.Combat: DrawCombat(g); break;
                case GameScreen.Reward: DrawRewards(g); break;
                case GameScreen.Shop: DrawShop(g); break;
                case GameScreen.Rest: DrawRest(g); break;
                case GameScreen.Event: DrawEvent(g); break;
                case GameScreen.Victory: case GameScreen.Defeat: DrawEnding(g); break;
            }
        }
        if (!_menu && Battle?.Choice is not null) DrawCombatChoice(g);
        switch (_interaction.Top)
        {
            case PlayOverlay.Pause: DrawPause(g); break;
            case PlayOverlay.Deck: DrawDeck(g); break;
            case PlayOverlay.Help: DrawHelp(g); break;
            case PlayOverlay.Potion: DrawPotion(g); break;
            case PlayOverlay.Settings: DrawSettings(g); break;
            case PlayOverlay.Glossary: DrawGlossary(g); break;
            case PlayOverlay.Library: DrawLibrary(g); break;
            case PlayOverlay.UpgradePreview: DrawUpgradePreview(g); break;
            case PlayOverlay.CharacterSelect: DrawCharacterSelection(g); break;
            case PlayOverlay.RuleDetail: DrawFullRule(g); break;
        }
        DrawToast(g);
        DrawTooltip(g);
        DrawCheckpointStatus(g);
    }

    private void DrawAmbient(Graphics g)
    {
        for (int i = 0; i < 17; i++)
        {
            float x = (i * 173 + 71) % 1280 + MathF.Sin(_clock * .3f + i) * 14;
            float y = 120 + (i * 117 % 620) + MathF.Sin(_clock * .5f + i * 4) * 9;
            Art.Ellipse(g, Color.FromArgb((int)(18 + (Math.Sin(_clock + i) + 1) * 14), Art.Gold), x, y, i % 3 + 1.5f, i % 3 + 1.5f);
        }
    }

    private Font FontOf(float size, bool bold = false, bool serif = false)
        => _text.FontOf(_loc.Language, size, bold, serif);

    private void TextAt(Graphics g, string text, RectangleF rect, float size = 16, Color? color = null, bool bold = false, bool serif = false, StringAlignment align = StringAlignment.Near, StringAlignment vertical = StringAlignment.Near)
    {
        using var b = new SolidBrush(color ?? Art.Paper);
        using var format = new StringFormat { Alignment = align, LineAlignment = vertical, Trimming = StringTrimming.EllipsisWord };
        g.DrawString(_loc.T(text), FontOf(size, bold, serif), b, rect, format);
    }

    private void Label(Graphics g, string text, float x, float y, float w, float h, float size = 16, Color? color = null, bool bold = false, bool serif = false, StringAlignment align = StringAlignment.Near)
        => TextAt(g, text, new(x, y, w, h), size, color, bold, serif, align, StringAlignment.Center);

    private void Button(Graphics g, RectangleF r, string text, Action action, bool enabled = true, bool primary = false, string tip = "", float size = 17, string tag = "")
    {
        bool hovered = r.Contains(_mouse) && enabled;
        Color fill = !enabled ? Color.FromArgb(40, 48, 47) : primary ? (hovered ? Color.FromArgb(183, 72, 51) : Art.Red) : hovered ? Color.FromArgb(62, 87, 83) : Color.FromArgb(29, 50, 52);
        Art.Panel(g, new(r.X, r.Y + 4, r.Width, r.Height), Color.FromArgb(100, 0, 0, 0), null, 7);
        Art.Panel(g, r, fill, enabled ? Color.FromArgb(hovered ? 200 : 110, Art.Gold) : Color.FromArgb(60, Art.Gold), 7);
        TextAt(g, text, r, size, enabled ? Art.Paper : Color.FromArgb(120, 147, 146, 130), true, false, StringAlignment.Center, StringAlignment.Center);
        _hits.Add(new(r, action, enabled, tip, tag));
    }

    private void Headline(Graphics g, string eyebrow, string title, string subtitle)
    {
        Label(g, eyebrow.ToUpperInvariant(), 70, 91, 1130, 26, 12, Art.Gold, true);
        Label(g, title, 69, 122, 1110, 54, 36, Art.Paper, false, true);
        Label(g, subtitle, 71, 181, 1090, 33, 15, Color.FromArgb(180, 197, 186));
    }

    private void DrawMenu(Graphics g)
    {
        using (var shade = new LinearGradientBrush(new PointF(0, 0), new PointF(850, 0), Color.FromArgb(220, 8, 19, 22), Color.Transparent)) g.FillRectangle(shade, 0, 0, 880, 800);
        Label(g, "REA / SPIRE", 90, 48, 400, 34, 22, Art.Gold, true, true);
        Label(g, "A STRATEGY OF SMALL DECISIONS", 92, 137, 540, 29, 12, Color.FromArgb(169, 186, 176), true);
        TextAt(g, "A fire worth\ncarrying.", new(85, 185, 600, 185), 67, Art.Paper, false, true);
        TextAt(g, "Build a deck. Read the enemy.\nChoose your path through three changing lands.", new(92, 397, 520, 70), 20, Color.FromArgb(191, 202, 188));
        Button(g, new(91, 500, 235, 58), "NEW EXPEDITION", NewRun, primary: true);
        Button(g, new(340, 500, 230, 58), "CONTINUE", ContinueRun, _game is not null);
        Label(g, "EXPEDITION SEED", 92, 574, 300, 25, 11, Art.Gold, true);
        if (_previewMode)
        {
            Art.Panel(g, new(90, 602, 224, 35), Color.FromArgb(24, 41, 44), Color.FromArgb(90, Art.Gold), 2);
            Label(g, _seed.Text, 97, 605, 210, 29, 15, Art.Paper);
        }
        Button(g, new(329, 602, 112, 36), "RANDOM", RandomizeSeed, size: 12);
        if (_game is not null)
            Label(g, $"Saved: Act {_game.State.Act}  /  Floor {_game.State.Floor}  /  {_game.State.Hp} HP  /  {_game.State.Deck.Count} cards", 92, 657, 570, 30, 14, Color.FromArgb(173, 191, 179));
        Button(g, new(92, 716, 158, 38), "HOW TO PLAY", () => _help = !_help, size: 12);
        Button(g, new(264, 716, 102, 38), "QUIT", Close, size: 12);
        Button(g, new(380, 716, 190, 38), "SETTINGS", () => _settings = true, size: 12);
        Button(g, new(585, 716, 180, 38), "LIBRARIES", OpenLibrary, size: 12);
        Label(g, "Offline. Your choices, your ascent.", 817, 744, 390, 27, 12, Color.FromArgb(166, 179, 164), align: StringAlignment.Far);
        Art.Hero(g, new(770, 286, 261, 351), _clock, 0);
        Art.Flame(g, new(1080, 590, 57, 98), _clock);
        if (!string.IsNullOrEmpty(_saveError)) TextAt(g, _saveError, new(92, 654, 600, 55), 13, Color.FromArgb(239, 161, 131));
    }

    private void DrawHud(Graphics g)
    {
        Art.Panel(g, new(0, 0, 1280, 75), Color.FromArgb(235, 10, 24, 27), Color.FromArgb(60, Art.Gold), 1);
        Label(g, "REA / SPIRE", 24, 19, 160, 34, 20, Art.Gold, true, true);
        Art.Flame(g, new(198, 24, 18, 25));
        Label(g, $"{State.Hp} / {State.MaxHp}", 226, 15, 106, 42, 22, Color.FromArgb(240, 135, 110), true);
        Art.Ellipse(g, Art.Gold, 347, 27, 20, 20);
        Label(g, State.Gold.ToString(), 378, 16, 85, 40, 21, Art.Gold, true);
        Label(g, $"ACT {State.Act}  /  FLOOR {State.Floor}", 486, 19, 164, 34, 13, Color.FromArgb(183, 201, 188), true);
        Button(g, new(656, 18, 91, 38), "LIBRARY", OpenLibrary, size: 10, tip: "Browse cards, enemies, potions and relics. Shortcut: L.");
        Button(g, new(943, 18, 126, 38), $"DECK  {State.Deck.Count}", () => { _deckMode = "view"; _deckPage = 0; }, size: 12);
        Button(g, new(1080, 18, 75, 38), "HELP", () => _help = true, size: 12);
        Button(g, new(1166, 18, 91, 38), "MENU", () => _pause = true, size: 12);
        for (int i = 0; i < State.Potions.Count; i++)
        {
            int index = i;
            var r = new RectangleF(760 + i * 53, 18, 42, 39);
            Art.Panel(g, r, Color.FromArgb(33, 62, 65), Color.FromArgb(110, Art.Gold), 5);
            Art.Emblem(g, "potion:" + State.Potions[i], new(r.X + 9, r.Y + 4, 24, 31), Art.Gold);
            _hits.Add(new(r, () => { _potion = index; _selectedCard = -1; }, true, Catalog.PotionName(State.Potions[i]) + "\n" + Catalog.PotionDescription(State.Potions[i])));
        }
        for (int i = 0; i < Math.Min(12, State.Relics.Count); i++)
        {
            string id = State.Relics[i];
            var r = new RectangleF(24 + i * 36, 88, 28, 28);
            Art.Ellipse(g, Color.FromArgb(48, 77, 69), r.X, r.Y, r.Width, r.Height);
            Art.Emblem(g, id, new(r.X + 6, r.Y + 4, 16, 20), Art.Gold);
            string name = Catalog.Relics.TryGetValue(id, out RelicDefinition? relic) ? relic.Name + "\n" + relic.Description : id;
            _hits.Add(new(r, null, false, name));
        }
        if (!string.IsNullOrEmpty(_saveError)) Label(g, _saveError, 540, 78, 710, 27, 12, Color.FromArgb(244, 156, 127), align: StringAlignment.Far);
    }

    private static string ActName(int act) => act switch { 2 => "The Glass Citadel", 3 => "The Ashen Crown", _ => "The Rootbound Wilds" };

    private void DrawMap(Graphics g)
    {
        Headline(g, $"CHAPTER {State.Act} / CHOOSE YOUR ROUTE", ActName(State.Act), "Only the next row is within reach. Combat, shelter, and opportunity wait ahead.");
        Art.Panel(g, new(242, 230, 692, 512), Color.FromArgb(216, 224, 207, 170), Color.FromArgb(210, Art.Gold), 18);
        int maxRow = State.Nodes.Count == 0 ? 7 : State.Nodes.Max(n => n.Row);
        float rowGap = Math.Min(57, 426f / Math.Max(1, maxRow));
        PointF Position(MapNode n) => new(414 + n.Column * 174 + MathF.Sin(n.Row * 1.9f + n.Column) * 15, 699 - n.Row * rowGap);
        foreach (MapNode node in State.Nodes)
        {
            PointF p = Position(node);
            foreach (MapNode next in State.Nodes.Where(n => ExpeditionMap.Connects(node, n)))
            {
                PointF q = Position(next);
                bool visited = node.Visited && next.Visited;
                bool available = node.Row == State.CurrentRow && node.Column == State.CurrentColumn && _game!.IsNodeAvailable(next);
                using var pen = new Pen(available ? Color.FromArgb(200, 144, 65, 40) : Color.FromArgb(visited ? 165 : 90, 73, 72, 53),
                    available || visited ? 2.5f : 1.6f) { DashStyle = available || visited ? DashStyle.Solid : DashStyle.Dash };
                g.DrawLine(pen, p, q);
            }
        }
        foreach (MapNode node in State.Nodes)
        {
            PointF p = Position(node); bool available = _game!.IsNodeAvailable(node); bool current = node.Row == State.CurrentRow && node.Column == State.CurrentColumn;
            if (available) Art.Ellipse(g, Color.FromArgb(35 + (int)((Math.Sin(_clock * 2.5) + 1) * 12), 171, 87, 35), p.X - 27, p.Y - 27, 54, 54);
            Art.Ellipse(g, available ? Color.FromArgb(248, 237, 199) : node.Visited ? Color.FromArgb(111, 129, 103) : Color.FromArgb(189, 188, 154), p.X - 20, p.Y - 20, 40, 40);
            using (var pen = new Pen(current ? Art.Red : available ? Color.FromArgb(144, 65, 40) : Color.FromArgb(111, 113, 88), current ? 3 : 1.3f)) g.DrawEllipse(pen, p.X - 21, p.Y - 21, 42, 42);
            Art.NodeGlyph(g, node.Kind.ToString(), p, 14, node.Visited ? Color.FromArgb(49, 67, 55) : Color.FromArgb(67, 57, 46));
            var r = new RectangleF(p.X - 27, p.Y - 27, 54, 54);
            _hits.Add(new(r, available ? () => Apply(() => _game.SelectNode(node.Id)) : null, available, node.Kind + (available ? "\nChoose this route" : node.Visited ? "\nAlready visited" : "\nFollow a connecting path to this room"), "map:" + node.Id));
        }
        Label(g, "THE WAY FORWARD", 977, 271, 235, 30, 12, Art.Gold, true);
        NodeKind[] legend = [NodeKind.Combat, NodeKind.Elite, NodeKind.Event, NodeKind.Shop, NodeKind.Rest, NodeKind.Boss];
        for (int i = 0; i < legend.Length; i++)
        {
            Art.NodeGlyph(g, legend[i].ToString(), new(998, 331 + i * 48), 12, Art.Paper);
            Label(g, legend[i].ToString(), 1028, 312 + i * 48, 180, 38, 16, Color.FromArgb(209, 216, 194));
        }
        Label(g, "Your deck travels with you.", 28, 304, 185, 58, 18, Art.Gold, false, true);
        TextAt(g, "A small improvement today can change the final battle. Rest, refine, and spend wisely.", new(29, 381, 174, 150), 15, Color.FromArgb(169, 190, 174));
        Label(g, "Choose a glowing route node to begin.", 250, 752, 690, 28, 13, Color.FromArgb(190, 204, 183), align: StringAlignment.Center);
    }

    private void DrawCombat(Graphics g)
    {
        if (Battle is not BattleState battle) return;
        Label(g, battle.IsBoss ? "BOSS ENCOUNTER" : battle.IsElite ? "ELITE ENCOUNTER" : "COMBAT", 70, 123, 360, 23, 11, Art.Gold, true);
        Label(g, battle.EncounterName, 69, 150, 770, 45, 28, Art.Paper, false, true);
        Label(g, $"TURN {battle.Turn}", 1080, 138, 149, 34, 13, Color.FromArgb(190, 208, 193), true, align: StringAlignment.Far);
        Art.Character(g, new(215, 238, 194, 270), _game!.Character.Id, _clock, battle.Block);
        DrawCharacterResources(g, battle);
        DrawHealth(g, new(218, 510, 188, 17), State.Hp, State.MaxHp, battle.Block, _game.Character.Name);
        DrawStatusBadges(g, new(172, 540, 340, 21), ("Strength", battle.Strength), ("Dexterity", battle.Dexterity), ("Weak", battle.Weak), ("Vulnerable", battle.Vulnerable));
        var activePowers = battle.Powers.Where(p => p.Value > 0 && p.Key is not ("attacks_played" or "no_draw" or "temporary_strength" or "combust_hp") && !p.Key.StartsWith('_')).ToArray();
        for (int p = 0; p < Math.Min(8, activePowers.Length); p++)
        {
            var power = activePowers[p]; var icon = new RectangleF(172 + p * 29, 465, 25, 25);
            Art.Panel(g, icon, Art.Ink, Color.FromArgb(175, 157, 207), 4);
            Art.Emblem(g, power.Key, icon, Art.Paper);
            string powerName = Catalog.Cards.TryGetValue(power.Key, out var powerCard) ? powerCard.Name : power.Key;
            _hits.Add(new(icon, null, false, _loc.T(powerName) + " " + power.Value + "\n" + (powerCard?.Description ?? "")));
        }
        if (activePowers.Length > 8) Button(g, new(406, 465, 63, 25), "+" + (activePowers.Length - 8), () => ShowFullRule(string.Join("\n", activePowers.Select(p => _loc.T(Catalog.Cards.TryGetValue(p.Key, out var card) ? card.Name : p.Key.Replace('_', ' ')) + " " + p.Value))), size: 11);
        var living = battle.Enemies.Select((enemy, index) => (enemy, index)).Where(item => item.enemy.Hp > 0).ToArray();
        int count = living.Length;
        float step = count <= 1 ? 0 : count == 2 ? 225 : 180;
        float first = count <= 1 ? 850 : count == 2 ? 740 : 650;
        for (int i = 0; i < count; i++)
        {
            EnemyState enemy = living[i].enemy;
            float x = first + i * step; float w = count >= 3 ? 156 : 182;
            var area = new RectangleF(x - w / 2, 316, w, 185);
            if (_selectedCard >= 0) Art.Ellipse(g, Color.FromArgb(area.Contains(_mouse) ? 70 : 25, Art.Gold), area.X - 12, area.Y - 15, area.Width + 24, area.Height + 30);
            Art.Monster(g, area, enemy.ArtKey + " " + enemy.Id, _clock, false);
            string intent = _loc.T(enemy.IntentText);
            if (enemy.IntentDamage > 0) intent += "  " + enemy.IntentDamage + (enemy.IntentHits > 1 ? " × " + enemy.IntentHits : "");
            if (enemy.IntentBlock > 0) intent += "  +" + enemy.IntentBlock + " " + _loc.T("Block");
            Art.Panel(g, new(x - 88, 243, 176, 46), Color.FromArgb(220, 22, 42, 43), Color.FromArgb(95, Art.Gold), 8);
            if (enemy.IntentDamage > 0) Art.Sword(g, new(x - 83, 253, 15, 25), 0);
            else if (enemy.IntentKind == "defend") Art.Shield(g, new(x - 83, 254, 15, 22), Color.SkyBlue);
            else Art.Emblem(g, enemy.IntentKind == "debuff" ? "shockwave" : "inflame", new(x - 84, 252, 19, 27), Art.Gold);
            RichAt(g, intent, new(x - 62, 251, 143, 34), intent.Length > 22 ? 11 : 13, enemy.IntentDamage > 0 ? Color.FromArgb(242, 151, 123) : Color.FromArgb(169, 211, 189), align: StringAlignment.Center);
            DrawHealth(g, new(x - 82, 510, 164, 16), enemy.Hp, enemy.MaxHp, enemy.Block, enemy.Name);
            int target = living[i].index;
            _hits.Add(new(new(area.X - 18, area.Y - 20, area.Width + 36, area.Height + 70), () =>
            {
                if (_selectedCard >= 0) { int card = _selectedCard; Apply(() => _game!.PlayCard(card, target)); }
                else Toast(enemy.Name + ": " + intent);
            }, true, enemy.Name + "\n" + intent + (enemy.Vulnerable > 0 ? "\nVulnerable: attack damage increased by 50%." : "")));
            DrawStatusBadges(g, new(x - 95, 540, 190, 21), ("Strength", enemy.Strength), ("Weak", enemy.Weak), ("Vulnerable", enemy.Vulnerable), ("Poison", enemy.Poison), ("Doom", enemy.Doom));
        }
        Art.Ellipse(g, Color.FromArgb(36, 71, 73), 36, 609, 97, 97);
        using (var p = new Pen(Art.Gold, 2)) g.DrawEllipse(p, 41, 614, 87, 87);
        Label(g, battle.Energy.ToString(), 41, 619, 87, 52, 39, Art.Paper, true, true, StringAlignment.Center);
        Label(g, "ENERGY", 42, 669, 85, 22, 10, Art.Gold, true, align: StringAlignment.Center);
        Button(g, new(1075, 639, 158, 58), "END TURN  [E]", () => Apply(() => _game!.EndTurn()), primary: battle.Energy == 0, size: 14);
        DrawPile(g, new(38, 721, 100, 44), "DRAW", battle.DrawPile.Count, () => ShowPile("Draw pile", battle.DrawPile));
        DrawPile(g, new(1113, 721, 122, 44), "DISCARD", battle.Discard.Count, () => ShowPile("Discard pile", battle.Discard));
        int n = battle.Hand.Count;
        float cardWidth = n > 7 ? 145 : 158, cardHeight = 214;
        float handStep = Math.Min(cardWidth + 10, 825f / Math.Max(1, n));
        float handLeft = 630 - ((n - 1) * handStep + cardWidth) / 2;
        int hover = -1;
        for (int i = 0; i < n; i++)
        {
            var rect = new RectangleF(handLeft + i * handStep, 562 + Math.Abs(i - (n - 1) / 2f) * 4, cardWidth, cardHeight);
            if (rect.Contains(_mouse)) hover = i;
        }
        for (int i = 0; i < n; i++)
        {
            if (i == hover || i == _selectedCard) continue;
            DrawHandCard(g, battle, i, handLeft, handStep, cardWidth, cardHeight, false);
        }
        if (hover >= 0 && hover != _selectedCard) DrawHandCard(g, battle, hover, handLeft, handStep, cardWidth, cardHeight, true);
        if (_selectedCard >= 0 && _selectedCard < n) DrawHandCard(g, battle, _selectedCard, handLeft, handStep, cardWidth, cardHeight, true);
        Label(g, _selectedCard >= 0 ? "CHOOSE AN ENEMY  /  ESC TO CANCEL" : "CLICK A CARD TO PLAY  ·  1–9 SELECT  ·  E END TURN  ·  D DECK", 181, 777, 900, 19, 10, Color.FromArgb(157, 181, 168), align: StringAlignment.Center);
    }

    private List<CardInstance>? _pileCards;
    private string _pileTitle = "";
    private void ShowPile(string title, List<CardInstance> cards) { _pileCards = cards; _pileTitle = title; _deckMode = "pile"; _deckPage = 0; }

    private void DrawHandCard(Graphics g, BattleState b, int index, float left, float step, float w, float h, bool raised)
    {
        float y = 562 + Math.Abs(index - (b.Hand.Count - 1) / 2f) * 4 - (raised ? 29 : 0);
        var rect = new RectangleF(left + index * step, y, w, h);
        bool playable = _game!.CardPlayProblem(b.Hand[index]).Length == 0;
        DrawCard(g, b.Hand[index], rect, index == _selectedCard, playable, index + 1);
        _hits.Add(new(rect, () => PickCard(index), true, CardTip(b.Hand[index]), "card:" + index));
    }

    private void DrawHealth(Graphics g, RectangleF r, int hp, int max, int block, string name)
    {
        Art.Panel(g, r, Color.FromArgb(34, 25, 25), Color.FromArgb(80, Art.Paper), 5);
        if (hp > 0) Art.Panel(g, new(r.X + 2, r.Y + 2, Math.Max(1, (r.Width - 4) * hp / Math.Max(1, max)), r.Height - 4), Color.FromArgb(166, 58, 48), null, 3);
        Label(g, $"{hp} / {max}", r.X, r.Y - 1, r.Width, r.Height + 2, 11, Art.Paper, true, align: StringAlignment.Center);
        Label(g, name.ToUpperInvariant(), r.X - 22, r.Y + 19, r.Width + 44, 22, 11, Color.FromArgb(200, 205, 185), true, align: StringAlignment.Center);
        if (block > 0)
        {
            Art.Shield(g, new(r.X - 26, r.Y - 6, 25, 31), Color.FromArgb(76, 134, 163));
            Label(g, block.ToString(), r.X - 26, r.Y - 2, 25, 23, 11, Art.Paper, true, align: StringAlignment.Center);
        }
    }

    private void DrawPile(Graphics g, RectangleF r, string label, int count, Action action)
    {
        Art.Panel(g, r, Color.FromArgb(220, 23, 41, 43), Color.FromArgb(95, Art.Gold), 6);
        Label(g, label, r.X + 9, r.Y + 4, r.Width - 34, r.Height - 8, 10, Art.Gold, true);
        Label(g, count.ToString(), r.Right - 28, r.Y + 4, 23, r.Height - 8, 19, Art.Paper, true, align: StringAlignment.Center);
        _hits.Add(new(r, action, true, "Inspect " + label.ToLowerInvariant() + " pile"));
    }

    private void DrawCard(Graphics g, CardInstance card, RectangleF r, bool selected = false, bool playable = true, int number = 0, bool printed = false, bool compact = false, string compactHint = "Click to compare")
    {
        CardDefinition def = Catalog.GetCard(card.Id);
        Color accent = Art.CardAccent(card.Id, def.Kind.ToString());
        Color rarity = def.Rarity switch { CardRarity.Rare => Color.FromArgb(159, 110, 18), CardRarity.Uncommon => Color.FromArgb(43, 98, 146), _ => Color.FromArgb(114, 94, 65) };
        Art.Panel(g, new(r.X + 1, r.Y + 7, r.Width, r.Height), Color.FromArgb(130, 0, 0, 0), null, 11);
        Art.Panel(g, r, playable ? Art.Paper : Color.FromArgb(179, 167, 143), selected ? Color.FromArgb(255, 232, 158) : rarity, selected ? 2 : 9);
        if (selected) { using var pen = new Pen(Art.Gold, 3); using var path = Art.Round(new(r.X - 3, r.Y - 3, r.Width + 6, r.Height + 6), 11); g.DrawPath(pen, path); }
        float sx = r.Width / 180, sy = r.Height / 246;
        var art = new RectangleF(r.X + 10 * sx, r.Y + 39 * sy, r.Width - 20 * sx, 92 * sy);
        using (var brush = new LinearGradientBrush(art, accent, Color.FromArgb(27, 37, 37), 55)) g.FillRectangle(brush, art);
        Art.Ellipse(g, Color.FromArgb(30, Art.Paper), art.X + art.Width * .22f, art.Y + 6, art.Width * .57f, art.Height - 12);
        Art.Emblem(g, card.Id, new(art.X + art.Width * .23f, art.Y + 7, art.Width * .54f, art.Height - 12), Color.FromArgb(181, 213, 202));
        Label(g, Catalog.CardName(card), r.X + 28 * sx, r.Y + 7 * sy, r.Width - 34 * sx, 28 * sy, r.Width < 150 ? 12 : 13, Color.FromArgb(46, 39, 32), true, true, StringAlignment.Center);
        Art.Ellipse(g, accent, r.X - 5, r.Y - 4, 34 * sx, 34 * sx);
        int cost = !printed && !_menu && _game is not null && State.Screen == GameScreen.Combat ? _game.GetCardCost(card) : Catalog.PrintedCost(card);
        Label(g, cost < 0 ? "X" : cost >= 99 ? "—" : cost.ToString(), r.X - 5, r.Y - 5, 34 * sx, 34 * sx, 18 * sx, Art.Paper, true, true, StringAlignment.Center);
        int printedStars = Catalog.StarCost(card);
        if (printedStars != 0 || def.StarCost != 0)
        {
            int stars = !printed && !_menu && _game is not null && State.Screen == GameScreen.Combat ? _game.GetStarCost(card) : printedStars;
            Art.Panel(g, new(r.Right - 42 * sx, r.Y + 36 * sy, 42 * sx, 25 * sy), Color.FromArgb(54, 34, 83), Art.Gold, 4);
            Label(g, "★ " + (stars < 0 ? "X" : stars), r.Right - 42 * sx, r.Y + 36 * sy, 42 * sx, 25 * sy, 12 * sx, Art.Gold, true, align: StringAlignment.Center);
        }
        string kind = def.Cost >= 99 ? "Status" : def.Kind.ToString();
        CardTarget target = !printed && _game is not null && State.Screen == GameScreen.Combat ? _game.GetCardTarget(card) : def.Target;
        string targetLabel = def.Kind == CardKind.Status ? "" : _loc.T(def.TargetScope switch
        {
            "RandomEnemy" => "Random enemy", "AnyAlly" or "AllAllies" or "AllLivingPlayersOnOwnSideIncludingSelf" => "Allies",
            _ => target switch { CardTarget.AllEnemies => "All enemies", CardTarget.Enemy => "One enemy", _ => "Self" }
        });
        Label(g, _loc.T(kind) + (targetLabel.Length > 0 ? " · " + targetLabel : ""), r.X + 6, r.Y + 133 * sy, r.Width - 12, 17 * sy, 9 * sx, accent, true, align: StringAlignment.Center);
        if (compact) Label(g, compactHint, r.X + 6, r.Y + 158 * sy, r.Width - 12, 48 * sy, 11, Color.FromArgb(47, 43, 36), align: StringAlignment.Center);
        else RichAt(g, CardFaceRule(card, r), new(r.X + 11 * sx, r.Y + 151 * sy, r.Width - 22 * sx, 76 * sy), r.Width >= 180 ? 14 : 12, Color.FromArgb(47, 43, 36), true, StringAlignment.Center);
        Label(g, def.Rarity.ToString(), r.X + 11, r.Bottom - 20 * sy, r.Width - 35, 16 * sy, 9 * sx, rarity, true);
        if (number > 0) Label(g, number.ToString(), r.Right - 22, r.Bottom - 24, 19, 19, 10, accent, true, align: StringAlignment.Center);
        if (card.Upgraded) Art.Ellipse(g, Art.Teal, r.Right - 16, r.Y + 2, 7, 7);
    }

    private void DrawRewards(Graphics g)
    {
        if (State.Reward is not RewardState reward) return;
        Headline(g, reward.AfterBoss ? "THE GUARDIAN FALLS" : "ENCOUNTER COMPLETE", reward.AfterBoss ? "A road beyond the ruins" : "Spoils for the journey", "Take what you need. Every card changes the shape of your deck.");
        Button(g, new(253, 244, 239, 48), reward.GoldClaimed ? "GOLD COLLECTED" : $"TAKE {reward.Gold} GOLD", () => Apply(() => _game!.ClaimGold()), !reward.GoldClaimed, size: 14);
        if (reward.RelicId is string relicId)
        {
            string name = Catalog.Relics.TryGetValue(relicId, out RelicDefinition? relic) ? relic.Name : relicId;
            Button(g, new(508, 244, 254, 48), reward.RelicClaimed ? "RELIC COLLECTED" : "TAKE " + name.ToUpperInvariant(), () => Apply(() => _game!.ClaimRelic()), !reward.RelicClaimed, tip: relic?.Description ?? "", size: 12);
        }
        if (reward.PotionId is string potionId)
            Button(g, new(779, 244, 249, 48), reward.PotionClaimed ? "POTION COLLECTED" : "TAKE " + Catalog.PotionName(potionId).ToUpperInvariant(), () => Apply(() => _game!.ClaimPotion()), !reward.PotionClaimed, tip: Catalog.PotionDescription(potionId), size: 12);
        if (!reward.CardClaimed)
        {
            if (reward.BonusCardChoices is { Count: > 0 }) Label(g, _loc.T("Remaining card offers") + " " + (reward.BonusCardChoices.Count + 1), 430, 298, 420, 25, 13, Art.Gold, align: StringAlignment.Center);
            float start = 640 - (reward.Cards.Count * 206 + Math.Max(0, reward.Cards.Count - 1) * 31) / 2f;
            for (int i = 0; i < reward.Cards.Count; i++)
            {
                int index = i; var r = new RectangleF(start + i * 237, 332, 206, 282);
                if (r.Contains(_mouse)) r.Y -= 9;
                DrawCard(g, reward.Cards[i], r);
                _hits.Add(new(r, () => Apply(() => _game!.TakeRewardCard(index)), true, "Add " + Catalog.CardName(reward.Cards[i]) + " to your deck"));
            }
            Button(g, new(515, 639, 250, 42), "SKIP CARD REWARD", () => Apply(() => _game!.SkipCardReward()), size: 12);
        }
        else
        {
            Art.Panel(g, new(360, 365, 560, 205), Color.FromArgb(195, 23, 45, 45), Color.FromArgb(110, Art.Gold), 12);
            Label(g, "READY FOR THE NEXT STEP", 390, 402, 500, 42, 22, Art.Gold, true, true, StringAlignment.Center);
            Label(g, $"Your deck now holds {State.Deck.Count} cards.", 390, 464, 500, 42, 17, Art.Paper, align: StringAlignment.Center);
        }
        if (reward.RemovalChoices > 0)
        {
            Button(g, new(70, 710, 247, 54), "FREE CARD REMOVAL", () => { _deckMode = "remove"; _deckPage = 0; }, size: 13);
            Button(g, new(331, 710, 194, 54), "SKIP REMOVAL", () => Apply(() => _game!.SkipRemovalReward()), size: 12);
        }
        Button(g, new(967, 710, 243, 54), reward.AfterBoss ? "ONWARD" : "RETURN TO THE MAP", () => Apply(() => _game!.ContinueRewards()), primary: true, size: 14);
    }

    private void DrawShop(Graphics g)
    {
        if (State.Shop is not ShopState shop) return;
        Headline(g, "THE ROADSIDE MERCHANT", "Something for the ascent", "Cards, curious relics, and a lighter deck. Gold spent here may save your life.");
        int n = shop.Offers.Count;
        int cols = n > 5 ? 4 : Math.Max(1, n);
        float width = n > 5 ? 174 : Math.Min(190, 1000f / Math.Max(1, n) - 14);
        float start = 640 - (cols * width + (cols - 1) * 18) / 2;
        for (int i = 0; i < n; i++)
        {
            int index = i; ShopOffer offer = shop.Offers[i];
            var r = new RectangleF(start + (i % cols) * (width + 18), 240 + (i / cols) * 222, width, n > 5 ? 174 : 254);
            if (offer.Card is CardInstance card) DrawCard(g, card, r, false, !offer.Sold);
            else
            {
                Art.Panel(g, r, Color.FromArgb(215, 28, 48, 48), Color.FromArgb(115, Art.Gold), 10);
                Art.Ellipse(g, Color.FromArgb(24, Art.Gold), r.X + 35, r.Y + 40, width - 70, width - 70);
                Art.Emblem(g, offer.RelicId ?? "potion:" + offer.PotionId, new(r.X + width * .3f, r.Y + 37, width * .4f, 78), Art.Gold);
                string name = offer.RelicId is string rid && Catalog.Relics.TryGetValue(rid, out RelicDefinition? relic) ? relic.Name : Catalog.PotionName(offer.PotionId ?? "");
                TextAt(g, name, new(r.X + 10, r.Y + 126, width - 20, Math.Min(63, r.Height - 133)), 16, Art.Paper, true, true, StringAlignment.Center);
            }
            string tip = offer.Card is CardInstance c ? Catalog.Describe(c) : offer.RelicId is string id && Catalog.Relics.TryGetValue(id, out RelicDefinition? relicDef) ? relicDef.Description : Catalog.PotionDescription(offer.PotionId ?? "");
            _hits.Add(new(r, null, false, tip));
            Button(g, new(r.X, r.Bottom + 9, width, 38), offer.Sold ? "SOLD" : $"{offer.Price} GOLD", () => Apply(() => _game!.BuyShopOffer(index)), !offer.Sold && State.Gold >= offer.Price, tip: tip, size: 13);
        }
        Button(g, new(70, 708, 318, 54), shop.RemoveUsed ? "CARD REMOVAL USED" : $"REMOVE A CARD  /  {shop.RemoveCost} GOLD", () => { _deckMode = "remove"; _deckPage = 0; }, !shop.RemoveUsed && State.Gold >= shop.RemoveCost, size: 13);
        Button(g, new(991, 708, 220, 54), "LEAVE THE SHOP", () => Apply(() => _game!.LeaveShop()), primary: true, size: 14);
    }

    private void DrawRest(Graphics g)
    {
        Headline(g, "A QUIET MOMENT", "The last light of the campfire", "Lay down your pack. Mend your wounds, or return to the road stronger.");
        Art.Ellipse(g, Color.FromArgb(30, 247, 164, 69), 431, 274, 421, 358);
        for (int i = 0; i < 5; i++) Art.Line(g, Color.FromArgb(106, 68, 42), 15, new(554 + i * 12, 579), new(715 - i * 8, 604));
        Art.Flame(g, new(557, 304 + MathF.Sin(_clock * 2) * 3, 164, 288), _clock);
        Label(g, "REST", 86, 330, 310, 48, 28, Art.Paper, false, true, StringAlignment.Center);
        TextAt(g, "Recover 30% of your maximum HP.\nA little warmth goes a long way.", new(97, 397, 290, 83), 18, Color.FromArgb(183, 200, 184), false, false, StringAlignment.Center);
        Button(g, new(92, 513, 300, 60), "RECOVER", () => Apply(() => _game!.RestHeal()), primary: true);
        Label(g, "REFINE", 880, 330, 310, 48, 28, Art.Paper, false, true, StringAlignment.Center);
        TextAt(g, "Permanently upgrade a card.\nSharpen the edge of your deck.", new(893, 397, 290, 83), 18, Color.FromArgb(183, 200, 184), false, false, StringAlignment.Center);
        Button(g, new(886, 513, 300, 60), "UPGRADE A CARD", () => { _deckMode = "upgrade"; _deckPage = 0; }, State.Deck.Any(c => !c.Upgraded && Catalog.GetCard(c.Id).Cost < 99));
    }

    private void DrawEvent(Graphics g)
    {
        if (State.Event is not EventState ev) return;
        Headline(g, "AN ENCOUNTER ON THE ROAD", ev.Title, "The spire offers nothing without a choice.");
        Art.Panel(g, new(70, 238, 738, 439), Color.FromArgb(219, 23, 41, 42), Color.FromArgb(90, Art.Gold), 12);
        TextAt(g, ev.Body, new(103, 269, 674, 140), 20, Art.Paper, false, true);
        for (int i = 0; i < ev.Options.Count; i++)
        {
            int index = i; EventOption option = ev.Options[i];
            var r = new RectangleF(100, 434 + i * 70, 677, 57);
            Button(g, r, option.Label + "  —  " + option.Description, () => Apply(() => _game!.ChooseEventOption(index)), primary: i == 0, tip: option.Description, size: 14);
        }
        Art.Ellipse(g, Color.FromArgb(25, Art.Gold), 852, 275, 326, 326);
        Art.DrawTower(g, 1014, 281, .51f, Color.FromArgb(160, 8, 20, 24));
        Art.Poly(g, Art.Gold, new(983, 479), new(1015, 443), new(1050, 479), new(1015, 516));
        Art.Ellipse(g, Color.FromArgb(151, 224, 175), 1002, 467, 26, 26);
    }

    private void DrawEnding(Graphics g)
    {
        bool won = State.Screen == GameScreen.Victory;
        Headline(g, won ? "THE ASCENT IS COMPLETE" : "YOUR FIRE FADES", won ? "The summit is yours." : "A story to carry forward.", won ? "You made a weapon of your choices. The road remembers." : "Another route, another deck, another chance to reach the crown.");
        Art.Character(g, new(524, 246, 210, 278), _game!.Character.Id, _clock, 0);
        var r = new RectangleF(284, 558, 712, 93);
        Art.Panel(g, r, Color.FromArgb(220, 22, 43, 44), Color.FromArgb(120, Art.Gold), 12);
        string[] values = [$"ACT {State.Act}", $"FLOOR {State.Floor}", $"{State.BattlesWon} WINS", $"{State.Deck.Count} CARDS"];
        for (int i = 0; i < values.Length; i++) Label(g, values[i], r.X + i * 178, r.Y + 19, 178, 55, 17, Art.Paper, true, align: StringAlignment.Center);
        Button(g, new(389, 696, 263, 57), "NEW EXPEDITION", NewRun, primary: true);
        Button(g, new(670, 696, 220, 57), "MAIN MENU", MainMenu);
        Label(g, "SEED " + State.Seed, 420, 757, 440, 27, 12, Art.Gold, align: StringAlignment.Center);
    }

    private void Scrim(Graphics g)
    {
        using var b = new SolidBrush(Color.FromArgb(215, 3, 10, 14)); g.FillRectangle(b, 0, 0, 1280, 800);
        _hits.Clear();
    }

    private void DrawPause(Graphics g)
    {
        Scrim(g);
        Art.Panel(g, new(410, 150, 460, 510), Color.FromArgb(245, 18, 38, 42), Color.FromArgb(155, Art.Gold), 15);
        Label(g, "A MOMENT OF STILLNESS", 438, 223, 404, 30, 12, Art.Gold, true, align: StringAlignment.Center);
        Label(g, "Expedition paused", 435, 268, 410, 56, 30, Art.Paper, false, true, StringAlignment.Center);
        Button(g, new(461, 357, 358, 51), "RETURN TO THE JOURNEY", () => _pause = false, primary: true, size: 14);
        Button(g, new(461, 424, 358, 51), "SAVE & MAIN MENU", MainMenu, size: 14);
        Button(g, new(461, 491, 358, 51), "SAVE & QUIT", Close, size: 14);
        Button(g, new(461, 552, 172, 44), "SETTINGS", () => _settings = true, size: 12);
        Button(g, new(647, 552, 172, 44), "LIBRARIES", OpenLibrary, size: 12);
        Label(g, "Your run is also saved after every decision.", 443, 615, 394, 29, 12, Color.FromArgb(158, 184, 170), align: StringAlignment.Center);
    }

    private void DrawDeck(Graphics g)
    {
        Scrim(g);
        Art.Panel(g, new(91, 89, 1098, 650), Color.FromArgb(250, 16, 35, 39), Color.FromArgb(135, Art.Gold), 14);
        string title = _deckMode switch { "upgrade" => "Choose a card to upgrade", "remove" => "Choose a card to remove", "pile" => _pileTitle, _ => "Your traveling deck" };
        Label(g, title, 123, 108, 900, 45, 27, Art.Paper, false, true);
        if (_deckMode == "upgrade") Label(g, "Select a card to preview its upgrade before confirming.", 125, 151, 900, 20, 12, Art.Gold);
        Button(g, new(1082, 108, 74, 37), "CLOSE", () => _deckMode = null, size: 11);
        List<CardInstance> cards = _deckMode == "pile" ? _pileCards ?? [] : State.Deck;
        int pages = Math.Max(1, (cards.Count + 7) / 8); _deckPage = Math.Clamp(_deckPage, 0, pages - 1);
        for (int visible = 0; visible < 8; visible++)
        {
            int index = _deckPage * 8 + visible; if (index >= cards.Count) break;
            CardInstance card = cards[index];
            var r = new RectangleF(211 + visible % 4 * 221, 172 + visible / 4 * 247, 181, 229);
            bool active = _deckMode is "upgrade" or "remove" && (_deckMode != "upgrade" || Catalog.CanUpgrade(card));
            if (_deckMode == "remove" && Catalog.Keywords(card).HasFlag(CardKeyword.Eternal)) active = false;
            DrawCard(g, card, r, false, _deckMode != "upgrade" || Catalog.CanUpgrade(card));
            _hits.Add(new(r, active ? () =>
            {
                string mode = _deckMode!;
                if (mode == "upgrade") PreviewCampUpgrade(index);
                else { Apply(() => _game!.RemoveDeckCard(index)); _deckMode = null; }
            } : null, active, active ? title : Catalog.Describe(card), "deck:" + index));
        }
        Label(g, $"{cards.Count} CARDS  /  PAGE {_deckPage + 1} OF {pages}", 465, 680, 350, 31, 12, Art.Gold, true, align: StringAlignment.Center);
        Button(g, new(134, 678, 127, 37), "PREVIOUS", () => _deckPage--, _deckPage > 0, size: 11);
        Button(g, new(1015, 678, 127, 37), "NEXT", () => _deckPage++, _deckPage + 1 < pages, size: 11);
    }

    private void DrawHelp(Graphics g)
    {
        Scrim(g);
        Art.Panel(g, new(237, 136, 806, 530), Color.FromArgb(250, 19, 39, 43), Color.FromArgb(140, Art.Gold), 15);
        Label(g, "READ THE ENEMY. BUILD YOUR ANSWER.", 276, 163, 720, 40, 25, Art.Paper, true, true, StringAlignment.Center);
        string[] instructions =
        [
            "Choose a glowing route node. Different paths offer fights, shops, events, and rest.",
            "Each combat turn starts with energy and a fresh hand. Cards cost the number in their corner.",
            "Select a card. Single-enemy cards ask for a target; self and all-enemy cards resolve immediately.",
            "Read the intent above each enemy. Block absorbs damage, then clears at the next player turn.",
            "Press E to end your turn. Use D to inspect your deck. Escape cancels targeting or pauses.",
            "Spend gold, upgrade your best cards, and reach all three guardians. F11 toggles fullscreen.",
            "The game saves after every decision. Continue restores your exact run and random state."
        ];
        for (int i = 0; i < instructions.Length; i++)
        {
            Art.Ellipse(g, Art.Gold, 279, 240 + i * 47, 7, 7);
            RichAt(g, instructions[i], new(302, 228 + i * 47, 692, 45), 15, Color.FromArgb(207, 216, 197));
        }
        Button(g, new(312, 599, 300, 43), "Combat terms", () => _glossary = true, size: 14);
        Button(g, new(636, 599, 300, 43), "BACK TO THE JOURNEY", () => _help = false, primary: true, size: 12);
    }

    private void DrawPotion(Graphics g)
    {
        if (_game is null || _potion >= State.Potions.Count) { _potion = -1; return; }
        Scrim(g);
        string id = State.Potions[_potion];
        Art.Panel(g, new(361, 162, 558, 475), Color.FromArgb(250, 19, 40, 43), Color.FromArgb(140, Art.Gold), 14);
        Label(g, Catalog.PotionName(id), 399, 191, 483, 42, 27, Art.Paper, true, true, StringAlignment.Center);
        RichAt(g, Catalog.PotionDescription(id), new(403, 252, 475, 76), 18, Art.Paper, align: StringAlignment.Center);
        int potion = _potion;
        int[] targets = PlayInteraction.PotionTargets(id, State);
        if (targets.Contains(-1)) Button(g, new(409, 349, 461, 47), "USE ON YOURSELF", () => Apply(() => _game.UsePotion(potion)), primary: true, size: 13);
        if (targets.Length == 0) Label(g, "Use this potion in combat.", 409, 349, 461, 47, 15, Art.Gold, align: StringAlignment.Center);
        int row = 0;
        if (State.Screen == GameScreen.Combat && Battle is not null)
        {
            for (int i = 0; i < Battle.Enemies.Count; i++)
            {
                if (!targets.Contains(i)) continue; int target = i;
                Button(g, new(409, 349 + row++ * 59, 461, 47), "TARGET " + Battle.Enemies[i].Name.ToUpperInvariant(), () => Apply(() => _game.UsePotion(potion, target)), primary: row == 1, size: 12);
            }
        }
        Button(g, new(506, 576, 267, 39), "KEEP FOR LATER", () => _potion = -1, size: 12);
    }

    private void DrawToast(Graphics g)
    {
        if (_toastTime <= 0 || string.IsNullOrEmpty(_toast)) return;
        var r = new RectangleF(316, _menu ? 88 : 115, 648, 53);
        Art.Panel(g, r, Color.FromArgb(245, 24, 48, 49), Color.FromArgb(150, Art.Gold), 8);
        TextAt(g, _toast, new(r.X + 15, r.Y + 7, r.Width - 30, r.Height - 14), 14, Art.Paper, false, false, StringAlignment.Center, StringAlignment.Center);
    }

    private void DrawTooltip(Graphics g)
    {
        Hit? hit = _hits.LastOrDefault(h => h.Rect.Contains(_mouse));
        _interaction.ObserveHover(hit?.Tip ?? "");
        if (hit is null || string.IsNullOrWhiteSpace(hit.Tip) || !_interaction.TooltipReady) return;
        float x = Math.Clamp(_mouse.X + 18, 15, 955), y = _mouse.Y + 23;
        string translated = _loc.T(hit.Tip);
        float height = Math.Clamp(35 + (translated.Length / (_loc.Chinese ? 20 : 37) + translated.Count(c => c == '\n') + 1) * 20, 70, 300);
        if (y + height > 785) y = _mouse.Y - height - 15;
        Art.Panel(g, new(x, y, 308, height), Color.FromArgb(252, 12, 29, 34), Color.FromArgb(150, Art.Gold), 8);
        RichAt(g, hit.Tip, new(x + 14, y + 12, 281, height - 23), 13, Art.Paper);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _timer.Stop(); _timer.Dispose(); _backdrop?.Dispose(); _text.Dispose(); if (_previewMode) _seed.Dispose(); }
        base.Dispose(disposing);
    }
}
