namespace Spire.Core;

public enum GameScreen { Map, Combat, Reward, Shop, Rest, Event, Victory, Defeat }
public enum NodeKind { Combat, Elite, Rest, Shop, Event, Boss }
public enum CardKind { Attack, Skill, Power, Status }
public enum CardRarity { Basic, Common, Uncommon, Rare, Ancient, Token, Status }
public enum CardTarget { Enemy, Self, AllEnemies }
[Flags]
public enum CardKeyword { None = 0, Exhaust = 1, Ethereal = 2, Retain = 4, Innate = 8, Sly = 16, Unplayable = 32, MultiplayerOnly = 64, Eternal = 128 }

public sealed class CardInstance
{
    public string Id { get; set; } = "strike";
    public bool Upgraded { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int PersistentBonus { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? CombatCost { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? TurnCost { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public CardKeyword ExtraKeywords { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public CardKeyword TurnKeywords { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Inky { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? DeckIndex { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int BonusReplays { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool PlayedThisTurn { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ClearTurnCostOnPlay { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? TurnStarCost { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int UntilPlayedCostDelta { get; set; }
    public CardInstance() { }
    public CardInstance(string id, bool upgraded = false) { Id = id; Upgraded = upgraded; }
    public CardInstance Copy() => new(Id, Upgraded) { PersistentBonus = PersistentBonus, CombatCost = CombatCost,
        TurnCost = TurnCost, ExtraKeywords = ExtraKeywords, TurnKeywords = TurnKeywords, Inky = Inky, DeckIndex = DeckIndex,
        BonusReplays = BonusReplays, PlayedThisTurn = PlayedThisTurn, ClearTurnCostOnPlay = ClearTurnCostOnPlay,
        TurnStarCost = TurnStarCost, UntilPlayedCostDelta = UntilPlayedCostDelta };
}

public sealed record CardDefinition(string Id, string Name, int Cost, CardKind Kind,
    CardRarity Rarity, CardTarget Target, string Description, string UpgradedDescription,
    string CharacterId = "ironclad", int? UpgradedCost = null, int StarCost = 0, int? UpgradedStarCost = null,
    CardKeyword Keywords = CardKeyword.None, CardKeyword? UpgradedKeywords = null,
    string ChineseName = "", string ChineseDescription = "", string ChineseUpgradedDescription = "", bool CanUpgrade = true, string TargetScope = "");
public sealed record RelicDefinition(string Id, string Name, string Description, string CharacterId = "shared", string Rarity = "Common", string ChineseName = "", string ChineseDescription = "");
public sealed record PotionDefinition(string Id, string Name, string Description, string CharacterId, CardTarget Target, string ChineseName, string ChineseDescription);
public readonly record struct ActionResult(bool Success, string Message)
{
    public static ActionResult Ok(string message = "") => new(true, message);
    public static ActionResult Fail(string message) => new(false, message);
}

public sealed class MapNode
{
    public string Id { get; set; } = "";
    public int Row { get; set; }
    public int Column { get; set; }
    public NodeKind Kind { get; set; }
    public bool Visited { get; set; }
    // Missing in older checkpoints: retain their original adjacent-column routes.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? NextNodeIds { get; set; }
}

public sealed class EnemyState
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string ArtKey { get; set; } = "beast";
    public int Hp { get; set; }
    public int MaxHp { get; set; }
    public int Block { get; set; }
    public int Strength { get; set; }
    public int Vulnerable { get; set; }
    public int Weak { get; set; }
    public int Poison { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Doom { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, int>? Powers { get; set; }
    public int Move { get; set; }
    public string IntentKind { get; set; } = "attack";
    public string IntentText { get; set; } = "Attack";
    public int IntentDamage { get; set; }
    public int IntentHits { get; set; } = 1;
    public int IntentBlock { get; set; }
}

public sealed class BattleState
{
    public List<EnemyState> Enemies { get; set; } = [];
    public List<CardInstance> DrawPile { get; set; } = [];
    public List<CardInstance> Hand { get; set; } = [];
    public List<CardInstance> Discard { get; set; } = [];
    public List<CardInstance> Exhaust { get; set; } = [];
    public int Energy { get; set; } = 3;
    public int Turn { get; set; } = 1;
    public int Block { get; set; }
    public int Strength { get; set; }
    public int Dexterity { get; set; }
    public int Vulnerable { get; set; }
    public int Weak { get; set; }
    public int Frail { get; set; }
    public int CardsPlayed { get; set; }
    public Dictionary<string, int> Powers { get; set; } = [];
    public bool IsElite { get; set; }
    public bool IsBoss { get; set; }
    public string EncounterName { get; set; } = "Encounter";
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CharacterCombatState? Character { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CardChoice? Choice { get; set; }
}

public sealed class RewardState
{
    public int Gold { get; set; }
    public bool GoldClaimed { get; set; }
    public List<CardInstance> Cards { get; set; } = [];
    public bool CardClaimed { get; set; }
    public string? RelicId { get; set; }
    public bool RelicClaimed { get; set; }
    public string? PotionId { get; set; }
    public bool PotionClaimed { get; set; }
    public bool AfterBoss { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<List<CardInstance>>? BonusCardChoices { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int RemovalChoices { get; set; }
}

public sealed class ShopOffer
{
    public CardInstance? Card { get; set; }
    public string? RelicId { get; set; }
    public string? PotionId { get; set; }
    public int Price { get; set; }
    public bool Sold { get; set; }
}

public sealed class ShopState
{
    public List<ShopOffer> Offers { get; set; } = [];
    public int RemoveCost { get; set; } = 65;
    public bool RemoveUsed { get; set; }
}

public sealed class EventOption
{
    public string Label { get; set; } = "";
    public string Description { get; set; } = "";
}

public sealed class EventState
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Body { get; set; } = "";
    public List<EventOption> Options { get; set; } = [];
}

public sealed class GameState
{
    public int Version { get; set; } = 1;
    public uint Seed { get; set; }
    public uint RngState { get; set; }
    // Null preserves the exact shape and meaning of pre-character checkpoints.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? CharacterId { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, int>? RelicCounters { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public DecisionReplay? PendingDecision { get; set; }
    public GameScreen Screen { get; set; } = GameScreen.Map;
    public int Act { get; set; } = 1;
    public int Floor { get; set; }
    public int Hp { get; set; } = 80;
    public int MaxHp { get; set; } = 80;
    public int Gold { get; set; } = 99;
    public int CurrentRow { get; set; } = -1;
    public int CurrentColumn { get; set; } = 1;
    public List<MapNode> Nodes { get; set; } = [];
    public List<CardInstance> Deck { get; set; } = [];
    public List<string> Relics { get; set; } = [];
    public List<string> Potions { get; set; } = [];
    public BattleState? Battle { get; set; }
    public RewardState? Reward { get; set; }
    public ShopState? Shop { get; set; }
    public EventState? Event { get; set; }
    public int BattlesWon { get; set; }
    public List<string> Log { get; set; } = [];
}

// The game engine implements this API in GameSession.cs. The renderer consumes
// only these data objects and the catalog; no original game assembly is linked.
public sealed partial class GameSession
{
    public GameState State { get; private set; }
    public event Action? Changed;
    public GameSession(GameState state) { State = state; }
    private void Notify() { if (!_decisionExecuting) Changed?.Invoke(); }
}
