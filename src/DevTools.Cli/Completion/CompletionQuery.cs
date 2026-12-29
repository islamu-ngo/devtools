using System.CommandLine;
using System.Collections.Immutable;
using System.Runtime.Versioning;
using DevTools.Cli.Grammar;
using DevTools.Cli.Inspection;
using DevTools.Cli.Output;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Selection;
using DevTools.Execution.Policy;

namespace DevTools.Cli.Completion;

/// <summary>Parse the other tokens with the public model. An edited value never constrains its own candidates.</summary>
internal sealed class CompletionQuery(RootCommand root, CommandRoute[] routes, ParserConfiguration parser,
    PresentationOptions presentation, TimeProvider clock)
{
    internal string[] Candidates(CompletionFrame frame)
    {
        if (!OperatingSystem.IsLinux() || frame.Tokens.Any(token => token.StartsWith('@') || token.StartsWith('[') || token == "--"))
        {
            return [];
        }

        IEnumerable<string> values = frame.Active == 0 ? Commands(frame) : Inspect(frame);
        return [.. values.Where(value => value.StartsWith(frame.Prefix, StringComparison.Ordinal))
            .Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)];
    }

    [SupportedOSPlatform("linux")]
    private IEnumerable<string> Commands(CompletionFrame frame)
    {
        if (frame.Tokens.Length == 1)
        {
            return root.Subcommands.Select(command => command.Name);
        }

        var scope = new CompletionScope(clock);
        return routes.Where(Compatible).Select(route => route.Command.Name);

        bool Compatible(CommandRoute route)
        {
            string[] tokens = [route.Command.Name, .. frame.Tokens[1..]];
            ParseResult parsed = root.Parse(tokens, parser);
            if (!Accepts(parsed, route))
            {
                return false;
            }
            if (route.Purpose == InspectionPurpose.Version)
            {
                return true;
            }
            return route.Partial(parsed) is InspectionRequest request && scope.Compatible(request, route.Words(parsed));
        }
    }

    private bool Accepts(ParseResult parsed, CommandRoute route) =>
        parsed.Errors.Count == 0 && parsed.UnmatchedTokens.Count == 0 && parsed.CommandResult.Command == route.Command &&
        presentation.Accepts(parsed) &&
        !root.Options.Concat(route.Command.Options).Any(option => parsed.GetResult(option)?.IdentifierTokenCount > 1 ||
            (option.Action is not null && parsed.GetResult(option) is { Implicit: false }));

    [SupportedOSPlatform("linux")]
    private IEnumerable<string> Inspect(CompletionFrame frame)
    {
        CommandRoute? route = routes.FirstOrDefault(candidate => candidate.Command.Name == frame.Tokens[0]);
        if (route is null || route.Purpose is InspectionPurpose.Version or InspectionPurpose.Completion)
        {
            return [];
        }

        string previous = frame.Tokens[frame.Active - 1];
        Option? editing = route.Command.Options.Concat(root.Options)
            .FirstOrDefault(option => option is Option<string> && option.Name == previous);
        int start = editing is null ? frame.Active : frame.Active - 1;
        string[] retained = [.. frame.Tokens[..start], .. frame.Tokens[(frame.Active + 1)..]];
        ParseResult parsed = root.Parse(retained, parser);
        if (!Accepts(parsed, route) ||
            (editing is not null && parsed.GetResult(editing) is { Implicit: false }) ||
            route.Partial(parsed) is not InspectionRequest request)
        {
            return [];
        }

        string[] words = route.Words(parsed);
        if (words.Any(word => !IdentifierRules.IsIdentifier(word)))
        {
            return [];
        }
        ResourceKind? axis = route.Filters.Where(item => item.Value == editing).Select(item => (ResourceKind?)item.Key).SingleOrDefault();
        var scope = new CompletionScope(clock);
        if (editing is not null && axis is null)
        {
            return editing == presentation.Format && scope.Compatible(request, words) ? presentation.AvailableFormats(parsed) : [];
        }

        if (route.Purpose == InspectionPurpose.Compare)
        {
            return words.Length == 0 && editing is null ? ["membership"] : [];
        }
        PolicySnapshot snapshot = scope.Inspect(request.Repository);
        ResourceCatalog catalog = snapshot.Declarations.Catalog;
        if (request.Bind(catalog) is not SelectionConstraints constraints)
        {
            return [];
        }
        bool firstWord = route.Purpose is not (InspectionPurpose.Verify or InspectionPurpose.Audit or InspectionPurpose.Build or InspectionPurpose.Test) &&
            editing is null && !frame.Prefix.StartsWith('-') &&
            (frame.Active == 1 || route.Words(root.Parse(frame.Tokens[..frame.Active], parser)).Length == 0);
        if (route.Purpose is InspectionPurpose.List or InspectionPurpose.Describe)
        {
            return firstWord ? scope.Kinds(request, words, constraints) : Resources(request, words, catalog, constraints, axis);
        }
        OperationKey operation = route.Purpose switch
        {
            InspectionPurpose.Audit => OperationKey.Audit,
            InspectionPurpose.Build => OperationKey.Build,
            InspectionPurpose.Test => OperationKey.Test,
            _ => OperationKey.Verify,
        };
        if (route.Purpose is InspectionPurpose.Doctor or InspectionPurpose.Explain)
        {
            if (firstWord)
            {
                return scope.Operations(request, words, constraints);
            }
            if (words.Length == 0 || words[0] == "compare")
            {
                return words is ["compare"] && request.Filters.IsEmpty && editing is null ? ["membership"] : [];
            }
            if (!Enum.TryParse(words[0], ignoreCase: true, out operation) || !Enum.IsDefined(operation) ||
                SafeProjection.Code(operation) != words[0])
            {
                return [];
            }
            words = words[1..];
        }

        var rows = CompletionScope.Rows(snapshot: snapshot, operation: operation, subjects: words, constraints: constraints);
        if (rows.IsEmpty)
        {
            return [];
        }
        if (axis is ResourceKind target)
        {
            return AllowsAxis(operation, target) ? Values(rows, target) : [];
        }
        if (words.Length == 0 && !frame.Prefix.StartsWith('-'))
        {
            return rows.Select(row => Name(catalog, row.Subject));
        }
        return route.Command.Options.Concat(root.Options.Where(option => option.Recursive))
            .Where(option => option.Action is null && presentation.Allows(option, parsed) &&
                parsed.GetResult(option) is not { Implicit: false } &&
                route.Allows(option, parsed) && Applicable(option, route, operation, rows))
            .Select(option => option.Name);
    }

    private static bool Applicable(Option option, CommandRoute route, OperationKey operation, ImmutableArray<ConfigurationRow> rows)
    {
        foreach (var (axis, registered) in route.Filters)
        {
            if (option == registered)
            {
                return AllowsAxis(operation, axis) && Values(rows, axis).Any();
            }
        }
        return true;
    }

    private static bool AllowsAxis(OperationKey operation, ResourceKind axis) =>
        operation != OperationKey.Audit && !(operation == OperationKey.Build && axis is ResourceKind.Provider or ResourceKind.Profile);

    private static IEnumerable<string> Resources(InspectionRequest request, string[] words, ResourceCatalog catalog,
        SelectionConstraints constraints, ResourceKind? axis)
    {
        bool plural = request.Purpose == InspectionPurpose.List;
        if (words.Length == 0 || ResourceNames.Match(words[0], plural) is not ResourceKind kind || words.Length > (plural ? 1 : 2) ||
            !request.Filters.Keys.All(filter => ResourceNames.Allows(kind, filter)))
        {
            return [];
        }
        var relations = new ResourceRelations(catalog, constraints);
        IEnumerable<ResourceKey> resources = words.Length == 2 ? catalog.Find(kind, words[1]) :
            catalog.Resources.Keys.Where(key => key.Kind == kind);
        var visible = resources.Where(relations.Includes);
        if (axis is ResourceKind target)
        {
            return ResourceNames.Allows(kind, target)
                ? Values(visible.SelectMany(relations.Rows), target)
                : [];
        }
        return !plural && words.Length == 1 && kind != ResourceKind.Repository
            ? visible.Select(key => Name(catalog, key)) : [];
    }

    private static string Name(ResourceCatalog catalog, ResourceKey key) =>
        catalog.Find(key.Kind, key.ShortName).Length == 1 ? key.ShortName : key.Id;

    private static IEnumerable<string> Values(IEnumerable<ConfigurationRow> rows, ResourceKind axis)
    {
        foreach (ConfigurationRow row in rows)
        {
            ResourceKey? key = axis switch
            {
                ResourceKind.Project => row.Project,
                ResourceKind.Profile => row.Profile,
                ResourceKind.Provider => row.Provider,
                ResourceKind.Runtime => row.Runtime,
                ResourceKind.Framework => row.Framework,
                ResourceKind.Solution => row.Solution,
                _ => null,
            };
            if (key is ResourceKey value)
            {
                yield return value.Id;
            }
        }
    }
}
