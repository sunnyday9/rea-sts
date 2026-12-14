using Spire.Core;

namespace Spire.App;

internal enum CardLibraryFilter { All, Attack, Skill, Power, Status }

internal sealed class CardLibrary
{
    private readonly CardDefinition[] _catalog = Catalog.Cards.Values.ToArray();
    private CardDefinition[] _filtered = Catalog.Cards.Values.ToArray();
    internal CardLibraryFilter Filter { get; private set; }
    internal string CharacterId { get; private set; } = "all";
    internal int Page { get; private set; }
    internal int Count => _filtered.Length;
    internal int Pages => Math.Max(1, (Count + 7) / 8);
    internal string SelectedId { get; private set; } = "strike";
    internal IReadOnlyList<CardDefinition> Visible => _filtered.Skip(Page * 8).Take(8).ToArray();
    internal void SetFilter(CardLibraryFilter filter)
    {
        Filter = filter; Page = 0;
        Refresh();
    }
    internal void SetCharacter(string id) { CharacterId = id; Page = 0; Refresh(); }
    private void Refresh()
    {
        _filtered = _catalog.Where(card => (CharacterId == "all" || card.CharacterId == CharacterId) && (Filter switch
        {
            CardLibraryFilter.All => true,
            CardLibraryFilter.Status => card.Kind == CardKind.Status || card.Cost >= 99,
            _ => card.Cost < 99 && card.Kind.ToString() == Filter.ToString()
        })).ToArray();
        SelectedId = _filtered.FirstOrDefault()?.Id ?? "strike";
    }
    internal void TurnPage(int change)
    {
        Page = Math.Clamp(Page + change, 0, Pages - 1);
        if (!_filtered.Skip(Page * 8).Take(8).Any(c => c.Id == SelectedId))
            SelectedId = _filtered.Skip(Page * 8).FirstOrDefault()?.Id ?? "strike";
    }
    internal void Select(string id) { if (_filtered.Any(c => c.Id == id)) SelectedId = id; }
}

internal sealed class CampUpgradePreview
{
    private CardInstance? _chosen;
    private int _index = -1;
    internal CardInstance? Before { get; private set; }
    internal CardInstance? After { get; private set; }
    internal bool Choose(GameSession game, int index)
    {
        _chosen = null; _index = -1; Before = After = null;
        if (game.State.Screen != GameScreen.Rest || index < 0 || index >= game.State.Deck.Count) return false;
        CardInstance card = game.State.Deck[index];
        if (!Catalog.CanUpgrade(card)) return false;
        _chosen = card; _index = index;
        Before = card.Copy(); After = card.Copy(); After.Upgraded = true;
        return true;
    }
    internal bool CanConfirm(GameSession game) => game.State.Screen == GameScreen.Rest && _chosen is { Upgraded: false }
        && _index >= 0 && _index < game.State.Deck.Count && ReferenceEquals(game.State.Deck[_index], _chosen);
    internal ActionResult Confirm(GameSession game) => CanConfirm(game)
        ? game.RestUpgrade(_index) : ActionResult.Fail("That card cannot be upgraded.");
}
