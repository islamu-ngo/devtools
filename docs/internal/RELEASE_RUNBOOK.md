# Release Runbook

**Current state:** preparation and incident guidance only. The repository has no configured publisher, production credentials or release command. This document does not authorize publication.

**Local-only milestone:** use sections 1 and 2 for the planned evaluation. Keep the tool archive, relative feed configuration, checksum list and instructions together. Compare all four files with the consumer's independent approval before restore. Exercise the relocated copy from an empty cache with the producer path inaccessible, then recheck the copy and original separately. Retain private observations outside the folder. Stop here for local work; section 4 applies if a problem arises. Sections 3 and 5 describe a future public release, not current tasks.

## 1. Establish custody

Identify the responsible maintainer, reviewed source revision, intended destination, package identity and evidence owner. Verify that the proposed build and publication environments are distinct where privileged credentials are involved. A package name alone is not proof of identity.

## 2. Rehearse the candidate

Use a private, isolated consumer with synthetic data. Exercise the actual packed tool and inspect the archive and dependencies. Include a representative operation, an incompatible request, a controlled mismatch and the expected non-interactive result. Ensure an unrelated existing tool pin remains unchanged.

Test any claimed offline path with known prerequisites and network access disabled. Deliberately omit a required artifact in a separate isolated control. Expect a clear refusal rather than an implicit download or weaker verification.

## 3. Verify distribution

Only the designated release owner may perform a separately approved publication. Preserve the original response and release identity. A timeout does not establish that the package was not accepted. Inspect the authoritative destination and reconcile the result before another action.

Acquire the published artifact in a clean consumer. Record the exact source, package, version, runtime, selected project SDK and operation result. Distinguish the digest of the candidate from that of the final distribution if signing or repository processing changes the bytes.

## 4. Respond to problems

| Observation | Response |
|---|---|
| Published artifact differs unexpectedly | Suspend adoption. Preserve both identities and investigate the chain of custody privately. |
| Installation resolves an unexpected command | Inspect manifest scope, feed selection, caches and global tools. Do not trust the apparent success. |
| An advertised combination cannot prove a required outcome | Narrow the support statement and identify affected consumers. A missing proof is not a clean pass. |
| False success or private data exposure | Follow [Security](../../SECURITY.md), establish the affected version range and tell owners what must be reassessed. |
| Known regression with a trusted prior release | Revert the consumer pin and corresponding approved inputs through review. Never override a security hold or resume an incompatible run. |

## 5. Close the release record

Publish the facts a consumer needs to reproduce adoption. List exact versions, supported operations and omissions. Record any affected artifacts and follow-up ownership. Hand evidence to the consuming team without modifying its policy or silently changing its pins.

[Checklist](RELEASE_CHECKLIST.md) · [Operations reference](OPERATIONS_REFERENCE.md) · [Consumer release lifecycle](../public/release-lifecycle.md)
