using DevTools.Witness;
using TUnit.Core;

namespace DevTools.Beta;

[NotInParallel]
public sealed class MembershipCases
{
    [Test, DisplayName("Same label"), Property("Claim", "allow"), Property("Lane", "pure")]
    [Property("Role", "reader"), Property("Role", "writer")]
    public void Allowed() => BodyWitness.Record(occurrence: nameof(Allowed), outcome: BodyOutcome.Passed);

    [Test, DisplayName("Same label"), Property("Claim", "deny"), Property("Lane", "pure")]
    public void Denied() => BodyWitness.Record(occurrence: nameof(Denied), outcome: BodyOutcome.Passed);

    [Test, Property("Claim", "ALLOW"), Property("Lane", "different")]
    public void CaseVariant() => BodyWitness.Record(occurrence: nameof(CaseVariant), outcome: BodyOutcome.Passed);

    [Test, MethodDataSource(nameof(Rows)), DisplayName("Same row"), Property("Claim", "ordered")]
    public void Reordered(OrderedRow row) =>
        BodyWitness.Record(occurrence: row.ToString(), outcome: BodyOutcome.Passed);

    public static IEnumerable<OrderedRow> Rows() => Environment.GetEnvironmentVariable("DEVTOOLS_ROW_ORDER") switch
    {
        null or "forward" => [OrderedRow.First, OrderedRow.Second],
        "reverse" => [OrderedRow.Second, OrderedRow.First],
        _ => throw new InvalidOperationException("Unknown fixture order."),
    };
}
