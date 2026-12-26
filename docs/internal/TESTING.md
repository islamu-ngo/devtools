# Testing Strategy

**Status:** the [independent laboratory](../../PROJECTS.md#serial-verification) exercises repository, synthetic native producer and resource catalog controls. Consumer execution and installed-package criteria remain prospective.

## Required repository check

The [required workflow][required-check] targets each push to `main` on a disposable Linux x64 host. A job checks out without persisted credentials, provisions the pinned SDK and checksum-verified linters, lints the workflow, restores locked dependencies, builds Release and runs `repository`, `producer`, `discovery`, `Shell completions`, `Native contract` and `Required cases` serially. Different revisions do not cancel each other. Missing tools, failed isolation and absent checks are failures, not exclusions.

[required-check]: ../../.github/workflows/_build-test.yml "DevTools / required"

The VM must provide a private per-job `RUNNER_TEMP`, bounded resources, Bash, GNU utilities and working unprivileged Bubblewrap namespaces. `eng/ci-worker.sh` supplies an empty initial environment, private streams and an isolated home. It mounts reviewed inputs read-only, hides the Git directory and local workbench, and places `bin` and `obj` in per-job storage. Only provisioning receives network access. The workflow never publishes logs or packages. On a failed local rehearsal, inspect the owner-only `devtools/step.*` files inside the attempt directory; do not copy them into job summaries.

The laboratory loads [reviewed expectations](../../tests/DevTools.Conformance/RequiredGates.json) with a source-generated contract. The workflow uses the JSON subset of YAML to permit strict, duplicate-free structural inspection without a second YAML implementation. The fixture is **not** generated from the workflow. Review both adapter digests, permissions, action revisions, host, command order, exact arguments and check name independently before accepting a change. Both guides expose the same `required-check` link target and title. The parity drill changes individual steps, including tolerating failure and disabling an analyzer, and requires the expected refusal. It also checks one-sided documentation drift.

The local trial cannot detect its own deletion or approve coordinated changes to the checker and its expectations. Record the protected baseline revision, independent review and administrator confirmation of required hosted checks separately. A queued, skipped or absent job provides no assurance.

### Required case inventory

The [three-command gate](../../PROJECTS.md#required-cases) is independent of the test assembly. `cases discover` binds the evaluated Release module and compares each native UID's namespace, class, method and single `Case` trait with the reviewed `CaseGroups`. Missing classes, duplicate UIDs, swapped labels and unexpected rows block execution. The inventory is for DevTools' own Linux x64 tests, not consumer membership.

Discovery stdout is a machine document, not a diagnostic. Capture the complete strict UTF-8 stream and reject more than 32 MiB, draining through EOF even on overflow. Apply the same byte ceiling when reopening the admission document. Keep the 65,536-character diagnostic bound on stderr and ordinary SDK output. Never shorten the inventory to fit it.

Run the unfiltered application once after admission. `cases` consumes the private discovery and a single companion report. It checks group identity, original UID, display, trait pairs, attempt history, body spans and counters. Each required case needs exactly one clean original pass. A zero exit cannot replace a missing receipt. A stale start time or second settlement is refused; timestamps are a consistency check within the isolated job, not proof against a malicious host.

`repository` compares the solution with evaluated project, framework, package and source references, locked restore assets and Release runtime outputs. Tests references Core and Execution. Core has no runtime package. Execution references Core and Bullseye, which must also appear in CLI and Tests runtime closures. Both libraries require the SDK trim, single-file and AOT analyzers. The laboratory references neither library. Only Alpha and Beta may share fixture witness sources. Each test application also compiles one generated namespace input from the locked `TUnit.Core` package. Both its path and defining import must match the selected package assets.

### Linux audit custody

The [Child fixture](../../tests/fixtures/DevTools.Child/Program.cs) is a separate executable, not a TUnit application. Restore and build it in the fixture steps before discovery. Do not start a build from a test. The [custody suite](../../tests/DevTools.Tests/Custody/CustodyTests.cs) uses a fresh private host and store for each scenario. The outer worker must expose the unified cgroup hierarchy read-only, permit nested PID, user and network namespaces and provide `strace` syscall injection. The checker receives neither policy nor store. Its two declarations are read-only copies.

Verify actual entry, exit, stream closure, the three sealed record hashes and the caller exit. Exercise contention across two roots, idle and pressured pipes, damaged records, approval drift, real signals with a delayed response, descendant disappearance, `ENOSPC` on the intent flush and `/dev/full` during delivery. An independently supplied checker is not approved by installing this fixture. A protected or delegated worker needs its own qualification.

Keep the damaged-hash control distinct from `audit-reconciliation`. The latter changes a genuine receipt **and updates its digest** in the synthetic seal. Require exit `8`, reason `unresolved`, zero operations, no repeated checker entry and no new run until the original observations agree. Check the positive control with a fresh invocation. Independently check lease contention (`4`), checker failure (`5` despite native `17`) and review drift (`9`).

### Configured build controls

The lab's project evaluation queries use a fresh private `-getResultOutputFile` per project. Read each complete result with the strict 4 MiB native JSON reader. Reject missing or redirected output, duplicate fields, nonzero exit or unexpected diagnostics. Do not truncate the compile inventory to fit the smaller diagnostic stream limit.

Provision the .NET 10 and 11 reference packs before disconnecting. Run [native](../../PROJECTS.md#native-contract) separately from the fast suite. The lab creates its own fixture locks from empty sources, supplies an independent registration and traces actual SDK launches through the built CLI. Require the exact inner framework and moniker, private output, linked resource, copied input and helper bytes. A stale conventional assembly and same-named sibling must remain unused. Change SDK and directory files independently. Check zero launch on input mismatch and a refusal despite compiler success for an escaped output or copied test configuration.

For each successful inner build, verify the run identity and all three sealed record hashes. Independently walk the evaluated target's runtime directory depth first, sorting siblings by ordinal name. For every file append its UTF-8 relative path, one zero byte and the raw SHA-256 of its contents. The lowercase SHA-256 of this sequence must match **both** the receipt's `outputBinding` and the live CLI's `outputDigest`. Do not use the product's binding code or publish paths, file contents or journal records.

After checking the seal, challenge the same comparison with in-memory copies. Remove each digest, substitute a different valid digest and use the other framework's digest. Change the reply alone, the receipt alone and both together. Even matching claims must fail when they disagree with the files.

[BuildTests](../../tests/DevTools.Tests/Builds/BuildTests.cs) use prepared observations and refusal-only requests, never recursive builds. Retain the distinct axes of shared owners, reject changed or redirected runtime files and require a build-only document with an output digest. A successful build does not prove discovery or assertions.

### Membership controls

The same unconditional `native` step runs [ComparisonTrial](../../tests/DevTools.Conformance/Membership/ComparisonTrial.cs). Provision an independent reference with a prior denial and one owner. Compare two current owners with a matching local projection but no denial. Require both the lost and added edges, changes in omission, ambiguity and default, exact canonical bytes and zero body entries. Count builds and discoveries separately through the process trace. Reject a missing reference, unauthorized extra project and each independently modified sealed document without a launch.

[DiscoveryRecovery](../../tests/DevTools.Conformance/Membership/DiscoveryRecovery.cs) changes a synthetic journal record and recomputes its seal before each request. Require refusal for a missing build, a different owner's build **with that owner's correct digest**, a substituted runtime alone, a changed project under the original selection, and a sealed failed build. Verify the three record hashes before each challenge, exit `8` with `unresolved`, no new run directory and zero launches. Restore the original fixture bytes between challenges. These controls are separate from the three payload tamper refusals above.

The [prepared tests](../../tests/DevTools.Tests/Membership/MembershipTests.cs) exercise shared relationships, owner swaps, repeated or unsafe labels, unsupported native rows, the boundary at 32 MiB and the comparison-only result schema. Do not qualify a consumer on these synthetic observations.

### Suite evidence controls

Run the same unconditional `native` command. [SuiteTrial](../../tests/DevTools.Conformance/Suites/SuiteTrial.cs) observes process arguments and body files independently. Require two complete discoveries before the first assertion, one shared observation for two edges, one second-owner denial and no sentinel. Substitute a method in the final owner at the same count and require zero assertion processes and zero entries. In a separate fixture history the producer itself retries a failing assertion; require DevTools exit `5` even though the child exits `0`. No DevTools retry is permitted.

Challenge the journal three times, restoring the original bytes between controls. Substitute an excluded UID, promote a failed-first verdict, then replace the clean assertion's suite selection with a different reviewed generation's `selectionRef`. Keep the module selection unchanged. Recompute the altered record's seal entry and check all three record hashes before each request. Require exit `8`, reason `unresolved`, no new run directories and zero runtime launches in the independent process trace.

In a separate invocation, override a first-owner body error to a passing row. Verify the original body span still exposes the error and the second owner's assertion process never starts. [HistoryTests](../../tests/DevTools.Tests/Evidence/HistoryTests.cs) exercise original attempts, overrides, relationship swaps, generation reuse and incomplete evidence. [VerificationTests](../../tests/DevTools.Tests/Evidence/VerificationTests.cs) check the all-owner barrier and suite-only result contract. Do not combine incompatible synthetic histories to claim an observed real run.

### Static CLI controls

The test project's CLI edge sets both `ReferenceOutputAssembly="false"` and `Private="false"`. The first keeps the CLI out of compilation and the restored test graph. The second keeps the apphost, runtime configuration and dependency manifest out of test output. `repository` checks evaluated metadata, locks, selected assets, analyzer settings and outputs independently. The CLI references Core, Execution and its pinned parser. The laboratory has no product reference.

[RequestTests](../../tests/DevTools.Tests/Requests/RequestTests.cs) sends literal arguments to the built process, keeps stdin open without input, and checks refusals and accepted previews against the [reviewed decision vectors](../../tests/DevTools.Tests/SelectionCorpus.json). Every machine answer must pass strict JSON parsing and the [result schema](../../schemas/result.schema.json) using the same offline validator as the three input schemas. Exercise duplicate switches, rejected forwarding, stale continuations, withheld display text, terminal controls and oversized descriptions. A complete answer may report a blocked plan.

`Discoverable requests` runs [DiscoveryTrial](../../tests/DevTools.Conformance/Discovery/DiscoveryTrial.cs). The client has no built-in application names. It reads the command inventory, finds a collision, checks refusal, obtains explicit [caller intent](../../tests/fixtures/Inspection/intent.json), and compares the reference in the qualified explanation with the refined preview. It checks ordered pages, generation continuity, exit and zero starts, and rejects malformed, duplicate, contradictory and incomplete replies. The lab compares private file inventories after each request. This is built-entry evidence only.

Check owner summaries at two boundaries. The native tests compare every configured owner and count with the reviewed vectors, including a provider and runtime. Independently, [the discovery client](../../tests/DevTools.Conformance/Discovery/OwnerSummary.cs) counts distinct occurrences per `(project, framework, profile, provider, runtime)` from the edges. Every owner must occur exactly once with the right count, and the total must agree. Challenge the aggregate by swapping counts without changing the total. Removing, emptying, duplicating or changing an owner must also fail. Structural schema checks alone cannot compare these values.

The Linux qualification image must supply `/usr/bin/strace` and allow tracing descendants in the unprivileged private namespace. The [static witness](../../tests/DevTools.Conformance/Discovery/StaticWitness.cs) first exercises a disposable project read, write, stdin read, denied loopback connection, second executable and a real response-file open and read. It then requires none of these effects and a matching process exit for each CLI query. The negative `@request.rsp` query uses an existing file containing `list`. Require a usage refusal **and** no file open or read, including positioned reads. A filename in the launch arguments is not file access. A missing sensor, incomplete receipt or unexpected effect fails discovery. Traces may contain private bytes; never publish them.

### Native shell completions

Run [the ordered commands](../../PROJECTS.md#shell-completions). In the isolated worker, `shells prepare` records the SDK host, evaluated CLI output, runtime and content digests for the product inputs and payload. The `shells` invocation verifies the same generation with the receipt and build outputs mounted read-only. This binding tests the local build, **not** a package installation. The laboratory has no CLI reference.

Use a private Linux x64 image with `/usr/bin/script`, `stty`, `timeout`, `sha256sum`, Bash 5.3.20, Zsh 5.9.2, Fish 4.9.3, PowerShell 7.7.1 and PSReadLine. These versions are pinned for this Linux qualification, not a general support matrix. Each shell's framed CLI query is traced separately from timing. The expected reply must match exactly, with no child, project read, file mutation, response-file access or connection. Only the query receives framed stdin. Load each exported adapter in a disposable session. The [terminal probe](../../tests/DevTools.Conformance/Shells/TerminalSession.cs) observes the literal buffer before Tab and captures the resulting edit without executing it. Each query starts a fresh CLI process. A raw callback return or a manual timing of the parser alone cannot prove this behavior.

Use 100 projects, 1,000 capabilities and 2,000 compatible rows. For each shell record startup separately, ten first requests in fresh sessions and 30 further requests in an already-open session. This cold measurement does not flush OS page caches. Record all values in private evidence. Use nearest-rank p95: at most 250 ms warm and 1 s cold. A missing sample, a mismatch or any insertion over 1 s fails the trial. A local result does not qualify hosted workers or other platforms.

Keep a competing `islamu` executable on the private `PATH`, plus a stale resolver cache, a nested tool manifest and a matching decoy filename. A shell can perform extra command discovery when no executable is registered at all. The timed result describes the provisioned environment only. The competing executable must never run. Check the original and completed line on both sides of the cursor and require a positive match as well as a refusal. A synthetic producer must leave a start marker before its malformed response or stall can count as a refusal control.

### Static policy controls

The [policy tests](../../tests/DevTools.Tests/Policy/PolicyTests.cs) construct disposable Linux x64 checkout and review directories from a [synthetic corpus](../../tests/DevTools.Tests/PolicyCorpus.json). The fixture fills the external record with the temporary root identity and hashes of the exact document bytes, independently of the reader. A fixed clock separates expiry from revocation age. The candidate contains no actual project files; a static read must not need MSBuild, a provider or a platform probe.

Check exact and excessive byte counts, unknown and duplicate fields, bad ownership and references, local review presented as protected, linked inputs and changed declarations. Declaration approval alone still leaves membership unknown.

The `approval-custody` case distinguishes the failure reasons. It reads the worker's effective UID independently from Linux `/proc/self/status`, verifies a private directory (`0700`) and file (`0600`), and supplies a protected record. A different provisioned owner must fail with `OwnerMismatch`. With the actual owner, the writable fixture must reach `WritableMount`. Neither a permissions failure nor an unavailable mount status satisfies that assertion. This is a refusal control, not a positive protected CI witness.

The [independent schema tests](../../tests/DevTools.Tests/Policy/PolicySchemaTests.cs) use `Corvus.Text.Json.Validator` only in `DevTools.Tests`. The build copies the four input schemas and one result schema (Draft 2020-12) next to the test assembly. Compilation of the schemas uses the embedded dialect and local fragments with file and HTTP resolution disabled and format assertions enabled. A checkout cannot supply another schema.

Each case validates the same document content with the schema and the production reader, checking both against explicit expected outcomes. Structural errors must fail both checks. A validly spelled but undeclared project or module passes structural validation and fails catalog binding. Duplicate properties, byte limits, file ownership and expiration remain reader or authority checks, not claims about the schema evaluator. The repository trial independently checks the private direct reference and its [four-package closure](../../THIRD-PARTY-NOTICES.md#schema-validation-in-devtoolstests-only). Neither native fixture, production library nor the laboratory can acquire these packages.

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
