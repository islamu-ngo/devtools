# Execution and Recovery

**Selected design:** execute the admitted targets through Bullseye. Preserve evidence and resource ownership independently of a successful walk through the target graph.

## Local declaration audit

[LocalExecution](../../src/DevTools.Execution/Operations/LocalExecution.cs) requires local review of the entire selected row, its profile and effect. No CI hint may select workstation authority. Replace the former `auditHost` in external `host.json` with `executionHost`. Provide one absolute `store` outside both the checkout and policy tree, a `bubblewrapSha256` pin, a required `delegatedCgroup` boolean and both registration arrays. `checks` entries contain `id`, `configuration`, `profile` and `checkerSha256`; `builds` entries follow the [configured build profile](../public/configuration-reference.md#configured-build-profile). An unused array must be empty. Use the same private local store on every checkout sharing the resource budget. Provision the checker as `<checkerSha256>.dll` beside the host record, owner-only. Policy files are not command lines.

Provision `/usr/bin/bwrap` separately on the trusted worker. Require a reviewed root-owned binary on an immutable host image and nested namespace support. A launch without an explicit payload mount cannot enter `/audit`. The private release pipe is inherited separately from stdin, stdout and stderr. After the launch record is durable, recheck policy, checker and launcher before sending the mount. The sealed payload contains the declaration snapshots, checker and tool-generated runtime configuration. The checker receives one argument `audit-v1`. Only exit 0 with exactly `audit-v1 pass` and LF can pass; an explicit failure response is `audit-v1 fail` and LF with nonzero exit. Never interpret a nonzero launcher exit as a checker verdict.

The lease is a nonblocking exclusive lock on the private store directory. Memory admission uses physical headroom and the tightest visible ancestor `memory.max` less `memory.current`. Reserve 64 MiB free storage before dispatch. A delegated profile needs its own child cgroup; never retire a shared group. The ordinary worker uses a private PID namespace and a supervisor responsible for its init process. A host slot that must precede SDK startup is a separate prerequisite.

Serialize the complete private intent before reserving its directory. The 1 MiB reader bound applies to encoded bytes, including escaped paths, labels and the selection transcript, even if each declaration fits separately. Write and hash those same bytes. An oversized first intent is unavailable (`3`, no run); a later refusal cannot erase or replay earlier work.

Each run reserves a fresh directory. Install `intent.json`, `launch.json`, `receipt.json`, then `seal.json` by flushing a private new file, moving without overwrite and syncing the parent directory. Only a complete closure permits a seal. Unexpected or unsealed prior records block dispatch; do not remove or retry them automatically. `delivery-failed.json` is a separate transport note, not a different result. These are private local consistency records, not signed attestations.

[RunInventory](../../src/DevTools.Execution/Journal/RunInventory.cs) checks `payload/` against the operation and its receipt. A build has a source directory; discovery and assertions have isolated settings. Each also has the sandbox account file. Audit uses its captured declarations and checker instead. Only the recorded outputs may accompany these inputs. Even a `.pending` copy beside the correct final file blocks dispatch.

Check the generated worker account and checker runtime configuration byte for byte. Audits, standalone builds and the last comparison discovery retain `repository.json` and `requirements.json` privately. Resolve the exact configuration, subject, profile and axes against those bytes and the recorded generation. Compare the resulting selection reference, declared effects and build boundary. A standalone library or runtime-specific build is not a portable discovery executable. The build child sees only `source/`, never the journal copies of the declarations.

Every comparison intent binds its invocation, owner count and local and reference digests. Bootstrap has neither digest. Before launching the last discovery, capture the earlier discovery runs and their native and runtime digests in configuration order. Check that chain against the retained declarations even if the last discovery never publishes.

The [declared module list](../../src/DevTools.Execution/Membership/DeclaredModule.cs) is shared by live selection and comparison recovery. Account for all project inputs. A comparison needs a build for every test project and every configured owner named by an obligation. A focused verification instead needs its exact selected owners. Only live admission can check the current host boundary and grant permission to run.

When the last discovery publishes, retain the reviewed membership bytes as `reference.json` if present. Reconstruct the proposal and change report from the earlier discoveries and the final owner's own rows. Never consult the current checkout for historical bindings. Reject older histories missing these bindings.

Require the effective user to own every journal record, delivery note, captured input, nested input directory and publication. Reject group or other access to private records even if every digest matches. Verify each file through the same open descriptor used to read its bytes or compute its digest. These checks do not turn untrusted child scratch files into journal records. For assertions, compare the retained producer report under `scratch/results` with its private publication and recheck the result inventory before accepting a clean transport claim.

`build.inputs` and the required `build.packages` map bind the exact files and their SHA-256 digests. A standalone package-free build records `{}` for packages. A discovery build records every approved archive by filename. The `.feed` directory under `source` is reserved for these archives, not consumer inputs. Derive every permissible directory from the maps, open each component without following links and compare the file bytes. Generated SDK outputs and child scratch do not expand this inventory. Earlier records missing the map fail closed without migration or replay.

[RunStore](../../src/DevTools.Execution/Journal/RunStore.cs) owns durable writes. [JournalReader](../../src/DevTools.Execution/Journal/JournalReader.cs) checks the record set and hashes before sealing, on later admission and before a delivery note. Only a published run can have a seal and a subsequent delivery note. [VerifiedHistory](../../src/DevTools.Execution/Journal/VerifiedHistory.cs) checks the source, frozen peers and predecessor relationships. The private receipt records `completion` separately from exit, signal, reply, containment and both stream closures. Translate `acceptedReply` and `failedReply` to one checker reply; reject both set. The same [settlement decision](../../src/DevTools.Core/Execution/Settlement.cs) governs live and recorded facts. A checker replying successfully during caller cancellation must still record `Cancelled`. `Busy` and `Unavailable` are admission results; `Unresolved` cannot be sealed.

Before applying outcome precedence, [RunReceipt](../../src/DevTools.Execution/Journal/RunReceipt.cs) checks the Linux x64 launcher facts. A normal exit can be any value from 0 to 255. Never infer a signal from a high exit. When the launcher reports a signal, require a terminating signal and its matching `ProcessExitStatus` exit (`128` plus the native signal number). For example, `143` with `SIGTERM` and `143` without a signal are both possible; `143` with `SIGINT` is not. A stop is not an exit.

## Configured builds

Validate the captured `global.json` against `build.consumerSdk` even for a stopped build with no peers. Live capture and recovery use the same SDK rule: exact version, `rollForward: disable` and no `paths`. Recovery checks the digest and parses the same privately read bytes. Matching a digest alone cannot establish that the policy selected the recorded SDK.

The checker runs as namespace init. The SDK instead needs a separate init to supervise compiler descendants and a synthetic local account for NuGet. [LinuxSandbox](../../src/DevTools.Execution/Custody/LinuxSandbox.cs) supplies one mapped account outside the payload, not the host account database. Neither route receives a checkout mount, user credentials or network access. The build receives the separately provisioned SDK root read-only. Expose only trusted system and SDK trees on this worker.

`intent.json` binds the selected project, solution key, profile, framework alias, effective moniker, runtime, tool runtime, consumer SDK, working directory and input digests before dispatch. `scratch/evaluation.json` is private SDK output; a successful process with missing or inconsistent output cannot report `built`. The receipt binds the runtime directory digest. Do not execute files out of scratch on the strength of a historical build receipt. Inspection and continuation of old private formats are not supported.

## Before the first assertion

Resolve the complete [selected claim](CONSUMER_QUALIFICATION.md#mixed-solution-controls) first. Ask the SDK for the admitted configured roots and their effective dependencies, not every project in the solution. A linked asset, generator or helper may affect output without supplying a single test. Bind those inputs and outputs; do not infer test ownership from an executable file or a directory name.

```text
admit configured roots and resource profile
  └─ build all required roots and validate outputs
       └─ discover all required batches
            └─ compare the entire reviewed selection
                 └─ freeze the accepted bindings
                      └─ admit each execution against the freeze
```

The [invocation graph](../../src/DevTools.Execution/Operations/ExecutionGraph.cs) gives Bullseye explicit dependencies. The first discovery waits for the last serial build. Each later discovery depends on its own build and the preceding discovery. The freeze depends on every discovery. Each assertion depends on the freeze and, after the first batch, the preceding assertion. One configured owner can satisfy several obligations without repeating work. The target names bind the phase, parent selection or comparison purpose, and configured module selection rather than a list position.

Make every execution depend on the same successful reconciliation. A callback that records a mismatch but returns ordinary success must not release successors. Observe both launch and body markers independently. Discovery itself may run setup code, so it requires admission even when assertions never start. `compare membership` ends before assertion dispatch; static preview never enters this graph.

The [module coordinator](../../src/DevTools.Execution/Membership/ModuleRun.cs) builds every required owner, discovers every batch, and compares all rows before materializing any assertion command. Under one lease it assigns a fresh parent invocation, even if a previous request had the same selection reference. The first durable assertion intent binds all discovery runs, including those for later owners. Each discovery already binds the source build, assembly, runtime digest, trait mapping and authorized labels. Check every peer against that invocation, not merely the next module. The [evidence contract](EVIDENCE_CONTRACT.md#admitted-suite-evidence) distinguishes parent selection, module selection and invocation. A missing prior record or unresolved cleanup never grants a second attempt.

One invocation cannot span a reboot. [InvocationHistory](../../src/DevTools.Execution/Journal/InvocationHistory.cs) checks the boot ID and nondecreasing launcher start ticks in build, discovery and assertion order, both for the active freeze and for stopped histories. Even without a parent selection, a comparison discovery must follow its own build on the same boot. Distinct processes can start in the same tick. The same boot, PID and start tick cannot identify two launches. Independent invocations need not share a boot.

Record only the trait keys in a discovery mapping. Derive their validity from the keys even when cancellation left no publication. A serialized `isValid` property is an unknown field, not evidence.

Before the first build, `authorization.reviewedBindings` commits to the reviewed member rows of every selected owner, including rows outside the requested assertions. It is the SHA-256 of the compact canonical `members` array for those owners, without a trailing newline. All operations in that invocation must agree. A discovery-only prefix can record drift. Once an assertion references the freeze, reconstruct the array from **all** peer discoveries and compare it to the commitment, even if an earlier failure prevented later batches from starting. No current checkout or fresh discovery substitutes for those records.

Each build can supply only one discovery, including for comparison. Each discovery can supply only one assertion batch. Referencing all peers in a freeze does not consume them. Discovery publishes through stdout: check the empty `scratch/results` directory live, before sealing and when reading a published discovery. An extra entry contradicts that publication. Do not require the directory if cancellation prevented publication.

**Failure witness:** in an Event experiment, three cases ran before a later project's discovery mismatch was detected. Requiring all selected discoveries before the first assertion reduced that to zero. A private test fixture should independently observe actual body entry, not simply read the scheduler's own status.

Recheck the sealed peer discoveries and all preceding assertion reports before creating an assertion run and again before releasing the blocked launcher. The same full-set check applies at settlement and on later admission. Never publish an aggregate pass from accumulated counts if an earlier original disappeared. A failed containment check prevents sealing even when the child has exited and both streams closed. If the bound original already establishes failure, keep that failure and report unknown settlement separately. Do not convert an unsealed receipt into permission to continue.

Check caller cancellation and the invocation deadline again after validation, before writing intent. A signal observed there must not leave a new run directory. Reconcile the serial prefix for each authorized invocation even if drift or cancellation stopped it before the first assertion. Each configured owner may appear only once in that invocation's build phase. Build keys must be distinct from each other and from every suite or verification row in the parent selection, including case aliases. Check the original commitment, not a newer checkout. No discovery may overlap any build, and no operation may follow a failed predecessor.

If discovery already published its output when the final review is interrupted, keep the exact private digest and discovery receipt. Require a released payload, exit zero without a launcher signal, closed streams and confirmed containment. The seal records the interruption, not success. Only `DiscoveryInspected` with `Passed` can contribute to an assertion freeze.

Use the linked cancellation token to stop the child, not to infer the cause. Track the caller signal, overall deadline and child deadline separately. A final input review that loses a required file records `ReviewLost`; it cannot erase a bound assertion failure. Determine the original outcome from the captured bytes **before** publishing either the payload or the receipt. Failure at either write leaves the parent request and actual released batches in the public result. Only the settled journal decision may authorize a seal; an observed failure alone cannot.

Count the sandbox launcher in `operationsStarted` even if cancellation closes the mount pipe without releasing a payload. Count an assertion in `assertionBatches` only when the launcher receives the release instructions. A sealed `payloadReleased: false` requires caller cancellation or deadline expiry and no output binding. Launcher start, release and test body entry are distinct observations.

The dispatch owns its exclusively created child cgroup until retirement. If setup, launch recording or pre-release validation fails, still attempt cleanup. Never signal a populated group without confirmed attachment, retry a failed retirement, or let exceptional cleanup seal an unresolved operation.

After an assertion release, inspect the original publication when exit and both pipe closures are confirmed, even if a signal ended the launcher. An independently bound failure still yields exit `5`; a signalled publication cannot settle. This differs from a caller cancellation that stopped the launcher before any publication.

## Process custody

| Moment | Required observation |
|---|---|
| Admission | A single eligible owner, effective limits, permitted effects and a private run location. Resolve contention before launch. |
| Before dispatch | A durable start intent tied to the exact operation, inputs and generation. |
| After dispatch | Child identity and ownership, including a trustworthy exit for short-lived children. A PID alone can be reused. |
| Execution | Concurrent drainage of stdout and stderr. Bound retained data independently from the renderer. Preserve errors and incomplete observations. |
| Cancellation | Stop admitting successors. Request controlled shutdown and reconcile any descendants and external resources still owned. |
| Settlement | Confirm process and stream completion, reconcile expected outputs, verify inputs, preserve failure facts and establish cleanup status. |
| Publication | Expose a final result only when its required dependencies are satisfied. Retain the immutable observation even if delivery fails. |

A cleanup callback attached only to a successful final target cannot handle a prior failure. The invocation owner must still reconcile resources on errors and cancellation. After process loss a later inspector needs evidence of what happened, not an assumption that finalization ran.

## Recovery decisions

| Evidence after exclusive ownership is re-established | Decision |
|---|---|
| Prior child still active, or resource ownership uncertain | Inspect or return busy. No second launch. |
| Complete successful prefix, unchanged inputs and a never-started successor | Only that eligible successor may be admitted after checking generation and dependencies. |
| Durable start without a reliable final outcome | Interrupted or unknown. Do not automatically replay. |
| Known previous failure | Preserve the failure. A new run is a new decision, not a continuation of success. |
| All required observations sealed, final publication interrupted | Complete publication only. Do not rebuild or retest. |
| Extra receipt, unknown generation, changed binary or stale pointer | Refuse continuation and preserve the original evidence. |
| Prior advisory run | Inspect as advisory history. No verified resume or promotion. |

Validate the **exact** expected receipt set, not just the presence of the files one hopes to find. Check the observed phase and generation again after acquiring ownership. An older reader must refuse unknown formats rather than guessing how an action should be resumed.

## Where the tool's guarantees stop

Local coordination prevents automatic repeat of uncertain work. It does not guarantee exactly-once completion after a machine failure. A service may have accepted an effect even if its response was lost. Transactional behavior, idempotency, tenant access and reconciliation of real business operations belong to the owning application or fixture.

The .NET host cannot itself enforce a lease that must exist before **any** SDK process starts. Such consumers need an already admitted environment or a trusted bootstrap boundary. Keep command policy and result interpretation out of that bootstrap.

[Evidence contract](EVIDENCE_CONTRACT.md) · [Operations reference](OPERATIONS_REFERENCE.md) · [Security model](SECURITY_MODEL.md)
