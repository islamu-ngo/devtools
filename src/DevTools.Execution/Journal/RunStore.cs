using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Identity;
using DevTools.Core.Selection;
using DevTools.Execution.Policy.Files;

namespace DevTools.Execution.Journal;

/// <summary>The set of run directories is the durable unresolved index. A missing seal blocks dispatch.</summary>
[SupportedOSPlatform("linux")]
internal sealed class RunStore
{
    private const string _intent = "intent.json";
    private const string _launch = "launch.json";
    private const string _receipt = "receipt.json";
    private const string _seal = "seal.json";
    private const string _failedDelivery = "delivery-failed.json";
    private readonly string _directory;
    private readonly Sha256Digest _intentDigest;
    private Sha256Digest _launchDigest;

    internal RunStore(string store, RunKey key, RunIntent intent)
    {
        Key = key;
        _directory = DurableFiles.CreateDirectory(store, key.Value);
        _intentDigest = DurableFiles.Publish(_directory, _intent, intent, ExecutionJsonContext.Default.RunIntent);
        Payload = DurableFiles.CreateDirectory(_directory, "payload");
        Scratch = DurableFiles.CreateDirectory(_directory, "scratch");
    }

    internal RunKey Key { get; }
    internal string Payload { get; }
    internal string Scratch { get; }

    internal void RecordLaunch(LaunchReceipt launch) =>
        _launchDigest = DurableFiles.Publish(_directory, _launch, launch, ExecutionJsonContext.Default.LaunchReceipt);

    internal void RecordDeliveryFailure()
    {
        using var directory = LinuxPolicyFiles.OpenDirectory(_directory);
        if (!HasSeal(_directory) || Sha256Digest.Compute(LinuxPolicyFiles.Read(directory, _intent).Content.Span) != _intentDigest)
        {
            throw new IOException("Cannot bind delivery to its original decision.");
        }
        DurableFiles.Publish(_directory, _failedDelivery, FailureNote);
    }

    private static ReadOnlySpan<byte> FailureNote => """{"schemaVersion":1,"delivery":"failed"}"""u8;

    internal void Finish(RunReceipt receipt)
    {
        if (!_launchDigest.IsValid)
        {
            throw new IOException("Cannot seal without a recorded launch.");
        }
        Sha256Digest result = DurableFiles.Publish(_directory, _receipt, receipt, ExecutionJsonContext.Default.RunReceipt);
        var seal = new RunSeal(SchemaVersion: 1, Run: Key.Value, Intent: _intentDigest.Hex,
            Launch: _launchDigest.Hex, Receipt: result.Hex);
        if (!ReconcilesSource(_directory, ReadVerified(_directory, seal, sealedRun: false)))
        {
            throw new IOException("Unexpected run contents.");
        }
        DurableFiles.Publish(_directory, _seal, seal, ExecutionJsonContext.Default.RunSeal);
    }

    internal static bool Reconciled(string store, HashSet<Guid>? publications = null)
    {
        try
        {
            int remaining = 10_000;
            publications ??= [];
            foreach (string path in Directory.EnumerateFileSystemEntries(store))
            {
                if (--remaining < 0 || !HasSeal(path, publications))
                {
                    return false;
                }
            }
            return true;
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException or
            InvalidDataException or ArgumentException or FormatException or InvalidOperationException or KeyNotFoundException)
        {
            // A damaged or unreadable prior run is unresolved work, not an absent prerequisite.
            return false;
        }
    }

    private static bool HasSeal(string path, HashSet<Guid>? publications = null)
    {
        RecoveredRun? run = ReadSealed(path);
        return ReconcilesSource(path, run) && (publications is null || run?.Receipt.Assertion is not { } batch ||
            publications.Add(batch.Publication));
    }

    private static bool ReconcilesSource(string path, RecoveredRun? run)
    {
        if (run is null)
        {
            return false;
        }
        if (run.Intent.Assertion is { } batch)
        {
            if (!RunKey.TryParse(batch.DiscoveryRun, out RunKey parent) || Path.GetDirectoryName(path) is not string root)
            {
                return false;
            }
            string sourcePath = Path.Combine(root, parent.Value);
            RecoveredRun? discovery = ReadSealed(sourcePath);
            if (discovery is null || !discovery.IsDiscoveryFor(run.Intent) ||
                !AssertionRecovery.Matches(path: path, assertion: run, sourcePath: sourcePath, discovery: discovery))
            {
                return false;
            }
            run = discovery;
        }
        if (run.Intent.Discovery is not { } link)
        {
            return true;
        }

        // Resolve only a validated sibling. A discovery cannot serve as a build, so never follow a chain.
        if (!RunKey.TryParse(link.BuildRun, out RunKey source) || Path.GetDirectoryName(path) is not string store)
        {
            return false;
        }
        RecoveredRun? build = ReadSealed(Path.Combine(store, source.Value));
        return build is not null && build.IsSourceFor(run.Intent);
    }

    private static RecoveredRun? ReadSealed(string path)
    {
        using var directory = LinuxPolicyFiles.OpenDirectory(path);
        if (!RunKey.TryParse(Path.GetFileName(path), out var key) || !LinuxPolicyFiles.Exists(directory, _seal))
        {
            return null;
        }
        RunSeal seal = Read(LinuxPolicyFiles.Read(directory, _seal).Content, ExecutionJsonContext.Default.RunSeal);
        return seal.SchemaVersion == 1 && seal.Run == key.Value ? ReadVerified(path, seal, sealedRun: true) : null;
    }

    private static RecoveredRun? ReadVerified(string path, RunSeal seal, bool sealedRun)
    {
        HashSet<string> expected = [with(StringComparer.Ordinal), _intent, _launch, _receipt, "payload", "scratch"];
        using var directory = LinuxPolicyFiles.OpenDirectory(path);
        LinuxPolicyFiles.RequirePrivate(directory, LinuxPolicyNative.EffectiveUser(), protectedMount: false);
        if (sealedRun)
        {
            expected.Add(_seal);
            if (LinuxPolicyFiles.Exists(directory, _failedDelivery))
            {
                if (!LinuxPolicyFiles.Read(directory, _failedDelivery).Content.Span.SequenceEqual(FailureNote))
                {
                    return null;
                }
                expected.Add(_failedDelivery);
            }
        }
        if (!expected.SetEquals(new DirectoryInfo(path).EnumerateFileSystemInfos().Select(item => item.Name)))
        {
            return null;
        }
        using var scratch = LinuxPolicyFiles.Child(directory, "scratch");
        using var payload = LinuxPolicyFiles.Child(directory, "payload");
        var context = ExecutionJsonContext.Default;
        RunIntent intent = Read(Checked(_intent, seal.Intent), context.RunIntent);
        LaunchReceipt launch = Read(Checked(_launch, seal.Launch), context.LaunchReceipt);
        RunReceipt receipt = Read(Checked(_receipt, seal.Receipt), context.RunReceipt);
        if (intent.SchemaVersion != 1 || launch.SchemaVersion != 1 || receipt.SchemaVersion != 1 ||
            intent.Run != seal.Run || launch.Run != seal.Run || receipt.Run != seal.Run ||
            launch.Pid <= 0 || launch.StartTicks <= 0 || launch.Boot == Guid.Empty ||
            !SelectionReference.TryParse(intent.Selection, out _) || !receipt.SupportsSeal(intent))
        {
            return null;
        }
        if (receipt.Discovery is not null && (intent.Discovery is not { } source || receipt.OutputBinding is not string binding ||
            !receipt.Discovery.Matches(payload, source, binding)))
        {
            return null;
        }
        return new RecoveredRun(Intent: intent, Receipt: receipt);

        ReadOnlyMemory<byte> Checked(string name, string digest)
        {
            ReadOnlyMemory<byte> bytes = LinuxPolicyFiles.Read(directory, name).Content;
            return Sha256Digest.Compute(bytes.Span).Hex == digest ? bytes : throw new IOException("Run receipt changed.");
        }
    }

    private static T Read<T>(ReadOnlyMemory<byte> content, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> contract)
        where T : class
    {
        using JsonDocument document = JsonDocument.Parse(content,
            new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 32 });
        return document.RootElement.Deserialize(contract) ?? throw new JsonException("Missing receipt.");
    }
}
