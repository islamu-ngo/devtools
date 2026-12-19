# Consumer and Platform Qualification

**No combination below is certified by this checkout.** The examples describe real differences discovered during the founding assessment. Historical package pins are evidence inputs, not versions recommended for new installations.

## Repository profiles

| Consumer | Useful discriminator | What would invalidate a generic assumption |
|---|---|---|
| ISLAMU Event | Domain and application checks for event creation; separate API and browser surfaces | A pure serialization pass cannot prove live authorization or publication. |
| ISLAMU Configurator | CLI, Terminal.Gui and Avalonia tests with a separate native helper | A helper compiled under a test directory is not necessarily a suite. A pseudo-terminal and a native window have different lifetimes. |
| ISLAMU Release Engineering | Offline tool consumption, build-only children and package checks | A passing rehearsal does not grant signing credentials or publication authority. |

Historical example: Event's pilot used TUnit 1.63.0 with MTP/TRX 2.3.3, while the inspected Configurator project used TUnit 1.81.16 and MTP/TRX 2.5.2. A reader qualified for one must not declare the other supported on the strength of a common file extension. Treat the two combinations as witnesses, not a required compatibility promise.

## Support record

For each claim, preserve the tool and artifact identity, consumer revision, OS and architecture, SDK and workloads, test application framework, target and runtime, runner mode, report producer versions, selected profile and independently observed controls. Record the responsible reviewer and unresolved limitations.

| Profile | Necessary evidence | Explicit non-claim |
|---|---|---|
| Pure | Isolated inputs, exact intended rows, no unauthorized external resources | Provider, identity or transport behavior |
| HTTP or provider integration | Actual host and provider, fixture identity, permitted side effects, denial observations and teardown | A different deployment or elevated runtime authority |
| Browser | Actual browser build, assets, locale, service topology and session cleanup | Native desktop behavior or all assistive technology |
| Terminal | Controlled pseudo-terminal, key sequences, focus, resize and shutdown | A redirected child transcript as proof of interaction |
| Desktop | Distinguish view model, headless controls, rendered output and a native host | Installer or real display behavior from a headless pass |
| Packed tool | Trusted package restore, exact entry point and consumer-visible behavior | Authorization to publish another release |

## Extensibility rehearsal

Keep the installed tool and its dependency closure unchanged. Add one consumer capability using only test declarations, requirements and a reviewed membership projection. Show that doctor, preview, comparison and verification agree on the new scope. Independently rename a declaration, add a parameter occurrence and move one method between eligible owners.

The stale baseline should identify the mismatch. The reviewed replacement should identify the correct owner without duplication. Include the transition from one to two owners and back. A collection checked inside a single test body is not a set of independently discovered test cases.

## Platform boundaries

Qualification is per host **and** profile. Linux resource and session ownership must account for effective container limits. Windows needs evidence for descendant containment and open file handles under CI. macOS needs evidence for native app processes, permissions and filesystem behavior. Remote browsers and containers need their own resource-owner observations. A tool that starts on a platform has established startup only.

[Testing strategy](TESTING.md) · [Public configuration](../public/configuration-reference.md)
