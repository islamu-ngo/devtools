using System.Runtime.Versioning;
using DevTools.Core.Identity;
using DevTools.Core.Selection;
using DevTools.Execution.Builds;
using DevTools.Execution.Evidence;
using DevTools.Execution.Journal;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Operations;

/// <summary>Describe and materialize the same captured inputs without consulting a new selection.</summary>
[SupportedOSPlatform("linux")]
internal sealed record OperationInputs(PolicySnapshot Snapshot, ExecutionHost Host, ResolvedRequest Request,
    SdkBuild? Build, NativeDiscovery? Discovery, NativeSuite? Suite)
{
    internal static ReadOnlySpan<byte> CheckerRuntime =>
        """{"runtimeOptions":{"tfm":"net11.0","framework":{"name":"Microsoft.NETCore.App","version":"11.0.1"}}}"""u8;

    internal Sha256Digest Checker => Host.Checks[Request.Plan.Selected.Subject].Checker;

    internal RunIntent Describe(RunKey run, DateTimeOffset created, PriorAssertion? previous) => new()
    {
        SchemaVersion = 1, Run = run.Value, Created = created, Root = Snapshot.Root.Identity.Hex,
        Repository = Snapshot.Declarations.Catalog.Repository.Id, Selection = Request.Reference.ToString(),
        Declarations = Request.Generation.Declarations.Hex, Policy = Request.Generation.Policy.Hex,
        Producer = Snapshot.Producer.Value, Configuration = Request.Plan.Selected.Key.Value,
        Profile = Request.Plan.Selected.Profile.Id, Sandbox = Host.Sandbox.Hex,
        Audit = Build is null ? Request.Plan.Selected.Subject.Id : null, Checker = Build is null ? Checker.Hex : null,
        Discovery = Suite is null ? Discovery?.Intent : null,
        Assertion = Suite is null ? null : Suite.Intent with { Previous = previous },
        Build = Build is null ? null : new BuildIntent(
            ToolRuntime: Environment.Version.ToString(), ConsumerSdk: Build.Registration.Sdk.ToString(),
            WorkingDirectory: SdkBuild.Source, Module: Build.Root.Project.Id,
            Project: Build.Project, Solution: Request.Plan.Selected.Solution?.Id,
            Framework: Build.Root.Framework.Id, Moniker: Build.Registration.Framework.FullName,
            Runtime: Build.Root.Runtime?.Id, OutputType: Build.Registration.OutputType,
            Inputs: Build.Registration.Inputs.ToDictionary(pair => pair.Key.Value, pair => pair.Value.Hex, StringComparer.Ordinal),
            Packages: Build.Feed?.Pins.ToDictionary(pair => pair.Key, pair => pair.Value.Hex, StringComparer.Ordinal) ?? []),
    };

    internal void Materialize(RunStore store, ReadOnlyMemory<byte> checker, RunIntent intent)
    {
        if (intent.RequiresDeclarations)
        {
            CaptureDeclarations(store);
        }
        if (Discovery is not null)
        {
            DurableFiles.Publish(store.Payload, "isolated.json", "{}"u8);
            return;
        }
        if (Build is not null)
        {
            string source = DurableFiles.CreateDirectory(store.Payload, "source");
            Build.Snapshot.Materialize(source);
            Build.Feed?.Materialize(source);
            return;
        }
        DurableFiles.Publish(store.Payload, "checker.dll", checker.Span);
        DurableFiles.Publish(store.Payload, "checker.runtimeconfig.json", CheckerRuntime);
    }

    private void CaptureDeclarations(RunStore store)
    {
        var files = Snapshot.Root.Capture();
        if (Sha256Digest.Compute(files.Repository.Content.Span) != Snapshot.Declarations.Digests.Repository ||
            Sha256Digest.Compute(files.Requirements.Content.Span) != Snapshot.Declarations.Digests.Requirements)
        {
            throw new IOException("Declaration drift.");
        }
        DurableFiles.Publish(store.Payload, "repository.json", files.Repository.Content.Span);
        DurableFiles.Publish(store.Payload, "requirements.json", files.Requirements.Content.Span);
    }
}
