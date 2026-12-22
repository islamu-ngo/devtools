using DevTools.Core.Catalog;
using DevTools.Core.Selection;
using DevTools.Execution.Builds;

namespace DevTools.Execution.Membership;

internal sealed record CandidateModule(ConfiguredModule Owner, ResolvedRequest Request, SdkBuild Build);
