# Research reports (`dev/report/`)

This directory is for local research and architecture assessments, not approved implementation plans. Only this README is tracked. A fresh clone will not include the local report files.

## Reading order

| Question | Local document | How to use it |
|---|---|---|
| What is the current interpretation of the original evidence? | `2026-12-20-founding-assessment-update.md` | Read first for the decisions that changed and the evidence still missing. |
| What should ISLAMU adopt, implement or leave out? | `islamu-devtools-build-versus-buy.md` · 19 December 2026, updated 20 December | Compare mechanisms and qualification costs. The workload matrix is a .NET design guide, not a list of supported platforms. |
| Why was a separate project proposed? | `islamu-devtools-dotnet-ecosystem-and-verification-strategy.md` · 18 December 2026 | Read as historical evidence, not current commands or package guidance. |

For a fresh clone, use the [project scope](../../docs/internal/PROJECT.md), [native evidence decision](../../docs/internal/adr/ADR-003-verification-evidence.md), [worked examples](../../docs/public/worked-examples.md) and [release record](../../docs/public/changelog/README.md). The product focuses on .NET; comparisons with other ecosystems are not an expansion of the roadmap.

## Founding assessment

`islamu-devtools-dotnet-ecosystem-and-verification-strategy.md` — **ISLAMU DevTools: one developer experience across the .NET portfolio**, 18 December 2026.

The local copy preserves the original Event report byte for byte. Its relative source links refer to the **Event** checkout at the time of research, not files that DevTools is supposed to contain. Resolve those links from the original `Event/dev/report/` directory. Do not edit the historical copy to make its links point at unrelated DevTools files.

The report distinguishes actual observations from proposed architecture. For the shared, self-contained decision record see [Architecture](../../docs/internal/ARCHITECTURE.md), [Decision records](../../docs/internal/adr/README.md) and [Consumer qualification](../../docs/internal/CONSUMER_QUALIFICATION.md).
