# Getting Started: Onboarding an ISLAMU Repository

[Public documentation](README.md) · [Release record](changelog/README.md)

**There is no tool to install from this checkout.** Keep using your repository's existing checks. The first planned exercise is a local installation in a disposable checkout, not a public release or a change to your live tool manifest.

Contributors can now check the DevTools build settings independently. Those checks use .NET SDK `11.0.101` and runtime `11.0.1` on Linux x64. Passing them does not verify your project or replace any required checks. You do not need to change your SDK pin to read this guide.

## What the local evaluation will require

The package custodian supplies a movable folder containing one original tool package in `feed/`, a relative `NuGet.Config`, `packages.sha256` and a `README.md`. Obtain the approved package ID, exact development version, command and file digests separately from the folder. A replacement archive can come with its own matching checksum.

With the consuming team's permission, test a copy at a different location using an empty, isolated cache. Verify the files before restore, the resolved command before running it and the copy again after use. The tool must resolve only from the local feed. A missing input is a reason to stop, not to switch to a global installation or an online source. Prepare the consumer's other dependencies separately; see [Offline operation and privacy](offline-and-privacy.md).

For this evaluation, use the local identity above in place of the public release check in step 1. Steps 2–5 describe what the consumer should learn. Passing them does not authorize replacing existing checks.

## Prerequisites

Before any installation, establish which repository you trust, who owns its verification policy and which behavior you intend to check. A local package restore is an operation on a developer machine, not a way to inspect an untrusted pull request safely.

Identify the subject, the projects that supply the tests, their targets and the environment each needs. They need not be the same project. An unrelated desktop workload need not be installed for an independently complete library check. If a necessary owner cannot run, report that gap rather than choosing an easier test. See the [mixed-solution example](worked-examples.md#one-solution-three-requests).

| Find in your repository | Why it matters |
|---|---|
| Approved branch, revision and working directory | A result for the wrong checkout answers the wrong question. |
| SDK selection, workloads and package sources | The tool's runtime and the SDK used to build your project can differ. |
| Existing local tool manifest | Do not create a second manifest or replace unrelated pins. |
| Required behavior, test projects and inputs | A folder name is not proof that every executable in it is a test. |
| Allowed resource profiles | A pure check must not silently start a browser, database, container or real service. |
| Required CI decisions | Keep the existing authority independently of the local result. |

## Step 1: Identify the released tool for public adoption

The [release record](changelog/README.md) must name a package ID, exact version, trusted NuGet source, command, runtime prerequisites and supported combinations. Confirm those against the consuming repository's approved pin. A source build or an identically named global command is not equivalent to the released artifact.

**Missing information?** Stop adoption and ask the repository owner. A tag or a package search result alone does not establish that the package is intended for you.

## Step 2: Prepare the consuming checkout

The selected distribution model is a per-repository .NET local tool. Review the manifest and package sources before restore. Record the version that actually resolves when invoked from the intended working directory. Do not silently fall back to a global installation.

For prepared or disconnected systems, follow [Offline operation and privacy](offline-and-privacy.md). A warm package cache on one machine does not demonstrate a reproducible installation on another.

## Step 3: Choose a meaningful first scope

Pick a small behavior that already has an independent test and a known counterexample. For a configuration editor, consider whether an invalid setting prevents saving. The test should observe the rejected save, not merely check that a validation message contains a word.

Describe the requirement, expected cases, eligible test owner, permitted environment and omissions. Use the [configuration reference](configuration-reference.md) to review those facts separately. Identify someone other than the generator who can recognize an incorrect change.

## Step 4: Inspect before running

Compare the intended scope with the proposed operation. Are all owners present? Will it start external resources? Is this inspection, comparison, quick feedback or verified work? Do not accept an unexpected profile to get past a missing prerequisite.

Preview must not evaluate the project, restore, build, probe services or run tests. A full [membership comparison](cli-reference.md#choose-an-operation) is a separate, explicitly authorized operation, not a preview.

An adoption rehearsal should cover both a successful check and a deliberate, harmless mismatch in a disposable fixture. For example, change one synthetic label while keeping the number of cases constant. The mismatch should prevent assertions from starting. Restore the fixture independently before drawing conclusions.

## Step 5: Record the adoption decision

Retain the package identity, consumer revision, environment, operation, expected and actual results, unproved claims and the prior working route. Do not retire a required consumer check solely because the package installed.

## Next steps

- [CLI reference](cli-reference.md) — understand the intended command surface.
- [Verification and trust](verification-and-trust.md) — decide what a result means.
- [Release lifecycle](release-lifecycle.md) — upgrade or withdraw a tool pin safely.
