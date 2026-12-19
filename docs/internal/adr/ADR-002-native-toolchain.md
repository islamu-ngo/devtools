# ADR-002: Native toolchain and orchestration

**Status:** Selected direction · 18 December 2026 · Project steward

## Context

Developer tooling must serve human terminals, redirected logs and machine consumers without allowing a change in display or target selection to alter what was checked.

## Decision

System.CommandLine owns public requests. Bullseye executes internally selected targets. Spectre.Console owns interactive presentation. Plain text and structured JSON are separate views of the same authoritative result. The SDK, MSBuild and NuGet own builds and package resolution. MTP and TUnit provide native discovery, execution and observations.

Do not pass public arguments through to the target executor, add a second CLI framework, parse a progress transcript as evidence or implement a second compiler cache. A consuming application can use its own CLI library without changing the DevTools parser.

## Consequences

The host must translate failure and cancellation explicitly. Dependency completion is insufficient evidence of a valid result. The terminal must be replaceable by a non-interactive sink without changing the execution. Package versions must be selected and qualified independently of this decision.

**Check:** demonstrate that a late discovery failure prevents every assertion, an unknown option cannot skip an operation, and a broken output channel cannot rewrite an original failure.
