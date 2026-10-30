using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using Spire.Core;

namespace Spire.App;

internal static class PlayPerformance
{
    internal static int Run(string[] args)
    {
        int index = Array.IndexOf(args, "--report");
        if (index < 0 || index + 1 >= args.Length) return 2;
        string reportPath = Path.GetFullPath(args[index + 1]);
        string scratch = Path.Combine(Path.GetDirectoryName(reportPath)!, "checkpoint-profile-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(scratch);
        ApplicationConfiguration.Initialize();
        var scenes = new List<object>();
        foreach (string language in new[] { "en", "zh-CN" })
        foreach (string scene in new[] { "menu", "combat", "glossary" })
        {
            using var form = new GameForm(previewMode: true);
            scenes.Add(form.MeasureScene(language, scene));
        }
        var game = GameForm.CombatFixture();
        var writer = new ExpeditionCheckpoints(Path.Combine(scratch, "queued.json"));
        // Prime serialization metadata before measuring normal decision requests.
        writer.Request(game); writer.FlushAsync().GetAwaiter().GetResult();
        double[] samples = new double[80];
        for (int i = 0; i < samples.Length; i++)
        {
            game.State.Gold = 100 + i;
            var clock = Stopwatch.StartNew(); writer.Request(game); clock.Stop(); samples[i] = clock.Elapsed.TotalMilliseconds;
        }
        writer.FlushAsync().GetAwaiter().GetResult();
        Array.Sort(samples);
        string app = typeof(GameForm).Assembly.Location, core = typeof(GameSession).Assembly.Location;
        var report = new
        {
            Success = true, AppSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(app))),
            CoreSha256 = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(core))),
            FrameBudgetMs = 33, Offscreen = true, DesktopInputTested = false, Render = scenes,
            CheckpointRequest = new { Requests = samples.Length, MedianMs = samples[samples.Length / 2], P95Ms = samples[(int)(samples.Length * .95)], MaxMs = samples[^1], FlushCompleted = !writer.Status.Pending },
            Limit = "Warmed 1280x800 application-owned memory rendering, not desktop composition or end-to-end player input latency. Managed allocations exclude native GDI allocations. Request timings capture immutable snapshots and enqueue writes; Flush separately waits for the filesystem."
        };
        File.WriteAllText(reportPath, JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        return 0;
    }
}
