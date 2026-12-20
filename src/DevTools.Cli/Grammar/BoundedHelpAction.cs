using System.CommandLine;
using System.CommandLine.Invocation;

namespace DevTools.Cli.Grammar;

internal sealed class BoundedHelpAction(Func<ParseResult, int> show) : SynchronousCommandLineAction
{
    public override int Invoke(ParseResult parseResult) => show(parseResult);
}
