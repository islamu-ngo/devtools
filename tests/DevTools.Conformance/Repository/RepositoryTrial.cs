using System.Text.Json;
using DevTools.Conformance.Contracts;

namespace DevTools.Conformance.Repository;

internal static class RepositoryTrial
{
    internal static async Task VerifyAsync(RepositoryLayout layout, QualificationBaseline baseline)
    {
        VerifySdkPolicy(baseline);
        ProjectContract[] projects = [.. layout.Projects(baseline)];
        ProjectContract core = projects.Single(project => project.Role == ProjectRole.Core);
        ProjectContract execution = projects.Single(project => project.Role == ProjectRole.Execution);
        ProjectContract tests = projects.Single(project => project.Role == ProjectRole.Tests);
        foreach (ProjectContract project in projects.Where(project => project.Role != ProjectRole.Tests))
        {
            if (project.DirectPackages(baseline).Contains(baseline.SchemaValidator) ||
                project.RuntimePackages(baseline).Keys.Intersect(baseline.SchemaPackages.Keys, StringComparer.OrdinalIgnoreCase).Any())
            {
                throw new InvalidDataException($"Schema package allowance escaped into {project.Name}.");
            }
        }
        if (core.MatchesReferences([tests.File.FullName]) || core.MatchesReferences([execution.File.FullName]) ||
            execution.MatchesReferences([core.File.FullName, tests.File.FullName]) ||
            tests.MatchesReferences([core.File.FullName]) ||
            tests.MatchesReferences([core.File.FullName, execution.File.FullName, layout.Laboratory.FullName]))
        {
            throw new InvalidDataException("A reverse or unexpected helper edge was admitted.");
        }

        foreach (ProjectContract project in projects)
        {
            BuildProperties build = await BuildEvaluation.ReadAsync(project: project, baseline: baseline);
            VerifyCompiler(build: build, root: layout.Root, baseline: baseline);
            VerifyRestore(build);
            VerifyWorker(build);
            RuntimeTrial.Verify(project: project, build: build, baseline: baseline);
        }
        Console.WriteLine("Verified evaluated Release graph, SDK policy and telemetry isolation.");
        await CompilerTrial.VerifyAsync(targetFramework: baseline.TargetFramework);
    }

    private static void VerifySdkPolicy(QualificationBaseline baseline)
    {
        using JsonDocument document = JsonDocument.Parse(
            utf8Json: File.ReadAllBytes(RepositoryLayout.SdkPin),
            options: new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 32 });
        JsonElement sdk = document.RootElement.GetProperty("sdk");
        if (sdk.GetProperty("version").GetString() != baseline.SdkVersion.ToString() ||
            sdk.GetProperty("rollForward").GetString() != "disable" ||
            sdk.GetProperty("allowPrerelease").GetBoolean() ||
            Environment.Version != baseline.RuntimeVersion)
        {
            throw new InvalidDataException("Unexpected SDK or runtime selection.");
        }
    }

    private static void VerifyCompiler(BuildProperties build, DirectoryInfo root, QualificationBaseline baseline)
    {
        if (!RepositoryLayout.IsRootImport(root: root, evaluatedPath: build.DirectoryBuildPropsPath) || build.IsPackable)
        {
            throw new InvalidDataException("Wrong project identity, import or packaging policy.");
        }

        if (build.NETCoreSdkVersion != baseline.SdkVersion || build.LangVersion != baseline.LanguageVersion ||
            build.TargetFramework != baseline.TargetFramework)
        {
            throw new InvalidDataException("Unexpected evaluated SDK, language or target framework.");
        }

        if (!AcceptsCompilerPolicy(build))
        {
            throw new InvalidDataException("Compiler or analyzer policy changed.");
        }

        // Change observed facts only. Never compile with diagnostics suppressed.
        if (AcceptsCompilerPolicy(build with { RunAnalyzers = false }) ||
            AcceptsCompilerPolicy(build with { RunAnalyzersDuringBuild = false }) ||
            AcceptsCompilerPolicy(build with { WarningsNotAsErrors = nameof(Sdk.SdkDiagnostic.IDE1006) }))
        {
            throw new InvalidDataException("Analyzer override escaped the evaluated compiler policy.");
        }
    }

    private static bool AcceptsCompilerPolicy(BuildProperties build) =>
        build.Deterministic && build.TreatWarningsAsErrors && build.EnforceCodeStyleInBuild &&
        build.EnableNETAnalyzers && build.RunAnalyzers is not false && build.RunAnalyzersDuringBuild is not false &&
        build.WarningsNotAsErrors.Length == 0 && build.Nullable == "enable" && build.AnalysisLevel == "latest-recommended";

    private static void VerifyRestore(BuildProperties build)
    {
        if (!build.ManagePackageVersionsCentrally || !build.CentralPackageTransitivePinningEnabled ||
            build.CentralPackageVersionOverrideEnabled || !build.RestorePackagesWithLockFile || !build.RestoreLockedMode)
        {
            throw new InvalidDataException("CI must restore centrally pinned dependencies in locked mode.");
        }

        if (!build.NuGetAudit || build.NuGetAuditLevel != "low" || build.NuGetAuditMode != "all")
        {
            throw new InvalidDataException("Incomplete NuGet audit coverage.");
        }
    }

    private static void VerifyWorker(BuildProperties build)
    {
        if (!build.ContinuousIntegrationBuild || build.BuildInParallel || build.UseSharedCompilation ||
            build.AvoidBuildServer != "1" || build.UseBuildServer != "0" || build.DisableNodeReuse != "1")
        {
            throw new InvalidDataException("The evaluated worker is not serial and isolated.");
        }

        if (build.TelemetryOptOut != "1" || build.TelemetryEndpoint.Length != 0)
        {
            throw new InvalidDataException("SDK telemetry isolation failed.");
        }
    }
}
