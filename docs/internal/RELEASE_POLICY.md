# Release Policy

## Distribution model

The selected distribution is an independently versioned .NET local tool through NuGet. The consuming repository pins the exact version it has validated. It should not rely on a globally current command or reference the developer tooling assemblies from its production runtime.

No package identity, source, publisher credential, version line or workflow is established by this document. The [public release record](../public/changelog/README.md) is the place to publish qualified identities, not an architectural example.

## Current milestone: local development only

Qualify one immutable development package through a portable folder feed. The producer retains the original, its build inputs and private observations. The consumer approves the exact identity independently, then exercises the relocated copy without access to the producer tree. Check both locations after use: a clean original cannot establish what happened to the copy.

This is the first evaluation milestone, not a substitute for public distribution. Neither local CI nor a successful evaluation may upload a package. NuGet.org staging, public or unlisted publication and publisher provisioning are paused. The public v0.1 criteria below apply only if that work is explicitly resumed.

## What counts as a usable v0.1?

| Question | Required evidence |
|---|---|
| What was built? | Reviewed source revision, exact SDK and dependency closure, candidate archive, license and provenance review. |
| What was published? | NuGet package ID, exact version, source, publisher identity and artifact verification. |
| Can another repository use it? | Independent restore or installation through NuGet, actual resolved command and a representative operation outside the DevTools build tree. |
| Can it reject incorrect work? | A controlled adverse case with the expected refusal, including proof of what did not run. |
| What is supported? | Qualified consumer, host and producer combinations plus explicit omissions and known limitations. |
| Who accepts adoption? | Consumer owner reviews the released behavior, local obligations and fallback route. |

A build, tag, local archive, successful help invocation or gallery listing alone is insufficient. Event's paused work is not automatically resumed by a release: the Event owner must revise its own plan against the shipped tool before any cutover.

## Versioning and support

Use independent semantic versions and immutable releases. Breaking changes are allowed; describe the affected contract and replacement. Do not add a compatibility alias solely to preserve obsolete behavior. An unsupported historical journal must be identified rather than interpreted using incompatible recovery rules.

The runtime that starts DevTools, the SDK selected inside a consumer, the target tested and the format of its reports may change independently. Publish support per tested combination. Unknown combinations must not silently inherit verified status.

## Authority

Use the repository's authorized release owner and an independently reviewed publication path. No pull request, consumer operation, local check or stored run receipt grants release permission. Preserve the distinction between candidate qualification and verification of the **distributed** artifact.

[Release checklist](RELEASE_CHECKLIST.md) · [Runbook](RELEASE_RUNBOOK.md) · [Consumer lifecycle](../public/release-lifecycle.md)
