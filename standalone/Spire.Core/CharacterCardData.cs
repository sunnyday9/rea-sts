using System.Text.Json;

namespace Spire.Core;

internal static class CharacterCardData
{
    internal static IEnumerable<CardDefinition> Load()
    {
        var assembly = typeof(CharacterCardData).Assembly;
        foreach (string resource in assembly.GetManifestResourceNames().Where(n => n.Contains(".Content.") && n.EndsWith(".cards.json", StringComparison.Ordinal)).Order())
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            var entries = JsonSerializer.Deserialize<List<Entry>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidDataException("Character card definitions are missing.");
            foreach (var e in entries)
            {
                CardKeyword keywords = Flags(e.Keywords), upgraded = Flags(e.UpgradedKeywords);
                if (e.MultiplayerOnly) { keywords |= CardKeyword.MultiplayerOnly; upgraded |= CardKeyword.MultiplayerOnly; }
                yield return new(e.Id, e.EnglishName, e.EnergyCost, Enum.Parse<CardKind>(e.Kind), Enum.Parse<CardRarity>(e.Rarity),
                    Enum.Parse<CardTarget>(e.Target), e.BaseDescription, e.UpgradedDescription, e.CharacterId,
                    e.UpgradedEnergyCost, e.StarCost, e.UpgradedStarCost, keywords, upgraded,
                    e.ChineseName, e.BaseDescriptionZh, e.UpgradedDescriptionZh, e.CanUpgrade ?? true, e.TargetScope);
            }
        }
    }
    private static CardKeyword Flags(string[] values)
    {
        CardKeyword flags = CardKeyword.None;
        foreach (string value in values) flags |= Enum.Parse<CardKeyword>(value);
        return flags;
    }
    private sealed class Entry
    {
        public string Id { get; set; } = "";
        public string EnglishName { get; set; } = "";
        public string ChineseName { get; set; } = "";
        public string CharacterId { get; set; } = "";
        public int EnergyCost { get; set; }
        public int UpgradedEnergyCost { get; set; }
        public int StarCost { get; set; }
        public int UpgradedStarCost { get; set; }
        public string Kind { get; set; } = "";
        public string Rarity { get; set; } = "";
        public string Target { get; set; } = "";
        public string TargetScope { get; set; } = "";
        public string[] Keywords { get; set; } = [];
        public string[] UpgradedKeywords { get; set; } = [];
        public bool MultiplayerOnly { get; set; }
        public bool? CanUpgrade { get; set; }
        public string BaseDescription { get; set; } = "";
        public string UpgradedDescription { get; set; } = "";
        public string BaseDescriptionZh { get; set; } = "";
        public string UpgradedDescriptionZh { get; set; } = "";
    }
}
