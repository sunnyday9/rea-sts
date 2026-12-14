using System.Drawing.Drawing2D;

namespace Spire.App;

// All scenery, characters, item emblems, and card illustrations are generated
// from these drawing primitives. This file loads no image or game resource.
internal static partial class Art
{
    internal static readonly Color Ink = Color.FromArgb(13, 24, 27);
    internal static readonly Color Gold = Color.FromArgb(225, 188, 111);
    internal static readonly Color Paper = Color.FromArgb(238, 218, 177);
    internal static readonly Color Red = Color.FromArgb(167, 60, 47);
    internal static readonly Color Teal = Color.FromArgb(64, 135, 130);

    internal static GraphicsPath Round(RectangleF r, float radius)
    {
        var p = new GraphicsPath();
        float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
        p.AddArc(r.Left, r.Top, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    internal static void Panel(Graphics g, RectangleF r, Color fill, Color? border = null, float radius = 12)
    {
        using var path = Round(r, radius);
        using var b = new SolidBrush(fill);
        g.FillPath(b, path);
        if (border is Color edge) { using var p = new Pen(edge, 1.3f); g.DrawPath(p, path); }
    }

    internal static void Poly(Graphics g, Color color, params PointF[] points)
    {
        using var b = new SolidBrush(color);
        g.FillPolygon(b, points);
    }

    internal static void Ellipse(Graphics g, Color color, float x, float y, float w, float h)
    {
        using var b = new SolidBrush(color);
        g.FillEllipse(b, x, y, w, h);
    }

    internal static void Line(Graphics g, Color color, float width, params PointF[] points)
    {
        using var p = new Pen(color, width) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        if (points.Length > 1) g.DrawLines(p, points);
    }

    internal static void Background(Graphics g, int act, bool menu)
    {
        var top = act switch { 2 => Color.FromArgb(38, 25, 38), 3 => Color.FromArgb(32, 25, 27), _ => Color.FromArgb(11, 30, 34) };
        var bottom = act switch { 2 => Color.FromArgb(67, 40, 45), 3 => Color.FromArgb(77, 37, 30), _ => Color.FromArgb(34, 60, 49) };
        using (var gradient = new LinearGradientBrush(new PointF(0, 0), new PointF(0, 800), top, bottom)) g.FillRectangle(gradient, 0, 0, 1280, 800);
        Ellipse(g, Color.FromArgb(14, 235, 210, 154), 710, 90, 450, 450);
        Ellipse(g, Color.FromArgb(180, 222, 206, 164), 1017, 114, 80, 80);
        Ellipse(g, top, 1039, 99, 83, 83);
        for (int layer = 0; layer < 3; layer++)
        {
            var points = new List<PointF> { new(0, 800) };
            for (int x = 0; x <= 1320; x += 55)
                points.Add(new PointF(x, 370 + layer * 75 + (float)(Math.Sin(x * .008 + layer * 3) * 72 + Math.Cos(x * .023) * 20)));
            points.Add(new(1320, 800));
            Poly(g, Color.FromArgb(35 + layer * 45, 7 + layer * 3, 20 + layer * 3, 24 + layer * 2), points.ToArray());
        }
        DrawTower(g, menu ? 880 : 1010, menu ? 95 : 155, menu ? 1.1f : .8f, Color.FromArgb(menu ? 165 : 60, 8, 19, 22));
        for (int i = 0; i < 10; i++)
        {
            float x = i * 153 - 70, treeHeight = 340 + (float)Math.Sin(i * 7.4) * 130;
            if (menu && x > 660) continue;
            Poly(g, Color.FromArgb(menu ? 38 : 80, 5, 15, 17), new(x - 42, 800), new(x + 10, 800 - treeHeight), new(x + 22, 800 - treeHeight), new(x + 53, 800));
            Line(g, Color.FromArgb(40, 4, 15, 14), 14, new(x + 17, 800 - treeHeight + 105), new(x - 70, 800 - treeHeight + 45));
            Line(g, Color.FromArgb(40, 4, 15, 14), 9, new(x + 20, 800 - treeHeight + 155), new(x + 101, 800 - treeHeight + 73));
        }
        using var ground = new LinearGradientBrush(new PointF(0, 470), new PointF(0, 800), Color.FromArgb(0, 7, 14, 17), Color.FromArgb(240, 7, 14, 17));
        g.FillRectangle(ground, 0, 470, 1280, 330);
        for (int i = 0; i < 20; i++)
        {
            float x = (i * 179 + 37) % 1280, y = 514 + i % 6 * 31;
            Poly(g, Color.FromArgb(22, 151, 173, 139), new(x, y), new(x + 65, y - 3), new(x + 81, y + 9), new(x + 5, y + 12));
        }
    }

    internal static void DrawTower(Graphics g, float x, float y, float scale, Color color)
    {
        var state = g.Save(); g.TranslateTransform(x, y); g.ScaleTransform(scale, scale);
        Poly(g, color, new(-110, 650), new(-75, 300), new(-58, 290), new(-45, 115), new(-26, 102), new(-18, 47), new(0, 5), new(17, 48), new(25, 102), new(45, 115), new(57, 288), new(82, 305), new(115, 650));
        Poly(g, Color.FromArgb(150, 5, 15, 17), new(0, 7), new(18, 49), new(26, 102), new(46, 115), new(58, 289), new(82, 306), new(115, 650), new(24, 650));
        for (int i = 0; i < 10; i++)
        {
            float wx = i % 2 == 0 ? -20 : 15, wy = 157 + i * 38;
            Panel(g, new(wx, wy, 7, 14), Color.FromArgb(90, 230, 166, 82), null, 2);
        }
        Line(g, Color.FromArgb(55, 203, 181, 131), 2, new(-75, 500), new(-25, 300), new(-10, 80));
        g.Restore(state);
    }

    internal static void Hero(Graphics g, RectangleF area, float clock, int block, bool subdued = false)
    {
        var state = g.Save(); g.TranslateTransform(area.X, area.Y + (float)Math.Sin(clock * 1.8f) * 2); g.ScaleTransform(area.Width / 190, area.Height / 250);
        Ellipse(g, Color.FromArgb(95, 0, 0, 0), 8, 227, 174, 19);
        Poly(g, Color.FromArgb(subdued ? 110 : 255, 118, 37, 35), new(70, 58), new(34, 121), new(12, 222), new(85, 204), new(122, 229), new(146, 168), new(118, 75));
        Poly(g, Color.FromArgb(53, 60, 58), new(71, 136), new(57, 188), new(42, 222), new(70, 227), new(93, 173), new(110, 218), new(145, 224), new(123, 181), new(119, 135));
        Poly(g, Color.FromArgb(173, 153, 115), new(42, 216), new(72, 215), new(69, 229), new(35, 229));
        Poly(g, Color.FromArgb(144, 126, 95), new(109, 216), new(145, 216), new(152, 229), new(113, 229));
        Poly(g, Color.FromArgb(105, 119, 117), new(55, 75), new(104, 64), new(132, 88), new(119, 146), new(70, 155), new(50, 126));
        Poly(g, Color.FromArgb(177, 187, 173), new(57, 77), new(84, 70), new(96, 139), new(70, 151), new(50, 123));
        Poly(g, Color.FromArgb(215, 198, 150), new(56, 76), new(36, 87), new(45, 108), new(65, 106));
        Poly(g, Color.FromArgb(131, 139, 127), new(110, 76), new(135, 89), new(133, 111), new(113, 107));
        Poly(g, Color.FromArgb(204, 180, 133), new(120, 101), new(143, 120), new(158, 105), new(168, 113), new(149, 143), new(133, 135), new(113, 116));
        Poly(g, Color.FromArgb(188, 166, 123), new(45, 102), new(28, 133), new(38, 146), new(58, 116));
        Poly(g, Color.FromArgb(121, 135, 132), new(72, 20), new(99, 14), new(120, 33), new(112, 63), new(95, 79), new(71, 58), new(65, 38));
        Poly(g, Color.FromArgb(217, 217, 188), new(72, 20), new(91, 16), new(89, 70), new(71, 58), new(65, 38));
        Poly(g, Color.FromArgb(35, 47, 46), new(72, 40), new(108, 36), new(104, 45), new(74, 49));
        Line(g, Gold, 2.5f, new(83, 43), new(90, 42));
        Poly(g, Color.FromArgb(168, 52, 42), new(78, 21), new(88, 0), new(118, -8), new(103, 11), new(100, 23));
        Sword(g, new RectangleF(147, 7, 35, 129), -.2f);
        if (block > 0) Shield(g, new RectangleF(9, 102, 47, 69), Color.FromArgb(135, 109, 187, 210));
        g.Restore(state);
    }

    internal static void Monster(Graphics g, RectangleF area, string key, float clock, bool dead)
    {
        var state = g.Save(); g.TranslateTransform(area.X, area.Y + (float)Math.Sin(clock * 2.0 + area.X) * 3); g.ScaleTransform(area.Width / 180, area.Height / 180);
        if (dead) { g.Restore(state); return; }
        key = key.ToLowerInvariant();
        Ellipse(g, Color.FromArgb(100, 0, 0, 0), 10, 157, 160, 17);
        if (DistinctMonster(g, key)) { g.Restore(state); return; }
        if (key.Contains("slime"))
        {
            using var body = new GraphicsPath(); body.AddBezier(17, 149, -12, 109, 50, 88, 48, 50); body.AddBezier(48, 50, 72, -12, 146, 9, 151, 66); body.AddBezier(151, 66, 151, 105, 199, 139, 164, 154); body.CloseFigure();
            using var b = new LinearGradientBrush(new Rectangle(10, 20, 170, 140), Color.FromArgb(105, 147, 90), Color.FromArgb(34, 75, 60), 90); g.FillPath(b, body);
            Ellipse(g, Color.FromArgb(90, 172, 200, 131), 59, 39, 35, 19);
            Ellipse(g, Ink, 61, 91, 14, 18); Ellipse(g, Ink, 119, 91, 14, 18);
            Line(g, Ink, 5, new(78, 124), new(94, 130), new(111, 122));
        }
        else if (key.Contains("cult") || key.Contains("mage") || key.Contains("wisp"))
        {
            Poly(g, Color.FromArgb(74, 57, 98), new(39, 159), new(64, 79), new(51, 56), new(82, 18), new(117, 30), new(133, 76), new(117, 83), new(156, 159));
            Poly(g, Color.FromArgb(111, 77, 125), new(42, 158), new(65, 87), new(85, 99), new(81, 159));
            Poly(g, Ink, new(69, 59), new(102, 45), new(121, 69), new(100, 88), new(76, 79));
            Line(g, Gold, 3, new(79, 65), new(87, 68)); Line(g, Gold, 3, new(103, 66), new(111, 62));
            Ellipse(g, Color.FromArgb(65, 205, 139, 230), 120, 82, 50, 50);
            Ellipse(g, Color.FromArgb(225, 212, 182, 231), 133, 94, 23, 23);
            Line(g, Gold, 3, new(52, 145), new(91, 121), new(135, 147));
        }
        else if (key.Contains("boss") || key.Contains("sentinel") || key.Contains("guardian") || key.Contains("knight") || key.Contains("warden"))
        {
            Poly(g, Color.FromArgb(74, 85, 90), new(38, 70), new(72, 42), new(126, 48), new(156, 78), new(139, 127), new(145, 164), new(112, 165), new(96, 131), new(71, 163), new(33, 163), new(47, 120));
            Poly(g, Color.FromArgb(137, 142, 130), new(71, 43), new(97, 42), new(104, 127), new(69, 119), new(48, 73));
            Poly(g, Color.FromArgb(102, 113, 111), new(64, 17), new(111, 9), new(134, 40), new(118, 72), new(79, 76), new(60, 48));
            Poly(g, Ink, new(69, 39), new(118, 30), new(116, 45), new(76, 51));
            Line(g, Color.FromArgb(250, 181, 92), 4, new(80, 42), new(109, 37));
            Poly(g, Gold, new(70, 20), new(47, -10), new(78, 8)); Poly(g, Gold, new(118, 15), new(149, -10), new(131, 33));
            Shield(g, new(15, 77, 49, 73), Color.FromArgb(143, 78, 54));
            Sword(g, new(146, 44, 24, 112), .2f);
        }
        else if (key.Contains("bird") || key.Contains("harpy"))
        {
            Poly(g, Color.FromArgb(130, 104, 114), new(77, 82), new(0, 38), new(23, 100), new(63, 124), new(85, 151), new(115, 135), new(176, 108), new(172, 46), new(116, 82));
            Poly(g, Color.FromArgb(191, 153, 121), new(74, 57), new(91, 30), new(121, 49), new(117, 77), new(138, 90), new(106, 98), new(79, 84));
            Ellipse(g, Ink, 104, 55, 7, 8); Line(g, Gold, 3, new(75, 149), new(67, 169)); Line(g, Gold, 3, new(112, 148), new(119, 166));
        }
        else
        {
            Poly(g, Color.FromArgb(97, 108, 88), new(20, 136), new(31, 92), new(63, 66), new(119, 70), new(148, 97), new(158, 131), new(173, 145), new(145, 149), new(129, 123), new(105, 137), new(75, 128), new(57, 151), new(24, 153));
            Poly(g, Color.FromArgb(139, 145, 107), new(13, 107), new(26, 69), new(65, 52), new(100, 83), new(88, 112), new(42, 127), new(14, 119));
            Poly(g, Color.FromArgb(44, 53, 44), new(14, 108), new(68, 110), new(48, 125), new(15, 119));
            Poly(g, Paper, new(25, 111), new(33, 112), new(29, 120)); Poly(g, Paper, new(46, 111), new(54, 111), new(50, 119));
            Ellipse(g, Color.FromArgb(233, 180, 83), 43, 81, 13, 9);
            Poly(g, Gold, new(30, 70), new(20, 33), new(52, 59)); Poly(g, Color.FromArgb(161, 153, 111), new(65, 58), new(83, 28), new(83, 77));
            Line(g, Color.FromArgb(151, 61, 50), 3, new(104, 81), new(121, 96), new(137, 121));
        }
        g.Restore(state);
    }

    internal static void Sword(Graphics g, RectangleF r, float angle = 0)
    {
        var state = g.Save(); g.TranslateTransform(r.X + r.Width / 2, r.Y + r.Height / 2); g.RotateTransform(angle * 100);
        float w = r.Width, h = r.Height;
        Poly(g, Color.FromArgb(191, 212, 205), new(-w * .16f, h * .2f), new(-w * .15f, -h * .35f), new(0, -h * .5f), new(w * .17f, -h * .35f), new(w * .14f, h * .2f));
        Poly(g, Color.FromArgb(116, 149, 148), new(0, -h * .5f), new(w * .17f, -h * .35f), new(w * .14f, h * .2f), new(0, h * .2f));
        Line(g, Gold, Math.Max(3, w * .15f), new(-w * .4f, h * .2f), new(w * .4f, h * .2f));
        Line(g, Color.FromArgb(111, 64, 45), w * .17f, new(0, h * .23f), new(0, h * .43f));
        Ellipse(g, Gold, -w * .15f, h * .41f, w * .3f, w * .3f); g.Restore(state);
    }

    internal static void Shield(Graphics g, RectangleF r, Color color)
    {
        Poly(g, color, new(r.X, r.Y), new(r.Right, r.Y), new(r.Right - r.Width * .09f, r.Y + r.Height * .65f), new(r.X + r.Width * .5f, r.Bottom), new(r.X + r.Width * .09f, r.Y + r.Height * .65f));
        Line(g, Color.FromArgb(180, Paper), 2, new(r.X + r.Width * .12f, r.Y + 4), new(r.Right - 5, r.Y + 4), new(r.Right - r.Width * .19f, r.Y + r.Height * .6f), new(r.X + r.Width * .5f, r.Bottom - 8));
    }

    internal static void Flame(Graphics g, RectangleF r, float phase = 0)
    {
        Poly(g, Color.FromArgb(198, 68, 39), new(r.X + r.Width * .05f, r.Bottom), new(r.X + r.Width * .02f, r.Y + r.Height * .54f), new(r.X + r.Width * .30f, r.Y + r.Height * .70f), new(r.X + r.Width * .5f, r.Y), new(r.X + r.Width * .68f, r.Y + r.Height * .41f), new(r.Right - 2, r.Y + r.Height * .30f), new(r.Right, r.Bottom));
        Poly(g, Gold, new(r.X + r.Width * .27f, r.Bottom), new(r.X + r.Width * .33f, r.Y + r.Height * .64f), new(r.X + r.Width * .54f, r.Y + r.Height * .42f), new(r.X + r.Width * .76f, r.Bottom));
        Ellipse(g, Color.FromArgb(40, 240, 173, 87), r.X - 15, r.Y - 20, r.Width + 30, r.Height + 40);
    }

    internal static void Emblem(Graphics g, string key, RectangleF r, Color accent)
    {
        if (DistinctEmblem(g, key, r, accent)) return;
        key = key.ToLowerInvariant();
        if (key.Contains("defend") || key.Contains("block") || key.Contains("armor") || key.Contains("wall") || key.Contains("shrug")) { Shield(g, new(r.X + r.Width * .22f, r.Y + r.Height * .03f, r.Width * .56f, r.Height * .92f), accent); return; }
        if (key.Contains("fire") || key.Contains("flame") || key.Contains("blood") || key.Contains("burn") || key.Contains("rage")) { Flame(g, new(r.X + r.Width * .22f, r.Y, r.Width * .56f, r.Height)); return; }
        if (key.Contains("draw") || key.Contains("battle_trance") || key.Contains("insight") || key.Contains("headbutt"))
        {
            for (int i = 0; i < 3; i++) { Panel(g, new(r.X + r.Width * .13f + i * 15, r.Y + 12 - i * 6, r.Width * .48f, r.Height * .7f), Color.FromArgb(180, accent), Paper, 4); }
            return;
        }
        Sword(g, new(r.X + r.Width * .28f, r.Y, r.Width * .44f, r.Height), -.38f);
        if (key.Contains("cleave") || key.Contains("twin") || key.Contains("whirl")) Sword(g, new(r.X + r.Width * .32f, r.Y, r.Width * .44f, r.Height), .38f);
    }

    internal static void NodeGlyph(Graphics g, string kind, PointF center, float radius, Color color)
    {
        float x = center.X, y = center.Y;
        switch (kind)
        {
            case "Combat": Sword(g, new(x - radius * .5f, y - radius * .8f, radius, radius * 1.6f), .35f); break;
            case "Elite": case "Boss":
                Poly(g, color, new(x - radius * .6f, y - radius * .4f), new(x - radius * .8f, y - radius), new(x - radius * .2f, y - radius * .65f), new(x + radius * .3f, y - radius * .65f), new(x + radius * .8f, y - radius), new(x + radius * .6f, y + radius * .5f), new(x, y + radius * .85f), new(x - radius * .6f, y + radius * .5f));
                Ellipse(g, Ink, x - radius * .35f, y - 2, radius * .22f, radius * .25f); Ellipse(g, Ink, x + radius * .15f, y - 2, radius * .22f, radius * .25f); break;
            case "Rest": Flame(g, new(x - radius * .62f, y - radius, radius * 1.24f, radius * 1.8f)); break;
            case "Shop":
                Poly(g, color, new(x - radius * .75f, y - radius * .35f), new(x, y - radius), new(x + radius * .75f, y - radius * .35f));
                Panel(g, new(x - radius * .6f, y - radius * .27f, radius * 1.2f, radius), color, null, 2); Panel(g, new(x - 3, y, 6, radius * .7f), Ink, null, 1); break;
            default: Ellipse(g, color, x - 5, y + radius * .5f, 10, 10); using (var p = new Pen(color, 5)) { g.DrawArc(p, x - radius * .5f, y - radius * .8f, radius, radius, 180, 250); g.DrawLine(p, x, y, x, y + radius * .3f); } break;
        }
    }
}
