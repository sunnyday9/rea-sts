using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using MegaCrit.Sts2.Core.Achievements;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Settings;
using MegaCrit.Sts2.Core.Timeline;
using MegaCrit.Sts2.GameInfo;

namespace MegaCrit.Sts2.Core.Runs.Metrics;

[JsonSourceGenerationOptions(WriteIndented = true, IncludeFields = true, UseStringEnumConverter = true, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, Converters = new Type[] { typeof(ModelIdMetricsConverter) })]
[JsonSerializable(typeof(RunMetrics))]
[JsonSerializable(typeof(AchievementMetric))]
[JsonSerializable(typeof(EpochMetric))]
[JsonSerializable(typeof(SettingsDataMetric))]
internal partial class MetricsSerializerContext : JsonSerializerContext
{
}
