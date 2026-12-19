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

## A stopped desktop rehearsal

A native helper was started and the terminal then disappeared. The test runner wrote a passing report, but the helper's final state is unknown.

**Decision:** inspect the original operation and its resources. Do not start a second helper, assume the first died or delete its workspace. If recovery cannot establish a safe next action, report the uncertainty to the resource owner.

## A quick local pass before review

A contributor gets a fast pass while changing validation logic. That is useful feedback. When a reviewer requests stronger evidence, the next operation is a separately admitted verified request. Editing a status field or linking the quick run in the pull request cannot make it verified.
