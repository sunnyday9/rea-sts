using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Spire.Core;

namespace Spire.App;

// Presentation only: saved card IDs, rules, RNG and run serialization stay invariant.
internal sealed class Localization
{
    private readonly Dictionary<string, string> _zh = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<(Regex Pattern, string Translation)> _templates = [];
    private readonly Dictionary<string, string> _cache = new(StringComparer.Ordinal);
    internal string Language { get; private set; } = "en";
    internal bool Chinese => Language == "zh-CN";
    internal Localization()
    {
        using var stream = typeof(Localization).Assembly.GetManifestResourceStream("Spire.App.Locales.zh-CN.tsv")
            ?? throw new InvalidOperationException("Chinese locale resource missing.");
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is string line)
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith('#')) continue;
            string[] pair = line.Split('\t');
            if (pair.Length != 2) throw new InvalidDataException("Invalid locale row: " + line);
            string english = pair[0].Replace("\\n", "\n"), chinese = pair[1].Replace("\\n", "\n");
            if (!_zh.TryAdd(english, chinese) && _zh[english] != chinese) throw new InvalidDataException("Conflicting locale row: " + english);
            if (!english.Contains("{0}")) continue;
            string expression = Regex.Escape(english);
            for (int i = 0; i < 8; i++) expression = expression.Replace(Regex.Escape("{" + i + "}"), "(?<p" + i + ">.+?)");
            _templates.Add((new Regex("^" + expression + "$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(100)), chinese));
        }
        using var cards = new StreamReader(typeof(Localization).Assembly.GetManifestResourceStream("Spire.App.Locales.cards.zh-CN.tsv")!);
        while (cards.ReadLine() is string row)
        {
            if (row.StartsWith('#') || string.IsNullOrWhiteSpace(row)) continue;
            string[] data = row.Split('\t');
            if (data.Length != 4) throw new InvalidDataException("Invalid card translation: " + row);
            CardDefinition card = Catalog.GetCard(data[0]);
            _zh[card.Name] = data[1]; _zh[card.Description] = data[2]; _zh[card.UpgradedDescription] = data[3];
        }
        foreach (CardDefinition card in Catalog.Cards.Values.Where(c => c.ChineseName.Length > 0))
        {
            _zh.TryAdd(card.Name, card.ChineseName);
            _zh[card.Description] = card.ChineseDescription;
            _zh[card.UpgradedDescription] = card.ChineseUpgradedDescription;
        }
        foreach (RelicDefinition relic in Catalog.Relics.Values.Where(r => r.ChineseName.Length > 0))
        { _zh[relic.Name] = relic.ChineseName; _zh[relic.Description] = relic.ChineseDescription; }
        foreach (string id in Catalog.PotionIds)
            if (Catalog.CharacterPotion(id) is { } potion)
            { _zh[potion.Name] = potion.ChineseName; _zh[potion.Description] = potion.ChineseDescription; }
        _templates.Sort((a, b) => b.Pattern.ToString().Length.CompareTo(a.Pattern.ToString().Length));
    }
    internal void Set(string language) => Language = language is "en" or "zh-CN" ? language : "en";
    internal bool Has(string english) => _zh.ContainsKey(english);
    internal string T(string text)
    {
        if (!Chinese || string.IsNullOrEmpty(text)) return text;
        if (_cache.TryGetValue(text, out string? translated)) return translated;
        return _cache[text] = Translate(text, 0);
    }
    private string Translate(string text, int depth)
    {
        if (!Chinese || string.IsNullOrEmpty(text) || depth > 4) return text;
        if (_zh.TryGetValue(text, out string? exact)) return exact;
        if (text.EndsWith('+')) return Translate(text[..^1], depth + 1) + "+";
        foreach (var (pattern, translation) in _templates)
        {
            Match match = pattern.Match(text);
            if (!match.Success) continue;
            return Regex.Replace(translation, @"\{(\d)\}", token => Translate(match.Groups["p" + token.Groups[1].Value].Value, depth + 1));
        }
        // Compose translated names/descriptions without translating identifiers or numbers.
        foreach (string separator in new[] { "\n", "  —  ", " & ", ": " })
            if (text.Contains(separator)) return string.Join(separator, text.Split(separator).Select(part => Translate(part, depth + 1)));
        if (text.EndsWith('.')) return Translate(text[..^1], depth + 1) is string shortText && shortText != text[..^1] ? shortText + "。" : text;
        return text;
    }
    internal void Load(string path)
    {
        if (!File.Exists(path)) return;
        var settings = JsonSerializer.Deserialize<LanguageSettings>(File.ReadAllText(path));
        Set(settings?.Language ?? "en");
    }
    internal void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(new LanguageSettings(Language), new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, path, true);
    }
    private sealed record LanguageSettings(string Language);
}
