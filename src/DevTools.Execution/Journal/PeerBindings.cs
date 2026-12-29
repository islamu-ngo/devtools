using DevTools.Core.Catalog;
using DevTools.Core.Policy;

namespace DevTools.Execution.Journal;

/// <summary>Facts shared by owners of one invocation, independent of discovery order.</summary>
internal sealed class PeerBindings
{
    private readonly ResourceSpellings _spellings = new();
    private readonly Dictionary<string, string> _projects = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string> _locators = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (string Path, string Digest)> _inputs = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _helpers = new(StringComparer.OrdinalIgnoreCase);
    private TraitMapping? _mapping;

    internal bool AcceptInput(string name, string digest) =>
        _inputs.TryAdd(name, (name, digest)) || _inputs[name] == (name, digest);

    internal bool Accept(RecoveredRun run)
    {
        RunIntent intent = run.Intent;
        // A stopped comparison may have neither a parent transcript nor a final catalog.
        if (run.Owner is not { } owner || !_spellings.Accept(owner.Project) ||
            !_spellings.Accept(owner.Profile) || !_spellings.Accept(owner.Framework) ||
            (run.Solution is { } solution && !_spellings.Accept(solution)))
        {
            return false;
        }
        if (intent.Discovery is { } discovery)
        {
            _mapping ??= discovery.Mapping;
            if (_mapping != discovery.Mapping)
            {
                return false;
            }
        }
        if (intent.Build is not { } build ||
            (_projects.TryGetValue(build.Module, out var path) && path != build.Project) ||
            (_locators.TryGetValue(build.Project, out var project) && project != build.Module) ||
            _helpers.Contains(build.Project))
        {
            return false;
        }
        _projects[build.Module] = build.Project;
        _locators[build.Project] = build.Module;
        foreach (var (archive, pin) in build.Packages)
        {
            if (!AcceptInput(Membership.DiscoveryProfile.FeedDirectory + "/" + archive, pin))
            {
                return false;
            }
        }
        foreach (var (name, digest) in build.Inputs)
        {
            if (!AcceptInput(name, digest))
            {
                return false;
            }
            if (name != build.Project && name.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                if (_locators.ContainsKey(name))
                {
                    return false;
                }
                _helpers.Add(name);
            }
        }
        return true;
    }
}
