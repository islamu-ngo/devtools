using System.Runtime.Versioning;
using DevTools.Core.Catalog;
using DevTools.Core.Selection;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Builds;

[SupportedOSPlatform("linux")]
internal sealed class SdkBuild
{
    internal const string Source = "/source";
    internal const string Artifacts = "/tmp/artifacts";
    internal const string Evaluation = "evaluation.json";
    internal const string Config = Source + "/NuGet.Config";
    internal const string FeedPath = Source + "/.feed";
    internal const string Packages = Artifacts + "/packages";

    internal SdkBuild(PolicySnapshot policy, WorkPlan plan, BuildRegistration registration)
    {
        Root = plan.BuildRoots.Single();
        Registration = registration;
        Snapshot = new InputSnapshot(policy, registration);
        var catalog = policy.Declarations.Catalog;
        Project = catalog.Resources[Root.Project].Locator ?? throw new IOException("Missing project.");
        if (!Snapshot.Paths.Contains(Project) || !Project.EndsWith(".csproj", StringComparison.Ordinal) ||
            Project.AsSpan().ContainsAny(';', ',', '%') ||
            catalog.Resources[Root.Project].Role == ProjectRole.Helper ||
            (plan.Selected.Solution is ResourceKey solution &&
                (catalog.Resources[solution].Locator is not string locator || !Snapshot.Paths.Contains(locator))))
        {
            throw new IOException("Unapproved build root.");
        }
        var projects = catalog.Resources.Values.Where(item => item.Key.Kind == ResourceKind.Project &&
            item.Locator is not null && Snapshot.Paths.Contains(item.Locator));
        Helpers = [.. projects.Where(item => item.Role == ProjectRole.Helper).Select(item => item.Locator!)];
        if (projects.Any(item => item.Key != Root.Project && item.Role != ProjectRole.Helper) ||
            Snapshot.Paths.Any(path => path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) &&
                path != Project && !Helpers.Contains(path, StringComparer.Ordinal)))
        {
            throw new IOException("Unexpected project in build boundary.");
        }
    }

    internal ConfiguredRoot Root { get; }
    internal ProducerFeed? Feed { get; init; }
    internal BuildRegistration Registration { get; }
    internal InputSnapshot Snapshot { get; }
    internal string Project { get; }
    internal string[] Helpers { get; }

    internal IEnumerable<string> Arguments()
    {
        yield return "msbuild";
        yield return $"{Source}/{Project}";
        foreach (string flag in new[] { "-restore", "-target:Build", "-nologo", "-m:1", "-nr:false",
            "-verbosity:quiet", "-noAutoResponse", "-p:TargetFramework=" + Root.Framework.Id })
        {
            yield return flag;
        }

        // A global TargetFramework narrows restore and invalidates a genuine multi-target lock.
        // Keep the full restore graph, then compile only the requested inner target.
        foreach (string property in SharedProperties())
        {
            yield return "-rp:" + property;
            yield return "-p:" + property;
        }
        yield return "-getProperty:" + string.Join(',', ExecutionJsonContext.Default.BuildProperties.Properties.Select(p => p.Name));
        yield return "-getItem:Compile,None,Content,ProjectReference,ReferenceCopyLocalPaths,PackageReference,EmbeddedResource";
        yield return "-getTargetResult:Build";
        yield return "-getResultOutputFile:/tmp/" + Evaluation;
    }

    private IEnumerable<string> SharedProperties()
    {
        yield return "RestoreLockedMode=true";
        yield return "RestoreConfigFile=" + Config;
        yield return "Configuration=Release";
        yield return "UseArtifactsOutput=true";
        yield return "ArtifactsPath=" + Artifacts;
        yield return "UseSharedCompilation=false";
        yield return "BuildInParallel=false";
        yield return "RestoreDisableParallel=true";
        yield return "DisableTransitiveFrameworkReferenceDownloads=true";
        if (Feed is not null)
        {
            yield return "RestoreSources=" + FeedPath;
            yield return "RestorePackagesPath=" + Packages;
        }
        if (Root.Runtime is ResourceKey runtime)
        {
            yield return "RuntimeIdentifier=" + runtime.Id;
        }
    }
}
