using DevTools.Core.Policy;

namespace DevTools.Execution.Custody;

/// <summary>Exclusion precedes inspection of private run state and lasts through settlement.</summary>
internal interface IHostCustody
{
    IDisposable? TryAcquire(string store, ResourceLimits limits);
}
