using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;
using Spire.Core;

namespace Spire.App;

public sealed partial class GameForm
{
    private readonly Localization _loc = new();
    private bool _settings { get => _interaction.Has(PlayOverlay.Settings); set => _interaction.Show(PlayOverlay.Settings, value); }
    private bool _glossary { get => _interaction.Has(PlayOverlay.Glossary); set => _interaction.Show(PlayOverlay.Glossary, value); }
    private string SettingsPath => Path.Combine(AppContext.BaseDirectory, "userdata", "settings.json");
    private static (string Key, string Short, string Help, Color Light, Color Dark)[] Terms => CombatTerms.All;
    private int _glossaryPage;
    private string _fullRule = "";

    private void ShowFullRule(string text) { _fullRule = text; _interaction.Show(PlayOverlay.RuleDetail); }
    private void DrawFullRule(Graphics g)
    {
        Scrim(g);
        Art.Panel(g, new(133, 95, 1014, 644), Color.FromArgb(253, 16, 35, 39), Art.Gold, 14);
        Label(g, "FULL RULES", 175, 117, 740, 40, 27, Art.Gold, true, true);
        RichAt(g, _fullRule, new(175, 181, 930, 467), 20);
        Button(g, new(508, 669, 264, 44), "BACK", () => _interaction.Show(PlayOverlay.RuleDetail, false), size: 14);
    }

    private string CardFaceRule(CardInstance card, RectangleF cardArea)
    {
        string rule = _loc.T(Catalog.Describe(card));
        if (card.Id == "sovereign_blade") return _loc.Chinese
            ? $"造成{10 + card.PersistentBonus}点伤害。\n保留。右键查看完整规则。"
            : $"Deal {10 + card.PersistentBonus} damage.\nRetain. Right-click for full rules.";
        int limit = (int)((cardArea.Width * .86f) / (_loc.Chinese ? 11 : 6) * Math.Max(1, (int)(cardArea.Height * .30f / 16))) - (_loc.Chinese ? 17 : 38);
        limit = Math.Max(_loc.Chinese ? 18 : 30, limit);
        if (rule.Length <= limit) return rule;
        int end = rule.LastIndexOf(_loc.Chinese ? '。' : '.', Math.Min(limit, rule.Length - 1));
        if (end < limit / 3) end = rule.LastIndexOf(_loc.Chinese ? '，' : ' ', Math.Min(limit, rule.Length - 1));
        if (end < 0) end = limit;
        return rule[..(end + 1)] + "…\n" + _loc.T("Right-click for full rules.");
    }

    private void ChangeLanguage(string language)
    {
        _loc.Set(language);
        _seed.AccessibleName = _loc.T("Expedition seed");
        if (!_previewMode)
        {
            try { _loc.Save(SettingsPath); Toast("Language saved. Your current expedition is unchanged."); }
            catch (Exception error) { Toast("Could not save settings: " + error.Message, 7); }
        }
        Invalidate();
    }

    private void DrawSettings(Graphics g)
    {
        Scrim(g);
        Art.Panel(g, new(330, 172, 620, 450), Color.FromArgb(250, 18, 38, 42), Art.Gold, 15);
        Label(g, "APPEARANCE & LANGUAGE", 365, 200, 550, 28, 12, Art.Gold, true, align: StringAlignment.Center);
        Label(g, "SETTINGS", 365, 239, 550, 58, 32, Art.Paper, true, align: StringAlignment.Center);
        Label(g, "LANGUAGE", 382, 315, 520, 30, 16, Art.Gold, true);
        Button(g, new(383, 363, 244, 65), "English", () => ChangeLanguage("en"), primary: !_loc.Chinese);
        Button(g, new(645, 363, 244, 65), "简体中文", () => ChangeLanguage("zh-CN"), primary: _loc.Chinese);
        Label(g, "Language changes apply immediately.", 365, 451, 550, 36, 16, Art.Paper, align: StringAlignment.Center);
        Button(g, new(510, 536, 260, 49), "BACK", () => _settings = false, size: 15);
    }

    private void RichAt(Graphics g, string source, RectangleF rect, float size = 14, Color? color = null,
        bool dark = false, StringAlignment align = StringAlignment.Near)
        => _text.Draw(g, _loc, source, rect, size, color, dark, align, _previewMode);
    private void DrawStatusBadges(Graphics g, RectangleF area, params (string Key, int Value)[] statuses)
    {
        var shown = statuses.Where(s => s.Value != 0).ToArray();
        float x = area.X;
        foreach (var status in shown)
        {
            int term = Array.FindIndex(Terms, t => t.Key == status.Key); if (term < 0) continue;
            string label = (_loc.Chinese ? _loc.T(status.Key) : Terms[term].Short) + " " + status.Value;
            float width = Math.Min(area.Width / Math.Max(1, shown.Length) - 3, g.MeasureString(label, FontOf(10, true)).Width + 12);
            var chip = new RectangleF(x, area.Y, width, area.Height);
            Art.Panel(g, chip, Color.FromArgb(245, 26, 36, 39), Terms[term].Light, 4);
            Label(g, label, x, area.Y, width, area.Height, 10, Terms[term].Light, true, align: StringAlignment.Center);
            _hits.Add(new(chip, null, false, Terms[term].Help));
            x += width + 3;
        }
    }

    private string CardTip(CardInstance card)
    {
        string description = Catalog.Describe(card);
        string bonus = card.PersistentBonus == 0 ? "" : "\n" + _loc.T("Instance bonus") + " +" + card.PersistentBonus;
        string restriction = Catalog.Keywords(card).HasFlag(CardKeyword.MultiplayerOnly) ? "\n" + _loc.T("Catalogue entry: requires multiplayer allies.") : "";
        string keywords = string.Join(", ", Enum.GetValues<CardKeyword>().Where(k => k != CardKeyword.None && Catalog.Keywords(card).HasFlag(k)).Select(k => _loc.T(k.ToString())));
        return _loc.T(Catalog.CardName(card)) + bonus + restriction + "\n" + _loc.T(description) + (keywords.Length == 0 ? "" : "\n" + keywords) + "\n" + string.Join("\n", Terms.Where(t => description.Contains(t.Key, StringComparison.OrdinalIgnoreCase)).Select(t => _loc.T(t.Help)));
    }

    private void DrawGlossary(Graphics g)
    {
        Scrim(g);
        Art.Panel(g, new(220, 100, 840, 650), Color.FromArgb(250, 19, 39, 43), Art.Gold, 15);
        Label(g, "SHARED COMBAT TERMS", 260, 125, 760, 45, 26, Art.Paper, true, align: StringAlignment.Center);
        int pages = (Terms.Length + 7) / 8; _glossaryPage = Math.Clamp(_glossaryPage, 0, pages - 1);
        for (int i = 0; i < Math.Min(8, Terms.Length - _glossaryPage * 8); i++)
            RichAt(g, Terms[_glossaryPage * 8 + i].Help, new(267, 187 + i * 57, 748, 49), 16);
        Button(g, new(264, 680, 160, 42), "PREVIOUS", () => _glossaryPage--, _glossaryPage > 0, size: 12);
        Button(g, new(510, 680, 260, 42), "BACK", () => _glossary = false, size: 14);
        Button(g, new(840, 680, 160, 42), "NEXT", () => _glossaryPage++, _glossaryPage + 1 < pages, size: 12);
    }
}
