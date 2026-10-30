using System.Text.Json;

namespace Spire.Core;

internal static class CharacterItemData
{
    private static readonly Entry[] Entries = Read();
    internal static IReadOnlyList<RelicDefinition> Relics { get; } = Entries.Where(e => e.Kind == "relic")
        .Select(e => new RelicDefinition(e.Id, e.EnglishName, e.Description, e.CharacterId, e.Rarity, e.ChineseName, e.DescriptionZh)).ToArray();
    internal static IReadOnlyDictionary<string, PotionDefinition> Potions { get; } = Entries.Where(e => e.Kind == "potion")
        .Select(e => new PotionDefinition(e.Id, e.EnglishName, e.Description, e.CharacterId, Enum.Parse<CardTarget>(e.Target), e.ChineseName, e.DescriptionZh)).ToDictionary(e => e.Id);
    private static Entry[] Read()
    {
        var assembly = typeof(CharacterItemData).Assembly; var entries = new List<Entry>();
        foreach (string resource in assembly.GetManifestResourceNames().Where(n => n.EndsWith(".items.json", StringComparison.Ordinal)).Order())
        {
            using var stream = assembly.GetManifestResourceStream(resource)!;
            entries.AddRange(JsonSerializer.Deserialize<List<Entry>>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? []);
        }
        return entries.ToArray();
    }
    private sealed class Entry
    {
        public string Kind { get; set; } = "";
        public string Id { get; set; } = "";
        public string EnglishName { get; set; } = "";
        public string ChineseName { get; set; } = "";
        public string Description { get; set; } = "";
        public string DescriptionZh { get; set; } = "";
        public string CharacterId { get; set; } = "";
        public string Rarity { get; set; } = "";
        public string Target { get; set; } = "Self";
    }
}
