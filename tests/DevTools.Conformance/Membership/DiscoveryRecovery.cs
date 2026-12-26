using System.Runtime.Versioning;
using System.Text.Json.Nodes;

namespace DevTools.Conformance.Membership;

/// <summary>Contradict one relationship at a time without invalidating the individual record hashes.</summary>
[SupportedOSPlatform("linux")]
internal static class DiscoveryRecovery
{
    private static readonly string[] _sealedRecords = ["intent", "launch", "receipt"];

    internal static async Task VerifyAsync(string store, string finalRun, Func<Task> requireBlocked)
    {
        string discovery = Path.Combine(store, finalRun);
        JsonObject intent = ComparisonFixture.Read(Path.Combine(discovery, "intent.json"));
        string build = Path.Combine(store, intent["discovery"]!["buildRun"]!.ToString());
        string runtime = intent["discovery"]!["runtimeDigest"]!.ToString();
        string other = Directory.EnumerateDirectories(store).Single(directory =>
            directory != build && ComparisonFixture.Read(Path.Combine(directory, "intent.json"))["discovery"] is null);
        string otherRuntime = ComparisonFixture.Read(Path.Combine(other, "receipt.json"))["outputBinding"]!.ToString();
        if (runtime == otherRuntime || ComparisonFixture.Read(Path.Combine(build, "receipt.json"))["outputBinding"]!.ToString() != runtime ||
            ComparisonFixture.Read(Path.Combine(other, "intent.json"))["build"]!["project"]!.ToString() ==
                intent["build"]!["project"]!.ToString())
        {
            throw new InvalidDataException("Expected two distinct successful owner builds.");
        }

        string missing = Guid.NewGuid().ToString("N");
        if (Directory.Exists(Path.Combine(store, missing)))
        {
            throw new InvalidDataException("Missing-build control unexpectedly exists.");
        }
        await ChallengeAsync(discovery, "intent", "missing build", record => record["discovery"]!["buildRun"] = missing);
        await ChallengeAsync(discovery, "intent", "crossed owner with matching runtime", record =>
        {
            record["discovery"]!["buildRun"] = Path.GetFileName(other);
            record["discovery"]!["runtimeDigest"] = otherRuntime;
        });
        await ChallengeAsync(discovery, "intent", "substituted runtime", record =>
            record["discovery"]!["runtimeDigest"] = otherRuntime);
        await ChallengeAsync(build, "intent", "crossed project under the same selection", record =>
            record["build"]!["project"] = "modules/other/other.csproj");
        await ChallengeAsync(build, "receipt", "sealed failed build", record =>
        {
            record["outcome"] = "BuildFailed";
            record["exitCode"] = 1;
            record["outputBinding"] = null;
        });

        Task ChallengeAsync(string directory, string field, string label, Action<JsonObject> mutate) =>
            RequireRejectionAsync(directory, field, label, mutate, requireBlocked);
    }

    internal static async Task RequireRejectionAsync(string directory, string field, string label, Action<JsonObject> mutate,
        Func<Task> requireBlocked)
    {
        string path = Path.Combine(directory, field + ".json");
        string sealPath = Path.Combine(directory, "seal.json");
        byte[] original = File.ReadAllBytes(path);
        byte[] originalSeal = File.ReadAllBytes(sealPath);
        JsonObject record = ComparisonFixture.Read(path);
        JsonObject seal = ComparisonFixture.Read(sealPath);
        string prior = ComparisonFixture.Digest(path);
        mutate(record);
        try
        {
            File.WriteAllText(path, record.ToJsonString());
            seal[field] = ComparisonFixture.Digest(path);
            File.WriteAllText(sealPath, seal.ToJsonString());
            JsonObject observed = ComparisonFixture.Read(sealPath);
            if (prior == ComparisonFixture.Digest(path) || _sealedRecords.Any(name =>
                observed[name]!.ToString() != ComparisonFixture.Digest(Path.Combine(directory, name + ".json"))))
            {
                throw new InvalidDataException("Invalid rehashed recovery control.");
            }
            Console.WriteLine($"Checking rehashed {label}.");
            await requireBlocked();
        }
        finally
        {
            File.WriteAllBytes(path, original);
            File.WriteAllBytes(sealPath, originalSeal);
        }
    }
}
