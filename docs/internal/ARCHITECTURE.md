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

`CatalogValidation` indexes declarations privately before checking references. A leaf verification or suite configuration names its exposing project; its obligations bind scenarios to configured test modules, which need not be that project. An aggregate instead names member configurations. Related projects are descriptive, not scheduling edges.

`ConfigurationGraph` and `WorkPlan` traverse the same `ConfigurationRow.Dependencies`. Every member and prerequisite must target the same operation as its parent. Checking each edge before the nonrecursive cycle check keeps the entire transitive closure within the requested operation. A build depending on a verification row or an audit depending on a verification aggregate invalidates the catalog. Dropping those assertions during planning would silently discard a declared obligation. SDK build dependencies remain separate.

Only a fully valid generation becomes frozen indexes with immutable alternatives and reverse membership. Exact lookup and qualified-name shorthand return candidates, never a dispatch decision. Duplicate identities, case aliases, invalid roles, missing obligations, cycles and over-budget input leave no partial catalog. The current bounds are 100,000 declarations, 100,000 configurations and 100,000 combined relationship entries. File admission and execution are separate work.

### Resolving a declaration

[SelectionResolver](../../src/DevTools.Core/Selection/SelectionResolver.cs) binds a catalog to the captured declaration and policy digests. Both partial and precise requests go through the same whole-row constraint check. `SelectionDecision` is a closed hierarchy: `SelectionProblem` supplies the reason and alternatives, while only `ResolvedRequest` has a `WorkPlan` and reference. No compatibility match, several subjects and several alternatives for one subject are distinct outcomes. A default matters only in the last case and only if it survived every explicit constraint.

The internal decision includes **unfiltered** candidates and conflicts. The caller must enforce visibility before presentation. The optional visible set limits only spelling advice (at most three same-kind IDs, at most one edit away); it cannot remove an ambiguous competitor. No host probe or readiness flag enters resolution.

`WorkPlan` visits prerequisites and aggregate members before their dependents. It retains each source configuration → scenario → observation relationship. Only observations with the same configured module and occurrence key are shared. The plan identifies directly containing aggregates excluded from a member choice. Each selection fact names its source row and whether it was explicit, unique, defaulted or required. Effects describe what the selected rows need, not what the host permits.

#### Selection reference v1

`v1:` followed by the lowercase SHA-256 digest of the following UTF-8 records without a BOM. Every line, including the last, ends in LF. Fields are separated by `|`; absent optional axes use empty fields. All variable fields are validated ASCII IDs, lowercase digest text, fixed tokens or the default bit. Delimiters cannot appear in IDs. The notation below names fields, not literal example values.

```text
selection-v1
repository|repository-id
declarations|declaration-digest
policy|policy-digest
intent|operation|strength|canonical-subject|selected-row
row|key|operation|subject|solution|project|profile|framework|provider|runtime|default-bit
member|source-row|member-row
prerequisite|source-row|required-row
edge|source-row|scenario|owner-project|owner-profile|owner-framework|owner-provider|owner-runtime|occurrence
effect|effect-token
```

Emit all selected rows by ordinal key (`1` for default, `0` otherwise). Visit those rows again in the same order, emitting each row's members then prerequisites by ordinal target key. Emit all edge lines in ordinal order of the complete encoded line, then distinct effect tokens in ordinal order. Operations are `audit`, `build`, `test`, `verify`; strengths are `verified` and `advisory`; effects are `assert`, `audit`, `build`, `discover`, `provider`. Input shorthand, origin annotations, display fields, clock and observed readiness are not added to these bytes.

The [independent vectors](../../tests/DevTools.Tests/SelectionCorpus.json) bind `beta.login` and `shared.access` with synthetic declaration and policy digests of 64 `a` and 64 `b` characters respectively. Matching the reference is necessary when relying on a preview, but admission still has to recheck authority and current inputs.

### Policy input and custody

[RepositoryRoot](../../src/DevTools.Execution/Policy/RepositoryRoot.cs) binds a provisioned Linux x64 root rather than searching parents for authority. The host provides canonical directories and a trusted invocation directory. Nested tool manifests and ambiguous roots are refusals. The Linux reader opens components relative to directory handles without following symlinks. It checks file kind, link count, size, mount and change metadata, and compares a second capture before returning a snapshot. Unsupported host profiles are not qualified by these checks.

[PolicyReader](../../src/DevTools.Execution/Policy/PolicyReader.cs) binds strict, source-generated version 1 inputs. The repository document declares available resources. Requirements join by configuration key and must consume every verification or suite row exactly once. `ResourceCatalog.TryCreate` remains the only graph admission path. The static reader does not open declared project locators, expand globs, run git or evaluate a project.

The [schema comparison](TESTING.md#static-policy-controls) uses a separate test-only implementation. `Corvus.Text.Json.Validator` is not part of the reader, the production runtime, the independent laboratory or the two native producer applications. The test project targets .NET 11 and consumes compatible `net10.0` validator assets.

Only the host supplies `PolicyLocation` and `HostRestrictions`. The local directory and record must belong to the effective user with no group or other access. Protected input must match the provisioned owner and reside on a read-only mount. A self-declared tier does not confer that authority. [PolicyResolver](../../src/DevTools.Core/Policy/PolicyResolver.cs) compares root, repository, base, reviewer, producer, validity and revocation age, then checks each required configuration, its effects, host limits and any registered audit. It can refuse the selection, never replace it. Static review can establish agreement of the approved membership documents but never freshness of the candidate inventory.

The declaration generation is SHA-256 over the two raw 32-byte digests in repository, requirements order. An external record binds the policy generation to the host generation followed by the record digest, hashed the same way. Without a record only the host generation is used and inspection reports missing approval. An earlier selection cannot be applied to a newly read snapshot.

Selection itself stays in memory. `PolicySnapshot.Inspect` reopens the bounded files through their original roots before checking authority. It compares file identity, version and byte digests with the first capture. A changed declaration or approval blocks a retained selection, even if the caller never asked for a fresh snapshot. Lost custody fails the read. These checks do not substitute for admission at dispatch.

### Public grammar and target binding

[CompositionRoot](../../src/DevTools.Cli/CompositionRoot.cs) wires a single [System.CommandLine model](../../src/DevTools.Cli/Grammar/CommandModel.cs) to inspection and admitted execution. The grammar produces a typed purpose, subject and constraints. The CLI asks the existing resolver for whole alternatives, then checks the exact resolved plan under policy custody. A projection cannot replace a missing owner or turn a declaration into a passing observation. Plain text and [JSON](../../schemas/result.schema.json) share the same decision.

For the execution design, Bullseye receives internally selected targets, not a forwarded user argument list. Exposing its own command switches would give callers another way to influence execution.

An invocation-local target collection is derived from one admitted description. Use explicit dependencies for the whole-selection barrier. Never depend on alphabetical order, incidental registration order or the first target that finishes.

### Native evaluation and outputs

[WorkPlan](../../src/DevTools.Core/Selection/WorkPlan.cs) keeps distinct configured roots separate from occurrence edges. A profile must resolve one approved project row with a framework before the local build route may start. A solution selector constrains membership, never launches a solution build. [InputSnapshot](../../src/DevTools.Execution/Builds/InputSnapshot.cs) materializes only externally bound bytes, including linked assets and helper sources. Neither source discovery by extension nor an ambient fallback is permitted.

[SdkBuild](../../src/DevTools.Execution/Builds/SdkBuild.cs) drives one serial `dotnet msbuild` process. Pass shared properties to restore (`-rp:`) and build (`-p:`) but select `TargetFramework` only for the inner build. Otherwise a single-framework restore can reject a correct multi-target lock. [BuildInspection](../../src/DevTools.Execution/Builds/BuildInspection.cs) compares post-target properties, selected items, locked assets, the `Build` result and copied files. [OutputBinding](../../src/DevTools.Execution/Builds/OutputBinding.cs) binds relative paths and exact bytes, retaining file identity to detect replacement even if contents are restored.

Use the consumer's evaluated SDK configuration rather than reconstructing imports from raw project XML. Bind the configuration, target framework, runtime identifier when relevant, effective properties, workload selection, input boundary and actual build outputs. One project can yield multiple eligible roots. Two projects can share a short assembly name without sharing an identity.

Output isolation and source freshness solve different problems. A private output directory avoids conventional-output reuse; it cannot prove that a generator did not read an untracked input or that a linked source was stable during compilation. Declare supported input boundaries. Refuse verified execution when a relevant external input cannot be accounted for.

### Evidence and publication

[ModuleRun](../../src/DevTools.Execution/Membership/ModuleRun.cs) uses the same lease, operation dispatcher, child custody and journal as a configured build. The host supplies the candidate directory and separately pinned package archives. Each discovered owner is bound to the exact build run and read-only output closure. [MembershipComparison](../../src/DevTools.Core/Membership/MembershipComparison.cs) checks required and observed relationships without doing I/O. [MembershipProposal](../../src/DevTools.Execution/Membership/MembershipProposal.cs) compares the deterministic projection with both the external reference and local copy. It publishes only to the private final discovery payload. See the [evidence contract](EVIDENCE_CONTRACT.md#local-membership-comparison) for the claim boundary.

Suite and capability requests reuse that coordinator with a reviewed selection, not a second scheduler. [LocalExecution](../../src/DevTools.Execution/Operations/LocalExecution.cs) checks an optional execution pin against the complete resolved intent. Policy must admit every row including aggregate members and prerequisites. A [selection freeze](../../src/DevTools.Core/Evidence/SelectionFreeze.cs) requires every scenario-to-occurrence edge, the complete discovered membership of each contributing owner and agreement with the approved projection. Only then may the coordinator prepare all exact UID batches. The [companion reader](../../src/DevTools.Execution/Evidence/CompanionReader.cs) binds native observations; Core decides whether the original history qualifies. A suite or member pass never implies aggregate coverage.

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
