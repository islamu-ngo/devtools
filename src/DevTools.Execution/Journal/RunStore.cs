using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Core.Execution;
using DevTools.Core.Identity;
using DevTools.Execution.Policy;

namespace DevTools.Execution.Journal;

/// <summary>Reserve one operation and publish its durable facts in order. Never repair an existing run.</summary>
[SupportedOSPlatform("linux")]
internal sealed class RunStore
{
    internal const string IntentName = "intent.json";
    internal const string LaunchName = "launch.json";
    internal const string ReceiptName = "receipt.json";
    internal const string SealName = "seal.json";
    internal const string DeliveryName = "delivery-failed.json";
    internal static ReadOnlySpan<byte> FailureNote => """{"schemaVersion":1,"delivery":"failed"}"""u8;

    private readonly string _directory;
    private readonly Sha256Digest _intentDigest;
    private Sha256Digest _launchDigest;
    private Sha256Digest _sealDigest;

    internal static ReadOnlyMemory<byte> EncodeIntent(RunIntent intent)
    {
        byte[] bytes = new byte[PolicyDocument.MaximumBytes];
        using var buffer = new MemoryStream(bytes);
        try
        {
            JsonSerializer.Serialize(buffer, intent, ExecutionJsonContext.Default.RunIntent);
        }
        catch (NotSupportedException error)
        {
            throw new InvalidDataException("Intent exceeds the private record limit.", error);
        }
        return bytes.AsMemory(0, checked((int)buffer.Position));
    }

    internal RunStore(string store, RunKey key, ReadOnlyMemory<byte> intent)
    {
        Key = key;
        _directory = DurableFiles.CreateDirectory(store, key.Value);
        DurableFiles.Publish(_directory, IntentName, intent.Span);
        _intentDigest = Sha256Digest.Compute(intent.Span);
        Payload = DurableFiles.CreateDirectory(_directory, "payload");
        Scratch = DurableFiles.CreateDirectory(_directory, "scratch");
    }

    internal RunKey Key { get; }
    internal string Payload { get; }
    internal string Scratch { get; }
    internal PriorAssertion? SuccessorBinding { get; private set; }

    internal void RecordLaunch(LaunchReceipt launch) =>
        _launchDigest = DurableFiles.Publish(_directory, LaunchName, launch, ExecutionJsonContext.Default.LaunchReceipt);

    internal void RecordDeliveryFailure()
    {
        if (!_sealDigest.IsValid || !VerifiedHistory.ReconcilesSource(_directory, JournalReader.ReadSealed(_directory, _sealDigest)))
        {
            throw new IOException("Cannot bind delivery to its original decision.");
        }
        DurableFiles.Publish(_directory, DeliveryName, FailureNote);
    }

    internal bool Finish(RunReceipt receipt)
    {
        if (!_launchDigest.IsValid)
        {
            throw new IOException("Cannot seal without a recorded launch.");
        }
        Sha256Digest digest = DurableFiles.Publish(_directory, ReceiptName, receipt, ExecutionJsonContext.Default.RunReceipt);
        if (!receipt.Contained)
        {
            return false;
        }
        var seal = new RunSeal(SchemaVersion: 1, Run: Key.Value, Intent: _intentDigest.Hex,
            Launch: _launchDigest.Hex, Receipt: digest.Hex);
        RecoveredRun? verified = JournalReader.BeforeSeal(_directory, seal);
        if (verified is null || !VerifiedHistory.ReconcilesSource(_directory, verified))
        {
            throw new IOException("Unexpected run contents.");
        }
        _sealDigest = DurableFiles.Publish(_directory, SealName, seal, ExecutionJsonContext.Default.RunSeal);
        if (receipt.Assertion is not null && verified.Outcome == ExecutionOutcome.Passed)
        {
            SuccessorBinding = new PriorAssertion(Run: Key.Value, Seal: _sealDigest.Hex);
        }
        return true;
    }
}
