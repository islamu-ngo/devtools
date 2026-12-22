# Execution and Recovery

**Selected design:** execute the admitted targets through Bullseye. Preserve evidence and resource ownership independently of a successful walk through the target graph.

## Local declaration audit

[LocalExecution](../../src/DevTools.Execution/Operations/LocalExecution.cs) requires local review of the entire selected row, its profile and effect. No CI hint may select workstation authority. Replace the former `auditHost` in external `host.json` with `executionHost`. Provide one absolute `store` outside both the checkout and policy tree, a `bubblewrapSha256` pin, a required `delegatedCgroup` boolean and both registration arrays. `checks` entries contain `id`, `configuration`, `profile` and `checkerSha256`; `builds` entries follow the [configured build profile](../public/configuration-reference.md#configured-build-profile). An unused array must be empty. Use the same private local store on every checkout sharing the resource budget. Provision the checker as `<checkerSha256>.dll` beside the host record, owner-only. Policy files are not command lines.

Provision `/usr/bin/bwrap` separately on the trusted worker. Require a reviewed root-owned binary on an immutable host image and nested namespace support. A launch without an explicit payload mount cannot enter `/audit`. The private release pipe is inherited separately from stdin, stdout and stderr. After the launch record is durable, recheck policy, checker and launcher before sending the mount. The sealed payload contains the declaration snapshots, checker and tool-generated runtime configuration. The checker receives one argument `audit-v1`. Only exit 0 with exactly `audit-v1 pass` and LF can pass; an explicit failure response is `audit-v1 fail` and LF with nonzero exit. Never interpret a nonzero launcher exit as a checker verdict.

The lease is a nonblocking exclusive lock on the private store directory. Memory admission uses physical headroom and the tightest visible ancestor `memory.max` less `memory.current`. Reserve 64 MiB free storage before dispatch. A delegated profile needs its own child cgroup; never retire a shared group. The ordinary worker uses a private PID namespace and a supervisor responsible for its init process. A host slot that must precede SDK startup is a separate prerequisite.

Each run reserves a fresh directory. Install `intent.json`, `launch.json`, `receipt.json`, then `seal.json` by flushing a private new file, moving without overwrite and syncing the parent directory. Only a complete closure permits a seal. Unexpected or unsealed prior records block dispatch; do not remove or retry them automatically. `delivery-failed.json` is a separate transport note, not a different result. These are private local consistency records, not signed attestations.

Before publishing a seal and when reconciling prior runs, [RunStore](../../src/DevTools.Execution/Journal/RunStore.cs) checks the record set and hashes, then reconstructs the [settlement decision](../../src/DevTools.Core/Execution/Settlement.cs). The private receipt must record the owner's `completion` observation separately from the child exit, signal, reply, containment and both stream closures. For example, a checker can reply successfully while shutting down after cancellation. That receipt must say `Cancelled`, not `Passed`. Missing or unknown observations, conflicting replies or a different outcome block the next dispatch. `Busy` and `Unavailable` are admission results; `Unresolved` cannot be sealed.

## Configured builds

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

These are dependencies, not a fixed number of steps. A single compatible build may serve multiple batches. One new project can change every later operation index without changing what “finished” means. Use semantic operation keys bound to the admitted plan. The consumer's serial policy takes precedence over available CPU count.

Make every execution depend on the same successful reconciliation. A callback that records a mismatch but returns ordinary success must not release successors. Observe both launch and body markers independently. Discovery itself may run setup code, so it requires admission even when assertions never start. `compare membership` ends before assertion dispatch; static preview never enters this graph.

**Failure witness:** in an Event experiment, three cases ran before a later project's discovery mismatch was detected. Requiring all selected discoveries before the first assertion reduced that to zero. A private test fixture should independently observe actual body entry, not simply read the scheduler's own status.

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
