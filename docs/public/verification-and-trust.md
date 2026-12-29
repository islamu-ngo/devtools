# Verification & Trust

[Public documentation](README.md) · [Worked examples](worked-examples.md) · [Troubleshooting](troubleshooting.md)

**Design contract for v0.1.** A verified result should be a statement about particular inputs and required observations. It is not a general certificate of quality or a permission to deploy.

The [DevTools repository check][required-check] covers the contributor build, synthetic test histories, [static CLI discovery](cli-reference.md#choose-an-operation), [registered audits](cli-reference.md#run-a-registered-audit) and [configured builds](cli-reference.md#build-a-configured-project) using synthetic fixtures. It does not evaluate your application. A local pass cannot establish that the hosted check ran or that a branch is protected.

[required-check]: ../../.github/workflows/_build-test.yml "DevTools / required"

## What did the operation prove?

A [reviewed suite](cli-reference.md#run-a-reviewed-suite) answers only whether the selected group's original observations passed. A final green retry is not a clean history. A missing original report cannot be replaced with a summary, and an unresolved result is not permission to repeat work. The current qualification covers synthetic modules on a provisioned Linux worker, not a consumer repository or hosted requirement.

The `selectionRef` identifies the reviewed suite or capability, not an individual module. Before starting new work, DevTools checks that each prior assertion belongs to the request recorded when its module was built and discovered. A reference from another selection cannot replace it, even if the module and test names match. A broken link leaves the journal unresolved: exit `8`, with no new operations started.

For [capability verification](cli-reference.md#verify-a-capability), compare the exact requested scope with the result. A member can pass while a required denial in another member has not run. Only the complete aggregate answers the aggregate question. Read the exclusions even on success.

Repeating the same request creates a new run. Evidence from two runs cannot be combined, even when their selection references match. If a later module changes while the first one runs, a clean first report does not establish a pass for the group. A recorded failure and incomplete cleanup can also coexist: inspect both `outcome` and `settlement` before acting.

The [native checks](../../PROJECTS.md#native-contract) exercise ordinary execution, verification, interruptions and report publication separately. If an earlier original disappears before the last batch settles, the group cannot pass. If DevTools observes a failed test but cannot store its report, the result is still `failed`, with `settlement: unknown`. Do not repeat the operation to fill the gap.

The same distinction applies within a report. A malformed test group, a damaged trace ID, a bad summary or an unknown later result cannot erase an independently confirmed failure. Each prevents settlement, as does a session count that disagrees with the selected tests. A cancelled run can finish without a report, but a damaged report is not a missing one. If settlement is unknown, do not rerun the request.

For example, two hooks with the same span ID prevent settlement but cannot hide a failure in a separately identified test body. If a hook instead reuses the case or body address, that link is ambiguous even if the hook has no status. Without other proof of failure, the result is incomplete (`8`), not failed (`5`).

The same ambiguity arises when two bodies claim one test trace, even if the second body has no span ID. A repeated case identifier also makes the link ambiguous, even if one copy lacks a value. DevTools still reports a failure established independently on another trace.

Keep the run store private to the account that created it. Granting another user or group access to a recorded file can block new work with exit `8` even if the file contents have not changed. Preserve the store for investigation rather than editing the records or retrying the operation.

Keep the original assertion results alongside their private copies. If the original is missing, differs from the copy, or the result directory contradicts a clean report, DevTools refuses new work. A suite may span several modules from one configuration, but a multi-configuration verification cannot be relabeled as a suite.

Build records now include the approved offline package digests as well as the source digests. An unexplained file anywhere in the captured source or feed blocks new work, even if it is only a pending copy. Older private build records without the package map cannot be verified. Preserve them for investigation; do not delete, convert or replay them to obtain a pass.

DevTools also checks the launch history before starting new work. If one verification appears to span a reboot, its launches run backwards or a pending report remains beside a sealed result, DevTools returns `8` without starting another operation. A membership comparison must discover tests on the same boot as the build that supplied them. Separate requests can run on different boots. A circular trace in a report cannot support a pass.

The captured `global.json` must agree with the SDK recorded for that build, even if discovery never began. A matching file digest does not resolve a conflicting SDK version. Older private discovery records that include a separate validity flag for trait names also block new work. Preserve those records rather than rewriting them.

Each comparison builds its own modules. If a comparison stops before discovery finishes, a later request still checks that each recorded build matches its selection and targets a supported test executable. Builds may use different profiles, but one comparison cannot refer to the same profile as both `unit` and `UNIT`. A mismatch blocks new work with exit `8`.

A cancelled membership comparison can leave no final discovery report. If the last discovery was reserved, DevTools still checks every module's build, configuration and trait keys against the declarations captured for that comparison. A missing earlier discovery or an undeclared module blocks new launches (`8`). Changing today's checkout cannot repair those records.

DevTools checks a completed comparison against the original discoveries from every module. A proposal and its change report can agree with each other and still name the wrong method. DevTools also checks standalone builds and audits against the declarations captured for that run, not today's checkout. Missing or contradictory records block new work with exit `8`, including older records without these bindings. Keep the private store intact for investigation.

Two discoveries cannot claim the same build run, even if the resulting assemblies match. Discovery reports its inventory without writing test results. An unexpected file in a published discovery’s results directory blocks new work with exit `8`.

If the first batch fails, DevTools still checks the discoveries for batches that never ran. A changed method, claim or scenario label in that recorded selection blocks new work (`8`), even if the number of cases is unchanged. Finding drift during discovery and stopping before any assertion is a valid recorded outcome.

If a signal stops the launcher after a failure was published, DevTools can still report exit `5` once the process and output streams have closed. The failure stands, but settlement remains unknown. A reversed retry history or an impossible duration cannot count as a verified pass.

Before starting new work, DevTools checks whether each recorded Linux exit is possible and agrees with any recorded signal. A contradictory receipt blocks the new request with exit `8`, even when the previous test failure was genuine.

If a passing result reports a retry but omits the attempt history, DevTools cannot tell which attempt a body exception belongs to. Without other evidence of failure, the result is incomplete (`8`), not a proven assertion failure (`5`).

An unreadable history entry does not prove a second attempt. If the only readable result points to the wrong test span, repeating its trace ID cannot establish a failure. A real retry can still show an earlier failure through its own recorded result and matching trace.

If a retry ends in an error, the final result and the last attempt must name the same exception type. A missing or conflicting type leaves settlement unknown. DevTools checks the recorded retry positions rather than assuming the last history entry is the final attempt. A missing entry cannot erase an earlier proven failure (`5`), and an extra unreadable entry cannot turn a cancellation into a failure (`8` if no other failure is proven).

A repeated diagnostic key on a span or event prevents settlement, even if both values agree. An otherwise clean report becomes incomplete (`8`), but an independently proven failure still produces exit `5`.

For example, suppose an assertion fails and a retry is cancelled. If the final case still identifies the retry, losing its body record does not change the earlier failure into a cancellation. DevTools reports `5` but cannot confirm settlement.

If two different cases claim the same retry position, neither can use that position to prove a body failure. Without another proven failure, the result is incomplete (`8`).

If a single assertion error and its test body agree, a missing exception type in a damaged history entry does not erase the failure. DevTools reports `5` but cannot confirm settlement. If the entry names a cancellation, that name still counts even when the status is missing or unreadable. Without another proven failure, both a conflicting assertion error and a passing override with that cancellation are incomplete (`8`).

For a single test error, the test result, failing case and body can still prove an assertion failure even when damaged retry metadata prevents settlement. DevTools reports that failure (`5`) with unknown settlement. A cancellation exception alone does not establish an assertion failure.

If a test overrides a body failure to show a pass, DevTools still reports the failure (`5`), even when the body threw an application exception rather than an assertion exception. A recorded operation cancellation, task cancellation or timeout instead leaves the evidence incomplete (`8`). Conflicting exception names prevent settlement. An independently recorded earlier failure still counts.

If you cancel after discovery publishes its results but before the final review finishes, DevTools can report exit `7` and a settled cancellation. This accounts for the completed process and its output. It does not authorize an assertion or verify the selected behavior.

DevTools checks the recorded builds even when discovery stopped early. The selected configuration must exist in the recorded request and account for its members. A build cannot stand in for that selection. If two configuration names in one request claim the same project, framework and profile, the second build cannot count for a different owner. DevTools refuses new work with exit `8`.

Use the same spelling for every reference to a resource. For example, an aggregate cannot use `UNIT` while its members use `unit` for the same profile. Projects can belong to different solutions, but a shared solution ID must match exactly across the claim and its builds. A claim can name a default alternative, but its recorded module builds must identify their configurations explicitly.

An operation also needs room for its private record. The encoded intent can exceed 1 MiB even when the input declarations fit, for example when paths require escaping. DevTools refuses that operation before creating its run directory. Keep a single spelling for every shared input path across projects.

Check the **behavior**, the **owners that supplied its evidence** and the **environment actually observed**. A build may include a helper that must never launch as a test application. A test in a different project may be essential. [Compare three requests in one solution](worked-examples.md#one-solution-three-requests).

| Result | Reasonable conclusion | Still unknown |
|---|---|---|
| Preview completed | The requested work was described. | Whether the selected tests exist, run or pass. |
| Comparison completed | Discovery was compared to a reference. | Whether the change is acceptable or the assertions pass. |
| Build succeeded | The configured output was produced. | Whether it satisfies a product requirement. |
| Test suite passed | The reported tests met that runner's success criteria. | Whether every required behavior was selected and passed on its first attempt. |
| Advisory pass | The selected behavior was checked for quick feedback. | The stronger input freshness and settlement guarantees required for verified evidence. |
| Verified locally | The admitted local request met the evidence requirements below. | Anything explicitly omitted, a different checkout, official CI approval or production behavior. |

## What a verified pass requires

1. **The right question.** A reviewed set of requirements and expected cases for the selected environment.
2. **The right inputs.** Evidence that the modules tested came from the admitted source and build configuration.
3. **The right cases.** Every selected owner completed discovery. Missing, extra or substituted cases were resolved before any assertion began.
4. **The first outcome.** Every required case has a complete, matching original outcome. A later successful retry cannot erase an original failure.
5. **The whole operation.** Child exits, reports, output collection, cleanup and final publication are accounted for. A success message alone is insufficient.

Discovery may initialize a framework or evaluate data sources. “Zero assertions started” is not the same as “nothing ran.” Check the profile before authorizing discovery.

## What the synthetic trials showed

For each selected framework, the configured build trial checks that the CLI's `outputDigest` matches both the private sealed receipt and an independent digest of the complete runtime directory. The files and receipt stay private. This identifies the output of that local build; it does not mean tests ran or passed.

On the tested Linux setup, a clean assertion and one that passed only after two failures both finished with one pass and a successful exit. The report's primary trace sometimes named the first attempt and sometimes the last. DevTools checks the ordered attempts and their individual results instead. A failure changed to a pass by a test hook needed a separate observation of the test body. A summary alone could not answer either question.

Two labels differing only in case also selected both tests. Exact native identifiers separated those fixed cases, but reversing a data source changed which body ran behind an unchanged identifier. Give every required occurrence a stable, distinct meaning. Matching display names, counts or row positions do not establish that meaning.

These are laboratory observations. They neither qualify another repository's configuration nor make a consumer command available.

## Read the boundaries

An API serialization test can prove that a response omits a sensitive field. It cannot prove the identity provider was consulted or that a revoked credential was refused. A headless window test can verify a control's state without using a real display. A result should name both what ran and what it leaves unproved.

If the test failed and cleanup also failed, keep both facts. Resolve the resource problem before deciding on another run. If a collector simply cannot determine what happened, the honest answer is **incomplete**, not a pass and not necessarily a product defect.

## What can a reviewer accept?

Look for the original observations, not just a merged report. A passing row can hide a failure changed by a test hook, and a stable-looking test ID can refer to a different input. The [local qualification decision](../internal/adr/ADR-003-verification-evidence.md) applies only to its tested combinations. If the required distinction is missing, a second green summary cannot supply it.

Check purpose, version, revision, profile, coverage, original outcome and settlement together. If any of those belong to another invocation, do not combine the pieces. A local result can inform review; only the consuming repository's authorized process decides which mandatory checks it satisfies.
