# Contributing to ISLAMU DevTools

We're glad you are interested in contributing to **ISLAMU DevTools** (`amirakrari/devtools`)!

There are many ways to help:
- Answer questions and share developer tooling ideas on [Discord](https://discord.gg/wrkY824Yv5)
- Report reproducible problems in verification, diagnostics, package consumption and recovery
- Submit focused pull requests for CLI capabilities, accessibility, evidence contracts or tests
- Improve public consumer onboarding guides and offline/online verification runbooks

> [!NOTE]
> **ISLAMU-Internal Open-Source Scope:**
> This repository is public and **MIT-licensed** so adopters and security auditors can inspect and verify every step of ISLAMU's developer tooling (and fork freely under MIT). However, **it is strictly internal tooling built for ISLAMU (`islamu-ngo/*`) repositories.** We will not expand scope to support arbitrary external CI providers, external organization workflows, or features outside what ISLAMU's own projects require.

ISLAMU DevTools is built and maintained by **Amir Akrari** on personal free time and funds, with **ISLAMU (ASBL en formation)** (a Belgian non-profit association in formation) being established as the operational and legal steward. Contributions are welcome — and **security discipline and alignment matter more than volume**.

> [!IMPORTANT]
> Because this repository is intended to sit in the shared tooling of ISLAMU projects, these guidelines are intentionally strict. Clear cryptographic boundaries, SHA-pinning discipline, and clean-room IP hygiene protect every downstream adopter.

---

## Table of Contents

- [Code of Conduct](#code-of-conduct)
- [Security Vulnerabilities & Disclosure](#security-vulnerabilities--disclosure)
- [High-Level Expectations](#high-level-expectations)
- [State of the Project](#state-of-the-project)
- [What Makes a Strong Contribution](#what-makes-a-strong-contribution)
  - [Security & Architecture Compliance](#security--architecture-compliance)
  - [Atomic Changes](#atomic-changes)
- [Discussion Is Required for Larger Changes](#discussion-is-required-for-larger-changes)
  - [How to Propose an Enhancement](#how-to-propose-an-enhancement)
- [Maintainer Bandwidth & Expectations](#maintainer-bandwidth--expectations)
- [AI Contribution Policy](#ai-contribution-policy)
- [Contributor Legal Status & Licensing](#contributor-legal-status--licensing)
  - [Clean-Room & IP Protection](#clean-room--ip-protection)
- [Ways to Contribute](#ways-to-contribute)
  - [1. Support Contributions](#1-support-contributions)
  - [2. Bug Report Contributions](#2-bug-report-contributions)
  - [3. Documentation Contributions](#3-documentation-contributions)
  - [4. Code & Workflow Contributions](#4-code--workflow-contributions)
- [Required Verification Before Submitting](#required-verification-before-submitting)
- [Submitting a Pull Request](#submitting-a-pull-request)
- [Development Guides & Resources](#development-guides--resources)

---

## Code of Conduct

This project and everyone participating in it is governed by the [Contributor Covenant 3.0 Code of Conduct](CODE_OF_CONDUCT.md). By participating, you are expected to uphold this code.

Please report unacceptable behavior to [contact@openislamu.org](mailto:contact@openislamu.org). All reports are investigated promptly, fairly, and with strict confidentiality.

---

## Security Vulnerabilities & Disclosure

> [!CAUTION]
> **Never report security vulnerabilities, workflow script-injection flaws, signature bypasses, or supply-chain weaknesses in public GitHub issues, discussions, or PRs.**

Follow our [Security Policy](SECURITY.md):
1. Report privately following [SECURITY.md](SECURITY.md) or email **[security@openislamu.org](mailto:security@openislamu.org)**.
2. Include the affected commit SHA, affected operation, or CLI command, plus complete reproduction steps.
3. Allow the maintainer time to coordinate fixes and downstream SHA-pin updates before public disclosure.

---

## High-Level Expectations

- **Strict ISLAMU-Internal Scope:** Every feature, execution profile, command, and packaging format must directly serve an active or planned `islamu-ngo/*` repository (`Release-Engineering`, `Event`, `Configurator`, `SecretKit`, `Control-Plane`, `PaaSKit`, etc.). We intentionally decline unbounded generic features, alternative CI-provider backends (GitLab CI, CircleCI, Jenkins), and external-org customization requests — external teams are welcome to fork under MIT.
- **Clear Architectural Separation:** Consumers own the required behavior, DevTools coordinates trusted operations, and the native .NET stack restores, builds and runs tests. Release authority belongs to the release owner.
- **Build vs. Buy Discipline:** Do not re-implement functionality supplied by System.CommandLine, Bullseye, Spectre.Console, MSBuild, NuGet, MTP or TUnit.
- **Centralized Ownership & Finite Review Bandwidth:** Single primary maintainer; quality, security, and maintainability always take precedence over feature volume.

---

## State of the Project

**Pre-release greenfield.** This checkout contains documentation and decisions for v0.1. No CLI, NuGet package, CI workflow or test project is available yet. Breaking changes are preferable to permanent aliases. Explain what changes, who is affected and what evidence supports the change.

- Walk through [Getting Started](docs/public/getting-started.md) from a fresh checkout. Report anything that assumes an unpublished package or access to a maintainer's machine.
- Challenge the [evidence contract](docs/internal/EVIDENCE_CONTRACT.md) with two histories that would look identical to a reviewer but deserve different outcomes.
- Describe what an actual consumer needs, including its SDK, platform constraints, fixtures and the results it cannot safely publish.
- Review the terminal experience without color, with output redirected, with a narrow window or with mixed-language text.

---

## What Makes a Strong Contribution

### Security & Architecture Compliance

- Favor upstream .NET facilities. System.CommandLine owns the public grammar, Bullseye the target dependencies, and Spectre.Console the human terminal. Do not forward arbitrary public arguments to a second parser.
- Keep consumer-specific assertions and permissions in the consumer. Avoid a dependency from application code to DevTools.
- Make false success difficult: unknown, interrupted, advisory and verified outcomes are different. Test them independently of the text displayed.
- Use synthetic data. Never include a developer's real run directory, test parameter values, customer records, tokens, private URLs or full binlogs.
- Record new third-party materials in [Third-Party Notices](THIRD-PARTY-NOTICES.md) after the [IP review](docs/internal/IP_GOVERNANCE.md). Do not copy source merely because it is publicly readable.

### Atomic Changes

**One pull request = one logical change.**

When fixing a bug or adding a targeted feature, do not reformat unrelated files, refactor untouched subsystems, or bundle unrelated workflow bumps.

---

## Discussion Is Required for Larger Changes

Discuss larger changes before implementation, especially changes to:
- The public CLI, evidence and recovery formats, or supported producer versions
- Offline access, data export, subprocess permissions or release credentials
- Dependencies, licenses, test selection or acceptance rules
- Cross-cutting repository architecture

Discuss proposals on [Discord](https://discord.gg/wrkY824Yv5) or contact [the maintainer](SUPPORT.md).

### How to Propose an Enhancement

Structure enhancement proposals for review with:
1. **Concrete ISLAMU Need:** Which specific `islamu-ngo/*` repository (`Event`, `Configurator`, `SecretKit`, `Control-Plane`, `PaaSKit`, etc.) requires this capability, and what concrete problem does it solve?
2. **Build vs. Buy Evaluation:** Does a mature MIT/Apache-2.0 component already solve this cleanly?
3. **Security & Trust Impact:** How does this interact with offline verification, child ownership, package identity, and zero-PII guarantees?
4. **Proposed Contract:** Exact config keys, command inputs/outputs, or manifest fields.

---

## Maintainer Bandwidth & Expectations

- ISLAMU DevTools is maintained by a single maintainer on personal time.
- Unsolicited major rewrites, unverified AI code dumps, or speculative third-party dependency additions will be closed without review.
- Focused, well-tested, security-hardened contributions aligned with the roadmap are warmly welcomed.

---

## AI Contribution Policy

AI-assisted contributions are **permitted and welcomed**, provided they follow strict standards:

1. **Mandatory Disclosure:** Disclose AI tool usage in the pull request description (tools used and scope).
2. **Human Understanding & Ownership:** You are responsible for every line submitted — including every shell quoting detail, regex anchor, permission scope, and test assertion.
3. **Human-Authored Summary:** Write the PR "Changes" section in your own words.
4. **Automated Spam Closure:** Unreviewed automated submissions disconnected from repository invariants will be closed.

AI coding agents contributing to this repository must follow [`AGENTS.md`](AGENTS.md).

---

## Contributor Legal Status & Licensing

ISLAMU-authored material in this repository is distributed under the **[MIT License](LICENSE)**. Contributors retain copyright in their contributions and submit them under the project's MIT license (inbound = outbound).

Unlike ISLAMU Event (`AGPL-3.0-or-later` + CLA), `amirakrari/devtools` is MIT-licensed and does **not** use an AGPLv3 CLA bot. Third-party assets and community texts (such as `CODE_OF_CONDUCT.md` under `CC BY-SA 4.0` and draft ISLAMU logos under `CC BY 4.0`) retain their respective licenses; see [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md).

### Clean-Room & IP Protection

Never copy third-party proprietary, copyleft-incompatible, or unverified source code, snippets, schemas, scripts, tests, or assets into this repository. Every runtime dependency or adopted external binary must use a permissive license (MIT, Apache-2.0, BSD, ISC) compatible with MIT distribution. See [`docs/internal/IP_GOVERNANCE.md`](docs/internal/IP_GOVERNANCE.md).

---

## Ways to Contribute

### 1. Support Contributions
- Search the [documentation hub](docs/README.md) and [support guide](SUPPORT.md) before opening a new question.
- Share sanitized observations, versions and relevant host details.

### 2. Bug Report Contributions
Use the [issue tracker](https://github.com/amirakrari/devtools/issues) for reproducible issues on `main` that are **not** security vulnerabilities. Redact all secrets, tokens, private keys, and PII.

### 3. Documentation Contributions
Follow the Dual-Documentation Parity Protocol in [`docs/README.md`](docs/README.md) and [`docs/internal/DOCUMENTATION_ARCHITECTURE.md`](docs/internal/DOCUMENTATION_ARCHITECTURE.md):
- Any change to CLI commands, configuration, evidence schemas, or verification steps must update both `docs/public/` (adopter/consumer guide) and `docs/internal/` (engineering specification) in the same PR.

### 4. Code & Workflow Contributions

All commits and PR titles must follow **Conventional Commits**:

```text
type(scope): description
```

**Types:** `feat`, `fix`, `perf`, `revert`, `docs` (visible) and `test`, `refactor`, `style`, `build`, `ci`, `chore` (internal). Use `build(dependencies)` for dependency updates.

**Approved Scopes:**
- *Public platform scopes:* `cli`, `verification`, `evidence`, `trust`, `recovery`, `terminal`, `security`
- *Engineering scopes:* `ci`, `dependencies`, `architecture`, `documentation`, `release`, `testing`, `build`

For example: `docs(verification): explain why a successful retry is not a clean pass`.

---

## Required Verification Before Submitting

For a documentation change:

1. Use relative links from the document containing the link. Respect filename case on Linux.
2. Check both the directory README and any relevant page in `docs/public/` or `docs/internal/`. Do not describe a proposed design as an available feature.
3. Render the edited Markdown. Check navigation, tables, code fences, headings, examples and image alternatives. Follow links from the root as well as from the edited page.
4. Inspect the complete change, including new files. `git diff --check` checks tracked changes; `git diff --cached --check` checks staged changes. Neither validates ignored working notes or untracked documents.

For future executable changes, follow the [testing guide](docs/internal/TESTING.md). Use a failing behavioral example for an evidence or security boundary. Preserve native diagnostics, cancellations, unrun work and failing outcomes. Do not make a check green by weakening it.

---

## Submitting a Pull Request

1. Branch from and target **`main`**.
2. Describe the affected reader, behavior change, exclusions and recovery path.
3. Check the [contribution contract](AGENTS.md) and both documentation tracks.
4. Record exact verification commands run and their outcomes honestly.

---

## Development Guides & Resources

- **Code of Conduct:** [`CODE_OF_CONDUCT.md`](CODE_OF_CONDUCT.md)
- **Security Policy:** [`SECURITY.md`](SECURITY.md)
- **MIT License:** [`LICENSE`](LICENSE)
- **Third-Party Notices:** [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md)
- **Documentation Hub:** [`docs/README.md`](docs/README.md)
- **Developer Guide:** [`docs/internal/DEVELOPER_GUIDE.md`](docs/internal/DEVELOPER_GUIDE.md)
- **Quick Reference (Invariants):** [`docs/internal/QUICK_REFERENCE.md`](docs/internal/QUICK_REFERENCE.md)
- **Architecture:** [`docs/internal/ARCHITECTURE.md`](docs/internal/ARCHITECTURE.md)
- **Security Model:** [`docs/internal/SECURITY_MODEL.md`](docs/internal/SECURITY_MODEL.md)
- **Testing Strategy:** [`docs/internal/TESTING.md`](docs/internal/TESTING.md)
- **IP & Clean-Room Governance:** [`docs/internal/IP_GOVERNANCE.md`](docs/internal/IP_GOVERNANCE.md)
- **Project Map:** [`PROJECTS.md`](PROJECTS.md)
