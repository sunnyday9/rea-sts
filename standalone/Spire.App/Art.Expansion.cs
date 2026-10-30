using Spire.Core;

namespace Spire.App;

internal static partial class Art
{
    // Authored procedural symbols: owner and effect family are visible even for
    // cards that share a cost/type. Stable details distinguish cards in a family.
    private static bool ExpansionEmblem(Graphics g, string id, Color accent)
    {
        string owner;
        CardKind kind = CardKind.Skill;
        if (Catalog.Cards.TryGetValue(id, out var card)) { owner = card.CharacterId; kind = card.Kind; }
        else if (Catalog.Relics.TryGetValue(id, out var relic)) owner = relic.CharacterId;
        else return false;
        if (owner == "ironclad" || owner == "shared") return false;
        uint mark = 2166136261;
        foreach (char c in id) mark = (mark ^ c) * 16777619;
        Color color = owner switch { "silent" => Color.FromArgb(149, 217, 125), "defect" => Color.FromArgb(139, 213, 243), "regent" => Color.FromArgb(238, 191, 246), "necrobinder" => Color.FromArgb(146, 226, 207), _ => Paper };
        if (id.Contains("defend") || id.Contains("guard") || id.Contains("protect")) Shield(g, new(20, 10, 63, 79), color);
        else if (owner == "defect")
        {
            Ellipse(g, color, 17, 14, 66, 66); Ellipse(g, Ink, 25, 22, 50, 50);
            if (id.Contains("cold") || id.Contains("frost") || id.Contains("glacier"))
                for (int i = 0; i < 3; i++) { var save = g.Save(); g.TranslateTransform(50, 47); g.RotateTransform(i * 60); Line(g, color, 5, new(-29, 0), new(29, 0)); g.Restore(save); }
            else if (id.Contains("dark") || id.Contains("doom")) Ellipse(g, Color.MediumPurple, 33, 30, 34, 34);
            else if (id.Contains("focus") || id.Contains("defrag")) { Star(g, 50, 47, 25, Gold, 6); Ellipse(g, Ink, 43, 40, 14, 14); }
            else Bolt(g, Gold);
        }
        else if (owner == "regent")
        {
            if (kind == CardKind.Attack || id.Contains("blade") || id.Contains("fencing")) { Sword(g, new(22, 6, 53, 87), .12f); Star(g, 77, 25, 16, Gold); }
            else { Star(g, 50, 46, 38, color, 4 + (int)(mark % 3)); Ellipse(g, Gold, 40, 36, 20, 20); }
        }
        else if (owner == "necrobinder")
        {
            if (id.Contains("soul") || id.Contains("spirit") || id.Contains("haunt"))
            { Drop(g, 50, 4, 43, color); Ellipse(g, Ink, 35, 44, 9, 14); Ellipse(g, Ink, 56, 44, 9, 14); }
            else
            { Ellipse(g, color, 21, 8, 58, 65); Panel(g, new(31, 61, 38, 26), color, null, 4); Ellipse(g, Ink, 29, 28, 17, 20); Ellipse(g, Ink, 53, 28, 17, 20); for (int i = 0; i < 3; i++) Line(g, Ink, 3, new(39 + i * 10, 69), new(39 + i * 10, 87)); }
        }
        else if (owner == "silent")
        {
            if (id.Contains("poison") || id.Contains("toxic") || id.Contains("venom") || id.Contains("fumes")) { Drop(g, 50, 3, 48, color); Ellipse(g, Ink, 35, 42, 10, 11); Ellipse(g, Ink, 56, 42, 10, 11); }
            else if (kind == CardKind.Attack || id.Contains("shiv") || id.Contains("blade"))
            { Sword(g, new(7, 6, 40, 82), -.22f); Sword(g, new(52, 6, 40, 82), .22f); }
            else { Panel(g, new(14, 17, 47, 65), color, Gold, 5); Panel(g, new(40, 8, 47, 65), Ink, color, 5); Star(g, 64, 40, 16, color, 4); }
        }
        else { Star(g, 50, 45, 38, color, 4 + (int)(mark % 4)); Ellipse(g, Ink, 35, 30, 30, 30); }
        for (int i = 0; i < 6; i++) if ((mark & (1u << i)) != 0) Ellipse(g, Gold, 10 + i * 14, 90, 5, 5);
        return true;
    }
}
