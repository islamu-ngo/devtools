using DevTools.Core.Catalog;
using DevTools.Core.Identity;

namespace DevTools.Core.Policy;

public sealed record AuditRegistration(ConfigurationKey Configuration, ResourceKey Profile, Sha256Digest Checker)
{
    internal bool Permits(ConfigurationRow row) =>
        Checker.IsValid && row.Operation == OperationKey.Audit && row.Key == Configuration &&
        row.Profile == Profile && row.Project is null && row.Solution is null &&
        row.Framework is null && row.Runtime is null && row.Provider is null;
}
