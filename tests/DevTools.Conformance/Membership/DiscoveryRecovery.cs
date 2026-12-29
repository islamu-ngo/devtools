using System.Runtime.Versioning;
using System.Text.Json.Nodes;

namespace DevTools.Conformance.Membership;

/// <summary>Contradict one relationship at a time without invalidating the individual record hashes.</summary>
[SupportedOSPlatform("linux")]
internal static class DiscoveryRecovery
{
    private static readonly string[] _sealedRecords = ["intent", "launch", "receipt"];

    internal static async Task RequireDomainAsync(string discovery, Func<Task> requireAllowed, Func<Task> requireBlocked)
    {
        string payload = Path.Combine(discovery, "payload");
        string repository = Path.Combine(payload, "repository.json");
        string requirements = ComparisonFixture.Digest(Path.Combine(payload, "requirements.json"));
        string source = ComparisonFixture.Read(Path.Combine(discovery, "intent.json"))["discovery"]!["buildRun"]!.ToString();
        string build = Path.Combine(Path.GetDirectoryName(discovery)!, source);
        byte[] original = File.ReadAllBytes(repository);
        var catalog = ComparisonFixture.Read(repository);
        var alternative = catalog["resources"]!.AsArray().Single(row => row!["kind"]!.ToString() == "profile")!.DeepClone();
        alternative["id"] = "other";
        catalog["resources"]!.AsArray().Add(alternative);
        List<string> failures = [];
        await CheckAsync("unused profile", catalog, requireAllowed);
        var uncovered = catalog.DeepClone();
        uncovered["configurations"]!.AsArray().Single(row => row!["id"]!.ToString() == "alpha-verify")!["profile"] = "other";
        await CheckAsync("obligation without build", uncovered, requireBlocked);
        catalog["inputs"]!.AsArray().Add("modules/unlisted/Other.csproj");
        await CheckAsync("unaccounted project input", catalog, requireBlocked);
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }

        async Task CheckAsync(string label, JsonNode declaration, Func<Task> observe)
        {
            try
            {
                File.WriteAllText(repository, " " + declaration.ToJsonString());
                string generation = ComparisonFixture.Hash(Convert.FromHexString(ComparisonFixture.Digest(repository) + requirements));
                await WithOwnerAsync(build, discovery, label, Rebind, observe);

                void Rebind(JsonObject record)
                {
                    record["declarations"] = generation;
                    record["selection"] = ComparisonFixture.BuildReference(record, "alpha-build", "alpha", "unit", "net11.0");
                }
            }
            catch (InvalidDataException error)
            {
                failures.Add($"{label}: {error.Message}");
            }
            finally
            {
                File.WriteAllBytes(repository, original);
            }
        }
    }

    internal static async Task RequireDeclaredPeerAsync(string[] runs, Func<Task> requireBlocked)
    {
        string discovery = runs.Single(path => Intent(path)["discovery"]?["module"]?.ToString() == "alpha");
        string source = Intent(discovery)["discovery"]!["buildRun"]!.ToString();
        string build = runs.Single(path => Path.GetFileName(path) == source);
        List<string> failures = [];
        await ChallengeAsync("alpha-build", "other");
        await ChallengeAsync("alpha-other", "unit");
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }

        static JsonObject Intent(string path) => ComparisonFixture.Read(Path.Combine(path, "intent.json"));

        async Task ChallengeAsync(string configuration, string profile)
        {
            string label = $"earlier owner {configuration}/{profile}";
            try
            {
                // Preserve the source relationship and both native digests. Only the captured catalog disagrees.
                await WithOwnerAsync(build, discovery, label, Change, requireBlocked);
            }
            catch (InvalidDataException error)
            {
                failures.Add($"{label}: {error.Message}");
            }

            void Change(JsonObject record)
            {
                if (record["selection"]!.ToString() != ComparisonFixture.BuildReference(record, "alpha-build", "alpha", "unit", "net11.0"))
                {
                    throw new InvalidDataException("Unexpected original Alpha selection.");
                }
                record["configuration"] = configuration;
                record["profile"] = profile;
                record["selection"] = ComparisonFixture.BuildReference(record, configuration, "alpha", profile, "net11.0");
            }
        }
    }

    private static Task WithOwnerAsync(string build, string discovery, string label, Action<JsonObject> change, Func<Task> observe) =>
        RequireRejectionAsync(build, "intent", "build: " + label, change, () =>
            RequireRejectionAsync(discovery, "intent", "discovery: " + label, change, observe));

    internal static async Task RequirePrefixAsync(string final, Func<Task> requireBlocked)
    {
        await ChallengeAsync("missing predecessor", prefix => prefix.Clear());
        await ChallengeAsync("duplicate predecessor", prefix => prefix.Add(prefix.Single()!.DeepClone()));
        await ChallengeAsync("wrong native digest", prefix => SwapDigest(prefix, "digest", "runtimeDigest"));
        await ChallengeAsync("wrong runtime digest", prefix => SwapDigest(prefix, "runtimeDigest", "digest"));

        Task ChallengeAsync(string label, Action<JsonArray> change) =>
            RequireRejectionAsync(final, "intent", label, record =>
                change(record["discovery"]!["priorDiscoveries"]!.AsArray()), requireBlocked);

        static void SwapDigest(JsonArray prefix, string target, string donor)
        {
            var peer = prefix.Single()!;
            if (peer[target]!.ToString() == peer[donor]!.ToString())
            {
                throw new InvalidDataException("Expected distinct discovery and runtime digests.");
            }
            peer[target] = peer[donor]!.DeepClone();
        }
    }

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
            // A stale successor digest would reject the fixture without exercising the challenged relationship.
            string run = Path.GetFileName(directory);
            string? successor = Directory.EnumerateDirectories(Path.GetDirectoryName(directory)!)
                .SingleOrDefault(other => ComparisonFixture.Read(Path.Combine(other, "intent.json"))
                    ["assertion"]?["previous"]?["run"]?.ToString() == run);
            if (successor is null)
            {
                await requireBlocked();
            }
            else
            {
                await RequireRejectionAsync(directory: successor, field: "intent", label: "dependent assertion seal",
                    mutate: next => next["assertion"]!["previous"]!["seal"] = ComparisonFixture.Digest(sealPath),
                    requireBlocked: requireBlocked);
            }
        }
        finally
        {
            File.WriteAllBytes(path, original);
            File.WriteAllBytes(sealPath, originalSeal);
        }
    }
}
