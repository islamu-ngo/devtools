using System.Diagnostics;
using System.Globalization;
using System.Runtime.Versioning;

namespace DevTools.Conformance.Shells;

[SupportedOSPlatform("linux")]
internal static class ShellTiming
{
    private const int _warmCount = 30;
    private const int _coldCount = 10;

    internal static async Task<bool> MeasureAsync(ShellFixture fixture, ShellEngine engine, string script)
    {
        List<TimeSpan> cold = [];
        List<TimeSpan> warm = [];
        List<TimeSpan> startup = [];
        for (int index = 0; index < _coldCount; index++)
        {
            await MeasureSessionAsync(fixture, engine, script, startup, cold, index == 0 ? warm : null);
        }

        TimeSpan warmLimit = TimeSpan.FromMilliseconds(250);
        TimeSpan coldLimit = TimeSpan.FromSeconds(1);
        Report("startup", startup);
        TimeSpan coldP95 = Report("cold", cold);
        TimeSpan warmP95 = Report("warm", warm);
        return cold.Count == _coldCount && warm.Count == _warmCount && coldP95 <= coldLimit && warmP95 <= warmLimit;
    }

    private static async Task MeasureSessionAsync(ShellFixture fixture, ShellEngine engine, string script,
        List<TimeSpan> startups, List<TimeSpan> cold, List<TimeSpan>? warm)
    {
        TerminalProfile profile = TerminalProfile.For(engine);
        var start = fixture.Start(script, profile.Command);
        long begin = Stopwatch.GetTimestamp();
        await using var terminal = new TerminalSession(start);
        await terminal.InitializeAsync(engine, profile.Setup);
        startups.Add(Stopwatch.GetElapsedTime(begin));
        const string Before = "islamu verify c42 --profile ";
        cold.Add(await terminal.InsertAsync(input: Before + "inte", expected: Before + "integration"));
        if (warm is null)
        {
            return;
        }
        for (int index = 0; index < _warmCount; index++)
        {
            bool unit = index % 2 == 0;
            warm.Add(await terminal.InsertAsync(
                input: Before + (unit ? "un" : "inte"), expected: Before + (unit ? "unit" : "integration")));
        }
    }

    private static TimeSpan Report(string label, List<TimeSpan> samples)
    {
        int rank = (samples.Count * 95 + 99) / 100;
        TimeSpan p95 = samples.Order().ElementAt(rank - 1);
        string values = string.Join(',', samples.Select(value => value.TotalMilliseconds.ToString("F3", CultureInfo.InvariantCulture)));
        Console.WriteLine(FormattableString.Invariant($"{label} p95={p95.TotalMilliseconds:F3}ms; all ms: {values}"));
        return p95;
    }
}
