# Documentation Architecture & Dual-Track Parity

**ISLAMU DevTools** separates documentation into two intentional tracks so consumer maintainers and adopters get crisp, actionable guides while core contributors and AI agents get exhaustive technical specifications.

---

## 1. Track Boundaries

| Track | Path | Audience | Style Rules |
|---|---|---|---|
| **Public Documentation** | `docs/public/` | Consumer repo maintainers, CI authors, self-hosters, auditors | Plain GitHub-flavored Markdown, zero raw HTML, verified examples for published releases, no internal C# class names or build trivia. |
| **Internal Specifications** | `docs/internal/` | Core contributors, security reviewers, AI coding agents | Exhaustive invariants, threat models, ADRs, exact schemas, file/module boundaries, testing & self-release runbooks. |
| **Local Workbench** | `dev/` | Active developer & agent sessions | Tracked scaffolding (`README.md`, `active/README.md`, `backlog/README.md`, `_journal/README.md`, `report/README.md`); ephemeral plans (`dev/active/*`), backlogs (`dev/backlog/*`), and research reports (`dev/report/`) are gitignored. |

---

## 2. Twin Parity Matrix

Whenever a PR modifies any external surface below, **both** the Public Guide and its Internal Technical Anchor must be updated in the same PR:

| External Surface Changed | Public Guide (`docs/public/`) | Internal Anchor (`docs/internal/`) |
|---|---|---|
| Onboarding and package resolution | [Getting started](../public/getting-started.md) | [Release policy](RELEASE_POLICY.md) and [security model](SECURITY_MODEL.md) |
| Command options and output | [CLI reference](../public/cli-reference.md) | [CLI and accessibility](CLI_AND_ACCESSIBILITY.md) |
| Eligibility, labels and required cases | [Configuration reference](../public/configuration-reference.md) | [Consumer qualification](CONSUMER_QUALIFICATION.md) |
| Evidence acceptance | [Verification and trust](../public/verification-and-trust.md) | [Evidence contract](EVIDENCE_CONTRACT.md) and [testing](TESTING.md) |
| Interruption and refusal | [Troubleshooting](../public/troubleshooting.md) | [Execution and recovery](EXECUTION_AND_RECOVERY.md) |
| Data movement and offline setup | [Offline and privacy](../public/offline-and-privacy.md) | [Security model](SECURITY_MODEL.md) |
| Version support, release, withdrawal | [Release lifecycle](../public/release-lifecycle.md) and [changelog](../public/changelog/README.md) | [Release runbook](RELEASE_RUNBOOK.md) |

---

## 3. Resolving Disagreements

If public documentation, internal specifications, and source code disagree:
1. Determine whether the divergence is a **product bug** (code violated the intended invariant) or a **stale doc** (intentional behavior change left docs behind).
2. Never silently rewrite a security invariant to match buggy code.
3. Update code and both documentation tracks atomically once the authoritative behavior is confirmed.

## 4. Publication check

Read changed pages from a clean clone. Verify headings, relative links, filenames, example data and version labels. No shared page should require private reports. An unreleased example must be marked as a proposal. Update the [documentation hub](../README.md) and [index](index.md) when a route changes.
