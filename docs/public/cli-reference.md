# CLI reference

[Public documentation](README.md) · [Getting started](getting-started.md) · [Troubleshooting](troubleshooting.md)

**Contributor build, not a release.** `islamu` below stands for the approved local entry. The [built CLI](../../PROJECTS.md#serial-verification) supports static inspection, registered audits, configured builds, membership comparison and reviewed suites on provisioned Linux x64. No consumer package is available. Check the [release record](changelog/README.md) before scripting adoption.

## Choose an operation

These are illustrative requests for the [mixed solution](worked-examples.md#one-solution-three-requests). They read declarations without evaluating projects, restoring packages, probing services, discovering tests or writing files. A fact that needs a live check remains unknown.

```text
islamu --help
islamu version
islamu list --format json
islamu list capabilities --project beta
islamu describe capability beta.login
islamu explain verify beta.login --profile unit
islamu doctor verify beta.login --profile unit
islamu verify beta.login --profile unit --plan
```

Help and version need no repository. `list` reports the command inventory. List `solutions`, `projects`, `capabilities`, `suites`, `profiles`, `providers`, `frameworks`, `runtimes`, `scenarios` or `audits`. Use `describe repository` or `describe <singular-kind> <id>` for detail. `explain` describes the intended work and `doctor` reports known prerequisites. `--plan` is mandatory for `verify`; `--fast` previews advisory strength. To inspect a full comparison without starting it, use `explain compare membership`.

The [local host profile](../internal/CLI_AND_ACCESSIBILITY.md#local-inspection-profile) determines which root can be inspected. `--repository <directory>` selects that exact root; it never chooses the policy directory. Use `--solution`, `--project`, `--profile`, `--framework`, `--runtime` and `--provider` only when applicable. A list can filter by related dimensions, not its own. For example, `list providers --profile integration` is valid; `list providers --provider sqlite` is not.

## Opt-in shell completion

`completion script <shell>` writes the embedded adapter to stdout. Choose `bash`, `zsh`, `fish` or `pwsh`. It never edits a profile. This is a contributor feature on provisioned Linux; it does not install a tool. Follow the [offline binding checklist](offline-and-privacy.md#bind-an-offline-completion-session) before sourcing anything.

The adapter passes a literal partial request to `completion query <shell>` on stdin. For example, with the mixed solution's two projects, Tab after `islamu verify login --project ` can offer `alpha` and `beta`. Tab after `islamu verify login --project beta --profile ` offers only `unit`. A provider suggestion means it was declared, not that it is running. Nothing is selected by the tool. A shell may insert a unique match.

Completion also uses text to the right of the cursor. In `islamu v beta.login --project beta --plan`, press Tab immediately after `v`. Only `verify` fits the rest of that line. Change the project to `alpha` and the same edit offers nothing.

Normal query output contains one literal candidate per line. `--format json` returns the same ordered `candidates` as data. Treat an invalid frame, failed binding or timeout as no suggestions. Never execute the returned text or treat suggestions as verified requests.

## Run a registered audit

`islamu audit dependencies --format json` runs a check only if an independent local review registers that audit and approves its exact configuration. The name is illustrative; no real consumer checker ships here. `explain audit dependencies` remains static. Neither request accepts project, profile, provider, framework or runtime selectors.

Unlike inspection, `audit` writes private records. The checker sees copies of the declarations, not the checkout. It runs offline with private temporary storage. A successful result has `purpose: audit`, `strength: repository-check`, `authority: local`, `settlement: settled`, `complete: true` and `outcome: success`. It does not certify dependencies generally, verify your application, or replace required checks.

| Audit exit | Meaning |
|---|---|
| `0` | The registered check passed and its evidence was sealed. |
| `3` | A prerequisite such as approval or the checker is unavailable. |
| `4` | The lease is busy. This request started no checker. |
| `5` | The checker explicitly reported failure. Its native exit stays private. |
| `7` | The caller cancelled the audit. |
| `8` | Evidence is insufficient. Check `reasons` for an invalid response, timeout or unresolved history. |
| `9` | The reviewed inputs drifted. Review the current selection before proceeding. |
| `10` | An infrastructure failure prevented a reliable checker verdict. |
| `11` | Required output delivery failed. This does not erase the recorded decision. |

An inconsistent prior run blocks dispatch even when its record hashes match. Ask the owner to reconcile it. Do not rerun just because output was lost.

## Build a configured project

```text
islamu explain build unit --project alpha --framework net10.0
islamu build unit --project alpha --framework net10.0 --format json
```

The first request reads declarations. Only the second can start the SDK. `unit` is a declared profile, not an MSBuild property. Use `--solution`, `--project`, `--framework` and `--runtime` to distinguish whole alternatives. No `--profile`, provider, custom targets, configuration switches or forwarded arguments are accepted. A solution selector never requests a solution-wide build.

An admitted [configured build profile](configuration-reference.md#configured-build-profile) uses a private copy of approved inputs and separate Release outputs. Require exit `0`, `purpose: build`, `strength: build-only`, `authority: local`, `outcome: built`, `complete: true` and `settlement: settled`. Check the expected profile, project, framework, optional solution and runtime, observed `sdk` and `outputDigest`. No tests ran. Do not treat the digest as a reusable artifact location or permission to publish.

Invalid or ambiguous selectors exit `2`; missing approval, inputs or host support exit `3`. Busy is `4`, a failed SDK build `6`, cancellation `7`, inconsistent history, timeout or invalid output `8`, and review drift `9`. Infrastructure and delivery failures use `10` and `11`. An SDK exit of zero alone cannot qualify an output.

## Compare test membership

```text
islamu explain compare membership
islamu compare membership --format json
```

Only the second command builds projects and launches discovery. It requires a [separately provisioned domain](configuration-reference.md#3-native-declarations-and-reviewed-membership), not a list of projects inferred from yesterday's results. It rejects focus filters, `--plan`, `--fast`, and forwarded runner options. Discovery can execute initialization code. Comparison never requests test assertions, approves a proposal or updates the checkout.

Read `purpose: compare-membership`, `strength: comparison-only` and the exit together:

| Outcome | Exit | Interpretation |
|---|---|---|
| `initial` | `3` | Explicit bootstrap without a trusted projection. Review the private proposal; `complete` is false. |
| `unavailable` | `3` or a specific failure code | No usable comparison. Check `reasons` and settlement; a missing reference is not an empty baseline. |
| `changed` | `9` | A complete comparison found drift. Review the private changes even when `added` and `removed` are both zero. |
| `unchanged` | `0` | Discovered bindings cover the declared obligations and the generated bytes match both the external reference and local copy. No assertions ran. |

`added` and `removed` count **binding edges**, not test passes. `obligationsMatch` checks the current requirements; `localMatches` checks the checkout copy. Neither substitutes for the independent reference. Use the private run identified by `run` to inspect the proposal corresponding to `proposalDigest`. A busy lease, failed build, cancellation, insufficient evidence, infrastructure failure or failed delivery uses the corresponding build exit above. Never publish native discovery files.

If a previous discovery cannot be linked to a sealed, successful build of the same configured module and runtime digest, the next operation stops before launching any child (`8`, `unresolved`). Preserve the private store for investigation. Do not replace the missing build with a new one or edit the receipts to make them agree.

## Run a reviewed suite

```text
islamu explain test checks.access
islamu test checks.access --profile unit --format json
```

The first request is static. The second runs the selected **suite**, not every test in a project and not a capability. This synthetic Linux profile requires reviewed [membership](configuration-reference.md#3-native-declarations-and-reviewed-membership), matching host permissions and one portable suite configuration. It does not support a provider, a raw test filter, forwarded arguments, `--fast` or `--plan`.

All required modules must finish discovery and agree with the approved membership before any assertion starts. A shared test runs once per configured owner. If a method disappears from the last module, no assertion starts in the first module either. A failed dependency cannot release the next batch.

Read `purpose: test`, `strength: suite-only`, `outcome`, `complete` and `settlement` together. `assertionBatches` counts assertion processes; `operationsStarted` also counts builds and discovery. `passedObservations` counts only clean batches' distinct observations. Exit `0` requires full original coverage. Exit `5` preserves an original failure even if a producer retry passed. Exit `8` indicates insufficient or unresolved evidence; `9` indicates drift. A failure can be settled without complete coverage. Never infer that a broader behavior passed or that another run is safe from an incomplete result.

## Future execution and history routes

The following are alternatives, **not** steps to run in order. The current CLI rejects them. A preview never falls through to execution.

| Proposed invocation | What it may do | What success does not prove |
|---|---|---|
| `islamu verify beta.login --profile unit` | Check the complete reviewed behavior against the selected inputs and environment | A different profile passed or the change may merge |
| `islamu verify beta.login --profile unit --fast` | Use incremental build feedback with the same required behavior | Fresh verification or permission to omit tests |
| `islamu status` / `islamu evidence <run-id>` | Inspect local records without starting work | A new observation, or that the original operation passed |
| `islamu resume <run-id>` | Check exclusive ownership and the exact recorded state before any continuation | Permission to repeat a step whose outcome is unknown |

## Inspecting a request

`login` alone is ambiguous even if only one application is ready. `describe` can show candidates without choosing one. Choose a qualified ID or refine by project. Choose a complete combination of profile, target and other required values, not an arbitrary mix of independently valid values.

`--project` identifies the subject; it does not remove other required test owners. The current directory, alphabetical order and last successful run do not settle ambiguity. Explicit `verify --interactive` is for human selection only. Cancellation or declining confirmation starts nothing. Completion can suggest candidates but cannot grant access.

## Requests that must stop

- Unknown commands, repeated or incompatible options, arbitrary executable paths or forwarded child arguments. A typo must not select a default operation.
- Response-file syntax such as `@request.rsp`. The CLI must reject the request without opening the file.
- Combining membership comparison with preview, a focus filter or fast feedback. Use the separate `compare membership` operation only when authorized.
- Filtering an aggregate down to one of its mandatory members, or substituting a provider because the intended one is unavailable.
- Resuming with different selection arguments, a path instead of a run ID, changed inputs or uncertain earlier effects.

## Reading the output

- **Interactive terminal:** look for the durable final statement, not an animation or a completed build row.
- **Plain text:** use an ordered, non-animated summary for redirected output, screen readers and review. Color must not be required.
- **Structured output:** read the result for the operation you requested. Never scrape human output.

`--format auto` and `--format plain` use non-animated text in this build. For `--format json`, require one [version 1 document](../../schemas/result.schema.json) on standard output, at most 256 KiB including its final newline. Do not combine JSON with display switches. Reject truncation, duplicate properties, unknown versions and inconsistent exit status. If `complete` is false, repeat the same list or description with `--cursor <nextCursor>` until complete. A stale cursor requires fresh inspection, not execution from a partial list.

For static inspection, exit `0` means the inspection succeeded, **not** that the work is approved. A preview may report `readiness: blocked` or `unknown`. Exit `2` means usage or selection failed; `3` means unavailable inputs, a blocked diagnosis or an answer too large to deliver. Cancellation, infrastructure and delivery failures use `7`, `10` and `11`. A failed delivery may leave no usable document.

A preview's `selectionRef` identifies the selected intent. It is not consent, an access grant or proof that source bytes are unchanged. The future execution option `--expect-selection` is unavailable. Never turn displayed text into a command.

For a resolved verification or suite request, `owners` cannot be empty. Check each owner’s project, framework, profile, provider and runtime against the required `edges`. Count each distinct occurrence once per configuration. In the [combined example](worked-examples.md#one-solution-three-requests), Alpha supplies two observations and Beta one. Swapping those counts is wrong even though the total remains three. Build and audit descriptions have no test owners.

[Verification and trust](verification-and-trust.md) · [Offline operation and privacy](offline-and-privacy.md)
