# Quick Reference — Engineering Invariants

Use this page to find the owner of a decision. It is not proof of enforcement. The controls below are design requirements until their implementation and test evidence exist.

| Before accepting… | Ask | Authority |
|---|---|---|
| A new command | Can malformed input reach another action? | [CLI contract](CLI_AND_ACCESSIBILITY.md) |
| A new capability | Can it be expressed by consumer data and existing profiles? | [Consumer qualification](CONSUMER_QUALIFICATION.md) |
| A focused request | Did we keep every required owner without running unrelated cases from their modules? | [Mixed solution controls](CONSUMER_QUALIFICATION.md#mixed-solution-controls) |
| A preview | Could this path evaluate projects, probe a service or dispatch work? | [Inspection and execution](CLI_AND_ACCESSIBILITY.md#inspection-and-execution) |
| A platform claim | Which actual host, profile and artifact produced the observation? | [Support record](CONSUMER_QUALIFICATION.md#support-record) |
| A changed test inventory | Who approved the removed or moved behavior? | [Governance](GOVERNANCE.md) |
| A new native reporting format | Can equal displays, skips and hidden failures be distinguished? | [Evidence contract](EVIDENCE_CONTRACT.md) |
| A graph change | Can a late discovery failure occur after an assertion starts? | [Execution and recovery](EXECUTION_AND_RECOVERY.md) |
| A retry or resume | Do we know the prior operation did not start or that only publication remains? | [Operations reference](OPERATIONS_REFERENCE.md) |
| A fast path | Can an advisory result ever authorize verified work? | [Verification and trust](../public/verification-and-trust.md) |
| A rich display | Can it change the exit, slow a child pipe or disclose raw data? | [Security model](SECURITY_MODEL.md) |
| A new package | Do its license, source, transitive closure and shipped assets match expectations? | [IP governance](IP_GOVERNANCE.md) |
| A release | Can a separate repository use the artifact acquired through NuGet? | [Release checklist](RELEASE_CHECKLIST.md) |

**Routing rule:** a consumer requirement is not a test result; a result is not a CI authorization; CI success is not a release credential. Keep the authorities separate even when a single screen presents them together.

## Planned verification controls

All rows remain **planned** until their [required check](TESTING.md#required-repository-check), adverse control and hosted protection have independent evidence. A local rehearsal alone is not enforcement.

| ID | Invariant | Owner | Planned evidence |
|---|---|---|---|
| INV-DT-01 | Only a valid public request can authorize its declared effects. | Host | Request tests and installed command |
| INV-DT-02 | Consumer requirements cannot approve themselves or widen host permissions. | Consumer reviewer | Policy, membership and native contract |
| INV-DT-03 | Build observations belong to the exact admitted configuration and inputs. | SDK integration | Build and native contract |
| INV-DT-04 | No assertion starts before full discovery reconciliation; no missing or failed original is a verified pass. | Protocol reviewer | Producer fidelity, histories and verification |
| INV-DT-05 | Unknown work is never replayed and unowned resources are never retired. | Platform owner | Child custody, crash and recovery |
| INV-DT-06 | Purpose, strength and authority cannot be promoted by presentation or aggregation. | Assurance | Strength and native contract |
| INV-DT-07 | Only bounded safe projections leave private custody; every supported channel preserves meaning. | Privacy and accessibility | Safe delivery, canaries and accessibility walkthrough |
| INV-DT-08 | Only the authorized artifact can advance, independently of its own verdict. | Package custodian and consumer | Archive, original and relocated handoff checks |
| INV-DT-09 | A support or performance claim names the evidence, environment and exclusions it covers. | Steward | Support, host and outside qualification |
| INV-DT-10 | Required checks run serially without suppression, bypass or undocumented contract changes. | Maintainers | Repository contract, workflow lint and negative mutations |
| INV-DT-11 | Every view resolves the same declared intent; ambiguity, drift or loss of a mandatory obligation prevents dispatch. | Maintainers and consumer reviewer | Discovery, selection, shells, guided and installed results |

[Engineering handbook](index.md) · [Repository map](../../PROJECTS.md)
