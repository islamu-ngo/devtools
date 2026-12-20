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

## Reading the local DevTools handoff

When `devtools/` is present, start with `devtools-context.md` and the newest entry under `Restart` in `devtools-tasks.md`. Check ownership, any pending command and the recorded revision before acting. A dated pause, a prior commit receipt or a checked box is not a current instruction. Never repeat work whose outcome is unknown. Use `devtools-plan.md` for the intended behavior and acceptance conditions, not as a second live status log.

When the local files are absent, the [engineering handbook](../../docs/internal/index.md) explains the design, the [evidence decision](../../docs/internal/adr/ADR-003-verification-evidence.md) bounds producer support and the [public examples](../../docs/public/worked-examples.md) explain the intended behavior. Neither the [research reports](../report/README.md) nor a documentation change authorizes implementation, adoption or release.

## Graduation of Durable Artifacts

Active workstream docs are working memory during execution. Durable knowledge must never stay trapped in an ephemeral folder:

- **Durable Decisions & Findings:** Record in [`dev/_journal/`](../_journal/README.md).
- **Architectural Standards:** Record as an ADR in [`docs/internal/adr/`](../../docs/internal/adr/README.md).
- **Deep Research / Audits:** Keep in `dev/report/` locally and distill durable specifications into `docs/internal/`.
- **Task Completion:** After verification and merge, reconcile the record with its owner before any authorized archival under `dev/zarchive/<task>/`. A pause is not completion.
