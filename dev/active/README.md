# Active Workstreams (`dev/active/`)

This directory holds **active, local development workstreams** governed by the Dev-Doc Triad (`*-plan.md`, `*-tasks.md`, `*-context.md`).

## Gitignore Policy & Rationale

- Subdirectories under `dev/active/` are **gitignored** (`dev/active/*`).
- **Why?** Task checkboxes, granular phase execution statuses, dirty worktree logs, and session contexts are ephemeral local working memory. Gitignoring them prevents commit log churn, PR noise, and branch merge conflicts.
- **Tracked Anchor:** Only `dev/active/README.md` is committed to Git to anchor the directory structure.

## Workstream contents

- `<task>-plan.md` records the intended behavior, constraints, scope and acceptance evidence.
- `<task>-tasks.md` records ownership, checks, actual outcomes and remaining work.
- `<task>-context.md` provides a short restart point, including any active hold, without repeating the ledger.

Inspect the known path directly. Many search tools omit ignored folders. Do not copy another repository's live plan into this one.

## Graduation of Durable Artifacts

Active workstream docs are working memory during execution. Durable knowledge must never stay trapped in an ephemeral folder:

- **Durable Decisions & Findings:** Record in [`dev/_journal/`](../_journal/README.md).
- **Architectural Standards:** Record as an ADR in [`docs/internal/adr/`](../../docs/internal/adr/README.md).
- **Deep Research / Audits:** Keep in `dev/report/` locally and distill durable specifications into `docs/internal/`.
- **Task Completion:** After verification and merge, reconcile the record with its owner before any authorized archival under `dev/zarchive/<task>/`. A pause is not completion.
