using System.CommandLine;

namespace DevTools.Cli.Grammar;

internal sealed class PresentationOptions
{
    internal Option<string> Format { get; } = new("--format") { Recursive = true };
    internal Option<bool> NoColor { get; } = new("--no-color") { Recursive = true, Arity = ArgumentArity.Zero };
    internal Option<bool> NoMotion { get; } = new("--no-motion") { Recursive = true, Arity = ArgumentArity.Zero };

    internal bool Accepts(ParseResult parsed) => parsed.GetValue(Format) is not string format ||
        AvailableFormats(parsed).Contains(format, StringComparer.Ordinal);

    internal string[] AvailableFormats(ParseResult parsed) => parsed.GetValue(NoColor) || parsed.GetValue(NoMotion)
        ? ["auto", "plain"] : ["auto", "json", "plain"];

    internal bool Allows(Option option, ParseResult parsed) =>
        parsed.GetValue(Format) != "json" || (option != NoColor && option != NoMotion);
}
