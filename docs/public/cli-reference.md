# CLI reference

[Public documentation](README.md) · [Getting started](getting-started.md) · [Troubleshooting](troubleshooting.md)

**Proposed interface, not executable instructions.** `islamu` stands for the independently approved repository-local entry point. No public binary, option spelling, exit-code table or output schema is released here. Check the [release record](changelog/README.md) before scripting any operation.

## Choose an operation

These are illustrative requests for the [mixed solution](worked-examples.md#one-solution-three-requests). They read declarations without evaluating projects, restoring packages, probing services, discovering tests or writing files. A fact that needs a live check remains unknown.

```text
islamu --help
islamu describe capability beta.login
islamu explain verify beta.login --profile unit
islamu doctor verify beta.login --profile unit
islamu verify beta.login --profile unit --plan
```

`list` and `describe` show available resources. `explain` describes the intended work and `doctor` reports known prerequisites. `--plan` previews the requested strength. To inspect the boundary of a full comparison without starting it, use `explain compare membership`.

The following are alternatives, **not** steps to run in order.

| Proposed invocation | What it may do | What success does not prove |
|---|---|---|
| `islamu compare membership` | Evaluate, build and discover across the entire approved candidate domain; show differences without running assertions or writing approvals | A suite passed or the new inventory is trusted |
| `islamu verify beta.login --profile unit` | Check the complete reviewed behavior against the selected inputs and environment | A different profile passed or the change may merge |
| `islamu verify beta.login --profile unit --fast` | Use incremental build feedback with the same required behavior | Fresh verification or permission to omit tests |
| `islamu test editor-pure` | Execute the named, bounded suite | Independent behavior coverage |
| `islamu build production` | Compile the declared roots for a build profile | Test execution |
| `islamu audit dependencies` | Check an allowlisted repository property | General security clearance |
| `islamu status` / `islamu evidence <run-id>` | Inspect local records without starting work | A new observation, or that the original operation passed |
| `islamu resume <run-id>` | Check exclusive ownership and the exact recorded state before any continuation | Permission to repeat a step whose outcome is unknown |

## Inspecting a request

`login` alone is ambiguous even if only one application is ready. `describe` can show candidates without choosing one. Choose a qualified ID or refine by project. Choose a complete combination of profile, target and other required values, not an arbitrary mix of independently valid values.

`--project` identifies the subject; it does not remove other required test owners. The current directory, alphabetical order and last successful run do not settle ambiguity. Explicit `verify --interactive` is for human selection only. Cancellation or declining confirmation starts nothing. Completion can suggest candidates but cannot grant access.

## Requests that must stop

- Unknown commands, repeated or incompatible options, arbitrary executable paths or forwarded child arguments. A typo must not select a default operation.
- Combining membership comparison with preview, a focus filter or fast feedback. Use the separate `compare membership` operation only when authorized.
- Filtering an aggregate down to one of its mandatory members, or substituting a provider because the intended one is unavailable.
- Resuming with different selection arguments, a path instead of a run ID, changed inputs or uncertain earlier effects.

## Reading the output

- **Interactive terminal:** look for the durable final statement, not an animation or a completed build row.
- **Plain text:** use an ordered, non-animated summary for redirected output, screen readers and review. Color must not be required.
- **Structured output:** read the result for the operation you requested. Never scrape human output.

For proposed `--format json` output, require one complete versioned document on standard output, separate from diagnostics. Reject truncation, duplicate properties, unknown versions and inconsistent exit status. Follow all pages needed for a decision under the same generation. A stale cursor requires fresh inspection, not execution from a partial list.

A preview's `selectionRef` can be supplied with `--expect-selection` to reject a changed selection. It is not consent, an access grant or proof that source bytes are unchanged. Recheck purpose, strength, scope, original outcome and settlement. Reading a failed run successfully is not a successful verification. Never turn displayed text into a command.

[Verification and trust](verification-and-trust.md) · [Offline operation and privacy](offline-and-privacy.md)
