using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using MegaCrit.Sts2.Core.Achievements;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Entities.Rngs;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Badges;
using MegaCrit.Sts2.Core.Nodes.Screens.FeedbackScreen;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Platform.Null;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves.MapDrawing;
using MegaCrit.Sts2.Core.Saves.Migrations;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Unlocks;

namespace MegaCrit.Sts2.Core.Saves;

[JsonSourceGenerationOptions(WriteIndented = true, IncludeFields = true, ReadCommentHandling = JsonCommentHandling.Skip, Converters = new Type[]
{
	typeof(ModelIdRunSaveConverter),
	typeof(SnakeCaseJsonStringEnumConverter<Achievement>),
	typeof(SnakeCaseJsonStringEnumConverter<AspectRatioSetting>),
	typeof(SnakeCaseJsonStringEnumConverter<VSyncType>),
	typeof(SnakeCaseJsonStringEnumConverter<GameMode>),
	typeof(SnakeCaseJsonStringEnumConverter<RelicRarity>),
	typeof(SnakeCaseJsonStringEnumConverter<RunRngType>),
	typeof(SnakeCaseJsonStringEnumConverter<PlayerRngType>),
	typeof(SnakeCaseJsonStringEnumConverter<MapPointType>),
	typeof(SnakeCaseJsonStringEnumConverter<ModSource>),
	typeof(SnakeCaseJsonStringEnumConverter<PlatformType>),
	typeof(SnakeCaseJsonStringEnumConverter<RewardType>),
	typeof(SnakeCaseJsonStringEnumConverter<RoomType>),
	typeof(SnakeCaseJsonStringEnumConverter<EpochState>),
	typeof(SnakeCaseJsonStringEnumConverter<FastModeType>),
	typeof(SnakeCaseJsonStringEnumConverter<CardCreationSource>),
	typeof(SnakeCaseJsonStringEnumConverter<CardRarityOddsType>),
	typeof(SnakeCaseJsonStringEnumConverter<ControllerMappingType>),
	typeof(SnakeCaseJsonStringEnumConverter<BadgeRarity>)
}, UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip, GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(NullLeaderboardFile))]
[JsonSerializable(typeof(SerializableRun))]
[JsonSerializable(typeof(FeedbackData))]
[JsonSerializable(typeof(SettingsSave))]
[JsonSerializable(typeof(PrefsSave))]
[JsonSerializable(typeof(ProfileSave))]
[JsonSerializable(typeof(SerializableProgress))]
[JsonSerializable(typeof(RunHistory))]
[JsonSerializable(typeof(List<MigratingData>))]
[JsonSerializable(typeof(List<List<PlayerMapPointHistoryEntry>>))]
[JsonSerializable(typeof(ModManifest))]
[JsonSerializable(typeof(JsonObject))]
[JsonSerializable(typeof(List<JsonNode>))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(List<Dictionary<string, object>>))]
[JsonSerializable(typeof(List<NullMultiplayerName>))]
internal partial class MegaCritSerializerContext : JsonSerializerContext
{
	public static JsonSerializerOptions DefaultGeneratedSerializerOptions => Default.GeneratedSerializerOptions;
}
