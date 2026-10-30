using Spire.Core;

namespace Spire.App;

internal enum LibrarySection { Cards, Enemies, Potions, Relics }

internal sealed class ReferenceLibrary
{
    private string[] _entries = [];
    internal LibrarySection Section { get; private set; } = LibrarySection.Cards;
    internal int Act { get; private set; } = 1;
    internal NodeKind Kind { get; private set; } = NodeKind.Combat;
    internal int Page { get; private set; }
    internal int Count => _entries.Length;
    internal int Pages => Math.Max(1, (Count + 7) / 8);
    internal string SelectedId { get; private set; } = "";
    internal IReadOnlyList<string> Visible => _entries.Skip(Page * 8).Take(8).ToArray();
    internal IReadOnlyList<EnemyState> Moves { get; private set; } = [];
    internal void SetSection(LibrarySection section) { Section = section; Refresh(); }
    internal void SetAct(int act) { if (act is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(act)); Act = act; Refresh(); }
    internal void SetKind(NodeKind kind)
    {
        if (kind is not (NodeKind.Combat or NodeKind.Elite or NodeKind.Boss)) throw new ArgumentException("Not an encounter type.");
        Kind = kind; Refresh();
    }
    private void Refresh()
    {
        _entries = Section switch
        {
            LibrarySection.Enemies => EncounterCatalog.Encounters(Act, Kind).SelectMany(group => group).Distinct(StringComparer.Ordinal).ToArray(),
            LibrarySection.Potions => Catalog.PotionIds.ToArray(),
            LibrarySection.Relics => Catalog.Relics.Keys.ToArray(), _ => []
        };
        Page = 0; Select(_entries.FirstOrDefault() ?? "");
    }
    internal void Select(string id)
    {
        if (_entries.Length > 0 && !_entries.Contains(id)) return;
        SelectedId = id;
        Moves = Section == LibrarySection.Enemies && id.Length > 0
            ? Enumerable.Range(0, EncounterCatalog.Enemies[id].MoveCycle).Select(move => GameSession.PreviewEnemy(id, Act, move)).ToArray() : [];
    }
    internal void TurnPage(int change)
    {
        Page = Math.Clamp(Page + change, 0, Pages - 1);
        if (!Visible.Contains(SelectedId)) Select(Visible.FirstOrDefault() ?? "");
    }
}
