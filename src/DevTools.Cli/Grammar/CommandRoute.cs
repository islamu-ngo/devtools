using System.CommandLine;
using System.Collections.Immutable;
using DevTools.Core.Catalog;
using DevTools.Core.Identity;
using DevTools.Core.Selection;

namespace DevTools.Cli.Grammar;

/// <summary>Bind only the arguments and options registered for this route.</summary>
internal sealed class CommandRoute
{
    private readonly Argument<string[]> _arguments = new("request") { Arity = ArgumentArity.ZeroOrMore };
    private readonly Option<string> _repository = new("--repository");
    private readonly Option<string> _cursor = new("--cursor");
    private readonly Option<bool> _plan = new("--plan") { Arity = ArgumentArity.Zero };
    private readonly Option<bool> _fast = new("--fast") { Arity = ArgumentArity.Zero };
    private readonly Option<string> _expect = new("--expect-selection");
    private readonly Dictionary<ResourceKind, Option<string>> _filters = [];

    internal CommandRoute(string name, InspectionPurpose purpose, string description)
    {
        Command = new Command(name, description);
        Purpose = purpose;
        if (purpose is InspectionPurpose.Version or InspectionPurpose.Completion)
        {
            return;
        }

        Command.Arguments.Add(_arguments);
        Command.Options.Add(_repository);
        if (purpose is InspectionPurpose.Audit or InspectionPurpose.Compare)
        {
            return;
        }
        ResourceKind[] axes = [ResourceKind.Solution, ResourceKind.Project, ResourceKind.Profile,
            ResourceKind.Provider, ResourceKind.Framework, ResourceKind.Runtime];
        foreach (ResourceKind axis in axes)
        {
            if (purpose == InspectionPurpose.Build && axis is ResourceKind.Profile or ResourceKind.Provider)
            {
                continue;
            }
            var option = new Option<string>("--" + ResourceNames.Singular(axis));
            _filters.Add(axis, option);
            Command.Options.Add(option);
        }
        if (purpose is InspectionPurpose.List or InspectionPurpose.Describe)
        {
            Command.Options.Add(_cursor);
        }
        if (purpose == InspectionPurpose.Verify)
        {
            Command.Options.Add(_plan);
            Command.Options.Add(_fast);
            Command.Options.Add(_expect);
        }
    }

    internal Command Command { get; }
    internal InspectionPurpose Purpose { get; }
    internal IReadOnlyDictionary<ResourceKind, Option<string>> Filters => _filters;

    internal Option<bool>? Requires(Option option) => option == _fast ? _plan : null;

    internal bool Allows(Option option, ParseResult parsed) =>
        Purpose != InspectionPurpose.Verify ||
        (Requires(option) is not { } prerequisite || parsed.GetValue(prerequisite)) &&
        (option != _expect || (!parsed.GetValue(_plan) && !parsed.GetValue(_fast))) &&
        (option != _plan && option != _fast || parsed.GetResult(_expect) is null);

    internal string[] Words(ParseResult parsed) => parsed.GetValue(_arguments) ?? [];

    internal InspectionRequest? Partial(ParseResult parsed)
    {
        var filters = ImmutableDictionary.CreateBuilder<ResourceKind, string>();
        foreach (var (kind, option) in _filters)
        {
            if (parsed.GetValue(option) is string id)
            {
                if (!IdentifierRules.IsIdentifier(id))
                {
                    return null;
                }
                filters.Add(kind, id);
            }
        }
        string? repository = parsed.GetValue(_repository);
        if (repository is "" || repository?.Any(char.IsControl) == true)
        {
            return null;
        }
        var request = new InspectionRequest(Purpose) { Repository = repository, Filters = filters.ToImmutable() };
        if (Purpose == InspectionPurpose.Verify && parsed.GetValue(_expect) is string pin)
        {
            return Allows(_expect, parsed) && SelectionReference.TryParse(pin, out var expected)
                ? request with { ExpectedSelection = expected } : null;
        }
        return request;
    }

    internal InspectionRequest? Bind(ParseResult parsed)
    {
        if (Purpose == InspectionPurpose.Version)
        {
            return new InspectionRequest(Purpose);
        }

        string[] words = Words(parsed);
        if (words.Any(word => !IdentifierRules.IsIdentifier(word)) || Partial(parsed) is not InspectionRequest request)
        {
            return null;
        }

        var filters = request.Filters;
        if (Purpose == InspectionPurpose.Compare)
        {
            return words is ["membership"] ? request with { Comparison = true } : null;
        }
        if (Purpose is InspectionPurpose.Build or InspectionPurpose.Audit or InspectionPurpose.Test)
        {
            OperationKey operation = Purpose switch
            {
                InspectionPurpose.Test => OperationKey.Test,
                InspectionPurpose.Build => OperationKey.Build,
                _ => OperationKey.Audit,
            };
            return words is [var name] ? Select(request, operation, name) : null;
        }
        if (Purpose is InspectionPurpose.List or InspectionPurpose.Describe)
        {
            ResourceKind? collection = (Purpose, words) switch
            {
                (InspectionPurpose.List, []) or (InspectionPurpose.Describe, ["repository"]) => ResourceKind.Repository,
                (InspectionPurpose.List, [var plural]) => ResourceNames.Match(name: plural, plural: true),
                (InspectionPurpose.Describe, [var singular, _]) when singular != "repository" =>
                    ResourceNames.Match(name: singular, plural: false),
                _ => null,
            };
            string? cursor = parsed.GetValue(_cursor);
            return collection is ResourceKind kind && filters.Keys.All(filter => ResourceNames.Allows(kind, filter)) &&
                (cursor is null || kind != ResourceKind.Repository)
                ? request with { Collection = kind, Name = words.Length == 2 ? words[1] : null, Cursor = cursor }
                : null;
        }

        if (Purpose == InspectionPurpose.Verify)
        {
            bool preview = parsed.GetValue(_plan);
            bool fast = parsed.GetValue(_fast);
            if (words is not [var subject] || (fast && !Allows(_fast, parsed)))
            {
                return null;
            }
            request = request with
            {
                Purpose = preview ? InspectionPurpose.Plan : InspectionPurpose.Verify,
                Strength = fast ? SelectionStrength.Advisory : SelectionStrength.Verified,
            };
            return Select(request, OperationKey.Verify, subject);
        }
        return words switch
        {
            [] when Purpose == InspectionPurpose.Doctor && filters.Count == 0 => request,
            ["compare", "membership"] when filters.Count == 0 => request with { Comparison = true },
            ["verify", var id] => Select(request, OperationKey.Verify, id),
            ["test", var id] => Select(request, OperationKey.Test, id),
            ["build", var id] when !filters.ContainsKey(ResourceKind.Profile) && !filters.ContainsKey(ResourceKind.Provider) =>
                Select(request, OperationKey.Build, id),
            ["audit", var id] when filters.Count == 0 => Select(request, OperationKey.Audit, id),
            _ => null,
        };
    }

    private static InspectionRequest? Select(InspectionRequest request, OperationKey operation, string name) =>
        SubjectSelector.TryCreate(operation: operation, name: name, selector: out var selector)
            ? request with { Subject = selector }
            : null;
}
