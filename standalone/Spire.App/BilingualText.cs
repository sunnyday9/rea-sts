using System.Drawing.Drawing2D;
using System.Text.RegularExpressions;

namespace Spire.App;

// One owner for font metrics, combat-term recognition, fitting and bounded reuse.
// Both native window drawing and bitmap fixtures use this same drawing interface.
internal sealed class BilingualText : IDisposable
{
    private readonly Dictionary<(string Language, float Size, bool Bold, bool Serif), Font> _fonts = [];
    private readonly Dictionary<LayoutKey, Layout> _layouts = [];
    private readonly Queue<LayoutKey> _insertionOrder = [];
    private readonly Dictionary<SurfaceKey, Bitmap> _surfaces = [];
    private readonly Queue<SurfaceKey> _surfaceOrder = [];
    private long _surfacePixels;
    private const long PixelBudget = 8_000_000;
    private const int Capacity = 256;
    private static readonly Regex Words = new(@"[A-Za-z]+(?:['’-][A-Za-z]+)*|[^\S\n]+|\n|.", RegexOptions.Compiled);
    private sealed record LayoutKey(string Language, string Text, float Width, float Height, float Size, float DpiX, float DpiY);
    private sealed record Run(string Word, float Width, int Term);
    private sealed record SurfaceKey(LayoutKey Layout, int Color, bool Dark, StringAlignment Alignment, float ScaleX, float ScaleY, System.Drawing.Text.TextRenderingHint Hint);
    private sealed record Layout(Run[][] Lines, float[] Widths, float Size, float LineHeight, bool Overflow);
    internal int PreparedLayouts { get; private set; }
    internal int CachedLayouts => _layouts.Count;
    internal long CachedPixels => _surfacePixels;

    internal Font FontOf(string language, float size, bool bold = false, bool serif = false)
    {
        var key = (language, size, bold, serif);
        if (!_fonts.TryGetValue(key, out Font? font))
            _fonts[key] = font = new Font(language == "zh-CN" ? "Microsoft YaHei UI" : serif ? "Georgia" : "Segoe UI", size,
                bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
        return font;
    }

    internal void Draw(Graphics g, Localization locale, string source, RectangleF rect, float size = 14,
        Color? color = null, bool dark = false, StringAlignment align = StringAlignment.Near, bool requireFit = false)
    {
        string text = locale.T(source);
        var key = new LayoutKey(locale.Language, text, rect.Width, rect.Height, size, g.DpiX, g.DpiY);
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        if (!_layouts.TryGetValue(key, out Layout? layout))
        {
            layout = Prepare(g, locale, text, rect.Size, size, format);
            if (_layouts.Count == Capacity) _layouts.Remove(_insertionOrder.Dequeue());
            _layouts.Add(key, layout); _insertionOrder.Enqueue(key); PreparedLayouts++;
        }
        if (requireFit && layout.Overflow) throw new InvalidOperationException("Rich text overflows its fixture bounds: " + source);
        using var transform = g.Transform;
        float[] matrix = transform.Elements;
        float scaleX = Math.Max(.01f, MathF.Abs(matrix[0])), scaleY = Math.Max(.01f, MathF.Abs(matrix[3]));
        var surfaceKey = new SurfaceKey(key, (color ?? Art.Paper).ToArgb(), dark, align, scaleX, scaleY, g.TextRenderingHint);
        if (!_surfaces.TryGetValue(surfaceKey, out Bitmap? surface))
        {
            surface = new Bitmap(Math.Max(1, (int)Math.Ceiling(rect.Width * scaleX)), Math.Max(1, (int)Math.Ceiling(rect.Height * scaleY)));
            surface.SetResolution(g.DpiX, g.DpiY);
            using (Graphics raster = Graphics.FromImage(surface))
            {
                raster.SmoothingMode = g.SmoothingMode; raster.TextRenderingHint = g.TextRenderingHint;
                raster.ScaleTransform(scaleX, scaleY);
                DrawPrepared(raster, locale.Language, layout, new(0, 0, rect.Width, rect.Height), color, dark, align, format);
            }
            while (_surfaceOrder.Count > 0 && (_surfaces.Count >= 128 || _surfacePixels + (long)surface.Width * surface.Height > PixelBudget))
            {
                SurfaceKey oldest = _surfaceOrder.Dequeue(); Bitmap discarded = _surfaces[oldest];
                _surfacePixels -= (long)discarded.Width * discarded.Height; _surfaces.Remove(oldest); discarded.Dispose();
            }
            if ((long)surface.Width * surface.Height <= PixelBudget)
            { _surfaces.Add(surfaceKey, surface); _surfaceOrder.Enqueue(surfaceKey); _surfacePixels += (long)surface.Width * surface.Height; }
        }
        var clip = g.Save(); g.SetClip(rect, CombineMode.Intersect);
        try { g.DrawImage(surface, new RectangleF(rect.X, rect.Y, surface.Width / scaleX, surface.Height / scaleY), new RectangleF(0, 0, surface.Width, surface.Height), GraphicsUnit.Pixel); }
        finally { g.Restore(clip); if (!_surfaces.ContainsKey(surfaceKey)) surface.Dispose(); }
    }

    private void DrawPrepared(Graphics g, string language, Layout layout, RectangleF rect, Color? color, bool dark, StringAlignment align, StringFormat format)
    {
        var clip = g.Save(); g.SetClip(rect, CombineMode.Intersect);
        try
        {
            float y = rect.Y;
            for (int line = 0; line < layout.Lines.Length; line++)
            {
                float width = layout.Widths[line];
                float x = rect.X + (align == StringAlignment.Center ? (rect.Width - width) / 2 : align == StringAlignment.Far ? rect.Width - width : 0);
                foreach (Run run in layout.Lines[line])
                {
                    Color ink = run.Term >= 0 ? (dark ? CombatTerms.All[run.Term].Dark : CombatTerms.All[run.Term].Light) : color ?? Art.Paper;
                    using var brush = new SolidBrush(ink);
                    g.DrawString(run.Word, FontOf(language, layout.Size, run.Term >= 0), brush, new PointF(x, y), format);
                    if (run.Term >= 0) Art.Line(g, Color.FromArgb(100, ink), .8f, new(x, y + layout.LineHeight - 3), new(x + run.Width, y + layout.LineHeight - 3));
                    x += run.Width;
                }
                y += layout.LineHeight;
            }
        }
        finally { g.Restore(clip); }
    }

    private Layout Prepare(Graphics g, Localization locale, string text, SizeF bounds, float initialSize, StringFormat format)
    {
        string[] tokens = Words.Matches(text).Select(m => m.Value).ToArray();
        string[] terms = CombatTerms.All.Select(t => locale.T(t.Key)).ToArray();
        var words = new List<(string Word, int Term)>();
        for (int index = 0; index < tokens.Length; index++)
        {
            string word = tokens[index]; int term = -1;
            for (int t = 0; t < terms.Length; t++)
            {
                if (locale.Chinese && index + terms[t].Length <= tokens.Length && string.Concat(tokens.Skip(index).Take(terms[t].Length)) == terms[t])
                { word = terms[t]; index += terms[t].Length - 1; term = t; break; }
                if (!locale.Chinese && (word.Equals(terms[t], StringComparison.OrdinalIgnoreCase) || word.Equals(terms[t] + "s", StringComparison.OrdinalIgnoreCase))) { term = t; break; }
            }
            words.Add((word, term));
        }
        for (float size = initialSize; ; size -= .5f)
        {
            var lines = new List<Run[]>(); var line = new List<Run>(); float lineWidth = 0;
            foreach (var word in words)
            {
                if (word.Word == "\n") { lines.Add(line.ToArray()); line.Clear(); lineWidth = 0; continue; }
                float width = g.MeasureString(word.Word, FontOf(locale.Language, size, word.Term >= 0), PointF.Empty, format).Width;
                if (lineWidth + width > bounds.Width && line.Count > 0)
                {
                    if (locale.Chinese && "，。！？；：、）】".Contains(word.Word) && line.Count > 1)
                    { Run previous = line[^1]; line.RemoveAt(line.Count - 1); lines.Add(line.ToArray()); line = [previous]; lineWidth = previous.Width; }
                    else { lines.Add(line.ToArray()); line.Clear(); lineWidth = 0; }
                }
                if (line.Count == 0 && string.IsNullOrWhiteSpace(word.Word)) continue;
                line.Add(new(word.Word, width, word.Term)); lineWidth += width;
            }
            if (line.Count > 0) lines.Add(line.ToArray());
            float height = FontOf(locale.Language, size).GetHeight(g) + 3;
            if (lines.Count * height > bounds.Height && size > 10) continue;
            return new(lines.ToArray(), lines.Select(l => l.Sum(r => r.Width)).ToArray(), size, height, lines.Count * height > bounds.Height + 1);
        }
    }
    public void Dispose()
    {
        foreach (Font font in _fonts.Values) font.Dispose();
        foreach (Bitmap bitmap in _surfaces.Values) bitmap.Dispose();
        _fonts.Clear(); _layouts.Clear(); _insertionOrder.Clear(); _surfaces.Clear(); _surfaceOrder.Clear(); _surfacePixels = 0;
    }
}
