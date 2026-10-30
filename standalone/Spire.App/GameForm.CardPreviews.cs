using Spire.Core;

namespace Spire.App;

public sealed partial class GameForm
{
    private readonly CardLibrary _library = new();
    private readonly CampUpgradePreview _upgradePreview = new();
    private void OpenLibrary() => _interaction.Show(PlayOverlay.Library);

    private void DrawLibrary(Graphics g)
    {
        Scrim(g);
        Art.Panel(g, new(44, 88, 1192, 650), Color.FromArgb(252, 16, 35, 39), Art.Gold, 14);
        Label(g, "LIBRARIES", 76, 106, 900, 38, 28, Art.Paper, true, true);
        Button(g, new(1122, 106, 80, 37), "CLOSE", () => _interaction.Show(PlayOverlay.Library, false), size: 11);
        DrawLibraryTabs(g);
        if (_reference.Section != LibrarySection.Cards) { DrawReferenceLibrary(g); return; }
        CardLibraryFilter[] filters = Enum.GetValues<CardLibraryFilter>();
        for (int i = 0; i < filters.Length; i++)
        {
            CardLibraryFilter filter = filters[i];
            Button(g, new(76 + i * 116, 203, 106, 34), filter.ToString(), () => _library.SetFilter(filter), primary: _library.Filter == filter, size: 12);
        }
        string[] owners = ["all", "ironclad", "silent", "regent", "necrobinder", "defect", "colorless"];
        for (int i = 0; i < owners.Length; i++)
        {
            string owner = owners[i];
            Button(g, new(76 + i * 80, 246, 73, 32), owner == "all" ? "All" : owner == "colorless" ? "Colorless" : Characters.Get(owner).Name,
                () => _library.SetCharacter(owner), primary: _library.CharacterId == owner, size: 10, tag: "library-owner:" + owner);
        }
        Label(g, "BASE / UPGRADED", 672, 203, 510, 34, 14, Art.Gold, true, align: StringAlignment.Center);
        var visible = _library.Visible;
        for (int i = 0; i < visible.Count; i++)
        {
            CardDefinition card = visible[i];
            var rect = new RectangleF(80 + i % 4 * 143, 291 + i / 4 * 185, 130, 172);
            DrawCard(g, new(card.Id), rect, selected: _library.SelectedId == card.Id, printed: true, compact: true);
            _hits.Add(new(rect, () => _library.Select(card.Id), true, CardTip(new(card.Id)), "library:" + card.Id));
        }
        CardInstance before = new(_library.SelectedId);
        CardInstance after = new(_library.SelectedId, Catalog.CanUpgrade(before));
        DrawComparison(g, before, after, new(672, 248, 510, 370));
        Button(g, new(686, 631, 482, 36), "READ FULL RULES", () => ShowFullRule(_loc.T(Catalog.CardName(before)) + "\n" + _loc.T("CURRENT CARD") + "\n" + _loc.T(Catalog.Describe(before)) + "\n\n" + _loc.T("AFTER UPGRADE") + "\n" + _loc.T(Catalog.Describe(after))), size: 12, tag: "full-card-rules");
        Button(g, new(80, 679, 122, 36), "PREVIOUS", () => _library.TurnPage(-1), _library.Page > 0, size: 11);
        Label(g, $"{_library.Count} CARDS  /  PAGE {_library.Page + 1} OF {_library.Pages}", 211, 679, 283, 36, 12, Art.Gold, true, align: StringAlignment.Center);
        Button(g, new(506, 679, 122, 36), "NEXT", () => _library.TurnPage(1), _library.Page + 1 < _library.Pages, size: 11);
    }

    private void DrawComparison(Graphics g, CardInstance before, CardInstance after, RectangleF area)
    {
        float width = (area.Width - 30) / 2;
        Label(g, "CURRENT CARD", area.X, area.Y, width, 28, 13, Art.Paper, true, align: StringAlignment.Center);
        bool canUpgrade = Catalog.CanUpgrade(before);
        Label(g, canUpgrade ? "AFTER UPGRADE" : "NO UPGRADE", area.X + width + 30, area.Y, width, 28, 13, Art.Gold, true, align: StringAlignment.Center);
        DrawCard(g, before, new(area.X, area.Y + 38, width, area.Height - 38), printed: true);
        DrawCard(g, after, new(area.X + width + 30, area.Y + 38, width, area.Height - 38), playable: canUpgrade, printed: true);
        _hits.Add(new(new(area.X, area.Y + 38, width, area.Height - 38), null, false, CardTip(before)));
        _hits.Add(new(new(area.X + width + 30, area.Y + 38, width, area.Height - 38), null, false, CardTip(after)));
    }

    private void PreviewCampUpgrade(int index)
    {
        if (_game is not null && _upgradePreview.Choose(_game, index)) _interaction.Show(PlayOverlay.UpgradePreview);
    }

    private void DrawUpgradePreview(Graphics g)
    {
        if (_game is null || _upgradePreview.Before is not CardInstance before || _upgradePreview.After is not CardInstance after)
        { _interaction.Show(PlayOverlay.UpgradePreview, false); return; }
        Scrim(g);
        Art.Panel(g, new(241, 91, 798, 651), Color.FromArgb(252, 16, 35, 39), Art.Gold, 15);
        Label(g, "UPGRADE PREVIEW", 280, 114, 720, 42, 28, Art.Paper, true, true, StringAlignment.Center);
        Label(g, "Compare first. Confirm to spend this campfire's upgrade choice.", 279, 164, 720, 34, 14, Art.Gold, align: StringAlignment.Center);
        DrawComparison(g, before, after, new(367, 212, 546, 389));
        Button(g, new(333, 655, 274, 51), "CHOOSE ANOTHER CARD", () => _interaction.Show(PlayOverlay.UpgradePreview, false), size: 13);
        Button(g, new(630, 655, 318, 51), "CONFIRM UPGRADE", () =>
        {
            Apply(() => _upgradePreview.Confirm(_game));
            if (State.Screen != GameScreen.Rest) _deckMode = null;
        }, _upgradePreview.CanConfirm(_game), primary: true, size: 14, tag: "confirm-upgrade");
    }
}
