using System.Text.Json;
using DevTools.Cli.Grammar;
using DevTools.Core.Catalog;
using DevTools.Execution.Operations;

namespace DevTools.Cli.Output;

/// <summary>Finish rendering before touching the only result channel. Never append a replacement after a partial write.</summary>
internal sealed class ResultWriter(Stream destination, CancellationToken cancellation)
{
    internal bool Machine { get; set; }
    internal bool Started { get; private set; }

    internal int Transport(ReadOnlySpan<byte> payload)
    {
        if (Started || payload.Length > ResultBuffer.MaximumContent)
        {
            return (int)ExitCode.Delivery;
        }
        if (cancellation.IsCancellationRequested)
        {
            return (int)ExitCode.Cancelled;
        }
        Started = true;
        try
        {
            destination.Write(payload);
            destination.Flush();
            return (int)ExitCode.Success;
        }
        catch (IOException)
        {
            return (int)ExitCode.Delivery;
        }
    }

    internal int Invalid() => Write(new InspectionResult(InspectionPurpose.Usage).Refuse(Refusal.InvalidRequest));

    internal static bool Fits(InspectionResult result)
    {
        try
        {
            using var buffer = new ResultBuffer();
            JsonSerializer.Serialize(buffer, result, ResultJsonContext.Default.InspectionResult);
            return PlainText.Render(result).Length <= ResultBuffer.MaximumContent;
        }
        catch (ResultLimitException)
        {
            return false;
        }
    }

    internal int Write(InspectionResult result)
    {
        if (Started)
        {
            return (int)ExitCode.Delivery;
        }
        if (cancellation.IsCancellationRequested)
        {
            result = new InspectionResult(result.Intent).Refuse(Refusal.Cancelled);
        }
        byte[] bytes;
        try
        {
            bytes = Encode(result);
        }
        catch (ResultLimitException)
        {
            result = new InspectionResult(result.Intent).Refuse(Refusal.ResultTooLarge);
            bytes = Encode(result);
        }
        return Deliver(bytes, result.Exit);
    }

    internal int VerificationTooLarge() => Write(new InspectionResult(InspectionPurpose.Usage)
        { Operation = "verify", Strength = "verified" }.Refuse(Refusal.ResultTooLarge) with
        { NextActions = [new("list", "capabilities")] });

    internal static void RequireVerificationCapacity(ExecutionResult selection)
    {
        // The scope, required rows and exclusions are fixed. Reserve the longest post-launch
        // fields before any effects, including the final LF in both output formats.
        var bound = ExecutionView.From(selection, OperationKey.Verify) with
        {
            Run = new string('f', 32), OperationsStarted = int.MaxValue, DiscoveriesCompleted = int.MaxValue,
            AssertionBatches = int.MaxValue, PassedObservations = int.MaxValue, ElapsedMilliseconds = long.MaxValue,
            Reasons = ["invalid-response"], NextActions = ["review-prerequisites"],
        };
        _ = EncodeExecution(bound, machine: false);
    }

    internal int WriteExecution(ExecutionView result)
    {
        if (Started)
        {
            return (int)ExitCode.Delivery;
        }
        try
        {
            return Deliver(EncodeExecution(result, Machine), result.Exit);
        }
        catch (ResultLimitException)
        {
            // Policy can refuse a resolved selection before execution needs a reservation.
            return result is { Purpose: "verify", OperationsStarted: 0, Run: null }
                ? VerificationTooLarge() : (int)ExitCode.Delivery;
        }
    }

    private static byte[] EncodeExecution(ExecutionView result, bool machine)
    {
        using var buffer = new ResultBuffer();
        JsonSerializer.Serialize(buffer, result, ResultJsonContext.Default.ExecutionView);
        if (machine)
        {
            return buffer.ToArray();
        }
        string scope = result.Purpose switch
        {
            "audit" => $"Repository audit {result.Audit ?? "(unavailable)"}",
            "compare-membership" when result.ProposalDigest is not null =>
                $"Membership (+{result.Added}, -{result.Removed}; obligations match: {result.ObligationsMatch}; local matches: {result.LocalMatches})",
            "compare-membership" => "Membership comparison",
            "test" => $"Suite {result.Suite ?? "(unavailable)"}: {result.PassedObservations}/{result.RequiredObservations?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "?"} observations passed",
            "verify" => $"Capability {result.Scope ?? "(unavailable)"}: {result.PassedObservations}/{result.RequiredObservations?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "?"} observations passed. " +
                $"Excluded: {string.Join(", ", result.Exclusions ?? [])}. Selection: {result.SelectionRef ?? "none"}",
            _ => $"Build {result.Project ?? "(unavailable)"} {result.Framework} {result.Runtime} SDK {result.Sdk ?? "unknown"}",
        };
        string counts = result.Purpose is "verify" or "test"
            ? FormattableString.Invariant($"Operations started: {result.OperationsStarted}. Discoveries completed: {result.DiscoveriesCompleted}. Assertion batches released: {result.AssertionBatches}.\n")
            : "";
        string refusal = result.BlockedConfiguration is { } blocked
            ? $"Required configurations: {string.Join(", ", result.RequiredRows ?? [])}. Blocked configuration: {blocked}.\n"
            : "";
        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(
                $"{scope}: {result.Outcome} ({result.Settlement}).\n" + counts + refusal +
                $"Run: {result.Run ?? "none"}. {string.Join(", ", result.Reasons)} {string.Join(", ", result.NextActions)}\n" +
                "Local only. No hosted checks or release approval.");
        return bytes.Length <= ResultBuffer.MaximumContent ? bytes : throw new ResultLimitException();
    }

    private int Deliver(byte[] bytes, ExitCode exit)
    {
        Started = true;
        try
        {
            destination.Write(bytes);
            destination.WriteByte((byte)'\n');
            destination.Flush();
            return (int)exit;
        }
        catch (IOException)
        {
            return (int)ExitCode.Delivery;
        }
    }

    private byte[] Encode(InspectionResult result)
    {
        using var buffer = new ResultBuffer();
        JsonSerializer.Serialize(buffer, result, ResultJsonContext.Default.InspectionResult);
        if (Machine)
        {
            return buffer.ToArray();
        }
        byte[] plain = PlainText.Render(result);
        return plain.Length <= ResultBuffer.MaximumContent ? plain : throw new ResultLimitException();
    }
}
