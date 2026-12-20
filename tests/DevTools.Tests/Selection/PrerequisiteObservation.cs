using DevTools.Core.Catalog;
using DevTools.Core.Selection;

namespace DevTools.Tests.Selection;

internal sealed record PrerequisiteObservation(OperationKey Operation, CatalogError Error, bool SchedulesAssertions)
{
    internal static PrerequisiteObservation Observe(OperationKey operation, string prerequisite)
    {
        var fixture = new SelectionExample();
        fixture.AddOperations();
        ConfigurationRow root = fixture.Rows.Single(row => row.Operation == operation);
        fixture.Replace(root with { Prerequisites = [fixture.Row(prerequisite).Key] });
        if (!ResourceCatalog.TryCreate(declarations: fixture.Resources, rows: fixture.Rows,
            catalog: out var catalog, error: out var error))
        {
            return new PrerequisiteObservation(Operation: operation, Error: error, SchedulesAssertions: false);
        }

        var resolver = new SelectionResolver(catalog: catalog, generation: fixture.Generation);
        var request = SelectionExample.Request(name: root.Subject.Id, operation: operation);
        WorkPlan plan = SelectionExample.Require(resolver.Resolve(request)).Plan;
        return new PrerequisiteObservation(
            Operation: operation, Error: error, SchedulesAssertions: plan.Effects.Contains(PlannedEffect.Assert));
    }
}
