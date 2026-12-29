using System.Runtime.Versioning;
using System.Text;
using System.Text.Json;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal static class VerificationLimits
{
    internal static async Task RequireResultLimitAsync(RepositoryLayout layout, QualificationBaseline baseline, string entry)
    {
        var fixture = new ComparisonFixture(layout, baseline);
        VerificationFixture.Configure(fixture);
        var claim = fixture.Requirements["claims"]!.AsArray().Single(item => item!["id"]!.ToString() == "shared.access")!;
        var omissions = claim["omissions"]!.AsArray();
        for (int i = 0; i < 2048; i++)
        {
            omissions.Add(FormattableString.Invariant($"omit{i:D4}").PadRight(128, 'x'));
        }
        await fixture.BindAsync();
        await new VerificationTrial(fixture, entry).ProvisionAsync();
        try
        {
            var observed = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "verify", "shared.access");
            if (observed.Launches.Length != 0 || observed.Answer.Text("authority") != "none" ||
                observed.Answer.GetProperty("reasons")[0].GetString() != "result-too-large")
            {
                throw new InvalidDataException("Oversized verification lacked a bounded refusal.");
            }
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("Oversized verification returned no valid result.", error);
        }
        Console.WriteLine("Oversized aggregate refused without launching an owner.");
    }

    internal static async Task RequireIntentLimitAsync(RepositoryLayout layout, QualificationBaseline baseline, string entry)
    {
        var fixture = new ComparisonFixture(layout, baseline);
        VerificationFixture.Configure(fixture);
        var inputs = fixture.Host["executionHost"]!["builds"]![0]!["inputs"]!.AsObject();
        // Literal ampersands fit the host document but expand to six bytes each in the journal.
        string prefix = new('&', 165);
        AddInputs(0, 970);
        await fixture.BindAsync();
        ProvisionCompactHost();
        var initial = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 4, "compare", "membership");
        long largest = initial.Runs.Max(run => new FileInfo(Path.Combine(run, "intent.json")).Length);
        if (initial.Answer.Text("outcome") != "initial" || initial.Launches.Length != 4 ||
            largest is < 1_030_000 or > 1_048_576)
        {
            throw new InvalidDataException("Expected a readable near-limit intent.");
        }
        AddInputs(970, 1000);
        fixture.Provision();
        ProvisionCompactHost();
        if (Encoding.UTF8.GetByteCount(inputs.ToJsonString()) <= 1_048_576)
        {
            throw new InvalidDataException("Expected an oversized private input map.");
        }
        var observed = await ObservedInvocation.CaptureAsync(fixture, entry, 3, 0, "compare", "membership");
        if (observed.Launches.Length != 0 || !initial.Runs.ToHashSet(StringComparer.Ordinal).SetEquals(Directory.EnumerateFileSystemEntries(fixture.Store)) ||
            observed.Answer.Text("settlement") != "not-started" || observed.Answer.Text("authority") != "none")
        {
            throw new InvalidDataException("Oversized intent created an unresolved run.");
        }
        Console.WriteLine("Oversized intent refused before journal reservation.");

        void AddInputs(int start, int end)
        {
            for (int i = start; i < end; i++)
            {
                string path = FormattableString.Invariant($"extra/{prefix}{i:D4}");
                fixture.Write(path, "content");
                inputs.Add(path, ComparisonFixture.Digest(Path.Combine(fixture.Checkout, path)));
                fixture.Repository["inputs"]!.AsArray().Add(path);
            }
        }

        void ProvisionCompactHost()
        {
            string compact = fixture.Host.ToJsonString().Replace("\\u0026", "&", StringComparison.Ordinal);
            if (Encoding.UTF8.GetByteCount(compact) >= 1_048_576 ||
                Encoding.UTF8.GetByteCount(fixture.Repository.ToJsonString()) >= 1_048_576)
            {
                throw new InvalidDataException("Expected readable source documents.");
            }
            fixture.Private("host.json", compact);
        }
    }
}
