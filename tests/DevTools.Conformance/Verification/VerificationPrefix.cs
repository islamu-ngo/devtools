using System.Runtime.Versioning;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal static class VerificationPrefix
{
    private static readonly string[] _invalidAssemblies = ["alpha, Version=invalid", "alpha"];

    internal static void ShareSolution(ComparisonFixture fixture)
    {
        const string PathName = "Workspace.slnx";
        fixture.Write(PathName, """
            <Solution>
              <Project Path="modules/alpha/alpha.csproj" />
              <Project Path="modules/beta/beta.csproj" />
            </Solution>
            """);
        fixture.Repository["inputs"]!.AsArray().Add(PathName);
        fixture.Repository["resources"]!.AsArray().Add(new JsonObject
        {
            ["id"] = "workspace", ["kind"] = "solution", ["display"] = "Workspace", ["owner"] = "team",
            ["description"] = "Shared solution", ["locator"] = PathName, ["projects"] = new JsonArray("alpha", "beta"),
        });
        foreach (var registration in fixture.Host["executionHost"]!["builds"]!.AsArray())
        {
            var row = fixture.Repository["configurations"]!.AsArray()
                .Single(item => item!["id"]!.ToString() == registration!["configuration"]!.ToString());
            row!["solution"] = "workspace";
            registration!["inputs"]![PathName] = ComparisonFixture.Digest(Path.Combine(fixture.Checkout, PathName));
        }
    }

    internal static async Task RequireDistinctAsync(ComparisonFixture fixture, string entry, string aggregate, string[] runs)
    {
        var builds = runs.Select(run => (Run: run, Intent: ComparisonFixture.Read(Path.Combine(run, "intent.json"))))
            .Where(item => item.Intent["discovery"] is null).ToDictionary(item => item.Intent["configuration"]!.ToString());
        var alpha = builds["alpha-build"].Intent;
        var beta = builds["beta-build"];
        string header = $"selection-v1\nrepository|sample\ndeclarations|{alpha["declarations"]}\npolicy|{alpha["policy"]}\n";
        if (builds.Count != 2 || builds.Values.Any(item => item.Intent["build"]!["solution"]?.ToString() != "workspace") ||
            beta.Intent["selection"]!.ToString() != Reference("beta-build", "beta"))
        {
            throw new InvalidDataException("Stopped history lacks the expected independent Beta build.");
        }
        await DiscoveryRecovery.RequireRejectionAsync(beta.Run, "intent", "duplicate owner before last discovery", record =>
        {
            record["build"] = alpha["build"]!.DeepClone();
            record["obligations"] = alpha["obligations"]!.DeepClone();
            record["selection"] = Reference("beta-build", "alpha");
        }, async () =>
        {
            await RequireBlockedAsync();
            var peer = new MaterializedPeer(alpha: builds["alpha-build"].Run, beta: beta.Run);
            await peer.WithMatchingInputsAsync(RequireBlockedAsync);
        });
        foreach (string key in new[] { "beta-verify", "beta-VERIFY", "both" })
        {
            await DiscoveryRecovery.RequireRejectionAsync(beta.Run, "intent", $"verification row {key} reused as build", record =>
            {
                record["configuration"] = key;
                record["selection"] = Reference(key, "beta");
            }, RequireBlockedAsync);
        }
        string discovery = runs.Except(builds.Values.Select(build => build.Run)).Single();
        List<string> failures = [];
        List<string> comparisons = [];
        await CheckAsync(() => DiscoveryRecovery.RequireRejectionAsync(beta.Run, "intent", "aliased peer solution", record =>
        {
            record["build"]!["solution"] = "WORKSPACE";
            record["selection"] = Reference("beta-build", "beta", solution: "WORKSPACE");
        }, RequireBlockedAsync));
        await CheckAsync(() => DiscoveryRecovery.RequireRejectionAsync(beta.Run, "intent", "undeclarable build default", record =>
        {
            record["build"]!["isDefault"] = true;
            record["selection"] = Reference("beta-build", "beta", isDefault: true);
        }, RequireBlockedAsync));
        // A strict document reader alone would hide a wrong default bit in the committed selection.
        await CheckAsync(() => DiscoveryRecovery.RequireRejectionAsync(beta.Run, "intent", "default build reference alone",
            record => record["selection"] = Reference("beta-build", "beta", isDefault: true), RequireBlockedAsync));
        await CheckAsync(() => RequireParentAsync(runs, RequireBlockedAsync, RequireAllowedAsync));
        await CheckAsync(() => new VerificationProvenance(fixture, entry)
            .RequireSdkAsync(runs, RequireBlockedAsync, RequireAllowedAsync));
        await CheckAsync(() => WithoutPublicationAsync(discovery, RequireBlockedAsync, RequireAllowedAsync));
        if (comparisons.Count >= 2)
        {
            await CheckAsync(() => VerificationProvenance.RequireEmptyResultsAsync(comparisons[0], RequireBlockedAsync));
            await CheckAsync(() => VerificationProvenance.RequireSeparateBuildsAsync(comparisons[0], comparisons[1], RequireBlockedAsync));
        }
        else
        {
            failures.Add("Missing independent successful comparisons.");
        }
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }

        async Task RequireAllowedAsync()
        {
            var valid = await ObservedInvocation.CaptureAsync(fixture, entry, 0, 4, "compare", "membership");
            if (valid.Launches.Length != 4 || valid.Answer.Text("outcome") != "unchanged")
            {
                throw new InvalidDataException("A valid cancelled discovery blocked a fresh comparison.");
            }
            comparisons.Add(Path.Combine(fixture.Store, valid.Answer.Text("run")));
        }

        async Task RequireBlockedAsync()
        {
            var refusal = await ObservedInvocation.CaptureAsync(fixture, entry, 8, 0, "verify", aggregate);
            if (refusal.Launches.Length != 0 || refusal.Answer.Text("authority") != "none")
            {
                throw new InvalidDataException("Contradictory cancelled prefix allowed execution.");
            }
        }

        async Task CheckAsync(Func<Task> control)
        {
            try
            {
                await control();
            }
            catch (InvalidDataException error)
            {
                failures.Add(error.Message);
            }
        }

        string Reference(string configuration, string project, bool isDefault = false, string solution = "workspace")
        {
            string vector = $"intent|build|verified|unit|{configuration}\nrow|{configuration}|build|unit|{solution}|{project}|unit|net11.0|||{(isDefault ? 1 : 0)}\neffect|build\n";
            return "v1:" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(header + vector)));
        }
    }

    private static async Task RequireParentAsync(string[] runs, Func<Task> requireBlocked, Func<Task> requireAllowed)
    {
        var parent = ComparisonFixture.Read(Path.Combine(runs[0], "intent.json"))["authorization"]!;
        string original = parent["commitment"]!["transcript"]!.ToString();
        const string Header = "intent|verify|verified|shared.access|both\n";
        const string Root = "row|both|verify|shared.access|||unit||||0\n";
        if (runs.Length != 3 || !original.Contains(Header, StringComparison.Ordinal) ||
            !original.Contains(Root, StringComparison.Ordinal) || parent["reference"]!.ToString() != Digest(original))
        {
            throw new InvalidDataException("Expected an intact aggregate prefix.");
        }
        await ChallengeAsync("build named as parent", Header, "intent|verify|verified|shared.access|beta-build\n", "beta-build");
        await ChallengeAsync("missing selected row", Root, "");
        await ChallengeAsync("duplicate selected row", Root, Root + Root);
        await ChallengeAsync("aliased selected row", Root, Root.Replace("|both|", "|BOTH|", StringComparison.Ordinal));
        await ChallengeAsync("wrong parent subject", Root, Root.Replace("shared.access", "alpha.login", StringComparison.Ordinal));
        await ChallengeAsync("wrong parent operation", Root, Root.Replace("|verify|", "|test|", StringComparison.Ordinal));
        await ChallengeAsync("detached member", "member|both|beta-verify\n", "");
        // The aggregate has no edges. Only the catalog's ban on two spellings of a profile can reject this.
        await ChallengeAsync("aliased aggregate profile", Root, Root.Replace("|unit|", "|UNIT|", StringComparison.Ordinal));
        await ChallengeAsync("aliased parent solution", Root, "row|both|verify|shared.access|WORKSPACE||unit||||0\n");
        await ChallengeAsync("matching parent solution", Root, "row|both|verify|shared.access|workspace||unit||||0\n",
            observe: requireAllowed);
        List<string> failures = [];
        foreach (bool suite in new[] { true, false })
        {
            try
            {
                if (suite)
                {
                    await ChallengeAsync("multi-row suite", "|verify|", "|test|", purpose: "Test");
                }
                else
                {
                    await ChallengeAsync("leaf profile disagrees with owners", "|alpha|unit|net11.0|||0\n",
                        "|alpha|other|net11.0|||0\n");
                }
            }
            catch (InvalidDataException error)
            {
                failures.Add($"suite={suite}: {error.Message}");
            }
        }
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }

        Task ChallengeAsync(string label, string from, string to, string configuration = "both", string purpose = "Verify",
            Func<Task>? observe = null)
        {
            string changed = original.Replace(from, to, StringComparison.Ordinal);
            string reference = Digest(changed);
            return ReplaceAsync(0);

            Task ReplaceAsync(int index) => index == runs.Length ? (observe ?? requireBlocked)() :
                DiscoveryRecovery.RequireRejectionAsync(runs[index], "intent", label, record =>
                {
                    var authorization = record["authorization"]!;
                    if (authorization["commitment"]!["transcript"]!.ToString() != original || changed == original)
                    {
                        throw new InvalidDataException("Unexpected original parent commitment.");
                    }
                    authorization["configuration"] = configuration;
                    authorization["purpose"] = purpose;
                    authorization["reference"] = reference;
                    authorization["commitment"]!["transcript"] = changed;
                }, () => ReplaceAsync(index + 1));
        }

        static string Digest(string text) => "v1:" + ComparisonFixture.Hash(Encoding.UTF8.GetBytes(text));
    }

    internal static async Task WithPendingReportAsync(string[] runs, Func<Task> requireBlocked)
    {
        string original = runs.Select(path => Path.Combine(path, "payload", "assertions.json")).First(File.Exists);
        string pending = original + ".pending";
        File.Copy(original, pending);
        try
        {
            Console.WriteLine("Checking pending publication beside a sealed assertion.");
            await requireBlocked();
        }
        finally
        {
            File.Delete(pending);
        }
    }

    private static async Task WithoutPublicationAsync(string run, Func<Task> requireBlocked, Func<Task> requireAllowed)
    {
        // Model cancellation before publication. No following discovery can expose the invalid mapping.
        string path = Path.Combine(run, "payload", "discovery.json");
        string held = Path.Combine(run, "scratch", "held-discovery");
        File.Move(path, held);
        try
        {
            await DiscoveryRecovery.RequireRejectionAsync(run, "receipt", "cancelled without publication", receipt =>
            {
                receipt["outputBinding"] = null;
                receipt["discovery"] = null;
            }, async () =>
            {
                await DiscoveryRecovery.RequireRejectionAsync(run, "intent", "aliased discovery traits", intent =>
                {
                    var mapping = intent["discovery"]!["mapping"]!;
                    mapping["occurrence"] = mapping["claim"]!.DeepClone();
                }, requireBlocked);
                foreach (string assembly in _invalidAssemblies)
                {
                    await DiscoveryRecovery.RequireRejectionAsync(run, "intent", $"invalid assembly {assembly}",
                        intent => intent["discovery"]!["assembly"] = assembly, requireBlocked);
                }
                await requireAllowed();
                await DiscoveryRecovery.RequireRejectionAsync(run, "intent", "contradictory mapping validity",
                    intent => intent["discovery"]!["mapping"]!["isValid"] = false, requireBlocked);
            });
        }
        finally
        {
            File.Move(held, path);
        }
    }
}
