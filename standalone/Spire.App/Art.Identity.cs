using System.Drawing.Drawing2D;

namespace Spire.App;

internal static partial class Art
{
    internal static Color CardAccent(string id, string kind) => id switch
    {
        "bash" or "thunderclap" or "shockwave" or "clothesline" or "disarm" => Color.FromArgb(114, 61, 126),
        "anger" or "wild_strike" or "hemokinesis" or "feed" or "rupture" or "offering" => Color.FromArgb(151, 42, 59),
        "inflame" or "combust" or "immolate" or "flame_barrier" or "burning_pact" => Color.FromArgb(158, 82, 27),
        "wound" or "burn" or "dazed" => Color.FromArgb(85, 83, 78),
        _ => kind switch { "Skill" => Color.FromArgb(33, 102, 110), "Power" => Color.FromArgb(97, 67, 137), _ => Color.FromArgb(141, 54, 36) }
    };

    private static void Star(Graphics g, float x, float y, float radius, Color color, int points = 5)
    {
        var polygon = Enumerable.Range(0, points * 2).Select(i =>
        {
            double a = Math.PI * i / points - Math.PI / 2;
            float r = i % 2 == 0 ? radius : radius * .43f;
            return new PointF(x + (float)Math.Cos(a) * r, y + (float)Math.Sin(a) * r);
        }).ToArray();
        Poly(g, color, polygon);
    }
    private static void Drop(Graphics g, float x, float y, float size, Color color)
    {
        Poly(g, color, new(x, y), new(x - size * .55f, y + size), new(x + size * .55f, y + size));
        Ellipse(g, color, x - size * .55f, y + size * .5f, size * 1.1f, size * 1.1f);
        Line(g, Color.FromArgb(160, Paper), 2, new(x - size * .15f, y + size * .6f), new(x - size * .3f, y + size));
    }
    private static void Bolt(Graphics g, Color color)
        => Poly(g, color, new(59, 3), new(20, 53), new(45, 51), new(33, 94), new(81, 34), new(55, 38));

    private static bool DistinctEmblem(Graphics g, string key, RectangleF r, Color accent)
    {
        var transform = g.Save(); g.TranslateTransform(r.X, r.Y); g.ScaleTransform(r.Width / 100, r.Height / 100);
        Color silver = Color.FromArgb(184, 216, 211), blood = Color.FromArgb(220, 103, 88);
        if (key.StartsWith("potion:"))
        {
            string type = key[7..];
            Color liquid = type switch { "heal" => blood, "fire" => Color.Orange, "strength" => Color.Coral, "block" => Color.SkyBlue, "energy" => Gold, _ => Color.MediumTurquoise };
            // Flask shapes and inset symbols both communicate type.
            if (type is "fire" or "energy") Poly(g, liquid, new(39, 30), new(62, 30), new(86, 87), new(15, 87));
            else if (type == "block") Shield(g, new(16, 30, 70, 61), liquid);
            else Ellipse(g, liquid, 15, 28, 70, 65);
            Panel(g, new(38, 7, 25, 40), silver, null, 4); Panel(g, new(34, 6, 33, 9), Gold, null, 2);
            if (type == "heal") { Line(g, Paper, 8, new(50, 54), new(50, 78)); Line(g, Paper, 8, new(38, 66), new(62, 66)); }
            else if (type == "fire") Flame(g, new(36, 48, 29, 35));
            else if (type == "strength") Star(g, 50, 67, 16, Ink, 4);
            else if (type == "energy") Star(g, 50, 66, 19, Ink, 6);
            else if (type == "draw") { Ellipse(g, Ink, 32, 55, 36, 22); Ellipse(g, Paper, 43, 58, 13, 16); }
            else Shield(g, new(35, 50, 30, 29), Ink);
            g.Restore(transform); return true;
        }
        switch (key)
        {
            case "strike": Sword(g, new(25, 2, 50, 94), -.3f); break;
            case "bash":
                Line(g, Gold, 12, new(51, 38), new(30, 94)); Poly(g, silver, new(21, 9), new(87, 27), new(74, 57), new(10, 39));
                Line(g, blood, 4, new(83, 60), new(73, 73), new(86, 88)); break;
            case "cleave": Sword(g, new(24, 3, 49, 89), .38f); using (var pen = new Pen(Gold, 5)) g.DrawArc(pen, 3, 14, 93, 67, 25, 150); break;
            case "twin_strike": Sword(g, new(3, 3, 43, 94), -.24f); Sword(g, new(52, 3, 43, 94), .24f); break;
            case "pommel": Sword(g, new(28, -25, 43, 110), 0); Ellipse(g, Gold, 33, 70, 34, 26); Star(g, 50, 83, 10, Paper, 4); break;
            case "heavy_blade": Sword(g, new(10, 2, 80, 94), -.12f); Line(g, Ink, 3, new(48, 15), new(48, 44)); break;
            case "anger": Poly(g, blood, new(16, 41), new(22, 20), new(36, 29), new(45, 14), new(57, 29), new(77, 24), new(84, 47), new(69, 76), new(68, 94), new(36, 94), new(26, 64)); Line(g, Gold, 4, new(28, 49), new(68, 50)); break;
            case "boomerang": Poly(g, silver, new(8, 70), new(40, 10), new(56, 8), new(94, 66), new(76, 59), new(49, 36), new(26, 62)); break;
            case "thunderclap": Bolt(g, Gold); Line(g, silver, 3, new(9, 80), new(24, 66)); Line(g, silver, 3, new(77, 80), new(92, 64)); break;
            case "clothesline": using (var pen = new Pen(Gold, 8)) g.DrawArc(pen, 10, 16, 80, 60, 0, 280); Line(g, silver, 7, new(10, 51), new(10, 95)); break;
            case "headbutt": Poly(g, silver, new(20, 25), new(70, 10), new(87, 41), new(78, 76), new(45, 88), new(18, 66)); Line(g, Ink, 7, new(36, 44), new(77, 35)); Star(g, 91, 16, 12, Gold, 4); break;
            case "body_slam": Shield(g, new(14, 9, 58, 82), silver); Star(g, 79, 60, 24, Gold, 6); break;
            case "wild_strike": Sword(g, new(18, 1, 54, 97), -.3f); Line(g, blood, 5, new(65, 15), new(85, 41), new(65, 60), new(82, 83)); break;
            case "hemokinesis": Drop(g, 44, 4, 45, blood); Sword(g, new(57, 19, 30, 71), .35f); break;
            case "whirlwind": for (int i = 0; i < 3; i++) { using var pen = new Pen(i == 1 ? Gold : silver, 5); g.DrawArc(pen, 7 + i * 11, 7 + i * 11, 86 - i * 22, 86 - i * 22, i * 70, 260); } break;
            case "bludgeon": Line(g, Gold, 13, new(47, 40), new(30, 96)); Poly(g, silver, new(31, 2), new(80, 12), new(88, 38), new(66, 60), new(24, 48), new(15, 24)); break;
            case "immolate": Flame(g, new(27, 3, 47, 83)); Line(g, blood, 5, new(6, 84), new(23, 66), new(49, 91), new(79, 64), new(95, 83)); break;
            case "feed": Poly(g, blood, new(8, 21), new(50, 39), new(92, 21), new(81, 78), new(50, 94), new(19, 78));
                for (int i = 0; i < 4; i++) Poly(g, Paper, new(20 + i * 18, 40), new(33 + i * 18, 40), new(25 + i * 18, 63)); break;
            case "defend": Shield(g, new(19, 4, 63, 89), accent); break;
            case "shrug": Shield(g, new(29, 29, 46, 65), accent); Line(g, silver, 6, new(5, 39), new(19, 20), new(34, 28)); Line(g, silver, 6, new(71, 27), new(85, 20), new(98, 40)); break;
            case "true_grit": Shield(g, new(17, 8, 65, 86), accent); Star(g, 52, 45, 22, Gold, 4); break;
            case "armaments": Poly(g, silver, new(8, 36), new(91, 36), new(71, 55), new(57, 57), new(62, 78), new(77, 86), new(23, 86), new(37, 77), new(39, 53), new(21, 53)); Line(g, Gold, 6, new(55, 4), new(49, 24)); break;
            case "flex": Line(g, silver, 19, new(18, 79), new(32, 48), new(60, 65), new(78, 39), new(69, 18)); Star(g, 24, 21, 11, Gold, 4); break;
            case "disarm": Sword(g, new(30, 2, 43, 94), -.25f); Poly(g, Ink, new(7, 44), new(86, 34), new(94, 47), new(14, 59)); Line(g, Gold, 3, new(23, 50), new(77, 42)); break;
            case "battle_trance": Ellipse(g, silver, 5, 27, 90, 43); Ellipse(g, Ink, 35, 21, 31, 56); Star(g, 51, 47, 13, Gold, 4); break;
            case "rage": Flame(g, new(22, 3, 62, 94)); Poly(g, Ink, new(24, 46), new(46, 52), new(38, 61)); Poly(g, Ink, new(76, 46), new(54, 52), new(62, 61)); break;
            case "burning_pact": Panel(g, new(12, 10, 64, 72), Paper, Gold, 3); Line(g, Ink, 3, new(23, 25), new(57, 25)); Line(g, Ink, 3, new(23, 37), new(49, 37)); Flame(g, new(49, 38, 43, 58)); break;
            case "flame_barrier": Shield(g, new(16, 9, 68, 87), accent); Flame(g, new(32, 24, 38, 59)); break;
            case "sentry_stance": Shield(g, new(10, 12, 45, 81), accent); Sword(g, new(60, 0, 30, 94), 0); break;
            case "offering": Drop(g, 50, 0, 24, blood); Poly(g, Gold, new(12, 45), new(88, 45), new(65, 72), new(57, 74), new(58, 87), new(76, 94), new(25, 94), new(43, 87), new(44, 74), new(33, 71)); break;
            case "impervious": Shield(g, new(7, 5, 64, 83), silver); Shield(g, new(34, 20, 59, 77), accent); break;
            case "shockwave": for (int i = 0; i < 3; i++) { using var pen = new Pen(i == 1 ? Gold : accent, 5); g.DrawEllipse(pen, 4 + i * 14, 4 + i * 14, 92 - i * 28, 92 - i * 28); } Star(g, 50, 50, 17, Paper, 4); break;
            case "limit_break": for (int i = 0; i < 3; i++) { using var pen = new Pen(Gold, 6); g.DrawEllipse(pen, 5 + i * 28, 38, 29, 22); } Star(g, 52, 48, 28, silver, 4); break;
            case "inflame": Ellipse(g, Color.FromArgb(70, Gold), 5, 3, 90, 90); Flame(g, new(29, 3, 43, 83)); Star(g, 86, 22, 9, Paper, 4); break;
            case "metallicize": for (int i = 0; i < 3; i++) Poly(g, i % 2 == 0 ? silver : accent, new(10 + i * 8, 13 + i * 25), new(75 + i * 6, 13 + i * 25), new(88 + i * 3, 31 + i * 25), new(3 + i * 6, 31 + i * 25)); break;
            case "rupture": Drop(g, 52, 3, 48, blood); Line(g, Paper, 5, new(51, 29), new(38, 48), new(63, 57), new(43, 83)); break;
            case "combust": Ellipse(g, blood, 16, 20, 68, 66); Flame(g, new(27, 0, 49, 75)); Line(g, Gold, 4, new(3, 40), new(16, 48)); Line(g, Gold, 4, new(84, 40), new(97, 31)); break;
            case "corruption": for (int i = 0; i < 4; i++) Line(g, i % 2 == 0 ? accent : silver, 7, new(50, 90), new(22 + i * 17, 61), new(14 + i * 23, 12)); Ellipse(g, Gold, 37, 26, 27, 28); break;
            case "demon_form": Poly(g, accent, new(19, 33), new(6, 1), new(39, 22), new(63, 22), new(94, 1), new(80, 40), new(77, 78), new(50, 96), new(22, 76)); Line(g, Gold, 5, new(26, 47), new(40, 51)); Line(g, Gold, 5, new(61, 51), new(75, 47)); break;
            case "barricade": for (int row = 0; row < 3; row++) for (int col = 0; col < 3; col++) Panel(g, new(3 + col * 32 + (row % 2) * 6, 12 + row * 25, 29, 22), row == 2 ? accent : silver, Ink, 2); break;
            case "wound": Panel(g, new(4, 33, 92, 36), Paper, Gold, 6); Line(g, blood, 7, new(38, 39), new(64, 63)); for (int i = 0; i < 3; i++) Ellipse(g, Ink, 13 + i * 8, 48, 3, 3); break;
            case "burn": Flame(g, new(23, 2, 57, 90)); Line(g, Ink, 5, new(5, 91), new(92, 12)); break;
            case "dazed": Star(g, 35, 29, 23, Gold); Star(g, 73, 53, 20, silver); Star(g, 27, 79, 15, Paper); break;
            case "anchor": Line(g, silver, 9, new(50, 22), new(50, 88)); using (var pen = new Pen(Gold, 7)) { g.DrawEllipse(pen, 38, 1, 25, 25); g.DrawArc(pen, 11, 32, 78, 55, 0, 180); } Line(g, silver, 6, new(27, 36), new(73, 36)); break;
            case "bag": case "marbles": Poly(g, accent, new(31, 4), new(69, 4), new(61, 29), new(85, 58), new(83, 91), new(17, 91), new(15, 58), new(39, 29)); Line(g, Gold, 6, new(31, 31), new(69, 31)); if (key == "marbles") for (int i = 0; i < 3; i++) Ellipse(g, i == 1 ? blood : silver, 29 + i * 14, 51 + i % 2 * 13, 15, 15); else Panel(g, new(34, 54, 32, 23), Paper, null, 2); break;
            case "vajra": Line(g, Gold, 10, new(50, 8), new(50, 92)); Star(g, 50, 20, 23, silver, 4); Star(g, 50, 80, 23, silver, 4); break;
            case "smooth_stone": Ellipse(g, silver, 9, 20, 82, 64); Ellipse(g, Paper, 22, 29, 34, 20); break;
            case "lantern": Panel(g, new(23, 24, 54, 64), Gold, silver, 5); Panel(g, new(32, 32, 36, 49), Ink, null, 3); Flame(g, new(39, 40, 23, 35)); Line(g, silver, 5, new(36, 23), new(36, 7), new(64, 7), new(64, 23)); break;
            case "red_skull": Ellipse(g, blood, 14, 7, 72, 62); Panel(g, new(30, 55, 42, 32), blood, null, 2); Ellipse(g, Ink, 27, 32, 16, 18); Ellipse(g, Ink, 57, 32, 16, 18); for (int i = 0; i < 3; i++) Line(g, Paper, 3, new(39 + i * 11, 70), new(39 + i * 11, 83)); break;
            case "happy_flower": for (int i = 0; i < 6; i++) { float angle = i * MathF.PI / 3; Ellipse(g, blood, 34 + MathF.Cos(angle) * 24, 31 + MathF.Sin(angle) * 24, 28, 28); } Ellipse(g, Gold, 31, 28, 34, 34); Line(g, accent, 6, new(48, 62), new(48, 97)); break;
            case "fan": Poly(g, blood, new(49, 91), new(1, 31), new(18, 10), new(47, 1), new(77, 10), new(99, 31)); for (int i = 0; i < 5; i++) Line(g, Gold, 3, new(49, 91), new(8 + i * 20, 23 - (i % 2) * 14)); break;
            case "meat": Line(g, Paper, 15, new(11, 87), new(77, 19)); Ellipse(g, blood, 25, 10, 65, 63); Ellipse(g, Gold, 43, 23, 31, 30); break;
            case "old_coin": case "golden_idol": Ellipse(g, Gold, 13, 8, 74, 84); if (key == "old_coin") Panel(g, new(35, 32, 30, 31), Ink, null, 2); else { Poly(g, Ink, new(26, 21), new(50, 39), new(76, 21), new(69, 66), new(50, 81), new(31, 66)); Ellipse(g, Gold, 38, 49, 7, 9); Ellipse(g, Gold, 57, 49, 7, 9); } break;
            case "blood_vial": Panel(g, new(30, 10, 40, 79), blood, silver, 10); Panel(g, new(26, 7, 48, 13), Gold, null, 3); Drop(g, 50, 34, 23, Paper); break;
            case "strawberry": Poly(g, blood, new(12, 27), new(88, 27), new(79, 69), new(50, 97), new(21, 69)); Star(g, 50, 24, 33, Color.SeaGreen, 5); for (int i = 0; i < 5; i++) Ellipse(g, Gold, 28 + i % 3 * 17, 49 + i / 3 * 20, 4, 7); break;
            case "burning_blood": Drop(g, 50, 0, 49, blood); Flame(g, new(34, 36, 33, 52)); break;
            case "black_blood": Drop(g, 50, 0, 49, Color.FromArgb(84, 51, 108)); Star(g, 50, 58, 23, Gold, 6); break;
            case "cinder_core": Star(g, 50, 49, 47, Gold, 8); Ellipse(g, blood, 26, 26, 48, 48); Flame(g, new(37, 32, 27, 36)); break;
            case "frozen_egg": Ellipse(g, silver, 23, 4, 56, 90); Line(g, Color.SteelBlue, 4, new(52, 15), new(40, 40), new(60, 54), new(42, 82)); break;
            default:
                if (!ExpansionEmblem(g, key, accent)) { g.Restore(transform); return false; }
                break;
        }
        g.Restore(transform); return true;
    }

    private static bool DistinctMonster(Graphics g, string key)
    {
        bool Is(string id) => key.EndsWith(" " + id, StringComparison.Ordinal);
        Color green = Color.FromArgb(91, 145, 101), violet = Color.FromArgb(135, 105, 163), steel = Color.FromArgb(142, 164, 166);
        if (Is("sprout"))
        {
            Line(g, green, 16, new(89, 155), new(83, 69), new(97, 23));
            Poly(g, green, new(87, 92), new(20, 70), new(10, 28), new(62, 42)); Poly(g, Color.SeaGreen, new(86, 69), new(147, 38), new(169, 2), new(110, 22));
            Star(g, 91, 57, 36, Gold, 6); Ellipse(g, Ink, 76, 49, 10, 13); Ellipse(g, Ink, 98, 49, 10, 13);
            Line(g, green, 7, new(89, 153), new(48, 171)); Line(g, green, 7, new(89, 153), new(133, 169));
        }
        else if (Is("spore"))
        {
            Panel(g, new(66, 64, 51, 92), Color.FromArgb(163, 169, 120), null, 19);
            Poly(g, violet, new(9, 73), new(30, 24), new(82, 6), new(133, 21), new(172, 76));
            Ellipse(g, Gold, 37, 33, 21, 13); Ellipse(g, Gold, 105, 35, 26, 16);
            Panel(g, new(76, 91, 30, 48), Gold, null, 7); Ellipse(g, Ink, 80, 100, 7, 10); Ellipse(g, Ink, 94, 100, 7, 10);
            Ellipse(g, Color.FromArgb(65, Gold), 48, 65, 89, 98);
        }
        else if (Is("crawler"))
        {
            for (int i = 0; i < 4; i++) { Line(g, steel, 6, new(35 + i * 33, 112), new(18 + i * 36, 155), new(5 + i * 41, 157)); Ellipse(g, i % 2 == 0 ? Color.FromArgb(154, 83, 57) : Color.FromArgb(86, 75, 65), 18 + i * 31, 66, 53, 63); }
            Line(g, Gold, 5, new(24, 86), new(6, 58)); Poly(g, Paper, new(17, 111), new(0, 112), new(11, 136)); Ellipse(g, Gold, 24, 89, 10, 10);
        }
        else if (Is("moth"))
        {
            Poly(g, violet, new(85, 81), new(7, 15), new(2, 88), new(51, 121), new(16, 160), new(75, 146), new(92, 92));
            Poly(g, Color.FromArgb(98, 121, 160), new(94, 81), new(171, 15), new(179, 88), new(126, 121), new(163, 160), new(105, 146), new(88, 92));
            Ellipse(g, Gold, 23, 54, 32, 40); Ellipse(g, Gold, 125, 54, 32, 40); Ellipse(g, Ink, 32, 63, 15, 21); Ellipse(g, Ink, 134, 63, 15, 21);
            Ellipse(g, steel, 78, 48, 25, 102); Line(g, Gold, 3, new(82, 52), new(65, 24)); Line(g, Gold, 3, new(96, 52), new(116, 24));
        }
        else if (Is("ember"))
        {
            Flame(g, new(34, 4, 111, 148)); Poly(g, Ink, new(51, 89), new(80, 99), new(72, 109)); Poly(g, Ink, new(126, 89), new(98, 99), new(106, 109));
            Star(g, 17, 34, 9, Gold, 4); Star(g, 162, 104, 12, Gold, 4);
        }
        else if (Is("prism"))
        {
            Poly(g, violet, new(90, 4), new(155, 72), new(93, 151), new(25, 74)); Poly(g, steel, new(90, 4), new(90, 151), new(25, 74));
            Poly(g, Ink, new(53, 65), new(92, 44), new(129, 66), new(91, 91)); Ellipse(g, Gold, 80, 52, 21, 30);
            Line(g, Gold, 3, new(9, 115), new(27, 97)); Line(g, Gold, 3, new(153, 97), new(170, 116)); Ellipse(g, violet, 64, 160, 56, 9);
        }
        else if (Is("leech"))
        {
            using var body = new GraphicsPath(); body.AddBezier(17, 142, 32, 123, 53, 22, 103, 43); body.AddBezier(103, 43, 161, 47, 157, 151, 157, 151);
            using var pen = new Pen(Color.FromArgb(164, 128, 56), 36) { StartCap = LineCap.Round, EndCap = LineCap.Round }; g.DrawPath(pen, body);
            for (int i = 0; i < 5; i++) Line(g, Gold, 4, new(62 + i * 17, 70 + i * i * 3), new(84 + i * 17, 68 + i * i * 3));
            Ellipse(g, Ink, 16, 121, 33, 31); for (int i = 0; i < 3; i++) Poly(g, Paper, new(20 + i * 8, 127), new(27 + i * 8, 127), new(24 + i * 8, 139));
        }
        else if (Is("brigand"))
        {
            Poly(g, Color.FromArgb(157, 77, 62), new(32, 156), new(50, 69), new(45, 32), new(82, 3), new(120, 27), new(114, 72), new(140, 156));
            Poly(g, Ink, new(58, 43), new(86, 20), new(109, 43), new(98, 65), new(67, 65)); Line(g, Gold, 4, new(67, 42), new(94, 42));
            Line(g, Color.FromArgb(80, 68, 57), 15, new(51, 138), new(41, 172)); Line(g, Color.FromArgb(80, 68, 57), 15, new(117, 137), new(129, 172));
            Sword(g, new(135, 56, 29, 100), .3f); Panel(g, new(48, 95, 81, 16), Gold, null, 3);
        }
        else if (Is("root_heart"))
        {
            for (int i = 0; i < 5; i++) Line(g, Color.FromArgb(112, 98, 64), 12, new(82, 100), new(26 + i * 31, 60), new(9 + i * 40, 13));
            Poly(g, Color.FromArgb(89, 103, 68), new(63, 47), new(111, 39), new(127, 146), new(159, 174), new(108, 156), new(88, 174), new(66, 154), new(19, 174), new(55, 134));
            Ellipse(g, Color.FromArgb(90, Gold), 49, 55, 83, 94); Drop(g, 89, 65, 41, Color.FromArgb(208, 136, 70));
            Line(g, Ink, 4, new(65, 61), new(78, 65)); Line(g, Ink, 4, new(98, 65), new(111, 61));
        }
        else if (Is("clockwork_king"))
        {
            Star(g, 89, 100, 76, Color.FromArgb(142, 111, 60), 12); Ellipse(g, steel, 39, 43, 101, 111); Ellipse(g, Ink, 53, 57, 73, 76);
            Poly(g, Gold, new(51, 12), new(62, 35), new(88, 4), new(113, 35), new(133, 12), new(125, 49), new(57, 49));
            Line(g, Gold, 6, new(89, 96), new(89, 64)); Line(g, Gold, 5, new(89, 96), new(112, 110));
            Line(g, steel, 11, new(24, 97), new(6, 144)); Line(g, steel, 11, new(150, 96), new(174, 145));
        }
        else if (Is("sentinel") || Is("stoneguard"))
        {
            Color stone = Is("stoneguard") ? Color.FromArgb(139, 128, 108) : Color.FromArgb(111, 141, 151);
            Poly(g, stone, new(23, 65), new(56, 38), new(133, 38), new(165, 75), new(146, 146), new(112, 160), new(68, 159), new(33, 146));
            Panel(g, new(58, 2, 72, 65), stone, Gold, 4); Line(g, Ink, 9, new(72, 30), new(113, 30));
            if (Is("sentinel")) Star(g, 91, 97, 33, Color.LightSkyBlue, 4);
            else { Line(g, Ink, 4, new(92, 51), new(77, 88), new(103, 109), new(90, 151)); Panel(g, new(1, 97, 47, 62), stone, Gold, 2); }
        }
        else if (Is("iron_warden"))
        {
            Poly(g, Color.FromArgb(126, 46, 40), new(43, 41), new(135, 43), new(166, 170), new(11, 170));
            Panel(g, new(35, 48, 112, 98), steel, Gold, 9); Panel(g, new(56, 4, 67, 63), steel, Gold, 5);
            Poly(g, Gold, new(52, 4), new(66, -8), new(85, 9), new(103, -8), new(127, 4), new(117, 18), new(64, 18));
            Line(g, Ink, 9, new(67, 35), new(111, 35)); Line(g, Gold, 6, new(83, 51), new(83, 122));
            Shield(g, new(6, 75, 50, 86), Color.FromArgb(106, 62, 50)); Sword(g, new(143, 16, 38, 149), .12f);
            Line(g, steel, 18, new(65, 144), new(61, 171)); Line(g, steel, 18, new(116, 144), new(121, 171));
        }
        else if (Is("lancer"))
        {
            // Narrow spear-bearing silhouette, separate from the broad revenant.
            Poly(g, Color.FromArgb(79, 95, 134), new(55, 58), new(109, 57), new(132, 152), new(29, 152));
            Panel(g, new(58, 11, 50, 52), steel, Gold, 8); Line(g, Ink, 8, new(65, 37), new(101, 37));
            Line(g, Gold, 5, new(146, 26), new(146, 173)); Poly(g, steel, new(145, -4), new(131, 34), new(160, 34));
            Line(g, steel, 14, new(53, 147), new(45, 173)); Line(g, steel, 14, new(112, 148), new(120, 173));
        }
        else return false;
        return true;
    }
}
