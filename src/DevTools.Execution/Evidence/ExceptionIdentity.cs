namespace DevTools.Execution.Evidence;

/// <summary>Missing diagnostics do not disagree. Two distinct names cannot describe the same exception.</summary>
internal readonly record struct ExceptionIdentity(string? Name, bool Conflicting = false)
{
    internal const string Assertion = "TUnit.Assertions.Exceptions.AssertionException";

    internal ExceptionIdentity Include(string? name) =>
        name is null || name == Name ? this : Name is null ? new(name, Conflicting) : new(null, true);

    internal ExceptionIdentity Combine(ExceptionIdentity other) =>
        other.Conflicting ? other : Include(other.Name);
}
