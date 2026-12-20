# Developer Guide

## Five-minute mental model

The intended product answers a question about a named behavior, not just a question about whether a process exited successfully. Follow one request through the design before changing any part of it.

### Example: an incomplete configuration

A maintainer wants to verify that an editor refuses to save when required information is absent. The consuming project defines the intended denial and an independent assertion that no file was written. It also names a valid case so a blanket refusal cannot satisfy the requirement.

| Stage | What the tool needs | A failure worth distinguishing |
|---|---|---|
| Parse | One explicit purpose, scope and output mode | A misspelled option falls through to another operation. |
| Resolve | Approved requirement, two distinct occurrences and allowed profile | A new inventory was generated from a suite that lost the denial. |
| Admit | Trusted roots, supported producer and permitted local effects | A fixture could write to a real user workspace. |
| Build | Evaluated output belonging to the configured inputs | The runner finds a stale conventional output with the same assembly name. |
| Discover | Both cases bound to the exact built module | One success case appears twice and the denial is missing. |
| Execute | Complete results for the frozen selection, including original attempts | A failed first attempt is hidden by a final pass. |
| Settle | Confirmed exit, complete streams, evidence and resource disposition | A child process may still own the file despite the parent exiting. |
| Present | One authoritative result, omissions and safe next action | The display describes an incomplete observation as a product defect. |

The tool cannot inspect a label and prove that the *assertion itself* checks for absence of the file. The consuming reviewer must inspect that oracle. The distinction prevents a common infrastructure mistake: moving responsibility for application correctness into the runner.

## Adding a behavior without adding a framework branch

Take the [Beta-only request](../public/worked-examples.md#one-solution-three-requests). Follow it through three boundaries:

1. **Resolution:** independently specify Beta's success and denial, including the success supplied by Alpha. Rename a project directory without changing its reviewed identity. A path-based implementation should fail this control.
2. **Execution:** make an unrelated integration provider unavailable, then withhold a required owner instead. Only the latter should block the complete unit claim. For a late discovery mismatch check for zero assertion launches across both owners.
3. **Presentation:** compare the exact selected owners, omissions and first failure in plain output, structured output and interactive review. A user must not need the private report to tell what was not checked.

If existing profiles can express the new behavior, change the consumer declaration, review data and tests. If the necessary observation is absent, describe two histories the current evidence cannot distinguish before proposing another integration. Do not take a dependency merely to produce a second summary of the same facts.

## Where to start a change

| Symptom | Start with | Bring to review |
|---|---|---|
| Wrong module or profile | [Consumer qualification](CONSUMER_QUALIFICATION.md) | Evaluated owner identity and the independent expected set |
| False success or missing original outcome | [Evidence contract](EVIDENCE_CONTRACT.md) | Two histories that a weak reader confuses |
| Child outlives terminal | [Execution and recovery](EXECUTION_AND_RECOVERY.md) | What was recorded before launch, after exit and during cleanup |
| Agent or screen reader loses the result | [CLI and accessibility](CLI_AND_ACCESSIBILITY.md) | Comparison across rich, plain and machine channels |
| Packaged tool behaves differently | [Release runbook](RELEASE_RUNBOOK.md) | Exact packed artifact and clean-consumer observation |

## Change review

Name the responsible layer, what was observed and what was not. Test the smallest failure that would catch a bad implementation. If the interface stays stable, check whether a change in evidence semantics still requires a public explanation. A result can become less trustworthy without any flag changing.

[Getting started](GETTING_STARTED.md) · [Quick reference](QUICK_REFERENCE.md) · [Testing](TESTING.md)
