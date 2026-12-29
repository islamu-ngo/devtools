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

Set both checker reply flags under `Passed` and separately under `InvalidResponse`. Both must block admission. A genuine empty reply with neither flag and `InvalidResponse` must allow a new request. Contrast normal high exits and matching signal exits with a mismatched signal and a stop signal. In [VerificationReceipts](../../tests/DevTools.Conformance/Verification/VerificationReceipts.cs), reseal a failed assertion with only its exit changed to `-1` or `256`. Neither may start new work.

### Configured build controls

The lab's project evaluation queries use a fresh private `-getResultOutputFile` per project. Read each complete result with the strict 4 MiB native JSON reader. Reject missing or redirected output, duplicate fields, nonzero exit or unexpected diagnostics. Do not truncate the compile inventory to fit the smaller diagnostic stream limit.

Provision the .NET 10 and 11 reference packs before disconnecting. Run [native](../../PROJECTS.md#native-contract) separately from the fast suite. The lab creates its own fixture locks from empty sources, supplies an independent registration and traces actual SDK launches through the built CLI. Require the exact inner framework and moniker, private output, linked resource, copied input and helper bytes. A stale conventional assembly and same-named sibling must remain unused. Change SDK and directory files independently. Check zero launch on input mismatch and a refusal despite compiler success for an escaped output or copied test configuration.

For each successful inner build, verify the run identity and all three sealed record hashes. Independently walk the evaluated target's runtime directory depth first, sorting siblings by ordinal name. For every file append its UTF-8 relative path, one zero byte and the raw SHA-256 of its contents. The lowercase SHA-256 of this sequence must match **both** the receipt's `outputBinding` and the live CLI's `outputDigest`. Do not use the product's binding code or publish paths, file contents or journal records.

After checking the seal, challenge the same comparison with in-memory copies. Remove each digest, substitute a different valid digest and use the other framework's digest. Change the reply alone, the receipt alone and both together. Even matching claims must fail when they disagree with the files.

[BuildTests](../../tests/DevTools.Tests/Builds/BuildTests.cs) use prepared observations and refusal-only requests, never recursive builds. Retain the distinct axes of shared owners, reject changed or redirected runtime files and require a build-only document with an output digest. A successful build does not prove discovery or assertions.

### Membership controls

[PublicationTrial](../../tests/DevTools.Conformance/Membership/PublicationTrial.cs) checks a missing UID in live discovery and in rehashed final discovery. Require exit `8` in both cases, with three starts live (two builds and discovery) and zero on reread. Change only group readability on each comparison publication and a retained assertion report; require zero new launches. The audit cases also challenge the captured declarations and delivery note without changing their bytes.

The same unconditional `native` step runs [ComparisonTrial](../../tests/DevTools.Conformance/Membership/ComparisonTrial.cs). Provision an independent reference with a prior denial and one owner. Compare two current owners with a matching local projection but no denial. Require both the lost and added edges, changes in omission, ambiguity and default, exact canonical bytes and zero body entries. Count builds and discoveries separately through the process trace. Reject a missing reference, unauthorized extra project and each independently modified sealed document without a launch.

[DiscoveryRecovery](../../tests/DevTools.Conformance/Membership/DiscoveryRecovery.cs) changes a synthetic journal record and recomputes its seal before each request. Require refusal for a missing build, a different owner's build **with that owner's correct digest**, a substituted runtime alone, a changed project under the original selection, and a sealed failed build. Verify the three record hashes before each challenge, exit `8` with `unresolved`, no new run directory and zero launches. Restore the original fixture bytes between challenges. These controls are separate from the three payload tamper refusals above.

The [prepared tests](../../tests/DevTools.Tests/Membership/MembershipTests.cs) exercise shared relationships, owner swaps, repeated or unsafe labels, unsupported native rows, the boundary at 32 MiB and the comparison-only result schema. Do not qualify a consumer on these synthetic observations.

### Suite evidence controls

Run the same unconditional `native` command. [SuiteTrial](../../tests/DevTools.Conformance/Suites/SuiteTrial.cs) observes process arguments and body files independently. Require two complete discoveries before the first assertion, one shared observation for two edges, one second-owner denial and no sentinel. Substitute a method in the final owner at the same count and require zero assertion processes and zero entries. In a separate fixture history the producer itself retries a failing assertion; require DevTools exit `5` even though the child exits `0`. No DevTools retry is permitted.

Challenge the journal three times, restoring the original bytes between controls. Substitute an excluded UID, promote a failed-first verdict, then replace the clean assertion's suite selection with a different reviewed generation's `selectionRef`. Keep the module selection unchanged. Recompute the altered record's seal entry and check all three record hashes before each request. Require exit `8`, reason `unresolved`, no new run directories and zero runtime launches in the independent process trace.

In a separate invocation, override a first-owner body error to a passing row. Verify the original body span still exposes the error and the second owner's assertion process never starts. [HistoryTests](../../tests/DevTools.Tests/Evidence/HistoryTests.cs) exercise original attempts, overrides, relationship swaps, generation reuse and incomplete evidence. [VerificationTests](../../tests/DevTools.Tests/Evidence/VerificationTests.cs) check the all-owner barrier and suite-only result contract. Do not combine incompatible synthetic histories to claim an observed real run.

### Capability verification controls

Keep the combined input-map and file mismatches. Separately, [MaterializedPeer](../../tests/DevTools.Conformance/Verification/MaterializedPeer.cs) supplies matching source and package bytes for each altered map in a stopped invocation. Verify the complete physical path set and file hashes before requesting admission. Otherwise an inventory mismatch could hide a missing peer check. For cancellation before publication, change the assembly identity separately from the trait keys and compare with a valid cancelled prefix.

The [admission fixture](../../tests/DevTools.Conformance/Verification/VerificationAdmission.cs) checks missing registration together with initial-only membership. Compare the blocked plan, scoped doctor and direct reply before provisioning the positive neighbour. [VerificationHistory](../../tests/DevTools.Conformance/Verification/VerificationHistory.cs) compares source and feed bytes to external registration and adds one pending sibling at a time beside the SDK pin, nested source and package archive. Require `8` with no new launch. Separately move only the final discovery finish past the first assertion start, verify the predecessor seal is still correct, and challenge the missing predecessor alone.

`history-first`, `history-pairing` and `history-override` own named reader subcases, including unrelated hook damage and a repeated primary trace with a wrong span. `verification-settlement` checks the outcome independently of each EOF and containment. `verification-pin` covers member substitution and approval drift; `static-boundary` owns the exact answer budget and exclusion pagination. Subcases are not additional independently discovered cases.

The second aggregate request also checks a valid predecessor history with distinct launcher PIDs and equal start ticks. Change only the last launch tick in the disposable prior invocation, recompute its seal, and restore both files afterward. A rule requiring strictly increasing ticks would reject this valid neighbour. In the reader, contrast a damaged timestamp on a linked exception event with a missing event and a mismatched session filter.

`Native contract` has [four mandatory serial commands](../../PROJECTS.md#native-contract) in the same worker. Each has its own bounded lifetime. Stop on the first failed command.

The native launch observers use `strace -f --seccomp-bpf` with `trace=execve` so unrelated SDK system calls need not stop the child. Keep the full process tree and private trace. Count actual runtime entries, not commands requested by the coordinator. Compare them with new run directories, body markers and the CLI result. A missing trace is not proof of zero starts. The broader static effects witness uses its own filters.

| Command | Evidence |
|---|---|
| `native` | Configured builds, membership, suites, prerequisite refusals and independent owner passes, journal and public result size limits |
| `native verification` | Malformed host registrations, comparison launch chronology, fresh reviewed membership, member and aggregate runs, execution pins, drift and cross-invocation history |
| `native interruptions` | Isolated cancellations, captured SDK policy, discovery mapping, missing inputs or prior originals, signals and deadline expiry |
| `native publications` | Private discovery and assertion files, delivery failures, receipt and payload collisions, malformed reports and damaged attempt traces |

The [verification trial](../../tests/DevTools.Conformance/Verification/VerificationTrial.cs) chooses an aggregate by its declared structure, then identifies the cross-owner member from the preview's edges and required configuration rows. A member must not borrow the aggregate's pin. Independently match each selected scenario and configured owner to the private journal, native starts and body markers. Expect two observations for the focused request and three for the aggregate, including both denials and a shared test that entered once. The sentinel must never enter.

Run the same aggregate twice. Even when selection references and discovery bytes agree, replacing a discovery link with its counterpart from another invocation must fail. Reseal the substituted record and challenge a frozen peer separately. Both require an unresolved result with zero subsequent starts. Change only the approved generation after a preview and require a drift refusal before any child. Change the last owner's method at equal count and require zero assertions after discovery.

Keep the combined cross-invocation challenges. [VerificationProvenance](../../tests/DevTools.Conformance/Verification/VerificationProvenance.cs) also removes the earlier consumer and later successor from a disposable history, verifies that the two intact prefixes permit comparison, then substitutes the earlier, unused discovery set. The native and runtime digests agree and every donor discovery precedes the retained assertion. In the cancelled prefix, independently rehash every parent record after changing the selected row or disconnecting a member.

[DamagedPublication](../../tests/DevTools.Conformance/Verification/DamagedPublication.cs) retains the untouched synthetic producer report outside the results directory and publishes a copy with one damaged hook. Require `5` with unknown settlement for an independently attributable override or failed retry, but `8` for an ambiguous override body. [VerificationDelivery](../../tests/DevTools.Conformance/Verification/VerificationDelivery.cs) directs verifier output to `/dev/full` after a clean assertion, an original failure and incomplete evidence from an extra artifact. Require delivery exit `11`, an unchanged original and matching seal, and exactly one separate note for the affected assertion.

Remove or substitute the clean original without altering its sealed copy. Separately, with the extra result file still present, promote only the decision, transport flag and outcome and rehash the receipt. Expect `8` without a new launch for each contradiction. Restore the truthful incomplete receipt and require a fresh comparison to complete with four starts.

In the stopped discovery prefix, switch all three authorizations to an internally consistent multi-row `test`, contradict a leaf's owner profile, or change just the aggregate profile's case. Separately commit an impossible default on the last build, with and without a matching extra field. Each contradiction must stop execution before launch. The restored prefix must still permit comparison.

Use two successful comparisons with identical inputs and different build runs. Add a result beside the first discovery, then restore the empty directory. Separately rebind the later discovery to the first build and refresh the intent seal. Neither contradiction may permit another runtime start.

After the first owner fails, replace the unstarted peer's discovery with a same-count native method substitution. Separately change its claim or add a secondary scenario. Rehash the payload, receipt and sole consuming freeze, including both seals. Require `8` and zero launches for each, while the original failed history and a drift-only prefix remain admissible. In the reader, vary the exception type on the body, event and passing result without changing the passing case. Contrast named cancellation, conflicting types, an intact assertion and a prior independently failed attempt.

Withhold the last comparison discovery. Give the last build a case alias of its peer's project, profile or framework, one at a time. Recompute the module selection and intent seal. Separately substitute a different valid digest for the sandbox and reseal only the changed intent. Each contradiction must produce `8` with no starts. Both the original prefix and a distinct profile must permit a new comparison.

In the reader, remove the last status slot after a first assertion error and a final cancellation. Then test a cancellation followed by an overridden cancellation with extra unreadable padding. In both trace orientations, require failure only in the first case and no settlement in either. Contrast intact histories and a final assertion after cancellation. Repeat an unrelated diagnostic key on a session, case, body or exception event, varying value order. Require the publication identity to survive, but never a seal.

Repeat the truncated cancellation with a missing final body, missing body ID, wrong parent, competing body or colliding hook. The final case still identifies the cancelled retry. Check these against a competing final case, with and without the final status, and a cancellation instead of the earlier assertion. None may seal.

Give two distinct retry cases the same position in both primary layouts. Contrast a direct failure with an assertion error, including a missing earlier body or event. Only the direct failure survives the collision. In the publication lane, use one owner and a cancelled final comparison without publications. Require a fresh initial comparison (`3`, two launches), then reseal just the discovery intent with a different valid occurrence key. Require `8` with zero launches.

For the same cancellation, add an unused profile to the captured catalog. Recompute the declaration generation, both module selections and both intent seals. This must admit a fresh comparison. Assign the unused profile to a verification obligation without adding its build, or add a project input without a project declaration. Each must block dispatch.

With two owners, cancel the last discovery without publication. The intact history must admit a fresh initial comparison (`3`, four launches). Change the earlier owner's profile or configuration in its build and discovery together, refreshing both selections and seals. Separately omit or duplicate the preceding discovery in the last intent, or substitute one of its native and runtime digests. Require `8` and zero launches for each.

In `native verification`, rehash a wrong proposal reference, an unknown change schema, a conflicting current claim and a method substitution in each owner. For method substitutions, update both documents consistently. Refuse each with `8` and zero starts. Put the final discovery on its source build's tick while leaving the intervening discovery later. This must fail even though the source precedes or ties its own discovery. Putting both discoveries on the last build's tick with distinct launchers must succeed. Contrast an empty account file with a same-length substitution.

In `native publications`, remove only the final discovery's UID. Update its receipt's `nativeDigest` and reseal it. Require `8` with zero starts, then repeat the same reformatting and digest update with the UID intact and require a fresh initial comparison.

In `native`, cross only the selection references of two package-free framework builds. In the custody cases, substitute another audit selection or change the checker runtime configuration after failed delivery. Require refusal before dispatch. Compare clean and overridden passing rows with null, empty and malformed attempt histories: neither may settle, but the uniquely bound body failure must survive.

[Reseal the negative fixtures](../../tests/DevTools.Conformance/Verification/VerificationChallenges.cs) one contradiction at a time. Promote a member using the aggregate's actual commitment while retaining the member's obligations. Substitute a configured module, change an unstarted peer's discovery bytes and receipt digest together, or change only that peer's assembly identity. Remove a failed assertion's receipt binding while retaining its original file. Each must produce exit `8` without a new runtime entry.

Also exchange whole assertion parents between repeated runs, cross the configured selection throughout an owner chain, substitute an undefined completion, and truncate a failed publication's receipt window. Recompute every affected seal. On successful requests check local authority, purpose, strength, scope, both generations, exact selection, outcome, settlement, required IDs, observation counts and started batches against the preview.

[Hold Alpha at a body marker](../../tests/DevTools.Conformance/Verification/VerificationInterruption.cs) in two separate requests. Signal the first CLI and require cancellation, no companion and settled custody. In the second, independently match Beta's evaluated runtime digest, change that private runtime and release Alpha. Inspect the original passing Alpha report independently. Require drift, both stream closures, containment and no Beta assertion. Neither result authorizes a retry.

Reseal a discovery created after its own finish, an earlier batch that timed out despite clean test rows, and a complete owner chain whose project is absent from its input map. Require exit `8` and zero runtime entries for each. Check a one-way transfer separately: a later Beta cannot use an unconsumed discovery from a cancelled invocation with identical inputs.

Also place the last build finish inside the first discovery. Repair every affected successor's seal reference for each semantic challenge. Otherwise a stale digest can hide the intended discrepancy. Signal the CLI on the first host-policy read after releasing the last held body; require cancellation despite clean original rows. Verify that late drift in plain mode names completed discoveries and zero released batches.

On the executable fixture, retain the exact host and declarations while renewing only approval. Require a changed policy generation, a changed preview reference and zero traced runtime entries for the old pin. Independently trace each rejected target switch. Check the `--fast` prerequisite in inventory and completion, and verify a valid execution document and missing-field refusals against the schema.

The [admission controls](../../tests/DevTools.Conformance/Verification/VerificationAdmission.cs) omit Beta's verification approval, build approval and host build registration separately. Require doctor and preview to identify the blocked configuration. Require both plain and machine execution refusals to name it and start nothing, then verify Alpha independently. Compare direct selection errors to the independent preview vectors. Challenge the build/discovery boundary on the drift-only history as well as a complete one. Signal during the first assertion's freeze check: expect exit `7`, four sealed operations and no assertion intent. Keep this control last so a stranded run is never replayed.

Substitute Alpha's runtime digest into both Beta's build receipt and discovery intent, reseal both and leave the assertion freeze intact. Require exit `8` with no starts. In the reader, check malformed groups in both orders, a failed attempt followed by an unknown status and inconsistent session counts. In a separate store, have Alpha publish malformed JSON content instead of a valid companion. Require unknown settlement, no seal and no new runtime launch on later admission. Keep cancellation with no publication as the positive control for settled custody.

Use isolated stores for each interruption. Move a declared input while the failing body waits, obstruct receipt publication, then obstruct original payload publication instead. All three require exit `5`, a real failed report, the original parent scope and one released assertion batch. Only the first may seal. Never run another request on an obstructed store.

Keep the registration but change Beta's executable to a library. Require a named `unsupported-build` refusal while Alpha remains usable. Separately copy Alpha's launcher incarnation into Beta's record, retain Beta's run ID and repair its seal. Require `8` without a launch. Exercise missing and duplicate tags on a real-shaped failed-first retry and contradictory counters at both summary levels.

Give the selected builds conflicting registered digests for a shared input. Require a named refusal before opening that input; Alpha alone must remain usable. Add a nested SDK pin or response file to both Beta intents, repair both seals and require `8` with no launches.

Reseal case aliases both within one input map and between owners. Require `8` with zero starts, even if both digests agree. Exchange retry indices on a cancellation followed by a pass and require incomplete evidence, not an assertion failure.

Give the [cancelled discovery prefix](../../tests/DevTools.Conformance/Verification/VerificationPrefix.cs) two builds of projects in one solution. Change only the second build's solution spelling and recompute its module reference and seal. Separately put that spelling on the aggregate row and refresh the parent commitment and all affected seals. Require `8` and zero starts in each case. Require a successful fresh comparison when the aggregate uses the exact spelling and again with the original solution-free aggregate after cancellation without publication.

Measure a blocked aggregate at exactly 256 KiB including LF, then add a single ASCII byte. Require a bounded refusal for the larger result. In an approved fixture, require zero new runtime entries for an oversized verification. Exercise a near-limit private intent and then grow the escaped input map beyond 1 MiB while every source document still fits. Require no new run directory or launch.

Follow the oversized refusal's suggested inspection through the final cursor. Compare each zero-based exclusion offset, the total and the concatenated IDs with the declaration. Remove only local membership on an approved non-initial host and require blocked doctor and preview without launches. Exercise an independently linked assertion error with missing primary identifiers and a contradictory single cancellation case.

Exercise the same failed-first retry with each attempt as the primary trace. Both must bind and preserve the failure. Exchange only the retry indices and require the binding to fail. Distinguish an earlier cancellation exception from an assertion exception under the same terminal pass. Duplicate retry tags on a single overridden case must invalidate settlement without hiding the linked body failure.

Use the real `SuiteTrial` application exception as a positive override control. Compare it with the same exception on an explicit `error` row, which is not an assertion. Vary only the exception names on an overridden pass to distinguish application errors from operation cancellation, task cancellation and timeout.

On an overridden pass, declare one retry but omit the attempt history. Require incomplete evidence without a seal whether the case index is absent, zero or one. A terminal failure must remain observable without that history.

In [RetryEvidence](../../tests/DevTools.Tests/Evidence/RetryEvidence.cs), put one unreadable slot before and after the only pass and repeat the primary trace. Changing only the primary span must distinguish a proven override from incomplete evidence. A lone contradictory slot must not turn a cancellation into an assertion. Conversely, an indexed assertion on a genuine retry must survive a broken primary span and damage to either the retry count or the later status.

Keep the terminal assertion and failing primary pair intact, then add a single `error` slot. Missing, null, blank and numeric exception types must preserve the failure without a seal. Contrast an explicit cancellation. Also check that an unreadable type cannot establish a terminal assertion or an indexed retry failure.

For a failed first attempt followed by an `error`, vary the primary trace without changing attempt order. Match the terminal and final indexed exception names, then change or omit just one name. Include different non-assertion exceptions. The first failure must survive every variation; only the matching pairs can bind.

The `audit-intent` control also interrupts a launch-record flush after attachment. A private directory stands in for the delegated group inside a separate mount namespace. Observe the attempted cleanup of that group, no signal to another group, no checker entry and no seal. This verifies exceptional control flow, not writable kernel cgroup delegation.

Exercise an omitted host SDK input separately from an absent build row. Only the latter changes the declaration generation: check that an independent focus refuses stale membership before restoring the row. Remove a later attempt status, exchange valid retry indices, substitute an unsupported case status and set a body duration negative. Reseal a stopped discovery as never released without removing its payload. In a separate store, [signal the synthetic launcher](../../tests/DevTools.Conformance/Verification/VerificationSignal.cs) after checking its identity and published failure. Require `5`, one released batch, no successor, unknown settlement and no seal. Do not repeat the operation.

Let the invocation deadline expire without a caller signal: require `8` and `timed-out`. Cancel a blocked launcher before release: require five starts but zero assertion batches. Move Alpha's sealed report while Beta waits in its body: require `8`, unknown settlement and no authority despite both test processes finishing cleanly.

In another isolated store, signal the caller on publication of the first discovery after both builds. Require exit `7`, three sealed operations, a cancelled discovery bound to the exact published bytes, no authority and no assertion intent or body.

Then [substitute the first owner for the second](../../tests/DevTools.Conformance/Verification/VerificationPrefix.cs) while retaining the second configuration ID. Recompute the module selection and intent digest. Require exit `8` without a new launch even though no assertion freeze exists.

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
