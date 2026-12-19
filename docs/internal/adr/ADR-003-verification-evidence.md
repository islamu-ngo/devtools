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
