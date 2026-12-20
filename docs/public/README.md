# Public Documentation

Welcome to the public guides for **ISLAMU DevTools**. This repository is open-source (MIT) for full supply-chain transparency and is scoped strictly as **internal developer tooling for ISLAMU (`islamu-ngo/*`) repositories**.

**No consumer release is recorded.** The checkout has a runnable qualification lab, not an installed `islamu` command. Start with the [release record](changelog/README.md) before changing any manifest. The examples below explain the intended contract.

The focus is **.NET only**. One solution might contain an API, Blazor UI, desktop client, console utility and shared library. You should be able to check one declared behavior without preparing every unrelated application. But if that behavior requires two applications, both must supply evidence. [Follow one request through a mixed solution](worked-examples.md#one-solution-three-requests).

Being able to inspect a declaration, build a project, execute a suite and verify a behavior are four different outcomes. A framework name on this site is an example, not a support promise.

## Guide Map

| Guide | Who It Is For | What You Will Accomplish |
|---|---|---|
| **[Getting Started](getting-started.md)** | Repository maintainers | Check package readiness before changing a manifest. |
| **[Release Lifecycle](release-lifecycle.md)** | Repository maintainers and operators | Distinguish publication from adoption and review an upgrade. |
| **[CLI Reference](cli-reference.md)** | Developers and CI authors | Compare the intended operations and their effects. |
| **[Configuration Reference](configuration-reference.md)** | Scope owners | Separate reviewed obligations from native declarations. |
| **[Verification & Trust](verification-and-trust.md)** | Reviewers | Understand the limits of a pass. |
| **[Worked Examples](worked-examples.md)** | Contributors | Decide what to do with a partial or conflicting result. |
| **[Offline & Privacy](offline-and-privacy.md)** | Operators | Prepare isolated use without exposing sensitive data. |
| **[Troubleshooting](troubleshooting.md)** | Everyone | Investigate failure without unsafe repetition. |
| **[Changelog](changelog/README.md)** | Adopters | Confirm the distribution status. |

**Availability:** DevTools v0.1 is not released in this checkout. The command names and examples below describe the intended experience. Continue using the current instructions in your own repository.

## Three questions to ask of any result

- **Purpose:** Was this a preview, a quick check, a verified request or an inspection of history?
- **Evidence:** Which required behaviors ran on which inputs, and what was omitted?
- **Authority:** Who is entitled to accept this result? A local check never grants permission to merge or publish.

When a result says a behavior is unproved, that is different from observing a product failure. The safest next step depends on which happened.

For contributors changing the tool itself, use the [engineering handbook](../internal/index.md).
