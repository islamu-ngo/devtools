using System.Collections.Immutable;
using System.Text.Json;

namespace DevTools.Conformance.Producer;

/// <summary>Compare the producer to the laboratory's prior observations, independent of any product reader.</summary>
internal sealed class CompanionReport
{
    private readonly HashSet<Guid> _generations = [];
    private readonly FixtureModule _module;
    private readonly Version _engineVersion;

    internal CompanionReport(FixtureModule module)
    {
        _module = module;
        string engine = Path.Combine(module.Assembly.DirectoryName ?? throw new InvalidDataException(), "TUnit.Engine.dll");
        _engineVersion = System.Reflection.AssemblyName.GetAssemblyName(engine).Version
            ?? throw new InvalidDataException("No TUnit assembly version.");
    }

    internal ImmutableDictionary<NativeUid, NativeHistory> Reconcile(NativeRun run, IEnumerable<DiscoveredCase> selected)
    {
        using JsonDocument document = run.OpenCompanion();
        return Reconcile(document: document, selected: selected);
    }

    internal ImmutableDictionary<NativeUid, NativeHistory> Reconcile(JsonDocument document, IEnumerable<DiscoveredCase> selected)
    {
        JsonElement root = document.RootElement;
        root.RequireKnownSchema();
        if (root.Text("assemblyName") != _module.Name || root.Text("runtimeVersion") != $".NET {Environment.Version}" ||
            Version.Parse(root.Text("tunitVersion")) != _engineVersion ||
            !Guid.TryParseExact(root.Text("publicationGeneration"), "N", out Guid generation) ||
            generation == Guid.Empty || !_generations.Add(generation))
        {
            throw new InvalidDataException("Companion identity, version or publication generation mismatch.");
        }

        var outstanding = selected.ToDictionary(row => row.Uid);
        if (outstanding.Count == 0)
        {
            throw new InvalidDataException("A report without an expected selection is not evidence.");
        }

        var observed = ImmutableDictionary.CreateBuilder<NativeUid, NativeHistory>();
        foreach (JsonElement group in root.GetProperty("groups").EnumerateArray())
        {
            foreach (JsonElement row in group.GetProperty("tests").EnumerateArray())
            {
                var uid = new NativeUid(row.Text("id"));
                if (!outstanding.Remove(uid, out DiscoveredCase? expected) ||
                    group.Text("namespace") != expected.Namespace || group.Text("className") != expected.ClassName ||
                    row.Text("methodName") != expected.Method || row.Text("className") != expected.ClassName ||
                    row.Text("displayName") != expected.Display ||
                    !Trait.Read(row.GetProperty("customProperties")).SequenceEqual(expected.Traits))
                {
                    throw new InvalidDataException("Unexpected, repeated or reassigned native occurrence.");
                }

                observed.Add(uid, NativeHistory.Read(row: row, spans: root.GetProperty("spans")));
            }
        }

        JsonElement summary = root.GetProperty("summary");
        if (outstanding.Count != 0)
        {
            throw new MissingOccurrenceException();
        }

        IEnumerable<AttemptOutcome> terminal = observed.Values.Select(history => history.Attempts[^1]);
        if (summary.GetProperty("total").GetInt32() != observed.Count ||
            summary.GetProperty("passed").GetInt32() != terminal.Count(outcome => outcome == AttemptOutcome.Passed) ||
            summary.GetProperty("failed").GetInt32() != terminal.Count(outcome => outcome is AttemptOutcome.Error or AttemptOutcome.Failed) ||
            summary.GetProperty("skipped").GetInt32() != terminal.Count(outcome => outcome == AttemptOutcome.Skipped) ||
            summary.GetProperty("cancelled").GetInt32() != terminal.Count(outcome => outcome == AttemptOutcome.Cancelled) ||
            summary.GetProperty("timedOut").GetInt32() != 0 ||
            summary.GetProperty("flaky").GetInt32() != observed.Values.Count(history => history.Attempts.Length > 1))
        {
            throw new InvalidDataException("Native report coverage or counters disagree.");
        }

        return observed.ToImmutable();
    }
}
