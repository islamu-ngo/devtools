using System.Collections.Immutable;
using System.Text.Json;

namespace DevTools.Conformance.Producer;

internal sealed record NativeHistory(
    ImmutableArray<AttemptOutcome> Attempts,
    Conclusion Conclusion)
{
    internal static NativeHistory Read(JsonElement row, JsonElement spans)
    {
        AttemptOutcome terminal = ReadStatus(row);
        if (terminal is AttemptOutcome.Skipped or AttemptOutcome.Cancelled or AttemptOutcome.Error)
        {
            return new NativeHistory(Attempts: [terminal], Conclusion: Conclusion.Incomplete);
        }

        ImmutableArray<AttemptOutcome> attempts = row.TryGetProperty("attempts", out JsonElement history)
            ? [.. history.EnumerateArray().Select(ReadStatus)]
            : [terminal];
        int retries = row.TryGetProperty("retryAttempt", out JsonElement retry) ? retry.GetInt32() : 0;
        if (attempts.IsDefaultOrEmpty || retries != attempts.Length - 1 || attempts[^1] != terminal)
        {
            throw new InvalidDataException("Missing or inconsistent retry history.");
        }

        if (attempts.Contains(AttemptOutcome.Failed))
        {
            return new NativeHistory(Attempts: attempts, Conclusion: Conclusion.OriginalFailure);
        }

        if (retries != 0 || terminal != AttemptOutcome.Passed)
        {
            throw new InvalidDataException("An unexplained retry cannot qualify.");
        }

        // A post-test override can erase the failure from the row, but not from this producer's body span.
        Conclusion conclusion = InspectSingleBody(row: row, spans: spans);
        return new NativeHistory(Attempts: attempts, Conclusion: conclusion);
    }

    private static Conclusion InspectSingleBody(JsonElement row, JsonElement spans)
    {
        string trace = row.Text("traceId");
        string parent = row.Text("spanId");
        JsonElement test = spans.EnumerateArray().Single(span =>
            span.Text("spanType") == "test case" && span.Text("traceId") == trace && span.Text("spanId") == parent);
        JsonElement identity = test.GetProperty("tags").EnumerateArray().Single(tag => tag.Text("key") == "tunit.test.node_uid");
        if (identity.Text("value") != row.Text("id"))
        {
            throw new InvalidDataException("Trace and native row disagree.");
        }

        JsonElement body = spans.EnumerateArray().Single(span =>
            span.Text("spanType") == "test body" && span.Text("traceId") == trace && span.Text("parentSpanId") == parent);
        return body.Text("status") switch
        {
            "Error" when body.GetProperty("events").EnumerateArray().Any(item => item.Text("name") == "exception")
                => Conclusion.OriginalFailure,
            "Unset" when !body.TryGetProperty("events", out _) && test.Text("status") == "Unset" => Conclusion.Clean,
            _ => Conclusion.Incomplete,
        };
    }

    private static AttemptOutcome ReadStatus(JsonElement row) => row.Text("status") switch
    {
        "passed" => AttemptOutcome.Passed,
        "failed" => AttemptOutcome.Failed,
        "skipped" => AttemptOutcome.Skipped,
        "cancelled" => AttemptOutcome.Cancelled,
        "error" => AttemptOutcome.Error,
        _ => throw new InvalidDataException("Unknown native attempt status."),
    };
}
