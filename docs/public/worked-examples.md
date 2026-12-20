# Worked examples: what does “passed” mean?

[Public documentation](README.md) · [Verification & trust](verification-and-trust.md)

These are illustrative cases, not captured output from a released DevTools binary. The first two are based on experiments in ISLAMU Event. The labels below are simplified.

## Two green cases, one original failure

| Observation | Run A | Run B |
|---|---|---|
| First case | Passed | Passed |
| Second case | Passed | Failed, then passed |
| Final reported passes | 2 | 2 |
| Process exit | 0 | 0 |

Run A may qualify if the other evidence is complete. Run B cannot be reported as a clean pass. A reviewer who sees only the last two rows cannot tell the runs apart. If the required attempt information is unavailable, the result is insufficient for this claim.

**Next step:** preserve the first failure and diagnose it. Another run cannot rewrite Run B.

## A missing negative test with the same total

Suppose the first project has three lifecycle checks. A second project should verify that both a complete and an incomplete event are handled correctly. Its new discovery contains two positive cases instead.

The total is unchanged. The correct action is to stop before running any assertion, including the three in the first project. Review the missing negative case and the unexpected addition separately. Do not approve a new inventory simply because its size is unchanged.

## One solution, three requests

Imagine two .NET applications, Alpha and Beta. They use the same sign-in logic, but each must enforce a different denial. The team reviewed one shared success case in `alpha-unit`, Alpha's denial in `alpha-unit` and Beta's denial in `beta-unit`. The **subject** is the behavior you asked about; the **owner** is the configured test application that supplies evidence. They need not be the same.

| Request on the unit profile | Required observations | Wrong shortcut |
|---|---|---|
| `alpha.login` | Shared success and Alpha denial | Require a database from another, unselected profile |
| `beta.login` | Shared success from Alpha and denial from Beta | Run only Beta, or run all of Alpha and include its unrelated denial |
| `shared.access` | Both denials and the shared success once | Filter the combined claim to one application |

The aggregate has four requirements-to-test links but just three distinct cases. Reuse is correct only because the **same configured occurrence** satisfies both success links. The same method under two required target frameworks would need two observations.

In the [static fixture](../../tests/fixtures/Inspection/), the test-module project IDs are `alpha` and `beta`; `alpha-unit` and `beta-unit` identify their unit configurations. Try `verify login --profile unit --plan`: the CLI refuses to choose. Add `--project beta`. The preview now names two observations: `beta.accept` from `alpha` and `beta.deny` from `beta`. It excludes `shared.access`. Without approval, the preview still explains this selection but reports `missing-approval`. With only the Alpha row approved, `doctor verify shared.access` reports the missing mandatory configuration rather than dropping it. No preview discovers or executes a test.

Suppose Beta cannot run. A complete, independently approved `alpha.login` remains possible. `login` alone is still ambiguous. `beta.login` and `shared.access` must both explain the missing owner and stop. If Beta instead discovers the wrong denial after Alpha was ready, **neither owner may start assertions**. Inspecting, building or discovering tests is not the same as running assertions.

## What did the environment prove?

These are illustrative boundaries, not a list of supported frameworks. Check the [release record](changelog/README.md) for actual combinations.

| Observation | A different claim that needs its own evidence |
|---|---|
| A Blazor component renders the expected validation error | A browser runs the intended interaction, including any script interop |
| An ASP.NET Core MVC or Web API test rejects an invalid request in a test host | The real provider persisted no change or a deployed endpoint behaved identically |
| An Avalonia headless control handles input | A native Avalonia or WPF window receives focus and closes correctly |
| A Spectre.Console application prints the expected redirected output | An interactive Terminal.Gui application handles resize, cancellation and terminal restoration |
| Shared .NET MAUI validation logic passes on a development machine | The installed app handles a device permission denial on the named platform |

If different machines are required, keep their observations separate. A consumer may require them all for the same revision. Combining the files does not establish that one invocation checked every owner before starting assertions.

## The same ID ran a different case

In the [local producer trial](../internal/EVIDENCE_CONTRACT.md#7-local-producer-observations), reversing two equal-looking inputs left discovery unchanged. Asking for the same test ID selected the other input. The right response is to require distinguishable, stable cases or decline verification. A green report and the expected ID cannot recover the missing distinction.

## A stopped desktop rehearsal

A native helper was started and the terminal then disappeared. The test runner wrote a passing report, but the helper's final state is unknown.

**Decision:** inspect the original operation and its resources. Do not start a second helper, assume the first died or delete its workspace. If recovery cannot establish a safe next action, report the uncertainty to the resource owner.

## A quick local pass before review

A contributor gets a fast pass while changing validation logic. That is useful feedback. When a reviewer requests stronger evidence, the next operation is a separately admitted verified request. Editing a status field or linking the quick run in the pull request cannot make it verified.
