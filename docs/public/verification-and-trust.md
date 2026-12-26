# Verification & Trust

[Public documentation](README.md) · [Worked examples](worked-examples.md) · [Troubleshooting](troubleshooting.md)

**Design contract for v0.1.** A verified result should be a statement about particular inputs and required observations. It is not a general certificate of quality or a permission to deploy.

The [DevTools repository check][required-check] covers the contributor build, synthetic test histories, [static CLI discovery](cli-reference.md#choose-an-operation), [registered audits](cli-reference.md#run-a-registered-audit) and [configured builds](cli-reference.md#build-a-configured-project) using synthetic fixtures. It does not evaluate your application. A local pass cannot establish that the hosted check ran or that a branch is protected.

[required-check]: ../../.github/workflows/_build-test.yml "DevTools / required"

## What did the operation prove?

A [reviewed suite](cli-reference.md#run-a-reviewed-suite) answers only whether the selected group's original observations passed. A final green retry is not a clean history. A missing original report cannot be replaced with a summary, and an unresolved result is not permission to repeat work. The current qualification covers synthetic modules on a provisioned Linux worker, not a consumer repository or hosted requirement.

The suite's `selectionRef` identifies the reviewed group, not an individual module. Before starting new work, DevTools checks that each prior assertion belongs to the suite recorded when its module was built and discovered. A reference from another selection cannot replace it, even if the module and test names match. A broken link leaves the journal unresolved: exit `8`, with no new operations started.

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

On the tested Linux setup, a clean assertion and one that passed only after two failures both finished with one pass and a successful exit. The original attempt records distinguished them. A failure changed to a pass by a test hook needed a separate observation of the test body. A summary alone could not answer either question.

Two labels differing only in case also selected both tests. Exact native identifiers separated those fixed cases, but reversing a data source changed which body ran behind an unchanged identifier. Give every required occurrence a stable, distinct meaning. Matching display names, counts or row positions do not establish that meaning.

These are laboratory observations. They neither qualify another repository's configuration nor make a consumer command available.

## Read the boundaries

An API serialization test can prove that a response omits a sensitive field. It cannot prove the identity provider was consulted or that a revoked credential was refused. A headless window test can verify a control's state without using a real display. A result should name both what ran and what it leaves unproved.

If the test failed and cleanup also failed, keep both facts. Resolve the resource problem before deciding on another run. If a collector simply cannot determine what happened, the honest answer is **incomplete**, not a pass and not necessarily a product defect.

## What can a reviewer accept?

Look for the original observations, not just a merged report. A passing row can hide a failure changed by a test hook, and a stable-looking test ID can refer to a different input. The [local qualification decision](../internal/adr/ADR-003-verification-evidence.md) applies only to its tested combinations. If the required distinction is missing, a second green summary cannot supply it.

Check purpose, version, revision, profile, coverage, original outcome and settlement together. If any of those belong to another invocation, do not combine the pieces. A local result can inform review; only the consuming repository's authorized process decides which mandatory checks it satisfies.
