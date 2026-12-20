# Platform Architecture

**Status:** selected responsibilities for the first DevTools release. This is a design document. Refer to [PROJECTS.md](../../PROJECTS.md) for implemented surfaces.

## 1. System boundary

DevTools is intended to ship as an independently versioned .NET local tool. A repository pins and invokes the package. Its application projects do not reference the tool. A consumer's production dependencies, domain types, authentication services and business handlers never become required dependencies of the shared host.

```text
developer / CI / operator
        │
        ▼
System.CommandLine → typed request ── inspection ──► bounded read-only result
        │
        ▼
consumer policy + configured owners + environment admission
        │
        ▼
one admitted work description ─────► expected evidence
        │                                   │
        ▼                                   │
Bullseye dependencies                       │
        │                                   │
        ▼                                   ▼
native SDK and test applications ───► reconcile and settle
                                            │
                     ┌──────────────────────┼──────────────────────┐
                     ▼                      ▼                      ▼
               Spectre.Console          plain text           structured JSON
```

The host can expose multiple surfaces without a second execution language. Code that interprets a test result does not know which rendering mode is active. The renderer cannot choose a broader suite or mark an invocation complete.

## 2. Four different relationships

| Relationship | Owner | Example |
|---|---|---|
| Build dependencies | .NET SDK, MSBuild and NuGet | Two test projects depend on one production library. |
| Behavioral prerequisites | Consuming repository | A scope requires a positive outcome and a denial. |
| Target dependencies | Bullseye | Both discoveries must complete before admission to execution. |
| Evidence dependencies | DevTools | The observed method, labels, configured module, attempt and binary must agree. |

Combining these graphs creates hidden coupling. A project reference cannot tell the tool whether a test is mandatory. A target completing does not make its report trustworthy. A journal describes observed work; it does not become an alternative scheduler.

## 3. Decisions at each boundary

### Resource catalog

[ResourceCatalog](../../src/DevTools.Core/Catalog/ResourceCatalog.cs) is the implemented, effect-free part of Core. `ResourceKey` binds repository, kind and canonical ID. `OwnerRole` identifies accountability; `ProjectRole` describes a project's function. Neither the display text nor the locator participates in identity. An occurrence key describes a reviewed observation, not a native runner UID.

`CatalogValidation` indexes declarations privately before checking references. A leaf configuration names its exposing project; its obligations bind scenarios to configured test modules, which need not be that project. An aggregate instead names member configurations. `ConfigurationGraph` checks members and prerequisites together without recursion. Related projects are descriptive, not scheduling edges.

Only a fully valid generation becomes frozen indexes with immutable alternatives. Exact lookup and qualified-name shorthand return candidates, never a dispatch decision. Duplicate identities, case aliases, invalid roles, missing obligations, cycles and over-budget input leave no partial catalog. The current bounds are 100,000 declarations, 100,000 configurations and 100,000 combined relationship entries. File admission, selection and execution are separate work.

### Public grammar and target binding

System.CommandLine parses a bounded request. The coordinator resolves the purpose, strength, profiles, permitted effects and relevant consumer inputs. Bullseye receives internally selected targets, not a forwarded user argument list. Exposing its own command switches would give callers another way to influence execution.

An invocation-local target collection is derived from one admitted description. Use explicit dependencies for the whole-selection barrier. Never depend on alphabetical order, incidental registration order or the first target that finishes.

### Native evaluation and outputs

Use the consumer's evaluated SDK configuration rather than reconstructing imports from raw project XML. Bind the configuration, target framework, runtime identifier when relevant, effective properties, workload selection, input boundary and actual build outputs. One project can yield multiple eligible roots. Two projects can share a short assembly name without sharing an identity.

Output isolation and source freshness solve different problems. A private output directory avoids conventional-output reuse; it cannot prove that a generator did not read an untracked input or that a linked source was stable during compilation. Declare supported input boundaries. Refuse verified execution when a relevant external input cannot be accounted for.

### Evidence and publication

Discovery, execution and report parsing have separate failure modes. The [evidence contract](EVIDENCE_CONTRACT.md) owns acceptance. The [execution owner](EXECUTION_AND_RECOVERY.md) binds observations to operations and confirms child state. A renderer consumes the settled result. Any transient messages before that point are provisional.

### Host and platform differences

An operation might only need a local test executable, or it may own browser processes, terminal state or a native window. A platform-specific component is justified when the OS changes what can be observed or controlled. Declaring a platform target does not prove child ownership on that platform. See [Consumer qualification](CONSUMER_QUALIFICATION.md).

## 4. What does not belong in the host

- An Event or Configurator class inventory, inferred tenant authority, application-specific test assertions or implicit product credentials.
- A custom compiler, package resolver, native test runner or second target executor.
- An executable plugin or command string read from an untrusted repository descriptor.
- A renderer that writes the durable verdict or automatically retries work.
- A mandatory hosted service for prepared local verification.

Separate assemblies can enforce valuable boundaries, but a directory diagram is not itself a design. Split components when the boundary is independently reviewable and can be tested, not to imitate the layers of an application.

## 5. Build-time conventions are a separate trust decision

A local tool runs on explicit invocation. A shared package containing MSBuild imports can affect IDE evaluation and transitive consumers before a contributor asks for anything. If reusable build defaults become necessary, evaluate them as a separately pinned distribution with explicit import scope. The local tool must not silently install those defaults.

[Decision records](adr/README.md) · [Security model](SECURITY_MODEL.md) · [Developer guide](DEVELOPER_GUIDE.md)
