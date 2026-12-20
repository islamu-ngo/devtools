# Documentation Hub

Welcome to the **ISLAMU DevTools** documentation hub. Following ISLAMU's dual-track documentation convention, documentation is separated cleanly into two audience-specific tracks:

```text
docs/
├── README.md               <-- You are here (The Documentation Router)
├── public/                 <-- Public Guides (For Consumer Repo Maintainers & Adopters Verifying Results)
└── internal/               <-- Engineering Brain (For Core Contributors, Security Reviewers)
```

---

DevTools focuses exclusively on ISLAMU's .NET repositories. The [contributor lab](internal/TESTING.md) exercises build policy and a bounded native test producer. **There is no released consumer tool.** The first distribution target is a repository-pinned local tool evaluated from a movable folder feed, without uploading the package.

**Start with a behavior, not a solution type.** A web application, desktop client and shared library can live in one checkout. See [which tests belong to a request](public/worked-examples.md#one-solution-three-requests), [which commands can start work](public/cli-reference.md#choose-an-operation) and [what maintainers must prove before claiming support](internal/CONSUMER_QUALIFICATION.md#support-record).

## 🧭 Choose Your Path

| I am a... | Goal | Go To |
|---|---|---|
| **Repository Maintainer** | Onboard an ISLAMU project | 📖 **[Consumer Quick Start](public/getting-started.md)** & **[Configuration Reference](public/configuration-reference.md)** |
| **CI / Workflow Author** | Distinguish tool exit from verified evidence | ⚙️ **[CLI Reference](public/cli-reference.md)** & **[Verification & Trust](public/verification-and-trust.md)** |
| **Self-Hoster / Adopter** | Work offline, preserve privacy and recover safely | 🔐 **[Offline & Privacy](public/offline-and-privacy.md)** & **[Troubleshooting](public/troubleshooting.md)** |
| **Developer / Contributor** | Read the design and propose a change | 🛠️ **[Developer Guide](internal/DEVELOPER_GUIDE.md)** & **[Testing](internal/TESTING.md)** |
| **Security Reviewer** | Understand process ownership, untrusted inputs and publishing | **[Security Model](internal/SECURITY_MODEL.md)** & **[Release Policy](internal/RELEASE_POLICY.md)** |

---

## 1. Public Documentation (`docs/public/`)

Curated for downstream repository maintainers, operators, and adopters verifying ISLAMU software. Plain Markdown, actionable examples, and zero internal C# implementation noise.

- **[Public Documentation Overview](public/README.md)**: Guided map of all consumer and adopter guides.
- **[Getting Started](public/getting-started.md)**: Release status and adoption requirements.
- **[Release Lifecycle](public/release-lifecycle.md)**: Local evaluation, future publication, adoption and safe rollback.
- **[CLI Reference](public/cli-reference.md)**: Proposed commands and output semantics.
- **[Configuration Reference](public/configuration-reference.md)**: Required behavior, profiles and reviewed membership.
- **[Verification & Trust](public/verification-and-trust.md)**: What a local observation establishes and what remains unproved.
- **[Worked Examples](public/worked-examples.md)**: Diagnose misleading passes and missing observations.
- **[Release Record](public/changelog/README.md)**: Package availability and support.

---

## 2. Internal Engineering Documentation (`docs/internal/`)

Exhaustive engineering specifications, architectural invariants, security threat models, ADRs, and self-release runbooks for maintainers and reviewers.

- **[Internal Documentation Index](internal/index.md)**: Master catalog of every internal engineering specification.
- **[Quick Reference](internal/QUICK_REFERENCE.md)**: Non-negotiable supply-chain, architecture, build, and style invariants.
- **[Architecture](internal/ARCHITECTURE.md)**: Command, target, execution and evidence boundaries.
- **[Security Model](internal/SECURITY_MODEL.md)**: Trusted inputs, evidence custody and distribution.
- **[Testing Strategy](internal/TESTING.md)**: Independent controls and packaged consumer qualification.

- **[Release Policy](internal/RELEASE_POLICY.md)**, **[Release Runbook](internal/RELEASE_RUNBOOK.md)**, & **[Release Checklist](internal/RELEASE_CHECKLIST.md)**: How DevTools is intended to ship and rolls out across ISLAMU repositories.
- **[Governance](internal/GOVERNANCE.md)**, **[Documentation Architecture](internal/DOCUMENTATION_ARCHITECTURE.md)**, & **[IP Governance](internal/IP_GOVERNANCE.md)**: Coding standards, dual-track parity matrix, and MIT clean-room rules.
- **[Architecture Decision Records (ADRs)](internal/adr/README.md)**: Formal architectural decisions (`ADR-001` through `ADR-003`).

---

## How to read a claim

| Label | Meaning |
|---|---|
| Current | Present in this checkout or in the named release. |
| Selected design | An agreed direction. It does not imply implementation or successful qualification. |
| Proposed | A concrete example or contract to validate before publishing it. |
| Historical observation | Evidence from an identified consumer or experiment. It does not certify DevTools. |

The [changelog](public/changelog/README.md) is the entry point for release-specific claims. The [repository map](../PROJECTS.md) records what can be checked in source. Neither an architecture diagram nor an example invocation establishes that a package exists.

## 🔄 Dual-Documentation Parity & Separation Protocol

To prevent public consumer guides and internal technical specifications from drifting apart, every pull request that changes external behavior (CLI commands, repository configuration, result schemas, verification steps, or package identity) **must update both tracks in the same PR**:

1. Update the **Public Guide** in `docs/public/` (adopter-friendly instructions and copy-pasteable configuration, no internal C# details).
2. Update the **Technical Anchor** in `docs/internal/` (exhaustive invariants, threat-model impact, and exact schemas).

See [`docs/internal/DOCUMENTATION_ARCHITECTURE.md`](internal/DOCUMENTATION_ARCHITECTURE.md) for the complete parity matrix.

[Repository home](../README.md) · [Contributing](../CONTRIBUTING.md) · [Support](../SUPPORT.md) · [Security](../SECURITY.md)
