# Quick Reference — Engineering Invariants

Use this page to find the owner of a decision. It is not proof of enforcement. The controls below are design requirements until their implementation and test evidence exist.

| Before accepting… | Ask | Authority |
|---|---|---|
| A new command | Can malformed input reach another action? | [CLI contract](CLI_AND_ACCESSIBILITY.md) |
| A new capability | Can it be expressed by consumer data and existing profiles? | [Consumer qualification](CONSUMER_QUALIFICATION.md) |
| A changed test inventory | Who approved the removed or moved behavior? | [Governance](GOVERNANCE.md) |
| A new native reporting format | Can equal displays, skips and hidden failures be distinguished? | [Evidence contract](EVIDENCE_CONTRACT.md) |
| A graph change | Can a late discovery failure occur after an assertion starts? | [Execution and recovery](EXECUTION_AND_RECOVERY.md) |
| A retry or resume | Do we know the prior operation did not start or that only publication remains? | [Operations reference](OPERATIONS_REFERENCE.md) |
| A fast path | Can an advisory result ever authorize verified work? | [Verification and trust](../public/verification-and-trust.md) |
| A rich display | Can it change the exit, slow a child pipe or disclose raw data? | [Security model](SECURITY_MODEL.md) |
| A new package | Do its license, source, transitive closure and shipped assets match expectations? | [IP governance](IP_GOVERNANCE.md) |
| A release | Can a separate repository use the artifact acquired through NuGet? | [Release checklist](RELEASE_CHECKLIST.md) |

**Routing rule:** a consumer requirement is not a test result; a result is not a CI authorization; CI success is not a release credential. Keep the authorities separate even when a single screen presents them together.

[Engineering handbook](index.md) · [Repository map](../../PROJECTS.md)
