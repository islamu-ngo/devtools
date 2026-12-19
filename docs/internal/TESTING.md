# Testing Strategy

**Status:** the [independent laboratory](../../PROJECTS.md#serial-verification) exercises repository and synthetic native producer controls. Product and installed-package criteria remain prospective.

## Required repository check

The [required workflow][required-check] targets each push to `main` on a disposable Linux x64 host. A job checks out without persisted credentials, provisions the pinned SDK and checksum-verified linters, lints the workflow, restores locked dependencies, builds Release and invokes `repository` and `producer` serially. Different revisions do not cancel each other. Missing tools, failed isolation and absent checks are failures, not exclusions.

[required-check]: ../../.github/workflows/_build-test.yml "DevTools / required"

The VM must provide a private per-job `RUNNER_TEMP`, bounded resources, Bash, GNU utilities and working unprivileged Bubblewrap namespaces. `eng/ci-worker.sh` supplies an empty initial environment, private streams and an isolated home. It mounts reviewed inputs read-only, hides the Git directory and local workbench, and places `bin` and `obj` in per-job storage. Only provisioning receives network access. The workflow never publishes logs or packages. On a failed local rehearsal, inspect the owner-only `devtools/step.*` files inside the attempt directory; do not copy them into job summaries.

The laboratory loads [reviewed expectations](../../tests/DevTools.Conformance/RequiredGates.json) with a source-generated contract. The workflow uses the JSON subset of YAML to permit strict, duplicate-free structural inspection without a second YAML implementation. The fixture is **not** generated from the workflow. Review both adapter digests, permissions, action revisions, host, command order, exact arguments and check name independently before accepting a change. Both guides expose the same `required-check` link target and title. The parity drill changes individual steps, including tolerating failure and disabling an analyzer, and requires the expected refusal. It also checks one-sided documentation drift.

The local trial cannot detect its own deletion or approve coordinated changes to the checker and its expectations. Record the protected baseline revision, independent review and administrator confirmation of required hosted checks separately. A queued, skipped or absent job provides no assurance.

## 1. Independent evidence

Each claim needs a case that a plausible wrong implementation would accept. If the system is supposed to prevent a test body from starting, observe entry using a disposable fixture independent of the scheduler's own status. If the reader detects a hidden retry, compare independently witnessed clean and retried histories. A test of a formatter is not a test of original execution.

| Layer | What to exercise | Independent observation |
|---|---|---|
| Policy | Duplicate identities, prerequisite cycles, profile conflicts, removed obligations | Approved fixture containing the expected edges and exclusions |
| Native producer | Discovery, filtered and parameterized cases, original attempts, missing reports | Body witnesses and producer artifacts from known inputs |
| Target graph | Shared dependencies, last discovery failure, cancellation, thrown target | Which children actually started and completed |
| Journal | Crash points, missing records, extra start and simultaneous resumes | Child count, preserved input/output identities and file history |
| Presentation | Redirection, broken streams, control characters and a narrow terminal | A stable semantic outcome, independent of the selected renderer |
| Package | Restore and invoke from a different checkout | Exact installed artifact and observations outside the source tree |

## 2. Controls that should catch false success

1. Replace one of two required cases while keeping the total unchanged. Expect refusal before execution.
2. Keep the ID set and label set unchanged but swap their pairings. Reject the joined evidence.
3. Give two rows identical displays, then reorder them. Check the original semantic identity, not display order.
4. Compare a clean history and a synthetic failure followed by a pass. A green final count must not hide the first failure.
5. Insert a late discovery mismatch after an earlier valid project. Require zero execution starts.
6. Supply the correct report under a different configured module or generation. Refuse it.
7. Interrupt before launch, after durable intent, after child start, during stream drainage and after final settlement. Verify the recovery decision for each boundary separately.
8. Inject missing, extra, malformed and stale records. The inspector must not repair or silently skip them.
9. Fail cleanup after an original assertion failure. Preserve both facts. Do not retry the assertion.
10. Present the same operation as advisory and verified. Confirm that no renderer, aggregator or CI consumer can promote the former.

## 3. Native execution and packaging

Use the repository's actual project map and documented constrained profile. Build one affected project in Release, then exercise the built outputs serially. Avoid accidental nested build concurrency. Keep the selected filter, observed case identities, counts, skips and missing evidence with the result. A test runner minimum alone is not proof of the required set.

The published candidate must be exercised as a package, not just as an in-process handler or compiler output. Include a clean local-tool consumer and an environment with no global command available. Confirm that resource files, reporting dependencies and licensing materials are present in the archive and that consumer application outputs do not acquire a DevTools runtime reference.

## 4. Performance evidence

Measure cold provisioning, cold execution, repeated work and an edited checkout separately. Report environment, sample count, configuration, selected cases, cache state, failures and interruptions. Measure startup, admission, restore, build, discovery, execution, reconciliation, cleanup and delivery separately from end-to-end wall time.

A faster run with reduced obligations is not a like-for-like improvement. Preserve the old and new semantic outcomes. Keep private machine data out of shared summaries.

[Consumer qualification](CONSUMER_QUALIFICATION.md) · [Release checklist](RELEASE_CHECKLIST.md)
