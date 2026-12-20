# Consumer and Platform Qualification

**No combination below is certified by this checkout.** The examples describe real differences discovered during the founding assessment. Historical package pins are evidence inputs, not versions recommended for new installations.

## Repository profiles

| Consumer | Useful discriminator | What would invalidate a generic assumption |
|---|---|---|
| ISLAMU Event | Domain and application checks for event creation; separate API and browser surfaces | A pure serialization pass cannot prove live authorization or publication. |
| ISLAMU Configurator | CLI, Terminal.Gui and Avalonia tests with a separate native helper | A helper compiled under a test directory is not necessarily a suite. A pseudo-terminal and a native window have different lifetimes. |
| ISLAMU Release Engineering | Offline tool consumption, build-only children and package checks | A passing rehearsal does not grant signing credentials or publication authority. |

Historical example: Event's pilot used TUnit 1.63.0 with MTP/TRX 2.3.3, while the inspected Configurator project used TUnit 1.81.16 and MTP/TRX 2.5.2. A reader qualified for one must not declare the other supported on the strength of a common file extension. Treat the two combinations as witnesses, not a required compatibility promise.

## Mixed solution controls

Review four questions separately. The [public Alpha/Beta example](../public/worked-examples.md#one-solution-three-requests) is synthetic; it is not a list of supported applications.

| Question | Authority | Adverse control |
|---|---|---|
| What does the request mean? | Validated catalog, reviewed compatible rows and mandatory closure | Leave only one ambiguous candidate ready. It must not win by availability. |
| Which inputs and helpers are needed? | Approved configured roots and their evaluated dependencies | Change a linked resource without changing the project file. Reject stale bytes. Build a required helper without discovering it as a test host. |
| Which cases must run? | Independent requirements and membership, then complete native discovery | Select Beta. Dropping Alpha's shared positive is wrong. Adding Alpha's unrelated denial is also wrong. |
| Which observation counts? | Qualified producer and environment, original history and settled execution | Replace an interactive test with redirected output or a device claim with a desktop build. Refuse the stronger claim. |

**Focused verification and domain comparison have different boundaries.** A structurally valid but unavailable alternative outside the required closure need not block an independently covered focus. It must remain visible for ambiguity checks. A missing required owner blocks the request. If the candidate domain cannot be accounted for, do not claim the focus is safe or silently launch a broader scan. An explicitly admitted comparison must account for the entire approved domain, including new owners and build-only helpers, before its proposal can be called complete.

For the combined example, independently expect four reviewed links, three distinct observations, and no excluded body entries. Make the last discovery wrong at equal count and observe zero execution launches across both owners. Restore the correct inputs separately and require all three observations. A verifier that always refuses is not a passing implementation.

## Support record

For each claim, preserve the tool and artifact identity, consumer revision, OS and architecture, SDK and workloads, test application framework, target and runtime, runner mode, report producer versions, selected profile and independently observed controls. Record the responsible reviewer and unresolved limitations.

Separate the tool runtime from the consumer SDK and the build target from the actual execution host. Record **inspection, build, suite execution and behavioral verification separately**. For example, cross-compilation is not an observation of a window on the target OS. A successful synthetic trial cannot populate a real consumer row. Requalify the affected combinations when their inputs, reporting behavior or environment change.

An application team may require independent results from several hosts. Preserve their artifact, revision, policy and invocation identities. Do not merge them into a single pre-execution discovery decision or treat a missing host as an optional omission.

| Profile | Necessary evidence | Explicit non-claim |
|---|---|---|
| Pure | Isolated inputs, exact intended rows, no unauthorized external resources | Provider, identity or transport behavior |
| HTTP or provider integration | Actual host and provider, fixture identity, permitted side effects, denial observations and teardown | A different deployment or elevated runtime authority |
| Browser | Actual browser build, assets, locale, service topology and session cleanup | Native desktop behavior or all assistive technology |
| Terminal | Controlled pseudo-terminal, key sequences, focus, resize and shutdown | A redirected child transcript as proof of interaction |
| Desktop | Distinguish view model, headless controls, rendered output and a native host | Installer or real display behavior from a headless pass |
| Packed tool | Trusted package restore, exact entry point and consumer-visible behavior | Authorization to publish another release |

## Extensibility rehearsal

Keep the installed tool and its dependency closure unchanged. Add one consumer capability using only consumer declarations, tests, requirements and a reviewed membership projection. Show that doctor and preview describe the intended selection, full comparison accounts for it in the wider domain, and verification observes it. Independently rename a declaration, add a stable and distinguishable parameter occurrence, and move one method between eligible owners. Include an indistinguishable changing row as a refusal control, not as evidence of supported growth.

The stale baseline should identify the mismatch. The reviewed replacement should identify the correct owner without duplication. Include the transition from one to two owners and back. A collection checked inside a single test body is not a set of independently discovered test cases.

## Platform boundaries

Qualification is per host **and** profile. Linux resource and session ownership must account for effective container limits. Windows needs evidence for descendant containment and open file handles under CI. macOS needs evidence for native app processes, permissions and filesystem behavior. Remote browsers and containers need their own resource-owner observations. A tool that starts on a platform has established startup only.

[Testing strategy](TESTING.md) · [Public configuration](../public/configuration-reference.md)
