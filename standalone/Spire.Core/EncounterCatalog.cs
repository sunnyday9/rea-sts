using System.Collections.ObjectModel;

namespace Spire.Core;

public sealed record EnemyDefinition(string Id, string Name, string ArtKey, int BaseHp, int MoveCycle,
    bool IsBoss = false, string? SummonId = null)
{
    public int HealthInAct(int act) => BaseHp + (IsBoss ? 0 : (act - 1) * BaseHp / 5);
}

/// <summary>The encounter source used by both expedition generation and libraries.</summary>
public static class EncounterCatalog
{
    public static IReadOnlyDictionary<string, EnemyDefinition> Enemies { get; } = new ReadOnlyDictionary<string, EnemyDefinition>(new[]
    {
        new EnemyDefinition("mossjaw", "Mossjaw", "beast", 46, 3),
        new EnemyDefinition("sprout", "Thorn Sprout", "plant", 24, 3),
        new EnemyDefinition("crawler", "Cinder Crawler", "insect", 22, 1),
        new EnemyDefinition("brigand", "Ash Brigand", "raider", 40, 3),
        new EnemyDefinition("spore", "Spore Lantern", "plant", 28, 3),
        new EnemyDefinition("slime", "Glass Slime", "slime", 25, 3),
        new EnemyDefinition("cultist", "Hollow Acolyte", "cultist", 35, 3),
        new EnemyDefinition("sentinel", "Ruined Sentinel", "golem", 42, 2),
        new EnemyDefinition("ember", "Living Ember", "flame", 23, 3),
        new EnemyDefinition("moth", "Veil Moth", "insect", 31, 3),
        new EnemyDefinition("revenant", "Iron Revenant", "knight", 56, 3),
        new EnemyDefinition("lancer", "Dusk Lancer", "knight", 52, 3),
        new EnemyDefinition("leech", "Gilded Leech", "beast", 36, 3),
        new EnemyDefinition("prism", "Prism Watcher", "crystal", 46, 3),
        new EnemyDefinition("stoneguard", "Stoneguard", "golem", 78, 3),
        new EnemyDefinition("iron_warden", "THE IRON WARDEN", "boss", 115, 4, true),
        new EnemyDefinition("root_heart", "HEART OF THE GROVE", "tree", 160, 5, true, "sprout"),
        new EnemyDefinition("clockwork_king", "THE CLOCKWORK KING", "king", 210, 6, true)
    }.ToDictionary(e => e.Id, StringComparer.Ordinal));

    private static IReadOnlyList<IReadOnlyList<string>> Pool(params string[][] groups)
        => Array.AsReadOnly(groups.Select(group => (IReadOnlyList<string>)Array.AsReadOnly(group)).ToArray());
    private static readonly IReadOnlyList<IReadOnlyList<string>>[] Normal =
    [
        Pool(["mossjaw"], ["sprout", "crawler"], ["brigand"], ["slime", "slime"], ["spore", "sprout"]),
        Pool(["lancer"], ["cultist", "ember"], ["revenant"], ["moth", "crawler"], ["leech", "slime"]),
        Pool(["prism", "ember"], ["stoneguard"], ["revenant", "moth"], ["lancer", "brigand"], ["cultist", "leech"])
    ];
    private static readonly IReadOnlyList<IReadOnlyList<string>>[] Elite =
    [
        Pool(["stoneguard"], ["sentinel", "sentinel"]), Pool(["revenant", "spore"], ["lancer", "cultist"]), Pool(["prism", "prism"], ["stoneguard", "ember"])
    ];
    private static readonly IReadOnlyList<IReadOnlyList<string>>[] Boss =
    [Pool(["iron_warden"]), Pool(["root_heart"]), Pool(["clockwork_king"])];

    public static IReadOnlyList<IReadOnlyList<string>> Encounters(int act, NodeKind kind)
    {
        if (act is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(act));
        return kind switch { NodeKind.Combat => Normal[act - 1], NodeKind.Elite => Elite[act - 1], NodeKind.Boss => Boss[act - 1], _ => throw new ArgumentException("Not an encounter type.", nameof(kind)) };
    }
    public static EnemyState CreateEnemy(string id, int act)
    {
        if (act is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(act));
        EnemyDefinition definition = Enemies.TryGetValue(id, out var enemy) ? enemy : throw new ArgumentException("Unknown enemy: " + id, nameof(id));
        int hp = definition.HealthInAct(act);
        return new EnemyState { Id = id, Name = definition.Name, ArtKey = definition.ArtKey, Hp = hp, MaxHp = hp };
    }
}
