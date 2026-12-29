using System.Runtime.Versioning;
using System.Text.Json;
using DevTools.Conformance.Contracts;
using DevTools.Conformance.Discovery;
using DevTools.Conformance.Membership;
using DevTools.Conformance.Producer;
using DevTools.Conformance.Repository;
using DevTools.Conformance.Suites;

namespace DevTools.Conformance.Verification;

[SupportedOSPlatform("linux")]
internal sealed class VerificationTrial(ComparisonFixture fixture, string entry)
{
    internal static async Task InterruptionsAsync(RepositoryLayout layout, QualificationBaseline baseline, string entry,
        bool publications)
    {
        List<string> failures = [];
        foreach (var fault in Enum.GetValues<VerificationFault>())
        {
            bool publicationFault = fault is VerificationFault.ReceiptCollision or VerificationFault.PayloadCollision
                or VerificationFault.MalformedReport or VerificationFault.DamagedRetry;
            if (publicationFault != publications)
            {
                continue;
            }
            // Each fault gets its own synthetic store. Never continue from a failed publication.
            var isolated = new ComparisonFixture(layout, baseline);
            VerificationFixture.Configure(isolated);
            if (fault == VerificationFault.DiscoveryReview)
            {
                VerificationPrefix.ShareSolution(isolated);
            }
            if (fault == VerificationFault.Deadline)
            {
                isolated.Repository["limits"]!["timeoutSeconds"] = 20;
            }
            await isolated.BindAsync();
            var control = new VerificationTrial(isolated, entry);
            await control.ProvisionAsync();
            string aggregate = await control.AggregateAsync();
            try
            {
                if (fault == VerificationFault.DamagedRetry)
                {
                    await new DamagedPublication(isolated, entry).RetryAsync();
                }
                else if (fault == VerificationFault.MalformedReport)
                {
                    await VerificationFixture.RequireUnsealedAsync(isolated, entry, aggregate);
                }
                else if (fault == VerificationFault.DiscoveryReview)
                {
                    await new VerificationCancellation(isolated, entry, aggregate).CancelDiscoveryAsync();
                }
                else
                {
                    await new VerificationInterruption(isolated, entry, aggregate).ChallengeAsync(fault);
                }
            }
            catch (InvalidDataException error)
            {
                failures.Add($"{fault}: {error.Message}");
            }
        }
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }
    }

    internal async Task VerifyAdmissionAsync()
    {
        List<string> failures = [];
        var bootstrap = new VerificationAdmission(fixture, entry, await AggregateAsync());
        await CheckAsync(bootstrap.RequireMissingMembershipAsync);
        await CheckAsync(bootstrap.RequireBootstrapPrecedenceAsync);
        await ProvisionAsync();
        await CheckAsync(() => VerificationHistory.RequireExactInputsAsync(fixture, async () =>
            await InvokeAsync(8, 0, "compare", "membership")));
        if (failures.Count != 0)
        {
            throw new InvalidDataException(string.Join("; ", failures));
        }
        await bootstrap.RequireLocalMembershipAsync();
        await bootstrap.RequirePrerequisitesAsync();

        async Task CheckAsync(Func<Task> check)
        {
            try
            {
                await check();
            }
            catch (InvalidDataException error)
            {
                failures.Add(error.Message);
            }
        }
    }

    internal async Task ProvisionAsync()
    {
        var initial = await InvokeAsync(3, 4, "compare", "membership");
        VerificationEvidence.RequireBodies(initial, []);
        string proposal = Path.Combine(fixture.Store, initial.Answer.Text("run"), "payload", "membership.json");
        var candidate = ComparisonFixture.Read(proposal);
        string[] labels = [.. candidate["members"]!.AsArray().Select(row =>
            $"{row!["project"]}:{row["scenario"]}:{row["occurrence"]}:{row["method"]}").Order(StringComparer.Ordinal)];
        if (initial.Answer.Text("outcome") != "initial" || !initial.Answer.GetProperty("obligationsMatch").GetBoolean() ||
            labels is not ["alpha:alpha.accept:valid:Allowed", "alpha:alpha.deny:denied:Denied",
                "alpha:alpha.exclude:excluded:Sentinel", "alpha:alpha.shared:valid:Allowed", "beta:beta.accept:valid:Denied"])
        {
            throw new InvalidDataException("Unexpected reviewed verification fixture.");
        }
        fixture.Private("membership.json", File.ReadAllText(proposal));
        File.Copy(proposal, fixture.Candidate);
        fixture.Provision();
    }

    private async Task<string> AggregateAsync()
    {
        JsonElement list = (await InvokeAsync(0, 0, "list", "capabilities")).Answer;
        if (!list.GetProperty("complete").GetBoolean())
        {
            throw new InvalidDataException("Incomplete verification inventory.");
        }
        var resources = list.GetProperty("resources").EnumerateArray().ToArray();
        return resources.Single(item => item.GetProperty("combinations")[0].GetProperty("members").GetArrayLength() == 2).Text("id");
    }

    internal async Task VerifySelectionsAsync()
    {
        string aggregate = await AggregateAsync();
        await new VerificationAdmission(fixture, entry, aggregate).RequireHostAndHistoryAsync();
        JsonElement plan = await PreviewAsync(aggregate);
        string crossOwner = plan.GetProperty("edges").EnumerateArray().GroupBy(edge => edge.Text("source"))
            .Single(group => group.Select(edge => edge.Text("owner")).Distinct(StringComparer.Ordinal).Count() == 2).Key;
        var rows = plan.GetProperty("requiredRows").EnumerateArray().ToArray();
        string member = rows.Single(row => row.Text("id") == crossOwner).Text("subject");
        JsonElement focus = await PreviewAsync(member);
        string pin = plan.Text("selectionRef");
        if (plan.GetProperty("requiredObservations").GetInt32() != 3 ||
            plan.GetProperty("edges").GetArrayLength() != 4 || focus.GetProperty("requiredObservations").GetInt32() != 2)
        {
            throw new InvalidDataException("Incomplete verification plan.");
        }
        await InvokeAsync(9, 0, "verify", member, "--expect-selection", pin);
        var narrowed = await InvokeAsync(2, 0, "verify", aggregate, "--project", rows.Single(row => row.Text("id") == crossOwner).Text("project"));
        string? reason = narrowed.Answer.GetProperty("reasons")[0].GetString();
        Console.WriteLine($"Aggregate project refusal: {reason}.");
        foreach (string option in new[] { "--skip-dependencies", "--dry-run", "--parallel", "--clear" })
        {
            await InvokeAsync(2, 0, "verify", aggregate, option);
        }
        var first = await VerifyAsync(plan);
        var second = await VerificationHistory.WithEqualTicksAsync(first, () => VerifyAsync(plan));
        if (VerificationEvidence.Reconcile(plan, first) == VerificationEvidence.Reconcile(plan, second))
        {
            throw new InvalidDataException("Repeated verification reused an invocation.");
        }
        await VerificationPeers.CrossInvocationsAsync(first, second, async () => await InvokeAsync(8, 0, "verify", aggregate));

        var focused = await VerifyAsync(focus);
        VerificationEvidence.Reconcile(focus, focused);
        VerificationEvidence.RequireBodies(focused, ["shared", "denial"]);
        if (!focused.Answer.GetProperty("exclusions").EnumerateArray().Any(id => id.GetString() == aggregate))
        {
            throw new InvalidDataException("Focused result omitted the excluded aggregate.");
        }
        string host = ComparisonFixture.Digest(Path.Combine(fixture.Policy, "host.json"));
        fixture.Provision();
        JsonElement revised = await PreviewAsync(aggregate);
        if (revised.Text("generation") != plan.Text("generation") || revised.Text("policyGeneration") == plan.Text("policyGeneration") ||
            revised.Text("selectionRef") == pin || host != ComparisonFixture.Digest(Path.Combine(fixture.Policy, "host.json")))
        {
            throw new InvalidDataException("Expected only the approval generation to change.");
        }
        await InvokeAsync(9, 0, "verify", aggregate, "--expect-selection", pin);
        Console.WriteLine("Approval-only drift and target options refused without runtime launches.");
        VerificationFixture.SetAlpha(fixture, fail: true);
        fixture.Provision();
        var failed = await InvokeAsync(5, 5, "verify", aggregate);
        if (failed.Answer.Text("outcome") != "failed" || failed.Launches.Any(line =>
            line.Contains("\"/module/beta.dll\"", StringComparison.Ordinal) && line.Contains("--filter-uid", StringComparison.Ordinal)))
        {
            throw new InvalidDataException("An original failure released a successor.");
        }
        var interruption = new VerificationInterruption(fixture: fixture, entry: entry, aggregate: aggregate);
        await interruption.VerifyAsync();
        VerificationFixture.SetAlpha(fixture);
        SuiteFixture.SetBeta(fixture, method: "Denied", retry: false, wait: true);
        fixture.Provision();
        string? reviewError = await interruption.CancelAtReviewAsync();
        SuiteFixture.SetBeta(fixture, method: "Replacement", retry: false);
        fixture.Provision();
        await InvokeAsync(9, 0, "verify", aggregate, "--expect-selection", pin);
        var changed = await InvokeAsync(9, 4, "verify", aggregate);
        VerificationEvidence.RequireBodies(changed, []);
        string? plainError = await VerificationEvidence.DriftSummaryAsync(fixture, entry, aggregate);
        await VerificationChallenges.RequireRejectionsAsync(member: focused, aggregate: plan, complete: first, repeated: second, failed: failed,
            stopped: changed, requireBlocked: async () => await InvokeAsync(8, 0, "verify", aggregate));
        SuiteFixture.SetBeta(fixture, method: "Denied", retry: false);
        fixture.Provision();
        await new VerificationCancellation(fixture, entry, aggregate).CancelBeforeIntentAsync();
        if (reason != "would-narrow-claim" || reviewError is not null || plainError is not null)
        {
            throw new InvalidDataException($"Project refusal: {reason}. {reviewError} {plainError}");
        }
        Console.WriteLine("Aggregate and focus covered; stale, narrowed, crossed and late-substitution requests refused.");
    }

    private async Task<JsonElement> PreviewAsync(string id)
    {
        JsonElement plan = (await InvokeAsync(0, 0, "verify", id, "--plan")).Answer;
        OwnerSummary.Require(plan);
        if (plan.Text("scope") != id || plan.GetProperty("reasons")[0].GetString() != "membership-reviewed")
        {
            throw new InvalidDataException("Preview lacked a reviewed selection.");
        }
        return plan;
    }

    private async Task<ObservedInvocation> VerifyAsync(JsonElement plan)
    {
        string pin = plan.Text("selectionRef");
        var execution = await InvokeAsync(0, 6, "verify", plan.Text("scope"), "--expect-selection", pin);
        JsonElement result = execution.Answer;
        if (result.Text("scope") != plan.Text("scope") || result.Text("selectionRef") != pin ||
            result.Text("purpose") != "verify" || result.Text("strength") != "verified" ||
            result.Text("outcome") != "passed" || result.Text("authority") != "local" ||
            result.Text("declarations") != plan.Text("generation") || result.Text("policy") != plan.Text("policyGeneration") ||
            result.GetProperty("assertionBatches").GetInt32() != plan.GetProperty("owners").GetArrayLength() ||
            result.GetProperty("requiredObservations").GetInt32() != plan.GetProperty("requiredObservations").GetInt32() ||
            !result.GetProperty("complete").GetBoolean() || result.Text("settlement") != "settled" ||
            result.GetProperty("passedObservations").GetInt32() != plan.GetProperty("requiredObservations").GetInt32() ||
            !result.GetProperty("requiredRows").EnumerateArray().Select(id => id.GetString())
                .SequenceEqual(plan.GetProperty("requiredRows").EnumerateArray().Select(row => row.Text("id"))))
        {
            throw new InvalidDataException("Execution diverged from the selected plan.");
        }
        if (plan.GetProperty("requiredObservations").GetInt32() == 3)
        {
            VerificationEvidence.RequireBodies(execution, ["alpha-denial", "shared", "denial"]);
        }
        return execution;
    }

    private async Task<ObservedInvocation> InvokeAsync(int exit, int launches, params string[] arguments)
    {
        var observed = await ObservedInvocation.CaptureAsync(fixture, entry, exit, launches, arguments);
        if (observed.Launches.Length != launches ||
            (exit == 8 && observed.Answer.GetProperty("reasons")[0].GetString() != "unresolved"))
        {
            throw new InvalidDataException("Unexpected runtime launch or refusal.");
        }
        return observed;
    }
}
