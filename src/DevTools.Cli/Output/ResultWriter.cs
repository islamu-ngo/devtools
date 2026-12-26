using System.Text.Json;
using DevTools.Cli.Grammar;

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

    internal int WriteExecution(ExecutionView result)
    {
        if (Started)
        {
            return (int)ExitCode.Delivery;
        }
        string scope = result.Purpose switch
        {
            "audit" => $"Repository audit {result.Audit ?? "(unavailable)"}",
            "compare-membership" when result.ProposalDigest is not null =>
                $"Membership (+{result.Added}, -{result.Removed}; obligations match: {result.ObligationsMatch}; local matches: {result.LocalMatches})",
            "compare-membership" => "Membership comparison",
            "test" => $"Suite {result.Suite ?? "(unavailable)"}: {result.PassedObservations}/{result.RequiredObservations?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "?"} observations passed",
            _ => $"Build {result.Project ?? "(unavailable)"} {result.Framework} {result.Runtime} SDK {result.Sdk ?? "unknown"}",
        };
        byte[] bytes = Machine
            ? JsonSerializer.SerializeToUtf8Bytes(result, ResultJsonContext.Default.ExecutionView)
            : System.Text.Encoding.UTF8.GetBytes(
                $"{scope}: {result.Outcome} ({result.Settlement}).\n" +
                $"Run: {result.Run ?? "none"}. {string.Join(", ", result.Reasons)} {string.Join(", ", result.NextActions)}\n" +
                "Local only. No product tests, hosted checks or release approval.");
        return bytes.Length > ResultBuffer.MaximumContent ? (int)ExitCode.Delivery : Deliver(bytes, result.Exit);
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
