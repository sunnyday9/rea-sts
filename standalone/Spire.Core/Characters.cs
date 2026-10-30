using System.Collections.ObjectModel;

namespace Spire.Core;

public sealed record CharacterDefinition(string Id, string Name, int StartingHp,
    IReadOnlyList<string> StartingDeck, string StartingRelic, string Description);

public static class Characters
{
    private static IReadOnlyList<string> Deck(string strike, int attacks, string defend, int skills, params string[] specials)
        => Array.AsReadOnly(Enumerable.Repeat(strike, attacks).Concat(Enumerable.Repeat(defend, skills)).Concat(specials).ToArray());

    public static IReadOnlyDictionary<string, CharacterDefinition> All { get; } = new ReadOnlyDictionary<string, CharacterDefinition>(new[]
    {
        new CharacterDefinition("ironclad", "Ironclad", 80, Deck("strike", 5, "defend", 4, "bash"), "burning_blood", "Strength, self-sacrifice and exhausting cards."),
        new CharacterDefinition("silent", "Silent", 70, Deck("silent_strike", 5, "silent_defend", 5, "neutralize", "survivor"), "ring_of_the_snake", "Poison, Shivs and active discard combinations."),
        new CharacterDefinition("regent", "Regent", 75, Deck("regent_strike", 4, "regent_defend", 4, "falling_star", "venerate"), "divine_right", "Gather Stars and Forge a Sovereign Blade."),
        new CharacterDefinition("necrobinder", "Necrobinder", 66, Deck("necrobinder_strike", 4, "necrobinder_defend", 4, "bodyguard", "unleash"), "bound_phylactery", "Summon Osty, harvest Souls and inflict Doom."),
        new CharacterDefinition("defect", "Defect", 75, Deck("defect_strike", 4, "defect_defend", 4, "zap", "dualcast"), "cracked_core", "Channel and evoke elemental Orbs with Focus.")
    }.ToDictionary(c => c.Id, StringComparer.Ordinal));

    public static CharacterDefinition Get(string? id) => All.TryGetValue(id ?? "ironclad", out var character)
        ? character : throw new ArgumentException("Unknown character.", nameof(id));
    public static bool IsStarterRelic(string id) => All.Values.Any(c => c.StartingRelic == id);
}

public enum OrbKind { Lightning, Frost, Dark, Plasma, Glass }
public sealed class OrbState
{
    public OrbKind Kind { get; set; }
    public int Charge { get; set; }
}

public sealed class CharacterCombatState
{
    public int Stars { get; set; }
    public int OstyHp { get; set; }
    public int OstyMaxHp { get; set; }
    public int OstyStrength { get; set; }
    public int Focus { get; set; }
    public int OrbSlots { get; set; }
    public List<OrbState> Orbs { get; set; } = [];
    public int ForgedDamage { get; set; }
    public int CardsDiscarded { get; set; }
    public int CardsDiscardedThisTurn { get; set; }
    public int AttacksThisTurn { get; set; }
    public int SkillsThisTurn { get; set; }
    public int PowersThisTurn { get; set; }
    public int CardsDrawnThisTurn { get; set; }
    public int CardsDrawn { get; set; }
    public int ShivsPlayedThisTurn { get; set; }
    public int EnergySpentThisTurn { get; set; }
    public List<DeferredCardPlay> DeferredPlays { get; set; } = [];
    public List<CardInstance> CardsNextTurn { get; set; } = [];
    public int ExtraCardRewards { get; set; }
    public int LightningChannels { get; set; }
    public int OrbChannels { get; set; }
    public int ZeroCostAttacksThisTurn { get; set; }
    public int LogicalCardsPlayedThisTurn { get; set; }
    public int StatusesDrawnThisTurn { get; set; }
    public bool DamagedSinceLastTurnStart { get; set; }
    public int StarsGainedThisTurn { get; set; }
    public int ManualPlaysThisTurn { get; set; }
    public int GeneratedCards { get; set; }
    public int OrbitEnergyRemainder { get; set; }
    public bool PaleBlueDotTriggered { get; set; }
    public bool EndTurnAfterResolution { get; set; }
    public int OstyAttacksThisTurn { get; set; }
    public int EtherealPlayed { get; set; }
    public int ExtraDrawsThisTurn { get; set; }
    public bool AppliedDoomThisTurn { get; set; }
    public int PlayerDoom { get; set; }
    public int CardsFinishedThisCombat { get; set; }
    public int AutomationDrawCounter { get; set; }
    public int PanacheCounter { get; set; }
    public bool NostalgiaUsed { get; set; }
    public bool MiniRegentTriggered { get; set; }
    public bool RegaliteTriggered { get; set; }
    public List<TimedBlast> Bombs { get; set; } = [];
    public Dictionary<int, int> HitsToEnemyThisTurn { get; set; } = [];
    public List<CardPlayResolution> InFlight { get; set; } = [];
}

public sealed class DeferredCardPlay
{
    public CardInstance Card { get; set; } = new();
    public int ParentDepth { get; set; }
}

public sealed class CardPlayResolution
{
    public CardInstance Card { get; set; } = new();
    public int TargetIndex { get; set; } = -1;
    public int EnergySpent { get; set; }
    public int EnergyValue { get; set; }
    public int StarsSpent { get; set; }
    public int StarValue { get; set; }
    public bool Exhaust { get; set; }
    public bool Duplicate { get; set; }
    public int AfterimageBlock { get; set; }
    public int SerpentDamage { get; set; }
    public int ExtraPlays { get; set; }
    public int StormChannels { get; set; }
    public int SubroutineEnergy { get; set; }
    public int MonologueStrength { get; set; }
    public int PanacheDamage { get; set; }
    public Dictionary<int, int> Strangle { get; set; } = [];
    public Dictionary<int, int> Oblivion { get; set; } = [];
}

public sealed class TimedBlast
{
    public int Damage { get; set; }
    public int TurnsLeft { get; set; } = 3;
}

public enum CardChoiceZone { Hand, Draw, Discard, Exhaust, Offered }
public enum CardChoiceAction { Discard, Exhaust, ReturnToHand, PutOnTop, Retain, Upgrade, Duplicate, Transform, GiveSly, Nightmare, AutoPlay, GiveEthereal, Transfigure }

// The choice itself is checkpointed. No delegates or renderer-only references
// are needed to resume a card that is waiting for the player's selection.
public sealed class CardChoice
{
    public string SourceId { get; set; } = "";
    public bool Upgraded { get; set; }
    public CardChoiceZone Zone { get; set; }
    public CardChoiceAction Action { get; set; }
    public int Minimum { get; set; }
    public int Maximum { get; set; }
    public List<int> AllowedIndices { get; set; } = [];
    public List<CardInstance> Offered { get; set; } = [];
    public int TargetIndex { get; set; } = -1;
    public int Amount { get; set; }
    public string Continuation { get; set; } = "";
}
