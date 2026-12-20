namespace DevTools.Core.Selection;

public sealed record SelectionRequest
{
    public required SubjectSelector Subject { get; init; }
    public required SelectionStrength Strength { get; init; }
    public SelectionConstraints Constraints { get; init; } = new();
}
