# Governance & Engineering Conventions

Operational governance standards for **ISLAMU DevTools**.

---

## 1. Repository Branching & Change Posture

- **ISLAMU-Internal Scope Boundary:** Open-source (MIT) for supply-chain transparency and verifiable trust, but scoped strictly to internal developer tooling needs of `islamu-ngo/*` repositories. Proposals must name the concrete ISLAMU repository that needs the capability; requests for generic external-org features or non-GitHub CI providers are out of scope.
- **Default & Integration Branch:** `main`. All feature, bug-fix, documentation, and dependency-bump pull requests branch from and target `main`.
- **Pre-1.0 Greenfield Posture:** Until `v1.0.0` is tagged, prefer clean breaking simplifications to repository inputs, CLI flags and evidence schemas over legacy compatibility shims. Document every breaking change in `docs/public/` and `docs/internal/` in the same PR.
- **Atomic PRs:** One pull request equals one logical change. Never mix unrelated formatting rewrites, dependency bumps, and feature additions.

---

## 2. Coding & Scripting Standards

Prefer a direct SDK command or pinned Action over a script. When automation needs logic, use C# in the existing project that owns the operation. This includes build tasks, validation, fixtures and test drivers. Do not introduce a second implementation for CI.

### C# and repository tooling

These conventions apply when executable projects are introduced. They are not claims about current compiler settings.

- File-scoped namespaces and one top-level type per file. Keep CLI parsing, console access and exit mapping out of policy decisions.
- Consumer names, application paths and business behavior belong in declarations and fixtures, not the shared engine.
- Central Package Management (`Directory.Packages.props`) with committed `packages.lock.json` and `RestoreLockedMode=true` in CI.
- Immutable strongly typed domain primitives and data contracts (`readonly record struct`, `sealed record`, `IReadOnlyList<T>`, `IReadOnlyDictionary<TKey, TValue>`) instead of stringly typed APIs.
- Zero `#pragma warning disable`, zero `[SuppressMessage]` workarounds, and zero `ABOUTME:` headers.

### Shell exceptions

Keep only the runner adapter that a technical constraint requires. A pre-runtime admission check may have to happen outside .NET. It must not be a second implementation of command parsing, selection or verification. Keep untrusted data out of shell interpolation.

---

## 3. Commit & PR Taxonomy

All commits and PR titles follow Conventional Commits (`type(scope): subject`). See [Contributing](../../CONTRIBUTING.md) for the shared taxonomy.

- **Release-visible types (`releaseVisibleTypes`):** `feat`, `fix`, `perf`, `revert`, `docs`
- **Internal types (`internalTypes`):** `test`, `refactor`, `style`, `build`, `ci`, `chore`
- **Public platform scopes (`publicScopes`):** `cli`, `verification`, `evidence`, `trust`, `recovery`, `terminal`, `security`
- **Engineering scopes (`engineeringScopes`):** `ci`, `dependencies`, `architecture`, `documentation`, `release`, `testing`, `build`

## 4. Review & Ownership

| Decision | Owner | Review question |
|---|---|---|
| Product priority and project license | Project steward | Does the work serve a real ISLAMU consumer and preserve distribution rights? |
| Command grammar, execution and evidence | DevTools maintainers | Which independent adverse case proves the boundary? |
| Application scenarios and reviewed membership | Consumer maintainers | What changed in the intended behavior, not just the inventory? |
| Permitted resources and mandatory checks | Consumer CI and environment owners | Can a local or untrusted result bypass a required observation? |
| Package identity, publication or withdrawal | Authorized release owner | Which exact artifact was qualified and who can publish it? |

Review is not publication authority. A change to a trust decision needs an explanation of the old and new behavior, who is affected, how incorrect acceptance is detected and how to contain a mistake. Record durable decisions in the [ADR index](adr/README.md).
