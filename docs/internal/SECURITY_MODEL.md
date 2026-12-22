# Security Model & Trust Boundaries

**Status:** design requirements and review questions. Report a suspected vulnerability through [SECURITY.md](../../SECURITY.md), not in this public handbook.

## Assets and authority

Protect consumer inputs, tool identity, process ownership, resource leases, sensitive diagnostics, reviewed obligations and the credibility of published results. A repository's source is not automatically trusted merely because it can be checked out. A local verdict is not a credential.

| Boundary | Risk | Required control | Independent check |
|---|---|---|---|
| Tool resolution | A nested manifest or global command resolves a different binary | Resolve from a trusted root and check actual package identity | Clean consumer with a competing command present |
| Policy | A change removes the requirement and its test together | Compare against a separately trusted prior revision and reviewer | Candidate is internally consistent but loses a required denial |
| Evaluation | Build imports or discovery execute code before tests | Separate static inspection from admitted evaluation; isolate untrusted input | Preview does not launch a test host or evaluate an unauthorized task |
| Process | A child survives cancellation or loses its observer | Durable launch intent, owner identity and bounded shutdown | Kill the observer in a private fixture and retain the child witness |
| Files | A result path points outside the current run or at an earlier artifact | Private, owned location and exact run/operation identity | Wrong-generation and redirected-path controls |
| Terminal | Child output becomes markup, a workflow instruction or private disclosure | Sanitize and bound each channel independently | Synthetic control sequences cannot change a result or trigger an action |
| CI | Untrusted branch input reaches a secret-bearing job | Separate unprivileged work from protected policy, publication and credentials | Fork or changed manifest cannot select a privileged operation |
| Archive | A different package is published from the one reviewed | Bind identity to the distributed artifact and authorized publisher | Inspect installation from the actual source, not a source-tree DLL |
| Local handoff | The package and adjacent checksum are replaced together | Keep the consumer's approved file identities outside the movable folder and the producer's write authority | Refuse before restore when independent approval is missing or differs; detect a change limited to the consumer copy |

## Local audit host

The [audit boundary](EXECUTION_AND_RECOVERY.md#local-declaration-audit) trusts an independently provisioned Linux worker, not a checker selected by the repository. The administrator owns the runtime image, immutable system directories, reviewed Bubblewrap digest, shared private store, and the decision to delegate a cgroup. The worker must not place credentials or private checkouts in the system or runtime mounts. Do not mix tenants or untrusted writers under the same user. A local host record does not establish protected CI authority.

The worker supplies network, PID and mount isolation. The launcher only receives the read-only payload after the policy generation and checker bytes are revalidated. An incomplete journal or lost owner requires investigation, not another launch. The [custody controls](../../tests/DevTools.Tests/Custody/CustodyTests.cs) establish behavior for a synthetic checker, not support for a real consumer or every cgroup arrangement.

## Local SDK build host

The same lease and journal govern the [configured build](EXECUTION_AND_RECOVERY.md#configured-builds). The host owner must inspect the exact projects, locks, imports, helpers, linked inputs and SDK image before approving their hashes. A project can execute code during evaluation or restore. Approval is not automatic: refuse unbounded tasks or uncontrolled reads. The standalone build fixture is package-free. Do not expose a developer's package cache, credential providers, home or checkout to the build. Provision a dedicated trusted SDK tree with the required targeting packs.

For [membership comparison](EVIDENCE_CONTRACT.md#local-membership-comparison), the host separately pins the offline modular test producer. Supply a private copy of each approved archive, never credentials or a writable shared package cache. Discovery executes consumer initialization; it is not equivalent to static inspection. Keep runtime output read-only and settings independent of the consumer. Only authorize known producer behavior, not arbitrary modules merely because their names appear in a declaration.

Separate the immutable source mount from private writable artifacts. Reconcile all declared input bytes again, the effective SDK and properties, locked restore and runtime closure. Never treat a successful SDK exit or a familiar filename as the verdict. Bound result delivery and leave native output, sensitive paths, assembly bytes and recovery records inside the worker.

## Data minimization

Keep native reports, HTML, discovery data, screenshots and binary logs private by default. They may contain raw test arguments, identities, paths or source. Redact before formatting or exporting. Do not rely on a filename extension, a hash of a predictable value or a colorized console to protect personal information.

By default, the local tool should require no hosted account or export of per-developer results. Any optional collection needs an explicit purpose, recipient, consent model, retention limit and incident owner. Include child-tool telemetry and dependency queries in offline testing. Do not promise zero network activity on the basis of a configuration flag alone.

## Limits

A checksum detects a mismatch against a trusted expected value; it does not identify a trustworthy publisher by itself. A local receipt is not independent proof against a malicious machine owner. A fresh output directory cannot prevent arbitrary tasks from reading external inputs. State which boundary was actually controlled, and reject a stronger unsupported claim.

[Operations reference](OPERATIONS_REFERENCE.md) · [Release policy](RELEASE_POLICY.md) · [Offline guide](../public/offline-and-privacy.md)
