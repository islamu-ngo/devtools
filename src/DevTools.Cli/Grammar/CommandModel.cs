using System.CommandLine;
using System.CommandLine.Parsing;
using DevTools.Cli.Inspection;
using DevTools.Cli.Output;

namespace DevTools.Cli.Grammar;

internal sealed class CommandModel
{
    private readonly RootCommand _root = new();
    private readonly Option<string> _format = new("--format") { Recursive = true };
    private readonly Option<bool> _color = Switch("--no-color");
    private readonly Option<bool> _motion = Switch("--no-motion");
    private readonly Option<bool> _help = Switch("--help");
    private readonly Option<bool> _version = new("--version") { Arity = ArgumentArity.Zero };
    private readonly CommandRoute[] _routes =
    [
        new("version", InspectionPurpose.Version, "Show the tool version."),
        new("list", InspectionPurpose.List, "List declared resources without evaluating projects."),
        new("describe", InspectionPurpose.Describe, "Describe a resource and its valid configurations."),
        new("explain", InspectionPurpose.Explain, "Explain how the request resolves."),
        new("doctor", InspectionPurpose.Doctor, "Report known prerequisites without probing them."),
        new("verify", InspectionPurpose.Plan, "Preview a capability with --plan. Execution is unavailable."),
    ];
    private readonly ResultWriter _writer;
    private readonly StaticInspection _inspection;

    internal CommandModel(ResultWriter writer, StaticInspection inspection)
    {
        _writer = writer;
        _inspection = inspection;
        _root.Directives.Clear();
        _root.Options.Clear();
        _help.Action = new BoundedHelpAction(Help);
        _version.Action = new BoundedVersionAction(Version);
        foreach (Option option in new Option[] { _format, _color, _motion, _help, _version })
        {
            _root.Options.Add(option);
        }
        _root.SetAction(Help);
        foreach (CommandRoute route in _routes)
        {
            route.Command.SetAction(parsed => Dispatch(route, parsed));
            _root.Subcommands.Add(route.Command);
        }
    }

    internal Task<int> InvokeAsync(string[] args, CancellationToken cancellationToken)
    {
        // A rejected forwarding delimiter can hide a presentation request from the parser.
        // This hint selects an error channel only; it never binds an option or admits work.
        _writer.Machine = ErrorChannel(args);
        if (args.Length > 128 || args.Any(token => token.Length > 4096))
        {
            return Task.FromResult(_writer.Invalid());
        }
        ParseResult parsed = _root.Parse(args, new ParserConfiguration
        {
            ResponseFileTokenReplacer = null,
            EnablePosixBundling = false,
        });
        OptionResult? format = parsed.GetResult(_format);
        if (format is not null)
        {
            _writer.Machine = format is { IdentifierTokenCount: 1, Tokens: [{ Value: "json" }] };
        }
        Command command = parsed.CommandResult.Command;
        bool help = parsed.GetResult(_help) is { Implicit: false };
        if (parsed.Errors.Count != 0 || parsed.UnmatchedTokens.Count != 0 ||
            args.Any(token => token is "--" or "" || token.StartsWith('@') || token.StartsWith('[')) ||
            _root.Options.Concat(command.Options).Any(option => parsed.GetResult(option)?.IdentifierTokenCount > 1) ||
            parsed.GetValue(_format) is not (null or "auto" or "plain" or "json") ||
            (_writer.Machine && (parsed.GetValue(_color) || parsed.GetValue(_motion))) ||
            (help && (parsed.GetResult(_version) is { Implicit: false } || command != _root &&
                (command.Options.Any(option => parsed.GetResult(option) is { Implicit: false }) ||
                 command.Arguments.Any(argument => parsed.GetResult(argument)?.Tokens.Count > 0)))))
        {
            return Task.FromResult(_writer.Invalid());
        }

        return parsed.InvokeAsync(new InvocationConfiguration
        {
            EnableDefaultExceptionHandler = false,
            ProcessTerminationTimeout = null,
            Output = TextWriter.Null,
            Error = TextWriter.Null,
        }, cancellationToken);
    }

    private bool ErrorChannel(string[] args)
    {
        int index = Array.IndexOf(args, _format.Name);
        return index >= 0 && index + 1 < args.Length && args[index + 1] == "json" &&
            index == Array.LastIndexOf(args, _format.Name);
    }

    private int Dispatch(CommandRoute route, ParseResult parsed)
    {
        if (route.Purpose == InspectionPurpose.Version)
        {
            return Version();
        }
        return route.Bind(parsed) is InspectionRequest request
            ? _writer.Write(_inspection.Inspect(request, Inventory()))
            : _writer.Invalid();
    }

    private int Help(ParseResult parsed) => _writer.Write(new InspectionResult(InspectionPurpose.Help)
    {
        Commands = Inventory().Where(item => parsed.CommandResult.Command == _root ||
            parsed.CommandResult.Command.Name == item.Name).ToArray(),
    });

    private int Version() => _writer.Write(new InspectionResult(InspectionPurpose.Version)
    {
        Version = typeof(CommandModel).Assembly.GetName().Version?.ToString() ?? throw new InvalidOperationException(),
    });

    private CommandView[] Inventory() =>
        [.. _routes.Select(route => CommandView.From(route, _root.Options.Where(option => option.Recursive)))];

    private static Option<bool> Switch(string name) => new(name) { Arity = ArgumentArity.Zero, Recursive = true };
}
