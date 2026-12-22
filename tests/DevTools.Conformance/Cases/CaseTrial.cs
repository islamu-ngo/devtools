using System.Collections.Immutable;
using System.Text.Json;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance.Cases;

/// <summary>Discovery and settlement surround one unfiltered native run in a private job directory.</summary>
internal sealed class CaseTrial
{
    private readonly DirectoryInfo _root = new(Path.Combine(Path.GetTempPath(), "required-cases"));
    private readonly CaseInventory _inventory;
    private readonly FixtureModule _module;

    private CaseTrial(CaseInventory inventory, FixtureModule module)
    {
        _inventory = inventory;
        _module = module;
    }

    internal static async Task<CaseTrial> BindAsync(RepositoryLayout layout, QualificationBaseline baseline)
    {
        if (!OperatingSystem.IsLinux() ||
            System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture != System.Runtime.InteropServices.Architecture.X64)
        {
            throw new InvalidDataException("No reviewed required cases for this host.");
        }

        var inventory = new CaseInventory(baseline.CaseGroups);
        FixtureModule module = await FixtureModule.BindAsync(
            fixtures: layout.Tests, module: baseline.TestProject, framework: baseline.TargetFramework);
        return new CaseTrial(inventory: inventory, module: module);
    }

    internal async Task DiscoverAsync()
    {
        if (_root.Exists || _root.LinkTarget is not null)
        {
            throw new InvalidDataException("Required cases need a fresh worker.");
        }

        _root.Create();
        Reserve("started");
        await CaseControls.VerifyTransportAsync();
        var launch = new FixtureLaunch(Module: _module, Selection: TrialFilter.DiscoveryOnly);
        string discovery = await launch.DiscoverJsonAsync();
        ImmutableArray<DiscoveredCase> rows = RequireInventory(discovery);
        CaseControls.VerifyDiscovery(inventory: _inventory, rows: rows);
        File.WriteAllText(path: Path.Combine(_root.FullName, "config.json"), contents: "{}");
        File.WriteAllText(path: Path.Combine(_root.FullName, "discovery.json"), contents: discovery);
        Reserve("admitted");
        Console.WriteLine($"Admitted {rows.Length} distinct native bindings before execution.");
    }

    internal void Verify()
    {
        if (!_root.Exists || _root.LinkTarget is not null)
        {
            throw new InvalidDataException("Missing private case receipt.");
        }

        Reserve("consumed");
        var admission = new FileInfo(Path.Combine(_root.FullName, "admitted"));
        var results = new DirectoryInfo(Path.Combine(_root.FullName, "results"));
        if (!admission.Exists || admission.LinkTarget is not null || results.LinkTarget is not null ||
            results.EnumerateFileSystemInfos().Any(FixtureLaunch.IsUnexpectedArtifact))
        {
            throw new InvalidDataException("Missing admission or unapproved native artifact.");
        }

        using JsonDocument discovery = NativeJson.ReadDiscovery(new FileInfo(Path.Combine(_root.FullName, "discovery.json")));
        ImmutableArray<DiscoveredCase> rows = RequireInventory(discovery.RootElement.GetRawText());
        using JsonDocument report = NativeJson.Read(results.EnumerateFiles("*.tunit-report.json").Single());
        var reader = new CompanionReport(_module);
        ImmutableDictionary<NativeUid, NativeHistory> histories = reader.Reconcile(document: report, selected: rows);
        if (!IsCurrent(report: report.RootElement, admitted: admission.LastWriteTimeUtc) ||
            !AllPassed(rows: rows, histories: histories))
        {
            throw new InvalidDataException("Required cases need a fresh, complete set of clean first attempts.");
        }

        CaseControls.VerifyResults(rows: rows, histories: histories, report: report.RootElement);
        Console.WriteLine($"Verified {rows.Length} required original passes; no omissions, skips, failures or retries.");
    }

    internal static bool IsCurrent(JsonElement report, DateTimeOffset admitted) =>
        report.GetProperty("groups").EnumerateArray().SelectMany(group => group.GetProperty("tests").EnumerateArray())
            .All(row => row.GetProperty("startTime").GetDateTimeOffset() >= admitted);

    internal static bool AllPassed(
        ImmutableArray<DiscoveredCase> rows, ImmutableDictionary<NativeUid, NativeHistory> histories) =>
        rows.Length > 0 && rows.Length == histories.Count && rows.All(row =>
            histories.TryGetValue(row.Uid, out NativeHistory? history) &&
            history is { Conclusion: Conclusion.Clean, Attempts: [AttemptOutcome.Passed] });

    private ImmutableArray<DiscoveredCase> RequireInventory(string discovery)
    {
        ImmutableArray<DiscoveredCase> rows = DiscoveredCase.Read(content: discovery, assembly: _module.FullName);
        return _inventory.Matches(rows)
            ? rows
            : throw new InvalidDataException("Discovery differs from the reviewed case bindings.");
    }

    private void Reserve(string name)
    {
        using FileStream marker = File.Open(path: Path.Combine(_root.FullName, name), mode: FileMode.CreateNew);
    }
}
