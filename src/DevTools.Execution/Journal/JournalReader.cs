using System.Runtime.Versioning;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using DevTools.Core.Identity;
using DevTools.Execution.Membership;
using DevTools.Execution.Policy;
using DevTools.Execution.Policy.Files;
using Microsoft.Win32.SafeHandles;

namespace DevTools.Execution.Journal;

/// <summary>One bounded decoder for proposed seals, historical reads and delivery checks.</summary>
[SupportedOSPlatform("linux")]
internal static class JournalReader
{
    internal static RecoveredRun? ReadSealed(string path, Sha256Digest? expectedSeal = null) =>
        ReadRun(path, proposed: null, expectedSeal: expectedSeal);

    internal static RecoveredRun? BeforeSeal(string path, RunSeal proposed) =>
        ReadRun(path, proposed: proposed, expectedSeal: null);

    private static RecoveredRun? ReadRun(string path, RunSeal? proposed, Sha256Digest? expectedSeal)
    {
        if (!RunKey.TryParse(Path.GetFileName(path), out var key))
        {
            return null;
        }
        using var directory = LinuxPolicyFiles.OpenDirectory(path);
        uint owner = LinuxPolicyNative.EffectiveUser();
        LinuxPolicyFiles.RequirePrivate(directory, owner, protectedMount: false);
        LinuxFileStatus before = LinuxPolicyFiles.Status(directory);
        if (!ExactEntries(directory, published: proposed is null))
        {
            return null;
        }
        using var scratch = LinuxPolicyFiles.Child(directory, "scratch");
        using var payload = LinuxPolicyFiles.Child(directory, "payload");
        LinuxPolicyFiles.RequirePrivate(payload, owner, protectedMount: false);
        LinuxPolicyFiles.RequirePrivate(scratch, owner, protectedMount: false);
        if (LinuxPolicyFiles.Status(payload).Mount != before.Mount || LinuxPolicyFiles.Status(scratch).Mount != before.Mount)
        {
            return null;
        }

        var context = ExecutionJsonContext.Default;
        RunSeal seal = proposed ?? Read(RunStore.SealName, context.RunSeal, expectedSeal?.Hex);
        if (seal.SchemaVersion != 1 || seal.Run != key.Value)
        {
            return null;
        }
        RunIntent intent = Read(RunStore.IntentName, context.RunIntent, seal.Intent);
        LaunchReceipt launch = Read(RunStore.LaunchName, context.LaunchReceipt, seal.Launch);
        RunReceipt receipt = Read(RunStore.ReceiptName, context.RunReceipt, seal.Receipt);
        var run = RecoveredRun.Bind(key, intent, launch, receipt);
        if (run is null || !RunInventory.MatchesPayload(payload, intent, receipt))
        {
            return null;
        }
        if (intent.RequiresDeclarations)
        {
            var declarations = CatalogReader.Read(LinuxPolicyFiles.ReadPrivate(payload, "repository.json"),
                LinuxPolicyFiles.ReadPrivate(payload, "requirements.json"));
            if (!run.MatchesDeclaration(declarations))
            {
                return null;
            }
            if (intent.Comparison is { } scope)
            {
                MembershipDocument? approved = null;
                if (receipt.Discovery is not null && scope.Reference is not null)
                {
                    var reference = LinuxPolicyFiles.ReadPrivate(payload, "reference.json");
                    if (Sha256Digest.Compute(reference.Span).Hex != scope.Reference)
                    {
                        return null;
                    }
                    approved = MembershipDocument.Read(reference, intent.Repository);
                }
                run = run with { Comparison = new ComparisonRecovery(declarations, approved) };
            }
        }
        if (receipt.Discovery is { } discovery)
        {
            if (!RunInventory.MatchesDiscoveryResults(scratch) || intent.Discovery is not { } source || run.Owner is not { } module ||
                discovery.Recover(payload, source, run.Output.Hex, module) is not { } rows)
            {
                return null;
            }
            run = run with { Rows = rows };
        }
        return before.SameVersion(LinuxPolicyFiles.Status(directory)) ? run : null;

        T Read<T>(string name, JsonTypeInfo<T> contract, string? digest) where T : class
        {
            var content = LinuxPolicyFiles.ReadPrivate(directory, name);
            if (digest is not null && Sha256Digest.Compute(content.Span).Hex != digest)
            {
                throw new InvalidDataException("Journal file does not match the recorded identity.");
            }
            using JsonDocument document = JsonDocument.Parse(content,
                new JsonDocumentOptions { AllowDuplicateProperties = false, MaxDepth = 32 });
            return document.RootElement.Deserialize(contract) ?? throw new JsonException("Missing receipt.");
        }
    }

    private static bool ExactEntries(SafeFileHandle directory, bool published)
    {
        HashSet<string> expected = [RunStore.IntentName, RunStore.LaunchName, RunStore.ReceiptName, "payload", "scratch"];
        if (published)
        {
            expected.Add(RunStore.SealName);
            if (LinuxPolicyFiles.Exists(directory, RunStore.DeliveryName))
            {
                if (!LinuxPolicyFiles.ReadPrivate(directory, RunStore.DeliveryName).Span.SequenceEqual(RunStore.FailureNote))
                {
                    return false;
                }
                expected.Add(RunStore.DeliveryName);
            }
        }
        return RunInventory.Entries(directory).All(item => expected.Remove(item.Name)) && expected.Count == 0;
    }
}
