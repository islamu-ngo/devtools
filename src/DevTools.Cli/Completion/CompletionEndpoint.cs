using System.Text;
using System.Text.Json;
using DevTools.Cli.Grammar;
using DevTools.Cli.Output;

namespace DevTools.Cli.Completion;

internal sealed class CompletionEndpoint(CompletionQuery query, ResultWriter writer)
{
    internal async Task<int> QueryAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(1));
            using Stream input = Console.OpenStandardInput();
            CompletionFrame? frame = await CompletionFrame.ReadAsync(input, timeout.Token).WaitAsync(timeout.Token);
            if (frame is null)
            {
                return Refuse(Refusal.InvalidRequest);
            }
            string[] candidates = query.Candidates(frame);
            if (AppDomain.CurrentDomain.GetAssemblies().Any(assembly =>
                assembly.GetName().Name is "Bullseye" or "Spectre.Console" or "Spectre.Console.Ansi"))
            {
                return Refuse(Refusal.Infrastructure);
            }
            timeout.Token.ThrowIfCancellationRequested();
            if (writer.Machine)
            {
                return writer.Write(new InspectionResult(InspectionPurpose.Completion) { Candidates = candidates });
            }
            if (candidates.Sum(value => (long)value.Length + 1) > ResultBuffer.MaximumContent)
            {
                return Refuse(Refusal.ResultTooLarge);
            }
            return writer.Transport(candidates.Length == 0 ? [] : Encoding.ASCII.GetBytes(string.Join('\n', candidates) + '\n'));
        }
        catch (OperationCanceledException)
        {
            return Refuse(Refusal.Cancelled);
        }
        catch (Exception error) when (error is JsonException or IOException or InvalidDataException or
            UnauthorizedAccessException or ArgumentException)
        {
            return Refuse(Refusal.RepositoryUnavailable);
        }
    }

    private int Refuse(Refusal reason)
    {
        InspectionResult result = new InspectionResult(InspectionPurpose.Completion).Refuse(reason);
        return writer.Machine ? writer.Write(result) : (int)result.Exit;
    }
}
