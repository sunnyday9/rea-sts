using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MegaCrit.Sts2.Core.Localization;

[JsonSourceGenerationOptions(WriteIndented = true, IncludeFields = true, UseStringEnumConverter = true)]
[JsonSerializable(typeof(Dictionary<string, SerializableDynamicVar>))]
internal partial class SerializableDynamicVarDictionarySerializerContext : JsonSerializerContext
{
}
