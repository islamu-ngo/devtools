using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Tests.Requests;
using TUnit.Assertions;
using TUnit.Assertions.Extensions;
using TUnit.Core;

namespace DevTools.Tests.Custody;

[SupportedOSPlatform("linux")]
[NotInParallel]
public sealed class CustodyTests
{
    [Test, Property("Case", "audit-settlement")]
    public async Task LocalSuccessRequiresPrivateLaunchExitAndSealAsync()
    {
        var example = new AuditExample("fast");
        JsonElement result = await example.RequestAsync(exit: 0);
        await Assert.That(result.GetProperty("run").GetString()).IsEqualTo(Path.GetFileName(example.Run));
        await Assert.That(result.GetProperty("strength").GetString()).IsEqualTo("repository-check");
        await Assert.That(result.GetProperty("authority").GetString()).IsEqualTo("local");
        await Assert.That(result.GetProperty("outcome").GetString()).IsEqualTo("success");
        foreach (string marker in new[] { "entered", "read-only", "exiting" })
        {
            await Assert.That(File.Exists(Path.Combine(example.Scratch, marker))).IsTrue();
        }
        var seal = InspectionExample.ReadObject(Path.Combine(example.Run, "seal.json"));
        foreach (string name in new[] { "intent", "launch", "receipt" })
        {
            await Assert.That(seal[name]!.GetValue<string>()).IsEqualTo(AuditExample.Hash(Path.Combine(example.Run, name + ".json")));
        }
        var receipt = InspectionExample.ReadObject(Path.Combine(example.Run, "receipt.json"));
        await Assert.That(receipt["exitCode"]!.GetValue<int>()).IsEqualTo(0);
        await Assert.That(receipt["stdoutClosed"]!.GetValue<bool>()).IsTrue();
        await Assert.That(receipt["stderrClosed"]!.GetValue<bool>()).IsTrue();
    }

    [Test, Property("Case", "audit-authority")]
    public async Task WrongCheckerOrUnresolvedHistoryPreventsEntryAsync()
    {
        var wrong = new AuditExample("fast");
        File.AppendAllText(wrong.Checker, "drift");
        await wrong.RequestAsync(exit: 3);
        await Assert.That(Directory.EnumerateFileSystemEntries(wrong.Store).Any()).IsFalse();

        var changed = new AuditExample("fast");
        await changed.RequestAsync(exit: 0);
        string run = changed.Run;
        File.AppendAllText(Path.Combine(run, "receipt.json"), " ");
        await changed.RequestAsync(exit: 8);
        await Assert.That(changed.Run).IsEqualTo(run);
    }

    [Test, Property("Case", "audit-reconciliation")]
    public async Task ContradictoryReceiptWithMatchingDigestBlocksDispatchAsync()
    {
        var example = new AuditExample("fast");
        await example.RequestAsync(exit: 0);
        string run = example.Run;
        string entry = Path.Combine(example.Scratch, "entered");
        File.Move(entry, entry + ".original");
        var receipt = InspectionExample.ReadObject(Path.Combine(run, "receipt.json"));
        foreach (string outcome in new[]
        {
            "Unresolved", "Busy", "Unavailable", "CheckerFailed", "InvalidResponse",
            "Infrastructure", "Cancelled", "TimedOut", "Drift",
        })
        {
            receipt["outcome"] = outcome;
            await RequireBlockedAsync();
        }

        receipt["outcome"] = "Passed";
        receipt["failedReply"] = true;
        await RequireBlockedAsync();

        // The same store must admit a deliberate new invocation with consistent evidence.
        receipt["failedReply"] = false;
        example.ReplaceReceipt(receipt);
        await example.RequestAsync(exit: 0);
        await Assert.That(Directory.EnumerateDirectories(example.Store).Count()).IsEqualTo(2);

        async Task RequireBlockedAsync()
        {
            example.ReplaceReceipt(receipt);
            JsonElement refusal = await example.RequestAsync(exit: 8);
            await Assert.That(refusal.GetProperty("reasons")[0].GetString()).IsEqualTo("unresolved");
            await Assert.That(refusal.GetProperty("operationsStarted").GetInt32()).IsEqualTo(0);
            await Assert.That(example.Run).IsEqualTo(run);
            await Assert.That(File.Exists(entry)).IsFalse();
        }
    }

    [Test, Property("Case", "audit-pressure")]
    public async Task ExitZeroCannotReplaceBoundedResponseAsync()
    {
        var pressure = new AuditExample("pressure");
        JsonElement result = await pressure.RequestAsync(exit: 8);
        await Assert.That(File.Exists(Path.Combine(pressure.Scratch, "flooded"))).IsTrue();
        await Assert.That(result.GetProperty("reasons")[0].GetString()).IsEqualTo("invalid-response");
        var empty = new AuditExample("empty");
        await empty.RequestAsync(exit: 8);
        var failed = new AuditExample("fail");
        JsonElement refusal = await failed.RequestAsync(exit: 5);
        await Assert.That(refusal.GetProperty("outcome").GetString()).IsEqualTo("failed");
        var receipt = InspectionExample.ReadObject(Path.Combine(failed.Run, "receipt.json"));
        await Assert.That(receipt["exitCode"]!.GetValue<int>()).IsEqualTo(17);
    }

    [Test, Property("Case", "audit-lease")]
    public async Task LeaseExcludesSecondCheckoutUntilExitAsync()
    {
        var holder = new AuditExample("wait", timeoutSeconds: 3);
        var contender = new AuditExample("fast", sharedStore: holder.Store);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        Task<JsonElement> first = holder.RequestAsync(exit: 8);
        try
        {
            await holder.AwaitMarkerAsync("entered", deadline.Token);
            JsonElement busy = await contender.RequestAsync(exit: 4);
            await Assert.That(busy.GetProperty("reasons")[0].GetString()).IsEqualTo("busy");
            await Assert.That(busy.GetProperty("operationsStarted").GetInt32()).IsEqualTo(0);
        }
        finally
        {
            await first;
        }
        await Assert.That((await first).GetProperty("reasons")[0].GetString()).IsEqualTo("timed-out");
        await contender.RequestAsync(exit: 0);
        await Assert.That(Directory.EnumerateDirectories(holder.Store).Count()).IsEqualTo(2);
    }

    [Test, Property("Case", "audit-signals")]
    public async Task InterruptAndTerminateSettleDescendantsAsync()
    {
        foreach (PosixSignal signal in new[] { PosixSignal.SIGINT, PosixSignal.SIGTERM })
        {
            var example = new AuditExample("tree");
            JsonElement result = await example.RequestAsync(exit: 7, signal: signal, marker: "descendant");
            await Assert.That(result.GetProperty("settlement").GetString()).IsEqualTo("settled");
            await Assert.That(File.Exists(Path.Combine(example.Scratch, "late-stream"))).IsTrue();
            await Assert.That(File.Exists(Path.Combine(example.Run, "seal.json"))).IsTrue();
            await Assert.That(File.Exists(Path.Combine(example.Scratch, "escaped"))).IsFalse();
        }
    }

    [Test, Property("Case", "audit-intent")]
    public async Task PrivateQuotaFailurePreventsLauncherAndSealAsync()
    {
        var example = new AuditExample("fast");
        JsonElement refusal = await example.RequestAsync(exit: 8, failIntent: true);
        await Assert.That(refusal.GetProperty("operationsStarted").GetInt32()).IsEqualTo(0);
        string[] trace = File.ReadAllLines(example.Trace);
        await Assert.That(trace.Any(line => line.Contains("intent.json.pending", StringComparison.Ordinal) &&
            line.Contains("ENOSPC", StringComparison.Ordinal) && line.Contains("INJECTED", StringComparison.Ordinal))).IsTrue();
        await Assert.That(trace.Any(line => line.Contains("execve(\"/usr/bin/bwrap\"", StringComparison.Ordinal))).IsFalse();
        await Assert.That(File.Exists(Path.Combine(example.Run, "seal.json"))).IsFalse();
        await example.RequestAsync(exit: 8);
        await Assert.That(Directory.EnumerateDirectories(example.Store).Count()).IsEqualTo(1);
    }

    [Test, Property("Case", "audit-drift")]
    public async Task ChangedGenerationAndCiHintCannotBorrowLocalApprovalAsync()
    {
        var example = new AuditExample("late");
        await example.RequestAsync(exit: 3, ci: true);
        await Assert.That(Directory.EnumerateDirectories(example.Store).Any()).IsFalse();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(8));
        Task<JsonElement> running = example.RequestAsync(exit: 9);
        try
        {
            await example.AwaitMarkerAsync("entered", deadline.Token);
            File.AppendAllText(example.Repository, " ");
        }
        finally
        {
            await running;
        }
        await Assert.That((await running).GetProperty("reasons")[0].GetString()).IsEqualTo("drift");
        await example.RequestAsync(exit: 3);
        await Assert.That(Directory.EnumerateDirectories(example.Store).Count()).IsEqualTo(1);
    }

    [Test, Property("Case", "audit-delivery")]
    public async Task BrokenOutputCannotRewriteOrRepeatTheCheckAsync()
    {
        var example = new AuditExample("fast");
        await Assert.That(await example.FailDeliveryAsync()).IsEqualTo(11);
        string run = example.Run;
        var receipt = InspectionExample.ReadObject(Path.Combine(run, "receipt.json"));
        var seal = InspectionExample.ReadObject(Path.Combine(run, "seal.json"));
        await Assert.That(receipt["outcome"]!.GetValue<string>()).IsEqualTo("Passed");
        await Assert.That(seal["receipt"]!.GetValue<string>()).IsEqualTo(AuditExample.Hash(Path.Combine(run, "receipt.json")));
        await Assert.That(File.Exists(Path.Combine(run, "delivery-failed.json"))).IsTrue();
    }
}
