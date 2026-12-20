# Internal Engineering Documentation Index

Master sitemap of all internal technical specifications for **ISLAMU DevTools**. For consumer repository onboarding and adopter verification guides, see [`docs/public/README.md`](../public/README.md).

---

**Status:** pre-release. The [lab](TESTING.md) has a [bounded producer decision](adr/ADR-003-verification-evidence.md), not an installed-product qualification. No consumer support matrix entry or release procedure has been certified. Distinguish design from recorded observations throughout this handbook.

## Understand the project

| Guide | Question it owns |
|---|---|
| [Project context](PROJECT.md) | Why share tooling? What stays with each application? |
| [Getting started](GETTING_STARTED.md) | What can I do in this checkout without installing anything? |
| [Developer guide](DEVELOPER_GUIDE.md) | How does one request become a result? |
| [Quick reference](QUICK_REFERENCE.md) | What would make a proposed change unsafe or misleading? |
| [Architecture](ARCHITECTURE.md) | Where do the command host, target graph, native tools and evidence rules meet? |
| [Architecture decision records](adr/README.md) | What choices have been made, and why? |

## Design and test behavior

| Contract | Question it owns |
|---|---|
| [Evidence contract](EVIDENCE_CONTRACT.md) | What proves the intended rows actually ran? |
| [Execution and recovery](EXECUTION_AND_RECOVERY.md) | What may run after failure or interruption? |
| [CLI and accessibility](CLI_AND_ACCESSIBILITY.md) | How can three outputs communicate one result? |
| [Testing](TESTING.md) | Which independent controls expose a false success? |
| [Consumer qualification](CONSUMER_QUALIFICATION.md) | How does a profile earn support in a real repository? |
| [Operations reference](OPERATIONS_REFERENCE.md) | What should be recorded, retained or escalated? |

## Govern and distribute

| Guide | Question it owns |
|---|---|
| [Governance](GOVERNANCE.md) | Who accepts a requirement, an exception or a release? |
| [Security model](SECURITY_MODEL.md) | Which inputs are untrusted and what authority must remain separate? |
| [IP governance](IP_GOVERNANCE.md) | What may enter source and the distributed archive? |
| [Documentation architecture](DOCUMENTATION_ARCHITECTURE.md) | Which document changes when behavior changes? |
| [Release policy](RELEASE_POLICY.md) | What counts as a usable release? |
| [Release checklist](RELEASE_CHECKLIST.md) | Which evidence must the release owner inspect? |
| [Release runbook](RELEASE_RUNBOOK.md) | How do operators handle publication, failed adoption and withdrawal? |

## Root Anchors

- [`AGENTS.md`](../../AGENTS.md) — Contribution constitution for AI agents and contributors.
- [`PROJECTS.md`](../../PROJECTS.md) — Project layout and per-surface verification commands.
- [`CONTRIBUTING.md`](../../CONTRIBUTING.md) — Public contributor workflow and standards.
- [`SECURITY.md`](../../SECURITY.md) — Vulnerability disclosure and supply-chain invariants.
- [`THIRD-PARTY-NOTICES.md`](../../THIRD-PARTY-NOTICES.md) — Third-party asset, community text and licensing notices.
