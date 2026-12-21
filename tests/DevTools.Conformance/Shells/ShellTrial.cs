using System.Runtime.Versioning;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Discovery;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance.Shells;

[SupportedOSPlatform("linux")]
internal static class ShellTrial
{
    internal static async Task VerifyAsync(RepositoryLayout layout, PreparedEntry entry, QualificationBaseline baseline)
    {
        await StaticWitness.VerifySensorAsync();
        var fixture = new ShellFixture(layout, entry);
        var scripts = new Dictionary<ShellEngine, string>();
        foreach (ShellEngine engine in Enum.GetValues<ShellEngine>())
        {
            Console.WriteLine($"Checking {engine}.");
            await ShellInventory.VerifyAsync(engine, baseline.ShellVersions[engine]);
            await fixture.CheckQueryAsync(engine);
            string script = await fixture.ExportAsync(engine);
            await ShellControls.VerifyAsync(fixture, engine, script);
            scripts.Add(engine, script);
        }
        bool passed = true;
        foreach (var (engine, script) in scripts)
        {
            Console.WriteLine($"Measuring {engine}.");
            passed &= await ShellTiming.MeasureAsync(fixture, engine, script);
            fixture.RequireIsolation();
            File.Delete(script);
            if (File.Exists(script))
            {
                throw new InvalidDataException("Export removal failed.");
            }
            Console.WriteLine($"Verified native {engine} insertion.");
        }
        if (!passed)
        {
            throw new InvalidDataException("A shell missed its completion latency budget.");
        }
    }
}
