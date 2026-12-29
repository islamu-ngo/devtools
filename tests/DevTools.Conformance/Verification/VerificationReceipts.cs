using System.Runtime.Versioning;
using System.Text.Json.Nodes;
using DevTools.Conformance.Membership;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal static class VerificationReceipts
{
    internal static async Task ChallengeFailureAsync(ObservedInvocation failed, Func<Func<Task>, Task> challenge,
        Func<Task> requireBlocked)
    {
        string run = failed.Runs.Single(path => File.Exists(Path.Combine(path, "payload", "assertions.json")));
        var intent = ComparisonFixture.Read(Path.Combine(run, "intent.json"));
        var receipt = ComparisonFixture.Read(Path.Combine(run, "receipt.json"));
        if (intent["assertion"] is null || receipt["outcome"]!.ToString() != "AssertionFailed" ||
            receipt["exitCode"]!.GetValue<int>() != 2 || receipt["signal"] is not null ||
            receipt["outputBinding"]!.ToString() != ComparisonFixture.Digest(Path.Combine(run, "payload", "assertions.json")))
        {
            throw new InvalidDataException("Expected a bound original assertion failure.");
        }

        await RejectAsync("unbound original failure", record =>
        {
            record["assertion"] = null;
            record["outputBinding"] = null;
            record["outcome"] = "InvalidResponse";
        });
        await RejectAsync("undefined completion", record => record["completion"] = "999");
        await RejectAsync("truncated original time window", record =>
        {
            record["finished"] = intent["created"]!.DeepClone();
            record["assertion"]!["decision"] = 0;
            record["outcome"] = "InvalidResponse";
        });
        await RejectAsync("negative Linux exit", record => record["exitCode"] = -1);
        await RejectAsync("oversized Linux exit", record => record["exitCode"] = 256);

        Task RejectAsync(string label, Action<JsonObject> mutate) => challenge(() =>
            DiscoveryRecovery.RequireRejectionAsync(run, "receipt", label, mutate, requireBlocked));
    }
}
