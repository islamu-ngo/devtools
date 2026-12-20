# End-to-End Release Lifecycle

[Public documentation](README.md) · [Changelog](changelog/README.md)

DevTools is intended to ship independently of the products that use it. A new DevTools release is an opportunity to review a pin, not permission to change every consumer at once. The following is the intended lifecycle, not evidence that a package exists.

## Local evaluation comes first

Evaluate a particular combination, not a framework name. Record the operation, application target, consumer SDK, test producer, host and observed profile alongside the tool identity. For example, a qualified redirected CLI run would not establish interactive terminal support. Recheck affected combinations after an upgrade; never transfer a previous pass to new bytes.

NuGet.org staging and publication are paused. The planned [local evaluation](getting-started.md#what-the-local-evaluation-will-require) uses the same package bytes in a separate checkout. It requires no publishing account and creates no public version. A failed trial leaves the existing consumer route in place. If a local version is withdrawn, restore a still-trusted complete folder, matching pin and approved inputs together, or suspend use.

## From candidate to adoption

| State | Evidence | Consumer action |
|---|---|---|
| Candidate | Source and qualification results under review | Do not make it the default for a production repository. |
| Locally evaluated | An authorized consumer restored the original from a relocated folder and observed the expected success and refusal | Record the environment, limits and fallback. Do not treat this as public availability. |
| Published | Identified package, source, release record and provenance | Check the publisher and exact supported environments. |
| Usable for your repository | The published artifact resolves and performs a representative operation in an independent consumer | Record the result, limitations and previous working pin or route. |
| Adopted | Consumer owners review and accept the change to their repository | Pin the qualified version. Retain independent CI authority. |
| Withdrawn | Maintainer identifies affected versions or unreliable claims | Stop relying on affected evidence and follow the recorded replacement or containment guidance. |

## What to compare on upgrade

Review changes to the runtime, supported test producers, command names, configuration, evidence formats, trust policy and recovery behavior. Record both the expected releases and the versions actually observed. Check a representative success and a mismatch that must fail. An installation alone does not prove that the correct tests ran.

Breaking changes are allowed. A new release may refuse an older journal. Preserve the existing evidence and resolve the prior operation with its owner; never relabel the old run as a new one.

## If adoption fails

Keep the previous trusted route where it is safe. For a suspected package identity or evidence integrity problem, do not install another copy from an unverified source. Contact [Security](../../SECURITY.md) privately. A security hold takes precedence over routine rollback.
