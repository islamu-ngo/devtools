using System.CommandLine;
using System.CommandLine.Parsing;
using DevTools.Cli.Completion;
using DevTools.Cli.Inspection;
using DevTools.Cli.Output;
using DevTools.Core.Selection;
using DevTools.Core.Execution;
using DevTools.Execution.Operations;

namespace DevTools.Cli.Grammar;

internal sealed class CommandModel
{
    private readonly RootCommand _root = new();
    private readonly ParserConfiguration _parser = new() { ResponseFileTokenReplacer = null, EnablePosixBundling = false };
    private readonly PresentationOptions _presentation = new();
    private readonly Option<bool> _help = Switch("--help");
    private readonly Option<bool> _version = new("--version") { Arity = ArgumentArity.Zero };
    private readonly CommandRoute[] _routes =
    [
        new("version", InspectionPurpose.Version, "Show the tool version."),
        new("completion", InspectionPurpose.Completion, "Export a script or query offline choices for bash, zsh, fish or pwsh."),
        new("list", InspectionPurpose.List, "List declared resources without evaluating projects."),
        new("describe", InspectionPurpose.Describe, "Describe a resource and its valid configurations."),
        new("explain", InspectionPurpose.Explain, "Explain how the request resolves."),
        new("doctor", InspectionPurpose.Doctor, "Report known prerequisites without probing them."),
        new("verify", InspectionPurpose.Verify, "Verify a whole capability or preview it without execution using --plan."),
        new("audit", InspectionPurpose.Audit, "Run one externally registered read-only repository check."),
        new("build", InspectionPurpose.Build, "Build an approved Release configuration without running tests."),
        new("test", InspectionPurpose.Test, "Run only the reviewed suite after all its owners reconcile discovery."),
        new("compare", InspectionPurpose.Compare, "Compare membership across all admitted modules without running assertions or approving changes."),
    ];
    private readonly ResultWriter _writer;
    private readonly StaticInspection _inspection;

    internal CommandModel(ResultWriter writer, StaticInspection inspection, TimeProvider clock, LocalExecution? execution)
    {
        _writer = writer;
        _inspection = inspection;
        _root.Directives.Clear();
        _root.Options.Clear();
        _help.Action = new BoundedHelpAction(Help);
        _version.Action = new BoundedVersionAction(Version);
        foreach (Option option in new Option[] { _presentation.Format, _presentation.NoColor, _presentation.NoMotion, _help, _version })
        {
            _root.Options.Add(option);
        }
        _root.SetAction(Help);
        foreach (CommandRoute route in _routes)
        {
            if (route.Purpose == InspectionPurpose.Completion)
            {
                var queryShell = new Argument<string>("shell");
                var command = new Command("query") { queryShell };
                var endpoint = new CompletionEndpoint(
                    query: new CompletionQuery(root: _root, routes: _routes, parser: _parser, presentation: _presentation, clock: clock),
                    writer: writer);
                command.SetAction((parsed, token) => TryShell(parsed.GetValue(queryShell), out _)
                    ? endpoint.QueryAsync(token) : Task.FromResult(writer.Invalid()));
                route.Command.Subcommands.Add(command);
                var scriptShell = new Argument<string>("shell");
                var script = new Command("script") { scriptShell };
                script.SetAction(parsed => TryShell(parsed.GetValue(scriptShell), out var shell)
                    ? ShellAdapter.Export(shell, writer) : writer.Invalid());
                route.Command.Subcommands.Add(script);
                route.Command.SetAction(_ => writer.Invalid());
            }
            else if (route.Purpose is InspectionPurpose.Audit or InspectionPurpose.Build or InspectionPurpose.Compare or InspectionPurpose.Test or InspectionPurpose.Verify)
            {
                route.Command.SetAction((parsed, token) => ExecuteAsync(route, parsed, execution, token));
            }
            else
            {
                route.Command.SetAction(parsed => Dispatch(route, parsed));
            }
            _root.Subcommands.Add(route.Command);
        }
    }

    private async Task<int> ExecuteAsync(CommandRoute route, ParseResult parsed, LocalExecution? execution, CancellationToken token)
    {
        if (route.Bind(parsed) is not InspectionRequest request)
        {
            return _writer.Invalid();
        }
        if (request.Purpose == InspectionPurpose.Plan)
        {
            return _writer.Write(_inspection.Inspect(request, Inventory()));
        }
        ExecutionResult result;
        ExecutionView view;
        if (request.Comparison)
        {
            result = OperatingSystem.IsLinux() && execution is not null
                ? await execution.CompareAsync(repository: request.Repository, cancellation: token)
                : new ExecutionResult(ExecutionOutcome.Unavailable);
            view = ExecutionView.Comparison(result);
        }
        else if (request.Subject is SubjectSelector subject)
        {
            try
            {
                result = OperatingSystem.IsLinux() && execution is not null
                    ? await execution.RunAsync(repository: request.Repository, subject: subject, bind: request.Bind,
                        requireVerificationCapacity: ResultWriter.RequireVerificationCapacity,
                        cancellation: token, expected: request.ExpectedSelection)
                    : new ExecutionResult(ExecutionOutcome.Unavailable);
            }
            catch (ResultLimitException)
            {
                return _writer.VerificationTooLarge();
            }
            if (result.Outcome == ExecutionOutcome.InvalidSelection)
            {
                return result.Problem is { } problem
                    ? _writer.Write(StaticInspection.ProjectSelection(new InspectionResult(InspectionPurpose.Usage)
                    {
                        Operation = SafeProjection.Code(subject.Operation), Strength = SafeProjection.Code(request.Strength),
                    }, problem))
                    : _writer.Invalid();
            }
            view = ExecutionView.From(result: result, operation: subject.Operation);
        }
        else
        {
            return _writer.Invalid();
        }
        int delivered = _writer.WriteExecution(view);
        if (delivered == (int)ExitCode.Delivery && OperatingSystem.IsLinux())
        {
            result.RecordDeliveryFailure();
        }
        return delivered;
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
        ParseResult parsed = _root.Parse(args, _parser);
        OptionResult? format = parsed.GetResult(_presentation.Format);
        if (format is not null)
        {
            _writer.Machine = format is { IdentifierTokenCount: 1, Tokens: [{ Value: "json" }] };
        }
        Command command = parsed.CommandResult.Command;
        bool help = parsed.GetResult(_help) is { Implicit: false };
        if (parsed.Errors.Count != 0 || parsed.UnmatchedTokens.Count != 0 ||
            args.Any(token => token is "--" or "" || token.StartsWith('@') || token.StartsWith('[')) ||
            _root.Options.Concat(command.Options).Any(option => parsed.GetResult(option)?.IdentifierTokenCount > 1) ||
            !_presentation.Accepts(parsed) ||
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

    private static bool TryShell(string? token, out CompletionShell shell) =>
        Enum.TryParse(token, ignoreCase: true, out shell) &&
        Enum.IsDefined(shell) && SafeProjection.Code(shell) == token;

    private bool ErrorChannel(string[] args)
    {
        int index = Array.IndexOf(args, _presentation.Format.Name);
        return index >= 0 && index + 1 < args.Length && args[index + 1] == "json" &&
            index == Array.LastIndexOf(args, _presentation.Format.Name);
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
