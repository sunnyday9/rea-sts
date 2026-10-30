using Spire.Core;

namespace Spire.App;

public sealed partial class GameForm
{
    private string _chosenCharacter = "ironclad";
    private CardChoice? _visibleChoice;
    private readonly List<int> _chosenCards = [];
    private int _choicePage;

    private void DrawCharacterSelection(Graphics g)
    {
        Scrim(g);
        Art.Panel(g, new(44, 88, 1192, 650), Color.FromArgb(252, 16, 35, 39), Art.Gold, 14);
        Label(g, "CHOOSE YOUR CHARACTER", 77, 106, 980, 45, 28, Art.Paper, true, true);
        Button(g, new(1111, 109, 90, 40), "BACK", () => _interaction.Show(PlayOverlay.CharacterSelect, false), size: 12);
        int index = 0;
        foreach (CharacterDefinition character in Characters.All.Values)
        {
            var rect = new RectangleF(77 + index++ * 229, 173, 213, 264);
            bool selected = _chosenCharacter == character.Id;
            Art.Panel(g, rect, selected ? Color.FromArgb(46, 70, 68) : Color.FromArgb(22, 43, 46), selected ? Art.Gold : Color.FromArgb(75, Art.Gold), 9);
            Art.Character(g, new(rect.X + 43, rect.Y + 14, 127, 186), character.Id, 0, 0);
            Label(g, character.Name, rect.X + 10, rect.Y + 201, rect.Width - 20, 29, 21, Art.Paper, true, true, StringAlignment.Center);
            Label(g, "HP " + character.StartingHp, rect.X + 10, rect.Y + 233, rect.Width - 20, 23, 13, Art.Gold, true, align: StringAlignment.Center);
            _hits.Add(new(rect, () => { _chosenCharacter = character.Id; }, true, character.Description, "character:" + character.Id));
        }
        CharacterDefinition chosen = Characters.Get(_chosenCharacter);
        Label(g, chosen.Name, 87, 459, 330, 43, 29, Art.Gold, true, true);
        RichAt(g, chosen.Description, new(87, 515, 441, 54), 18);
        RelicDefinition relic = Catalog.Relics[chosen.StartingRelic];
        Label(g, "STARTING RELIC", 579, 466, 590, 25, 12, Art.Gold, true);
        Label(g, relic.Name, 579, 498, 590, 31, 20, Art.Paper, true);
        RichAt(g, relic.Description, new(579, 537, 590, 63), 16);
        string deck = string.Join("  ·  ", chosen.StartingDeck.GroupBy(id => id).Select(group => group.Count() + " × " + _loc.T(Catalog.GetCard(group.Key).Name)));
        TextAt(g, deck, new(87, 587, 441, 54), 14, Color.FromArgb(185, 205, 188));
        Button(g, new(87, 661, 236, 46), "VIEW CHARACTER CARDS", () => { _reference.SetSection(LibrarySection.Cards); _library.SetCharacter(_chosenCharacter); _library.SetFilter(CardLibraryFilter.All); OpenLibrary(); }, size: 12);
        Button(g, new(854, 657, 338, 51), "BEGIN EXPEDITION", BeginCharacterRun, primary: true, tag: "begin-character");
        Label(g, "SEED " + _seed.Text, 377, 663, 410, 38, 14, Art.Gold, align: StringAlignment.Center);
    }

    private List<CardInstance> VisibleChoicePile(CardChoice choice) => choice.Zone switch
    {
        CardChoiceZone.Draw => Battle!.DrawPile,
        CardChoiceZone.Discard => Battle!.Discard,
        CardChoiceZone.Exhaust => Battle!.Exhaust,
        CardChoiceZone.Offered => choice.Offered,
        _ => Battle!.Hand
    };

    private void ObserveChoice(CardChoice choice)
    {
        if (ReferenceEquals(choice, _visibleChoice)) return;
        _visibleChoice = choice; _chosenCards.Clear(); _choicePage = 0;
    }

    private void ToggleChoice(int index)
    {
        if (Battle?.Choice is not { } choice || !choice.AllowedIndices.Contains(index)) return;
        ObserveChoice(choice);
        if (_chosenCards.Remove(index)) return;
        if (choice.Maximum == 1) _chosenCards.Clear();
        if (_chosenCards.Count < choice.Maximum) _chosenCards.Add(index);
    }

    private void ConfirmCombatChoice()
    {
        if (Battle?.Choice is not { } choice) return;
        ObserveChoice(choice);
        if (_chosenCards.Count < choice.Minimum || _chosenCards.Count > choice.Maximum) return;
        int[] indices = _chosenCards.ToArray();
        Apply(() => _game!.ChooseCards(indices));
    }

    private void HandleChoiceKey(KeyEventArgs e)
    {
        CardChoice choice = Battle!.Choice!; ObserveChoice(choice);
        int index = e.KeyCode is >= Keys.D1 and <= Keys.D8 ? e.KeyCode - Keys.D1
            : e.KeyCode is >= Keys.NumPad1 and <= Keys.NumPad8 ? e.KeyCode - Keys.NumPad1 : -1;
        if (index >= 0 && _choicePage * 8 + index < choice.AllowedIndices.Count) ToggleChoice(choice.AllowedIndices[_choicePage * 8 + index]);
        if (e.KeyCode == Keys.Enter) ConfirmCombatChoice();
        if (e.KeyCode == Keys.Right) _choicePage = Math.Min(_choicePage + 1, (choice.AllowedIndices.Count - 1) / 8);
        if (e.KeyCode == Keys.Left) _choicePage = Math.Max(0, _choicePage - 1);
        e.Handled = true;
    }

    private void DrawCombatChoice(Graphics g)
    {
        CardChoice choice = Battle!.Choice!; ObserveChoice(choice);
        Scrim(g);
        Art.Panel(g, new(91, 87, 1098, 652), Color.FromArgb(253, 16, 35, 39), Art.Gold, 14);
        Label(g, Catalog.CardName(new(choice.SourceId, choice.Upgraded)), 126, 105, 794, 42, 26, Art.Paper, true, true);
        Button(g, new(1020, 111, 131, 38), "PAUSE", () => _pause = true, size: 12);
        string verb = _loc.T(choice.Action switch
        {
            CardChoiceAction.Discard => "Choose cards to discard", CardChoiceAction.Exhaust => "Choose cards to exhaust",
            CardChoiceAction.ReturnToHand => "Choose cards to add to your hand", CardChoiceAction.PutOnTop => "Choose cards to put on top",
            CardChoiceAction.Retain => "Choose cards to retain", CardChoiceAction.Upgrade => "Choose cards to upgrade",
            CardChoiceAction.Duplicate => "Choose cards to copy", CardChoiceAction.Transform => "Choose cards to transform",
            CardChoiceAction.GiveSly => "Choose cards to give Sly", CardChoiceAction.Nightmare => "Choose a card to copy next turn",
            CardChoiceAction.AutoPlay => "Choose cards to play automatically", CardChoiceAction.GiveEthereal => "Choose cards to give Ethereal",
            _ => "Choose a card to replay"
        });
        Label(g, verb + " · " + _loc.T(choice.Zone.ToString() + " pile"), 127, 154, 1000, 30, 16, Art.Gold, true);
        Label(g, _loc.T("Selected") + " " + _chosenCards.Count + " / " + choice.Minimum + "–" + choice.Maximum, 127, 188, 1000, 27, 14);
        List<CardInstance> pile = VisibleChoicePile(choice);
        int pages = Math.Max(1, (choice.AllowedIndices.Count + 7) / 8);
        _choicePage = Math.Clamp(_choicePage, 0, pages - 1);
        for (int visible = 0; visible < 8; visible++)
        {
            int offset = _choicePage * 8 + visible; if (offset >= choice.AllowedIndices.Count) break;
            int index = choice.AllowedIndices[offset]; if (index >= pile.Count) continue;
            var rect = new RectangleF(178 + visible % 4 * 237, 229 + visible / 4 * 213, 191, 192);
            // Compact cards keep dense selectors readable; the full rule is a tooltip.
            DrawCard(g, pile[index], rect, selected: _chosenCards.Contains(index), printed: true, compact: true, number: visible + 1, compactHint: _chosenCards.Contains(index) ? "SELECTED" : "SELECT");
            _hits.Add(new(rect, () => ToggleChoice(index), true, CardTip(pile[index]), "choice:" + index));
        }
        Button(g, new(126, 677, 125, 38), "PREVIOUS", () => _choicePage--, _choicePage > 0, size: 11);
        Label(g, (_choicePage + 1) + " / " + pages, 259, 677, 132, 38, 13, Art.Gold, align: StringAlignment.Center);
        Button(g, new(399, 677, 125, 38), "NEXT", () => _choicePage++, _choicePage + 1 < pages, size: 11);
        Button(g, new(796, 673, 356, 46), "CONFIRM SELECTION  [ENTER]", ConfirmCombatChoice,
            _chosenCards.Count >= choice.Minimum && _chosenCards.Count <= choice.Maximum, primary: true, size: 13, tag: "confirm-choice");
    }

    private void DrawCharacterResources(Graphics g, BattleState battle)
    {
        if (battle.Character is not { } character) return;
        if (_game!.Character.Id == "regent" || character.Stars > 0)
        {
            Art.Panel(g, new(70, 207, 283, 37), Color.FromArgb(44, 30, 66), Art.Gold, 7);
            Label(g, _loc.T("Stars") + "  " + character.Stars, 85, 210, 250, 30, 20, Art.Gold, true);
        }
        if (_game.Character.Id == "necrobinder" || character.OstyMaxHp > 0)
        {
            Art.Emblem(g, "soul", new(81, 322, 70, 90), Color.FromArgb(157, 230, 212));
            Label(g, "OSTY", 69, 416, 105, 25, 13, Art.Teal, true, align: StringAlignment.Center);
            Label(g, character.OstyHp + " / " + character.OstyMaxHp, 69, 441, 105, 27, 14, Art.Paper, true, align: StringAlignment.Center);
            _hits.Add(new(new(69, 320, 106, 148), null, false, "Osty absorbs enemy attack damage after your Block. Summon restores and increases its HP."));
        }
        if (_game.Character.Id == "defect" || character.OrbSlots > 0)
        {
            Label(g, _loc.T("Focus") + " " + character.Focus + "  ·  " + _loc.T("Orb slots") + " " + character.OrbSlots, 70, _game.Character.Id == "regent" ? 252 : 207, 300, 26, 14, Color.LightSkyBlue, true);
            for (int i = 0; i < character.Orbs.Count; i++)
            {
                OrbState orb = character.Orbs[i]; float x = 410 + i * 48;
                Color color = orb.Kind switch { OrbKind.Lightning => Color.Gold, OrbKind.Frost => Color.LightSkyBlue, OrbKind.Dark => Color.MediumPurple, OrbKind.Plasma => Color.LightCoral, _ => Color.LightGreen };
                Art.Ellipse(g, Color.FromArgb(44, color), x, 205, 32, 32);
                using var pen = new Pen(color, 2); g.DrawEllipse(pen, x, 205, 32, 32);
                Label(g, orb.Kind is OrbKind.Dark or OrbKind.Glass ? orb.Charge.ToString() : (i + 1).ToString(), x, 207, 32, 27, 14, color, true, align: StringAlignment.Center);
                _hits.Add(new(new(x - 3, 200, 40, 42), null, false, _loc.T(orb.Kind.ToString()) + " · " + _loc.T("Front Orb evokes first. Orbs activate at the end of your turn; Plasma at the start.")));
            }
        }
        if (character.PlayerDoom > 0) DrawStatusBadges(g, new(70, 277, 130, 27), ("Doom", character.PlayerDoom));
    }
}
