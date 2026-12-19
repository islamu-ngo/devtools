# Developer Workbench (`dev/`)

The `dev/` directory holds engineering working memory, active implementation plans, lessons learned, deferred backlog ledgers and deep research reports for **ISLAMU DevTools**. Start in [docs/](../docs/README.md) for shared documentation.

## Directory Map & Git-Tracking Policy

| Path | Git-Tracked? | Purpose |
|---|---|---|
| [`dev/README.md`](README.md) | Tracked | You are here — router over the local developer workbench. |
| [`dev/active/`](active/README.md) | Anchor `README.md` tracked; subdirectories gitignored | Active local implementation plans using the Dev-Doc Triad (`*-plan.md`, `*-tasks.md`, `*-context.md`). |
| [`dev/backlog/`](backlog/README.md) | Anchor `README.md` tracked; entries gitignored | Deferred work, quarantined test failures, and successor workstreams not absorbed into an active PR. |
| [`dev/_journal/`](_journal/README.md) | Anchor tracked; notes gitignored | Reproducible findings and lessons awaiting promotion into shared documentation. |
| [`dev/report/`](report/README.md) | Anchor tracked; reports gitignored | Deep research reports, architecture audits and strategy memos kept locally until distilled into ADRs or `docs/`. |
| `dev/pause/` | Gitignored | Paused workstreams retained locally, with their ownership and restart conditions. |
| `dev/zarchive/` | Gitignored | Completed local Dev-Doc Triad workstreams retired after their production deliverables land on `main`. |

## Graduation Flow

Keep knowledge flowing from ephemeral local notes into durable repository truth:

1. **Research & Audit (`dev/report/`)** → Distill settled decisions into [`docs/internal/adr/`](../docs/internal/adr/README.md).
2. **Active Planning & Execution (`dev/active/<task>/`)** → Ship the relevant work, tests and dual-track docs. Retire completed plans only after reconciliation.
3. **Non-Obvious Lessons (`dev/_journal/`)** → Promote recurring patterns to [`docs/internal/QUICK_REFERENCE.md`](../docs/internal/QUICK_REFERENCE.md) or [`docs/internal/GOVERNANCE.md`](../docs/internal/GOVERNANCE.md).
