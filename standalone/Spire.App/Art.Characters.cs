using System.Drawing.Drawing2D;

namespace Spire.App;

internal static partial class Art
{
    internal static void Character(Graphics g, RectangleF area, string id, float time, int block)
    {
        if (id == "ironclad") { Hero(g, area, time, block); return; }
        var saved = g.Save();
        g.TranslateTransform(area.X, area.Y); g.ScaleTransform(area.Width / 180, area.Height / 246);
        float bob = MathF.Sin(time * 1.9f) * 2; g.TranslateTransform(0, bob);
        Color color = id switch { "silent" => Color.FromArgb(94, 154, 110), "regent" => Color.FromArgb(178, 132, 211), "necrobinder" => Color.FromArgb(101, 191, 182), _ => Color.FromArgb(105, 165, 199) };
        Ellipse(g, Color.FromArgb(80, 0, 0, 0), 26, 222, 131, 17);
        if (id == "defect")
        {
            Poly(g, Color.FromArgb(64, 85, 99), new(53, 88), new(122, 88), new(139, 167), new(117, 196), new(61, 196), new(42, 165));
            Poly(g, color, new(55, 22), new(115, 22), new(128, 72), new(101, 94), new(62, 77));
            Panel(g, new(67, 48, 48, 17), Ink, Gold, 4);
            Ellipse(g, Gold, 77, 50, 10, 10); Ellipse(g, Gold, 99, 50, 10, 10);
            Ellipse(g, color, 64, 111, 48, 48); Ellipse(g, Gold, 78, 126, 19, 19);
            Poly(g, color, new(47, 97), new(23, 112), new(16, 171), new(34, 177), new(60, 114));
            Poly(g, color, new(126, 97), new(154, 116), new(161, 173), new(142, 179), new(117, 114));
            Poly(g, color, new(60, 181), new(80, 188), new(72, 226), new(39, 226));
            Poly(g, color, new(103, 184), new(123, 180), new(143, 226), new(109, 226));
        }
        else
        {
            Poly(g, Color.FromArgb(22, 38, 43), new(61, 64), new(117, 64), new(146, 219), new(104, 230), new(93, 211), new(59, 232), new(29, 217));
            Poly(g, color, new(62, 75), new(86, 96), new(115, 75), new(134, 209), new(103, 198), new(85, 226), new(47, 211));
            Ellipse(g, Color.FromArgb(25, 38, 42), 56, 17, 66, 81);
            if (id == "silent")
            {
                Poly(g, Paper, new(63, 40), new(83, 51), new(106, 41), new(111, 74), new(87, 91), new(62, 73));
                Poly(g, Ink, new(66, 54), new(81, 63), new(71, 70)); Poly(g, Ink, new(103, 54), new(90, 63), new(102, 70));
                Poly(g, Paper, new(65, 39), new(37, 7), new(47, 49)); Poly(g, Paper, new(105, 39), new(137, 9), new(124, 52));
                Sword(g, new(5, 143, 28, 76), -.3f); Sword(g, new(139, 143, 28, 76), .3f);
            }
            else if (id == "regent")
            {
                Ellipse(g, Gold, 67, 41, 38, 38); Ellipse(g, Ink, 76, 54, 6, 7); Ellipse(g, Ink, 92, 54, 6, 7);
                Poly(g, Gold, new(52, 29), new(45, 0), new(72, 16), new(86, 0), new(102, 16), new(127, 0), new(119, 30));
                Sword(g, new(141, 96, 33, 129), .05f);
                for (int i = 0; i < 3; i++) Ellipse(g, Gold, 3 + i * 18, 90 + i * 15, 7, 7);
            }
            else
            {
                Poly(g, Paper, new(64, 43), new(108, 41), new(103, 82), new(77, 91), new(61, 70));
                Ellipse(g, Ink, 69, 54, 12, 13); Ellipse(g, Ink, 91, 53, 11, 13);
                for (int i = 0; i < 4; i++) Panel(g, new(75 + i * 6, 75, 3, 10), Ink, null, 1);
                using var staff = new Pen(Paper, 5); g.DrawLine(staff, 149, 54, 141, 228);
                Ellipse(g, color, 132, 33, 32, 39); Ellipse(g, Ink, 140, 43, 16, 19);
            }
        }
        if (block > 0) Shield(g, new(4, 128, 46, 67), Color.FromArgb(100, 161, 195));
        g.Restore(saved);
    }
}
