# Troubleshooting

[Public documentation](README.md) · [Support](../../SUPPORT.md)

**Today:** the checkout contains an executable [qualification lab](../internal/TESTING.md), not a released consumer CLI. A successful lab run does not install `islamu`. Check the [release record](changelog/README.md); do not install an unrelated package to work around the absence.

The following guide describes how to interpret the intended verification contract. It does not assume particular error strings or exit codes.

## First identify the stage

| Symptom | Check first | Safe next action |
|---|---|---|
| A command appears to work from one folder only | Checkout, local tool manifest and actual resolved executable | Return to the trusted root and compare the selected version. |
| A name matches two applications but only one can run | Intended subject and complete profile | Choose the qualified ID explicitly. Availability cannot resolve ambiguity. |
| A selected project needs tests from another project | [Reviewed owners](worked-examples.md#one-solution-three-requests) of the success and denial | Restore the missing prerequisite. Never remove an owner to make a combined request pass. |
| A preview is requested but comparison would build projects | Whether you need a description or fresh discovery | Use `explain compare membership` for the boundary. Run `compare membership` only with separate authorization. |
| The same ID appears against changing data | Stable case identity, not display name or row position | Withhold verification and ask the test owner for distinguishable cases. |
| An option is rejected | Request purpose and the exact supported syntax | Correct the request. Do not pass unknown flags through to the test host. |
| A project is absent from the preview | Eligibility, declared owners and configuration | Review the repository scope. Do not broaden to every executable under `tests/`. |
| Build failed before discovery | SDK, workload, package source, input and resource prerequisites | Preserve the first build failure. No product assertion was established. |
| Same total, different cases | Membership comparison against the trusted revision | Review additions, removals and changed owners. Do not replace the expected list automatically. |
| All tests look green but verification is incomplete | Original attempts, required modules, output integrity and cleanup | Identify the missing observation. Do not convert a summary into evidence. |
| Fast result rejected by a required check | Requested strength | Obtain the required independent result. Never relabel the existing run. |
| Busy or unavailable resource | Owner and effective resource profile | Inspect existing activity. Do not remove another operation's lock or change its concurrency. |
| No color or live progress | Terminal capabilities, redirection and accessibility preferences | Read the final plain summary. No animation is required for correctness. |

## If a terminal closes or a job is cancelled

1. Keep the original operation reference and workspace private. Do not immediately repeat the command.
2. Determine whether the original process, helper or external resource might still be running.
3. Separate a known exit from an unknown one. A missing monitor or closed terminal is not an exit.
4. If the operation is fully settled and only its summary is missing, inspect the saved result. If it is unfinished, use only a supported recovery decision from the owner.
5. If ownership, inputs or final state cannot be established, stop. Record the uncertainty and the effects that may have occurred.

See [Worked examples](worked-examples.md) for situations where another run would obscure the important failure.
