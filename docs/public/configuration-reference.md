# Configuration Reference

[Public documentation](README.md) · [Getting started](getting-started.md)

**Selected ownership model; no configuration schema is released yet.** The following describes the information a repository must supply. It is not a set of filenames or properties to paste into a checkout.

### Static inputs under development

The Linux x64 reader checks the version 1 documents below. Each is UTF-8 JSON, at most 1,048,576 bytes and 32 nesting levels. Duplicate properties, unknown fields and explicit nulls are refused. Omit an optional field instead of setting it to null. The linked Draft 2020-12 schemas describe the proposed shapes. A schema can check that a project ID is well formed, but only the reader can check that the project exists in the declared catalog. Neither check grants permission to run tests.

| Input | Who supplies it | What it can establish |
|---|---|---|
| [`.islamu/devtools/repository.json`](../../schemas/repository.schema.json) | Repository team | Resource IDs, relative locators, input files, configured rows, effect requests, limits and optional trait names. |
| [`.islamu/devtools/requirements.json`](../../schemas/requirements.schema.json) | Requirement owners | Claims, positive and denial scenarios, configured evidence owners, defaults, required members and omissions. |
| [`.islamu/devtools/membership.json`](../../schemas/membership.schema.json) | Consumer reviewers | Local copy of the proposed or reviewed projection. It is not the independent reference. |
| [`approval.json`](../../schemas/approval.schema.json) | Independent host provisioning, outside the checkout | Which exact declarations, configurations, producer, base and reviewed membership digest the named reviewer accepted for one root and time window. |

A default is a choice, not permission. For example, a default unit check can resolve even when an alternative requires an unavailable database. Choosing the database configuration still requires its own approval and effect limits; a refusal never changes it back to the unit check.

Local workstation review cannot substitute for protected CI review. Protected input requires a read-only mount. No public option can select a different approval file. Static inspection does not run consumer code or prove membership. A changed input requires a fresh inspection and comparison.

## 1. Repository identity and eligibility

The consuming team identifies a trusted repository, comparison revision, solution or project roots, supported build combinations and eligible test profiles. Declare permitted effects independently from project names. A utility built beside tests may be a fixture, not a test suite. A project with two target frameworks may require two separate observations.

| Concept | Meaning | Example |
|---|---|---|
| Capability | The question a contributor asks | Can the editor reject invalid configuration? |
| Scenario | One required situation or outcome | Required setting is missing. |
| Occurrence | A distinct test observation | Missing setting in a fresh workspace. |
| Configured owner | The admitted test module and build combination | Validation tests, Release, one target framework. |
| Profile | Permitted environment and effects | Pure logic with synthetic inputs; no external storage. |
| Omission | A claim not being made | A native file dialog was not exercised. |

### Names, locations and evidence owners

The [catalog](../../src/DevTools.Core/Catalog/ResourceCatalog.cs) distinguishes a resource by repository, kind and declared ID. Moving a project file changes its locator, not its identity. Two projects may both display “Account”. Neither the label nor a directory identifies which one you mean.

Use 1–128 ASCII characters. Each dot-separated segment starts with a letter or digit and continues with letters, digits, `-` or `_`. Capabilities, suites and scenarios have exactly two segments, such as `alpha.login`. A short name such as `login` can refer to **both** `alpha.login` and `beta.login`. A misspelling such as `typo.login` never falls back to `login`. Comparisons are exact; declarations differing only by case within one kind are invalid.

A project can expose a capability whose evidence comes from another project's test module. A helper cannot supply that evidence. An aggregate names required member configurations rather than a single exposing project. A dangling member, cycle or conflicting default invalidates the entire catalog. These are in-memory checks, not permission to build, provision or run anything.

Members and prerequisites must stay within the requested operation. A build or read-only audit cannot acquire test assertions by depending on a verification claim, even indirectly. The catalog rejects that declaration rather than running extra work or silently omitting the prerequisite. This rule does not change ordinary SDK project references.

### Choosing one configuration

The resolver checks a **whole declared combination**. If the alternatives are PostgreSQL on Linux and SQLite on Windows, choosing Windows identifies SQLite. Asking for PostgreSQL on Windows is incompatible. The fact that both values exist separately is not enough.

An exact project or profile can distinguish two claims. A default cannot: only after one claim remains can its single compatible default choose an alternative. Neither readiness nor declaration order breaks a tie. Spelling suggestions are limited to visible resources and never select one. A hidden competitor still prevents a unique choice.

In the [synthetic examples](../../tests/DevTools.Tests/SelectionCorpus.json), `beta.login` requires a positive observation from Alpha and a denial from Beta. Taking every test in Alpha would add an unrelated denial. Taking only Beta's tests would omit the positive. The separate `shared.access` aggregate requires both claims: four scenario relationships, but only three observations because the positive is shared. Selecting one member cannot satisfy the aggregate.

A complete choice carries a versioned selection reference. Equivalent shorthand and full IDs give the same reference for the same resolved plan. A changed declaration generation, policy, verification strength or evidence binding requires a new comparison. The reference does not grant consent, prove availability or establish that a test ran. This logic is available in Core, not yet as an installed command.

### Configured build profile

For the current Linux contributor build, declare a `build` row with a project, profile, explicit framework and only the `build` effect. The solution and runtime are optional constraints. List the project, helper projects, linked inputs, locks and effective configuration files in `inputs`. Give helpers the `helper` role; do not make them test owners.

The external host owner must independently review the exact source set and SDK imports. In `host.json` replace `auditHost` with [executionHost](../internal/EXECUTION_AND_RECOVERY.md#local-declaration-audit), retaining its private store and isolation settings. Supply `checks` and `builds` arrays, empty for an unused operation. A build registration has:

| Field | Reviewed value |
|---|---|
| `configuration` | One configured row ID, also authorized by the external approval and host permissions |
| `sdkVersion` | Exact installed SDK version matching the root `global.json` with `rollForward: disable` |
| `frameworkMoniker` | Effective framework identity, e.g. `.NETCoreApp,Version=v11.0`, separate from the declared alias |
| `outputType` | `Library` or `Exe` |
| `inputs` | Map from approved relative paths to lowercase SHA-256 digests, including `global.json`, `NuGet.Config`, project files, locks, linked sources, resources and effective directory imports |

Use the reviewed, package-free SDK profile with offline sources only. A registration admits at most 4,096 nonempty files, 1 MiB per file and 32 MiB total. Do not authorize arbitrary tasks, external reads, custom SDK search paths, uncontrolled generators or secrets. An unexpected nearer SDK or directory policy file blocks the request. The built-in trial covers synthetic .NET 10 and .NET 11 targets on a provisioned .NET 11 SDK, not a real consumer, a new workload installation or a protected CI verdict.

## 2. Human requirements

Name each required behavior, why it is necessary, any prerequisites, the permitted profile and the person or team who can review a change. Describe the expected adverse outcome as carefully as the positive one. A count does not explain why a case matters.

Avoid machine paths, credentials, test argument values, arbitrary executable strings and personal identifiers. Repository configuration may narrow what is allowed. It cannot grant permissions the host or CI owner did not authorize.

## 3. Native declarations and reviewed membership

Tests carry safe labels describing their behavioral identity. A generated review projection connects those identities to their scenarios and configured owners. It is derived from discovery, not from a hand-maintained list of class names.

The [comparison command](cli-reference.md#compare-test-membership) uses the repository's `traits` mapping. The default names are `islamu.claim`, `islamu.scenario`, `islamu.occurrence` and `islamu.secondary`. Require one qualified claim, one qualified primary scenario and one safe occurrence ID per row. Only the optional secondary key can repeat, once for each additional distinct scenario. The current profile refuses other traits, parameterized or generic methods, ambiguous rows and empty modules. Do not put personal information or test arguments in identifiers.

### Local comparison prerequisites

The host owner, not a command-line option, supplies `executionHost.comparison` in the external local policy:

- `domain`: one clean, relative source directory containing every eligible test project. The tool accounts for every file there against `inputs`. Keep caches and build outputs outside it. A new unaccounted project blocks the comparison even if the three checkout documents are unchanged.
- `packages`: exact lowercase archive filenames mapped to independently reviewed SHA-256 values. Place those files under the private policy directory's `packages/`, not in the checkout. The current Linux fixture uses SDK `11.0.101`, `net11.0`, TUnit Engine, Assertions and Core `1.95.8`, and Microsoft.Testing.Platform, its MSBuild package and Microsoft.Testing.Extensions.TrxReport.Abstractions `2.5.3`. This is a fixed offline producer profile, not a general package source.
- `initial`: `true` only for an explicitly authorized first proposal with neither membership file present. This does not bypass host registration, declaration approval, root binding, expiration or revocation checks. For normal comparison use `false` and supply the reviewed `membership.json` alongside `approval.json`, matching its `membershipDigest`.

Use one explicit `build` configuration per eligible `test-module` and profile, with project, framework, `effects: ["build","discover"]`, an approved `Exe` registration, and matching permissions and configuration IDs. This is separate from the standalone build-only row. Only pure, portable test modules without a required provider or runtime are qualified here. All required owners must be accounted for. The host can admit at most 64 modules and 128 MiB of captured inputs across registrations. A helper is never a discovery target.

The reviewer checks the **current** declaration digests and admitted inputs before any evaluation. Keeping the independently reviewed previous membership digest and file separate allows comparison of changed declarations without authorizing the candidate to replace its own baseline. A static `membership-reviewed` reason refers only to the reviewed documents. It is not evidence that the workspace still builds or that discovery would agree now.

| Change under review | Question for the reviewer |
|---|---|
| Method renamed | Do the same behaviors and assertions remain? |
| Parameter row added | Is this a new required observation, and is its label stable and non-sensitive? |
| Test moved between projects | Did the old occurrence disappear and the new one appear exactly once? Did the runtime or profile change? |
| Scenario removed | Who approved the change in product behavior? The generator cannot answer this. |
| New eligible project | Was the entire candidate set examined, not just owners in the old inventory? |

Keep the previous reviewed reference available independently of the proposed changes. Removing both a requirement and a test can leave the new files consistent but wrong. An unavailable comparison base is a review gap, not an empty previous list.

## 4. Local prerequisites and resources

Document what may be evaluated or started, the maximum permitted resources, how shared work is admitted and where private evidence belongs. Local restrictions can make a profile unavailable. They must not silently substitute a different test, reduce coverage or broaden access.

See [Offline operation and privacy](offline-and-privacy.md) before sharing any configuration or evidence.
