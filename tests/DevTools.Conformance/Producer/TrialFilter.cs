using System.Collections.Immutable;

namespace DevTools.Conformance.Producer;

internal sealed class TrialFilter
{
    private TrialFilter(ImmutableArray<string> arguments) => Arguments = arguments;

    internal ImmutableArray<string> Arguments { get; }
    internal static TrialFilter DiscoveryOnly { get; } = new([]);

    internal static TrialFilter Tree(string expression)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(expression);
        return new TrialFilter(["--treenode-filter", expression]);
    }

    internal static TrialFilter Exact(params ImmutableArray<NativeUid> identities)
    {
        if (identities.IsDefaultOrEmpty || identities.Distinct().Count() != identities.Length)
        {
            throw new InvalidDataException("A native execution requires distinct reviewed UIDs.");
        }

        return new TrialFilter(["--filter-uid", .. identities.Select(uid => uid.Value)]);
    }

    internal static TrialFilter Conflicting(string expression, NativeUid identity) =>
        new([.. Tree(expression).Arguments, .. Exact(identity).Arguments]);
}
