using Spire.Core;

namespace Spire.App;

public sealed partial class GameForm
{
    private readonly ReferenceLibrary _reference = new();

    private void DrawLibraryTabs(Graphics g)
    {
        LibrarySection[] sections = Enum.GetValues<LibrarySection>();
        for (int i = 0; i < sections.Length; i++)
        {
            LibrarySection section = sections[i];
            Button(g, new(76 + i * 141, 153, 131, 35), section.ToString(), () => _reference.SetSection(section),
                primary: _reference.Section == section, size: 13, tag: "library-tab:" + section);
        }
    }

    private void DrawReferenceLibrary(Graphics g)
    {
        if (_reference.Section == LibrarySection.Enemies)
        {
            for (int act = 1; act <= 3; act++)
            {
                int chosen = act;
                Button(g, new(76 + (act - 1) * 94, 203, 85, 34), "ACT " + act, () => _reference.SetAct(chosen), primary: act == _reference.Act, size: 12, tag: "enemy-act:" + act);
            }
            NodeKind[] kinds = [NodeKind.Combat, NodeKind.Elite, NodeKind.Boss];
            for (int i = 0; i < kinds.Length; i++)
            {
                NodeKind kind = kinds[i]; string label = kind == NodeKind.Combat ? "Normal" : kind.ToString();
                Button(g, new(368 + i * 94, 203, 85, 34), label, () => _reference.SetKind(kind), primary: kind == _reference.Kind, size: 12, tag: "enemy-kind:" + kind);
            }
        }
        else Label(g, _reference.Section == LibrarySection.Potions ? "POTION COLLECTION" : "RELIC COLLECTION", 79, 203, 555, 34, 15, Art.Gold, true);

        var visible = _reference.Visible;
        for (int i = 0; i < visible.Count; i++)
        {
            string id = visible[i]; var rect = new RectangleF(76 + i % 2 * 284, 253 + i / 2 * 96, 270, 84);
            bool enemy = _reference.Section == LibrarySection.Enemies, potion = _reference.Section == LibrarySection.Potions;
            Art.Panel(g, rect, _reference.SelectedId == id ? Color.FromArgb(47, 75, 68) : Color.FromArgb(26, 47, 49), _reference.SelectedId == id ? Art.Gold : Color.FromArgb(90, Art.Gold), 8);
            string name;
            if (enemy)
            {
                EnemyDefinition definition = EncounterCatalog.Enemies[id]; name = definition.Name;
                Art.Monster(g, new(rect.X + 7, rect.Y + 4, 71, 69), definition.ArtKey + " " + id, 0, false);
                Label(g, "HP " + definition.HealthInAct(_reference.Act), rect.X + 91, rect.Y + 49, 167, 23, 12, Art.Gold);
            }
            else
            {
                name = potion ? Catalog.PotionName(id) : Catalog.Relics[id].Name;
                Art.Emblem(g, potion ? "potion:" + id : id, new(rect.X + 14, rect.Y + 9, 59, 63), Art.Gold);
                Label(g, potion ? "Potion" : "Relic", rect.X + 91, rect.Y + 50, 166, 23, 11, Art.Gold);
            }
            TextAt(g, name, new(rect.X + 91, rect.Y + 9, 167, 39), 14, Art.Paper, true, true);
            _hits.Add(new(rect, () => _reference.Select(id), true, "", "reference:" + id));
        }
        if (_reference.SelectedId.Length > 0)
        {
            if (_reference.Section == LibrarySection.Enemies) DrawEnemyReference(g);
            else DrawItemReference(g);
        }
        Button(g, new(80, 679, 122, 36), "PREVIOUS", () => _reference.TurnPage(-1), _reference.Page > 0, size: 11);
        Label(g, $"{_reference.Count} ENTRIES  /  PAGE {_reference.Page + 1} OF {_reference.Pages}", 211, 679, 283, 36, 12, Art.Gold, true, align: StringAlignment.Center);
        Button(g, new(506, 679, 122, 36), "NEXT", () => _reference.TurnPage(1), _reference.Page + 1 < _reference.Pages, size: 11, tag: "reference-next");
        Label(g, "Reference only. Browsing does not change your expedition.", 682, 681, 513, 36, 12, Color.FromArgb(173, 193, 177), align: StringAlignment.Center);
    }

    private void DrawEnemyReference(Graphics g)
    {
        EnemyDefinition enemy = EncounterCatalog.Enemies[_reference.SelectedId];
        Label(g, enemy.Name, 683, 215, 513, 46, 25, Art.Paper, true, true, StringAlignment.Center);
        string kind = _reference.Kind == NodeKind.Combat ? "Normal" : _reference.Kind.ToString();
        Label(g, _loc.T("ACT " + _reference.Act) + " · " + _loc.T(kind) + " · HP " + enemy.HealthInAct(_reference.Act), 683, 267, 513, 29, 15, Art.Gold, true, align: StringAlignment.Center);
        Art.Monster(g, new(959, 314, 207, 207), enemy.ArtKey + " " + enemy.Id, 0, false);
        Label(g, "BASE MOVE CYCLE", 687, 316, 264, 29, 12, Art.Gold, true);
        for (int i = 0; i < _reference.Moves.Count; i++)
        {
            EnemyState move = _reference.Moves[i];
            string text = (i + 1) + ". " + _loc.T(move.IntentText);
            if (move.IntentDamage > 0) text += "  " + move.IntentDamage + (move.IntentHits > 1 ? " × " + move.IntentHits : "");
            if (move.IntentBlock > 0) text += "  +" + move.IntentBlock + " " + _loc.T("Block");
            RichAt(g, text, new(687, 358 + i * 38, 264, 35), 13);
        }
        Label(g, "ENCOUNTER GROUPS", 967, 532, 220, 27, 11, Art.Gold, true, align: StringAlignment.Center);
        var groups = EncounterCatalog.Encounters(_reference.Act, _reference.Kind).Where(group => group.Contains(enemy.Id));
        string formation = string.Join("\n", groups.Select(group => string.Join(" + ", group.GroupBy(id => id).Select(ids => _loc.T(EncounterCatalog.Enemies[ids.Key].Name) + (ids.Count() > 1 ? " × " + ids.Count() : "")))));
        RichAt(g, formation, new(967, 568, 220, 70), 13, align: StringAlignment.Center);
        Label(g, "Base values before buffs and debuffs.", 685, 607, 264, 25, 11, Color.FromArgb(173, 193, 177));
        if (enemy.SummonId is string summon)
            Label(g, "Can summon: " + EncounterCatalog.Enemies[summon].Name, 685, 635, 513, 28, 13, Art.Gold);
    }

    private void DrawItemReference(Graphics g)
    {
        string id = _reference.SelectedId; bool potion = _reference.Section == LibrarySection.Potions;
        string name = potion ? Catalog.PotionName(id) : Catalog.Relics[id].Name;
        string description = potion ? Catalog.PotionDescription(id) : Catalog.Relics[id].Description;
        Label(g, name, 681, 218, 514, 48, 27, Art.Paper, true, true, StringAlignment.Center);
        Art.Ellipse(g, Color.FromArgb(25, Art.Gold), 838, 291, 205, 205);
        Art.Emblem(g, potion ? "potion:" + id : id, new(863, 306, 156, 171), Art.Gold);
        RichAt(g, description, new(701, 517, 475, 77), 20, align: StringAlignment.Center);
        if (potion)
        {
            Label(g, Catalog.PotionTarget(id) == CardTarget.Enemy ? "Target: one living enemy" : "Target: yourself", 701, 604, 475, 25, 14, Art.Gold, align: StringAlignment.Center);
            Label(g, id == "heal" ? "Use in or out of combat." : "Use only in combat.", 701, 637, 475, 25, 13, Art.Paper, align: StringAlignment.Center);
        }
        else Label(g, "Relics apply automatically once acquired.", 701, 611, 475, 42, 14, Art.Gold, align: StringAlignment.Center);
    }
}
