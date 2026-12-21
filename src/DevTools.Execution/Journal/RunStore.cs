using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Identity;
using DevTools.Core.Selection;
using DevTools.Execution.Policy;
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

    internal RunStore(string store, RunKey key, AuditIntent intent)
    {
        Key = key;
        _directory = DurableFiles.CreateDirectory(store, key.Value);
        _intentDigest = DurableFiles.Publish(_directory, _intent, intent, ExecutionJsonContext.Default.AuditIntent);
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

    internal void Finish(AuditReceipt receipt)
    {
        if (!_launchDigest.IsValid)
        {
            throw new IOException("Cannot seal without a recorded launch.");
        }
        Sha256Digest result = DurableFiles.Publish(_directory, _receipt, receipt, ExecutionJsonContext.Default.AuditReceipt);
        var seal = new AuditSeal(SchemaVersion: 1, Run: Key.Value, Intent: _intentDigest.Hex,
            Launch: _launchDigest.Hex, Receipt: result.Hex);
        if (!Matches(_directory, seal, sealedRun: false))
        {
            throw new IOException("Unexpected run contents.");
        }
        DurableFiles.Publish(_directory, _seal, seal, ExecutionJsonContext.Default.AuditSeal);
    }

    internal static bool Reconciled(string store)
    {
        try
        {
            int remaining = 10_000;
            foreach (string path in Directory.EnumerateFileSystemEntries(store))
            {
                if (--remaining < 0 || !HasSeal(path))
                {
                    return false;
                }
            }
            return true;
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
        {
            // A damaged or unreadable prior run is unresolved work, not an absent prerequisite.
            return false;
        }
    }

    private static bool HasSeal(string path)
    {
        using var directory = LinuxPolicyFiles.OpenDirectory(path);
        if (!RunKey.TryParse(Path.GetFileName(path), out var key) || !LinuxPolicyFiles.Exists(directory, _seal))
        {
            return false;
        }
        AuditSeal seal = Read(LinuxPolicyFiles.Read(directory, _seal).Content, ExecutionJsonContext.Default.AuditSeal);
        return seal.SchemaVersion == 1 && seal.Run == key.Value && Matches(path, seal, sealedRun: true);
    }

    private static bool Matches(string path, AuditSeal seal, bool sealedRun)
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
                    return false;
                }
                expected.Add(_failedDelivery);
            }
        }
        if (!expected.SetEquals(new DirectoryInfo(path).EnumerateFileSystemInfos().Select(item => item.Name)))
        {
            return false;
        }
        using var scratch = LinuxPolicyFiles.Child(directory, "scratch");
        using var payload = LinuxPolicyFiles.Child(directory, "payload");
        var context = ExecutionJsonContext.Default;
        AuditIntent intent = Read(Checked(_intent, seal.Intent), context.AuditIntent);
        LaunchReceipt launch = Read(Checked(_launch, seal.Launch), context.LaunchReceipt);
        AuditReceipt receipt = Read(Checked(_receipt, seal.Receipt), context.AuditReceipt);
        return intent.SchemaVersion == 1 && launch.SchemaVersion == 1 && receipt.SchemaVersion == 1 &&
            intent.Run == seal.Run && launch.Run == seal.Run && receipt.Run == seal.Run &&
            launch.Pid > 0 && launch.StartTicks > 0 && launch.Boot != Guid.Empty &&
            SelectionReference.TryParse(intent.Selection, out _) && receipt.SupportsSeal();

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
