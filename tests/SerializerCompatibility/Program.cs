using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

// One assembly per invocation; comparison uses a saved baseline report.
try
{
    var options = ParseArguments(args);
    var assemblyPath = Path.GetFullPath(Required(options, "--assembly"));
    var dependenciesPath = Path.GetFullPath(Required(options, "--dependencies"));
    var releaseInfoPath = Path.GetFullPath(Required(options, "--release-info"));
    using var loadScope = new TargetAssemblyScope(dependenciesPath);
    var assembly = loadScope.LoadFromAssemblyPath(assemblyPath);
    var fixtures = new List<FixtureResult>();

    Type TargetType(string name) => assembly.GetType(name, throwOnError: true)!;
    JsonSerializerContext Context(string name) =>
        (JsonSerializerContext)(TargetType(name).GetProperty(
            "Default", BindingFlags.Public | BindingFlags.Static)!.GetValue(null)
            ?? throw new InvalidOperationException($"Null serializer context: {name}"));

    var releaseJson = File.ReadAllText(releaseInfoPath);
    using (var document = JsonDocument.Parse(releaseJson))
    {
        var root = document.RootElement;
        var expected = Values(
            ("Commit", root.GetProperty("commit").GetString()),
            ("Version", root.GetProperty("version").GetString()),
            ("Date", DateTime.Parse(root.GetProperty("date").GetString()!,
                CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal |
                DateTimeStyles.AssumeUniversal).ToUniversalTime().ToString("O")),
            ("Branch", root.GetProperty("branch").GetString()),
            ("MainAssemblyHash", root.GetProperty("main_assembly_hash").GetInt32()
                .ToString(CultureInfo.InvariantCulture)));
        fixtures.Add(RoundTrip("release-info",
            Context("MegaCrit.Sts2.Core.Debug.ReleaseInfoJsonSerializerContext"),
            TargetType("MegaCrit.Sts2.Core.Debug.ReleaseInfo"), releaseJson,
            value => Snapshot(value, expected.Keys), expected));
    }

    const string dynamicJson = """
        {
          "decimal": {"type":"Decimal","decimal_value":12345.6789012345678901234567},
          "negative": {"type":"Decimal","decimal_value":-0.125},
          "true": {"type":"Bool","bool_value":true},
          "false": {"type":"Bool","bool_value":false},
          "unicode": {"type":"String","string_value":"Spire 静态 \"quotes\"\nline"},
          "empty": {"type":"String","string_value":""},
          "dynamic-string": {"type":"DynamicString","string_value":"damage={Damage}"},
          "base-dynamic": {"type":"BaseDynamic","decimal_value":-7.5},
          "none": {"type":"None"}
        }
        """;
    var dynamicType = TargetType("MegaCrit.Sts2.Core.Localization.SerializableDynamicVar");
    var dictionaryType = typeof(Dictionary<,>).MakeGenericType(typeof(string), dynamicType);
    var expectedDynamic = new SortedDictionary<string, string?>(StringComparer.Ordinal);
    using (var document = JsonDocument.Parse(dynamicJson))
    {
        foreach (var item in document.RootElement.EnumerateObject())
        {
            var value = item.Value;
            expectedDynamic[$"{item.Name}.type"] = value.GetProperty("type").GetString();
            expectedDynamic[$"{item.Name}.decimalValue"] =
                value.TryGetProperty("decimal_value", out var number)
                    ? number.GetDecimal().ToString(CultureInfo.InvariantCulture) : "0";
            expectedDynamic[$"{item.Name}.boolValue"] =
                value.TryGetProperty("bool_value", out var boolean) && boolean.GetBoolean()
                    ? "true" : "false";
            expectedDynamic[$"{item.Name}.stringValue"] =
                value.TryGetProperty("string_value", out var text) ? text.GetString() : null;
        }
    }
    fixtures.Add(RoundTrip("dynamic-var-dictionary",
        Context("MegaCrit.Sts2.Core.Localization.SerializableDynamicVarDictionarySerializerContext"),
        dictionaryType, dynamicJson, DynamicSnapshot, expectedDynamic));

    fixtures.Add(RoundTrip("save-int64",
        Context("MegaCrit.Sts2.Core.Saves.MegaCritSerializerContext"),
        typeof(long), "9223372036854775000",
        value => Values(("Value", Scalar(value))),
        Values(("Value", "9223372036854775000"))));

    var achievementValues = Values(("BuildId", "fixture-build"),
        ("Achievement", "fixture-achievement"), ("TotalAchievements", "3"),
        ("TotalPlaytime", "1234567890123"), ("TotalRuns", "17"));
    fixtures.Add(RoundTrip("achievement-metric",
        Context("MegaCrit.Sts2.Core.Runs.Metrics.MetricsSerializerContext"),
        TargetType("MegaCrit.Sts2.Core.Achievements.AchievementMetric"),
        """
        {"buildId":"fixture-build","achievement":"fixture-achievement",
         "totalAchievements":3,"totalPlaytime":1234567890123,"totalRuns":17}
        """, value => Snapshot(value, achievementValues.Keys), achievementValues));

    var keywordValues = Values(("Name", "fixture-keyword"),
        ("BotKeyword", "bot_fixture"), ("BotText", "Text 静态\nsecond line"));
    fixtures.Add(RoundTrip("game-info-keyword",
        Context("MegaCrit.Sts2.GameInfo.GameInfoUploaderSerializerContext"),
        TargetType("MegaCrit.Sts2.GameInfo.Objects.Keywords"),
        """
        {"name":"fixture-keyword","bot_keyword":"bot_fixture","bot_text":"Text 静态\nsecond line"}
        """, value => Snapshot(value, keywordValues.Keys), keywordValues));

    var comparison = new List<ComparisonResult>();
    if (options.TryGetValue("--baseline-report", out var baselinePath))
    {
        var baseline = JsonSerializer.Deserialize<CompatibilityReport>(
            File.ReadAllText(baselinePath))
            ?? throw new InvalidOperationException("Invalid baseline report.");
        if (!baseline.Success || baseline.Fixtures.Count != fixtures.Count)
            throw new InvalidOperationException("Baseline failed or has different fixture coverage.");
        foreach (var fixture in fixtures)
        {
            var original = baseline.Fixtures.Single(item => item.Name == fixture.Name);
            comparison.Add(new ComparisonResult(fixture.Name,
                JsonNode.DeepEquals(JsonNode.Parse(original.SerializedJson),
                    JsonNode.Parse(fixture.SerializedJson)),
                original.TypedValues.SequenceEqual(fixture.TypedValues),
                original.SerializedJson == fixture.SerializedJson));
        }
    }

    var success = fixtures.All(item => item.TypedRoundTripPassed) &&
        comparison.All(item => item.JsonEquivalent && item.TypedValuesEqual);
    var report = new CompatibilityReport(success, assemblyPath,
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assemblyPath))),
        RuntimeInformation.FrameworkDescription, fixtures, comparison,
        ["All five contexts have bounded fixture coverage; save-int64 tests only a primitive.",
         "No game scenes, Godot native functions, saves, profiles, or network operations are used.",
         "Both assemblies run under this harness runtime; this does not reproduce the original bundled runtime.",
         "Equivalent fixtures do not establish compatibility for every serialized game type."]);
    var reportJson = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
    if (options.TryGetValue("--output", out var output))
    {
        var outputPath = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        File.WriteAllText(outputPath, reportJson);
    }
    Console.WriteLine(reportJson);
    return success ? 0 : 1;
}
catch (Exception error)
{
    Console.Error.WriteLine(error);
    return 1;
}

static FixtureResult RoundTrip(string name, JsonSerializerContext context, Type type,
    string input, Func<object, SortedDictionary<string, string?>> snapshot,
    SortedDictionary<string, string?> expected)
{
    var value = JsonSerializer.Deserialize(input, type, context)
        ?? throw new InvalidOperationException($"{name}: deserialized null.");
    var first = snapshot(value);
    var serialized = JsonSerializer.Serialize(value, type, context);
    var secondValue = JsonSerializer.Deserialize(serialized, type, context)
        ?? throw new InvalidOperationException($"{name}: roundtrip produced null.");
    var second = snapshot(secondValue);
    return new FixtureResult(name, serialized, second,
        expected.SequenceEqual(first) && expected.SequenceEqual(second));
}

static SortedDictionary<string, string?> DynamicSnapshot(object value)
{
    var result = new SortedDictionary<string, string?>(StringComparer.Ordinal);
    foreach (DictionaryEntry entry in (IDictionary)value)
        foreach (var field in new[] { "type", "decimalValue", "boolValue", "stringValue" })
            result[$"{entry.Key}.{field}"] = Scalar(entry.Value!.GetType().GetField(field)!
                .GetValue(entry.Value));
    return result;
}

static SortedDictionary<string, string?> Snapshot(object value, IEnumerable<string> names)
{
    var result = new SortedDictionary<string, string?>(StringComparer.Ordinal);
    foreach (var name in names)
        result[name] = Scalar(value.GetType().GetProperty(name)!.GetValue(value));
    return result;
}

static string? Scalar(object? value) => value switch
{
    null => null,
    bool boolean => boolean ? "true" : "false",
    DateTime date => date.ToUniversalTime().ToString("O"),
    IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
    _ => value.ToString()
};

static SortedDictionary<string, string?> Values(params (string Key, string? Value)[] values)
{
    var result = new SortedDictionary<string, string?>(StringComparer.Ordinal);
    foreach (var (key, value) in values) result.Add(key, value);
    return result;
}

static Dictionary<string, string> ParseArguments(string[] arguments)
{
    if (arguments.Length % 2 != 0)
        throw new ArgumentException("Arguments must be --name value pairs.");
    var result = new Dictionary<string, string>(StringComparer.Ordinal);
    var allowed = new[] { "--assembly", "--dependencies", "--release-info", "--output",
        "--baseline-report" };
    for (var index = 0; index < arguments.Length; index += 2)
    {
        if (!allowed.Contains(arguments[index]))
            throw new ArgumentException($"Unknown argument: {arguments[index]}");
        result.Add(arguments[index], arguments[index + 1]);
    }
    return result;
}

static string Required(Dictionary<string, string> options, string name) =>
    options.TryGetValue(name, out var value) ? value :
        throw new ArgumentException($"Required: {name}. See README.md for usage.");

sealed class TargetAssemblyScope(string dependenciesDirectory)
    : AssemblyLoadContext(isCollectible: true), IDisposable
{
    protected override Assembly? Load(AssemblyName name)
    {
        // Share the host BCL, especially JsonSerializerContext's type identity.
        if (name.Name is null || name.Name == "System" || name.Name == "mscorlib" ||
            name.Name == "netstandard" || name.Name.StartsWith("System.", StringComparison.Ordinal) ||
            name.Name.StartsWith("Microsoft.", StringComparison.Ordinal))
            return null;
        var path = Path.Combine(dependenciesDirectory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }

    protected override nint LoadUnmanagedDll(string name) =>
        throw new InvalidOperationException($"Native loading is forbidden in this harness: {name}");

    public void Dispose() => Unload();
}

sealed record FixtureResult(string Name, string SerializedJson,
    SortedDictionary<string, string?> TypedValues, bool TypedRoundTripPassed);
sealed record ComparisonResult(string Name, bool JsonEquivalent,
    bool TypedValuesEqual, bool ExactSerializedOutput);
sealed record CompatibilityReport(bool Success, string AssemblyPath, string AssemblySha256,
    string Runtime, List<FixtureResult> Fixtures, List<ComparisonResult> Comparison,
    string[] Limitations);
