# ADR-003: Preserve required observations and first attempts

**Status:** Selected direction · 18 December 2026 · Project steward

## Context

In the original Event experiments, equal counts hid a changed case and a successful retry hid an earlier failure in a final summary. An earlier execution order also let one project start assertions before another project's membership was found invalid.

## Decision

Validate all selected discoveries before any assertion. Bind reviewed semantic occurrences to native identities for the admitted invocation and reconcile original outcomes. Treat missing evidence, unsupported producer behavior and unknown settlement as insufficient. Keep quick feedback explicitly advisory. Never automatically repeat a potentially started effect.

Use the observations supplied by qualified native producers. A new observer requires a specific, demonstrated evidence gap, not speculation. Treat the absence of a local support record as uncertainty, not proof of an upstream defect.

## Consequences

There is an unavoidable cost to a complete discovery barrier and a stable input boundary. Measure that cost separately from compilation. A consumer may opt into weaker feedback, but cannot relabel it as verified. Retain independently classified counterexamples for producer upgrades.

**Check:** compare two runs with identical final counts but different first attempts, substitute one late row at the same count, and interrupt after child start but before exit. See [Evidence contract](../EVIDENCE_CONTRACT.md).

## Producer decision · 19 December 2026

**Limited to the synthetic Linux x64 profile.** With .NET SDK `11.0.101`, runtime `11.0.1`, modular TUnit `1.95.8` and Microsoft.Testing.Platform `2.5.3`, use direct built-module `--list-tests json` and the original TUnit JSON companion as the candidate observations. The [producer trial](../../../tests/DevTools.Conformance/Producer/ProducerTrial.cs) checks them against an independently authored [history corpus](../../../tests/DevTools.Conformance/Producer/ExpectedHistories.json). Markers exist only in the laboratory. They cannot become a consumer requirement or fill a gap in native evidence.

- **Proceed for stable, uniquely labeled cases only.** Reconcile each UID, owner, class, method and repeated trait pair before execution. Use exact `--filter-uid` only after that reconciliation. A tree expression selecting `allow` also selected `ALLOW`. Their UIDs separated them. Combining both filters failed before body entry.
- **Refuse the affected claim when evidence is insufficient.** Reversing the synthetic row source kept discovery byte-identical and swapped the bodies behind the UIDs. Matching UIDs and green reports cannot prove semantic stability. No row-position fallback. A missing companion, missing original, unsupported trace shape or unreviewed extension similarly prevents qualification.
- **Investigate rather than extend by default.** Reproduce discrepancies with fixed inputs and fresh outputs. A genuinely missing observation needs separate review, not a second reader, an injected hook or a silent downgrade. This experiment supplies no support claim for another operating system, producer version or consumer.

The original companion exposed failed `attempts` even when the last attempt passed. A post-test override instead required the exact linked body span; the final row alone was indistinguishable from a clean pass. The laboratory retains originals and tests a **synthetic** final-only `merged/` artifact. It does not install a retry postprocessor. Never choose a report by newest timestamp or scrape HTML.

No TRX writer was retained: no independent required fact justified another identifier mapping. `TrxReport.Abstractions` is a transitive package, not the writer. Platform [CTRF reporting](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-test-reports) (`retryAttempts`, `flaky`) and [server-mode JSON-RPC](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-server-mode) (`retry.is-superseded`) are future comparison candidates, not tested substitutes for framework-native histories. No alternative reporter or protocol is qualified by this decision.
