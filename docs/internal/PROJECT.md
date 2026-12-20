# Project Context

## What ISLAMU DevTools is

ISLAMU DevTools is the shared developer tooling project for ISLAMU's .NET software. It is intended to give contributors a consistent way to discover approved checks, understand their effects, observe their outcomes and recover safely across repositories.

The project is open source under the [MIT license](../../LICENSE). Its roadmap serves ISLAMU. That product mandate is not a restriction on the rights granted to others by the license.

## One ecosystem, different applications

The technical boundary is .NET, not a single UI framework, test project convention or directory structure. A solution may contain applications, libraries, generators, test hosts and supporting executables. Use the consumer's evaluated .NET build inputs, including material assets such as Razor, XAML or linked native resources. Supporting those inputs does not turn DevTools into a general-purpose build engine for other ecosystems.

Keep the decisions about **what was authorized, what was observed and what can safely happen next**. Delegate compilation, resolution, test discovery and execution to the [selected native tools](adr/ADR-002-native-toolchain.md). A new behavioral case within an existing profile should require consumer data, tests and review. A new execution environment needs a [qualification decision](CONSUMER_QUALIFICATION.md), not a switch on a framework name.

Design for independent use across different ISLAMU repositories. Public documentation should be understandable without private planning material. Broader support for the .NET community would require a separate stewardship decision; it is not implied by the license, the examples or a successful internal trial.

## Why a separate repository?

Event's contributor experiments exposed two different sources of cost. Teams repeat the mechanics of running builds, finding the right tests and interpreting failures. They also repeat the harder work of deciding when an operation can safely count as complete. A correction to the latter should not depend on every repository independently catching the same false pass.

An independently versioned NuGet tool can change without adding a runtime dependency to Event, Configurator, Release Engineering or another application. Each consumer chooses when to adopt a qualified release. Central ownership also concentrates risk: an error in a shared reader can misclassify many repositories at once. Independent consumer examples and release qualification are part of the product.

## What stays in each repository?

| DevTools | Consuming repository |
|---|---|
| Explain the selected capability and prerequisites | Define the business behavior and its exclusions |
| Request a native, configured build | Own SDK pins, build logic, package policy and required workloads |
| Discover and reconcile observations | Supply meaningful tests, labels, fixtures and independent expectations |
| Distinguish purpose, outcome and settlement | Decide which result is necessary for review |
| Bound process ownership, concurrency and recovery | Authorize environments and effects |
| Present a safe summary | Retain application logs and sensitive operational data under local policy |

## Relationship to other ISLAMU projects

**Event** is a source of evidence requirements, not the permanent owner of shared verification. **Configurator** provides a portability test across CLI, Terminal.Gui, browser and Avalonia surfaces. **Release Engineering** is a separate authority for release work. Its own CLI should remain usable independently of DevTools.

The first [local evaluation](RELEASE_POLICY.md#current-milestone-local-development-only) requires a portable package and an independent consumer, not a public release. Public v0.1 adoption is a separate decision. A consuming project must review the observed behavior against its own obligations before replacing its previous route. DevTools does not automatically resume or change any other project's work.

[Engineering handbook](index.md) · [Architecture](ARCHITECTURE.md) · [Consumer qualification](CONSUMER_QUALIFICATION.md)
