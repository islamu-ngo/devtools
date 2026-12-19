# ADR-001: One shared developer tool for ISLAMU

**Status:** Selected direction · 18 December 2026 · Project steward

## Context

Several ISLAMU applications need fast feedback, trustworthy evidence and usable diagnostics. Copying an implementation across repositories couples fixes to each team's upgrade effort. Putting it in a product assembly ties the contributor experience to a particular product's release, SDK and runtime dependencies.

## Decision

Develop DevTools in a dedicated open-source repository. Distribute it independently through NuGet as a repository-pinned .NET local tool. ISLAMU's needs govern support; the MIT license governs rights. Keep the ability to prepare an offline environment without a mandatory service account.

Each consumer owns its declarations, environments, test semantics, required CI and decision to adopt. DevTools owns shared operations and the interpretation of their evidence. Do not copy the shared tool into every consumer, require a globally current installation or inject it into application runtime code.

## Consequences

Centralization warrants sustained investment in supported platforms, qualification, accessibility, provenance and incident response. It also creates a common point of failure. Require independent consumer evidence for releases, preserve a safe rollback route and allow repositories to upgrade separately.

An intended package name is not a trusted package. A v0.1 adoption decision requires a published artifact, a successful independent restore and a meaningful consumer operation. See the [release policy](../RELEASE_POLICY.md).
