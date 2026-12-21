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
        Started = true;
        try
        {
            destination.Write(bytes);
            destination.WriteByte((byte)'\n');
            destination.Flush();
            return (int)result.Exit;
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
