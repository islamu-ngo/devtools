# AGENTS.md — Contribution Constitution

The always-on contract for every AI tool and human contributor working in **ISLAMU DevTools**. It defines what must never happen, where authority lives, how to verify changes, and how to communicate clearly.

## Posture

- **Open-Source Internal Tooling (`islamu-ngo/*` Only):** Public and MIT-licensed for full transparency and auditability, but strictly scoped to the development and verification needs of **ISLAMU repositories**. Never add speculative generic abstractions, external CI-provider backends, or features not directly required by an ISLAMU repository.
- **Pre-Release Greenfield (`main` branch):** Zero external adopters; breaking changes that simplify CLI contracts, evidence schemas, or repository configuration are preferred over compatibility shims. Obsolete flags, fields, and scripts are deleted rather than shimmed.

## Authority

| Order | Source | Answers |
|---|---|---|
| 1 | [`docs/internal/QUICK_REFERENCE.md`](docs/internal/QUICK_REFERENCE.md) & [`docs/internal/SECURITY_MODEL.md`](docs/internal/SECURITY_MODEL.md) | Non-negotiable supply-chain, cryptographic, build, and architectural invariants |
| 2 | [`docs/internal/ARCHITECTURE.md`](docs/internal/ARCHITECTURE.md) & [`docs/internal/adr/README.md`](docs/internal/adr/README.md) | CLI and evidence boundaries, target dependencies, repository contracts and adoption decisions |
| 3 | [`docs/internal/GOVERNANCE.md`](docs/internal/GOVERNANCE.md) & [`docs/internal/IP_GOVERNANCE.md`](docs/internal/IP_GOVERNANCE.md) | Coding conventions, documentation parity, and MIT/clean-room IP rules |
| 4 | [`PROJECTS.md`](PROJECTS.md) & [`docs/internal/TESTING.md`](docs/internal/TESTING.md) | Project layout, ownership boundaries, and verification commands |
| 5 | [`CONTRIBUTING.md`](CONTRIBUTING.md) | Pre-PR self-review checklist and submission requirements |

When any rule conflicts with a request, stop and ask the user. Never assume an exception.

## Prohibitions

1. **Stay Strictly Within ISLAMU Scope — Without Hardcoding One Product:** Never invent generic multi-CI backends, plugin frameworks, or features beyond what `islamu-ngo/*` repositories actually need. At the same time, never hardcode one specific ISLAMU repository's name, business scenarios, directory layout, or test-class inventory in the shared tool. Resolve these from reviewed consumer inputs.
2. **Preserve Per-Repo Authority:** Never replace a consumer's security policy, required CI, test obligations or release authority with a local DevTools verdict. Never replay a child operation whose outcome is unknown.
3. **Never Compromise Offline Trust:** Never require GitHub API calls or live network access for local checks after provisioning. Never place secrets, customer data or unredacted native evidence in source, tests, documentation or public artifacts.
4. **Cryptographic Pinning Only:** Never reference third-party GitHub Actions, reusable workflows, container base images, or external OSS binaries by mutable tag (`@main`, `@v1`, `:latest`). Pin full 40-character commit SHAs or SHA-256 digests (`@sha256:...`).
5. **No Untrusted Shell Interpolation:** Never interpolate `${{ inputs.* }}`, `${{ github.* }}`, or untrusted git/commit data directly inside GitHub Actions `run:` scripts. Bind strictly through `env:` and double-quoted POSIX Bash variables. Always run `actionlint` and `zizmor` on workflow/Action edits.
6. **Fail-Closed Verification & Parsing:** Never accept a missing case, unknown schema, hidden retry, incomplete discovery, unconfirmed exit or advisory result as verified evidence. No assertion may start before every selected module has reconciled discovery.
7. **Respect Build vs. Buy:** Keep one public grammar (System.CommandLine), one target executor (Bullseye) and one rich terminal layer (Spectre.Console). Delegate compilation, resolution, discovery and test execution to the SDK, MSBuild, NuGet, MTP and TUnit.
8. **MIT Clean-Room IP Hygiene:** Never copy third-party proprietary or copyleft source code, snippets, or non-permissive runtime dependencies into this MIT-licensed repository. Preserve notices for existing third-party assets (`THIRD-PARTY-NOTICES.md`).
9. **Tooling Language Discipline:** Never run or author ad-hoc Python or JavaScript/Node.js scripts. Persistent repository tooling is C# (`.NET 10`) or POSIX Bash in `eng/`.
10. **Strict Compiler & Build Discipline:** Never suppress warnings (`#pragma warning disable`, `[SuppressMessage]`, `NoWarn` inflation) to pass a build, never disable analyzers, and never run `.NET` builds or test suites in parallel.
11. **Honest Testing & Verification:** Never write tautological tests that mirror production formulas or mock internal core logic, never report an unexecuted command as passed, and never commit or push without explicit user authorization.
12. **Clean Style & Dual-Track Docs:** Never generate `ABOUTME:` headers or block-scoped C# namespaces; always update both `docs/public/` and `docs/internal/` in the same PR when external contracts, commands, schemas, or verification steps change.

## Verification

Pure documentation changes run link, hygiene, and `git diff --check` verification without unnecessary product builds. Check new files, anchors, images and both documentation tracks. This documentation baseline has no build or test projects.

Once projects exist, follow [`PROJECTS.md`](PROJECTS.md). Target the affected projects and surfaces individually; one `.NET` project at a time; Release configuration; record every command and exit outcome honestly.

## Readable Technical Communication

Applies to commit messages, PR descriptions, plans, reports, progress updates, and decision requests:

- Lead with the concrete problem, who is affected, what changes, and why it matters; then explain the technical mechanism and reasoning.
- Improve readability by **adding clear explanations, never by stripping technical detail, invariants, or exact identifiers**.
- **Final Teaching Summary:** Before ending a task, pausing, or claiming completion, teach the developer what changed — concrete files, patterns, invariants, data/control flow, verification executed, and what remains — so they understand the work without opening the diff.
- **Self-Contained Decision Briefs:** Never force the user to open `dev/active/` plan files or decode cryptic phase IDs to answer a question or approve a step. Always include: (1) Context & current position, (2) Plain-English substance alongside any labels, (3) The exact decision & trade-off, (4) Numbered actionable options with a clear recommendation, and (5) Immediate next action.

## Local Overrides

If `AGENTS.local.md` exists in the repository root (gitignored), follow it: it extends or overrides this file with machine-specific constraints.
