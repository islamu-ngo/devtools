# Execution and Recovery

**Selected design:** execute the admitted targets through Bullseye. Preserve evidence and resource ownership independently of a successful walk through the target graph.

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
