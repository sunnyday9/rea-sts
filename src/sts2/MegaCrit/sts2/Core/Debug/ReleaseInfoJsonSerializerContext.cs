using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MegaCrit.Sts2.Core.Debug;

[JsonSourceGenerationOptions(WriteIndented = true, UseStringEnumConverter = true, Converters = new Type[] { typeof(CustomDateTimeConverter) })]
[JsonSerializable(typeof(ReleaseInfo))]
internal partial class ReleaseInfoJsonSerializerContext : JsonSerializerContext
{
}
