# Troubleshooting

[Public documentation](README.md) · [Support](../../SUPPORT.md)

**Today:** there is no released CLI or executable project in this checkout. If you cannot find an installation command, check the [release record](changelog/README.md). Do not install an unrelated package to work around the absence.

The following guide describes how to interpret the intended verification contract. It does not assume particular error strings or exit codes.

## First identify the stage

| Symptom | Check first | Safe next action |
|---|---|---|
| A command appears to work from one folder only | Checkout, local tool manifest and actual resolved executable | Return to the trusted root and compare the selected version. |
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
