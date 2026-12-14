using Spire.Core;

namespace Spire.App;

internal enum PlayOverlay { Pause, Help, Settings, Glossary, Deck, Potion, Library, UpgradePreview, CharacterSelect, RuleDetail }

// Owns navigation and feedback for both mouse and keyboard input. There is one
// overlay order, and a committed decision always ends targeting and its prompt.
internal sealed class PlayInteraction
{
    private readonly List<PlayOverlay> _overlays = [];
    private string _hoverKey = "";
    private float _hoverSeconds;
    private bool _atTitle = true;
    internal bool AtTitle { get => _atTitle; set { _atTitle = value; _overlays.Clear(); SelectedCard = -1; } }
    internal PlayOverlay? Top => _overlays.Count == 0 ? null : _overlays[^1];
    internal bool BlocksGameplay => AtTitle || Top is not null;
    internal int SelectedCard { get; set; } = -1;
    internal string? DeckMode { get; private set; }
    internal int PotionIndex { get; private set; } = -1;
    internal string Message { get; set; } = "";
    internal float MessageSeconds { get; set; }
    internal bool TooltipReady => _hoverKey.Length > 0 && _hoverSeconds >= .3f;
    internal bool Has(PlayOverlay overlay) => _overlays.Contains(overlay);
    internal void Show(PlayOverlay overlay, bool visible = true, string? detail = null, int index = -1)
    {
        int existing = _overlays.IndexOf(overlay);
        if (!visible)
        {
            if (existing >= 0) _overlays.RemoveRange(existing, _overlays.Count - existing);
        }
        else
        {
            if (existing >= 0) _overlays.RemoveRange(existing, _overlays.Count - existing);
            _overlays.Add(overlay);
            SelectedCard = -1; ClearFeedback();
        }
        if (overlay == PlayOverlay.Deck) DeckMode = visible ? detail : null;
        if (overlay == PlayOverlay.Potion) PotionIndex = visible ? index : -1;
        ObserveHover("");
    }
    internal void Cancel()
    {
        if (Top is PlayOverlay top) Show(top, false);
        else if (SelectedCard >= 0) { SelectedCard = -1; ClearFeedback(); }
        else if (!AtTitle) Show(PlayOverlay.Pause);
    }
    internal void SelectEnemyCard(int index)
    {
        SelectedCard = SelectedCard == index ? -1 : index;
        Feedback(SelectedCard >= 0 ? "Choose an enemy. Escape cancels." : "Card selection cancelled.");
    }
    internal void DecisionCommitted()
    {
        SelectedCard = -1;
        Show(PlayOverlay.Potion, false);
        ClearFeedback();
    }
    internal void ActionFinished(ActionResult result)
    {
        if (result.Success) DecisionCommitted();
        if (!string.IsNullOrWhiteSpace(result.Message)) Feedback(result.Message, result.Success ? 3 : 5);
    }
    internal void Feedback(string message, float seconds = 3) { Message = message; MessageSeconds = seconds; }
    internal void ClearFeedback() { Message = ""; MessageSeconds = 0; }
    internal void Tick(float elapsed) { MessageSeconds = Math.Max(0, MessageSeconds - elapsed); _hoverSeconds += elapsed; }
    internal void ObserveHover(string key) { if (_hoverKey == key) return; _hoverKey = key; _hoverSeconds = 0; }
    internal static int[] PotionTargets(string id, GameState state)
    {
        if (state.Screen is GameScreen.Victory or GameScreen.Defeat) return [];
        if (id == "heal") return [-1];
        if (state.Screen != GameScreen.Combat || state.Battle is null) return [];
        if (Catalog.PotionTarget(id) != CardTarget.Enemy) return [-1];
        return state.Battle.Enemies.Select((enemy, index) => (enemy, index)).Where(e => e.enemy.Hp > 0).Select(e => e.index).ToArray();
    }
}
