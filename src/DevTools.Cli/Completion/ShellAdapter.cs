using DevTools.Cli.Output;

namespace DevTools.Cli.Completion;

internal static class ShellAdapter
{
    internal static int Export(CompletionShell shell, ResultWriter writer)
    {
        if (writer.Machine)
        {
            return writer.Invalid();
        }
        string extension = shell switch
        {
            CompletionShell.Bash => "bash",
            CompletionShell.Zsh => "zsh",
            CompletionShell.Fish => "fish",
            CompletionShell.Pwsh => "ps1",
            _ => throw new ArgumentOutOfRangeException(nameof(shell)),
        };
        using Stream template = typeof(ShellAdapter).Assembly.GetManifestResourceStream($"Adapters.islamu.{extension}")
            ?? throw new InvalidDataException("Missing reviewed shell adapter.");
        using var buffer = new ResultBuffer();
        template.CopyTo(buffer);
        return writer.Transport(buffer.GetBuffer().AsSpan(0, checked((int)buffer.Length)));
    }
}
