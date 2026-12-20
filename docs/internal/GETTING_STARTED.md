# Local Getting Started

## What is available

This checkout has an independent contributor laboratory, not an installable product. Documentation review needs no SDK, account or credentials.

1. Read the [project context](PROJECT.md) and [repository map](../../PROJECTS.md).
2. Read the [public getting-started guide](../public/getting-started.md) as a contributor unfamiliar with the project. Note what the guide promises today.
3. Follow the [request walkthrough](DEVELOPER_GUIDE.md). Pick one adverse case and trace whether a person, a terminal and a machine would all reach the same conclusion.
4. Read the [contribution constitution](../../AGENTS.md) and [contribution guidelines](../../CONTRIBUTING.md) before proposing a change.

## Check a documentation edit

From the repository root, `git status --short --untracked-files=all` identifies new files that normal diffs omit. Check tracked and staged edits separately with `git diff --check` and `git diff --cached --check`. Inspect new files directly. The commands do not validate references or rendering.

Open the root README and both documentation tracks in a Markdown preview. Check filename case, heading anchors, reference labels, table columns, code fences, the logo and image alternatives. Follow links from a page in a nested directory. A link that works from the repository root may resolve differently on that page.

Check that a clean clone does not require the contents of `dev/active/` or `dev/report/`. The private workbench may contain useful research, but published guidance must stand alone.

## Run the repository contract

Start from a reviewed checkout in an isolated Linux x64 worker. Before starting **any** SDK process, reserve the worker exclusively, bound memory, process count, disk use and elapsed time, and provide separate owner-only home and temporary directories on disk. The worker must resolve its own user ID. Withhold credentials, CI command files and all `OTEL_*` variables. Keep logs and disposable probes private. Do not use a developer's real home as a fixture.

Provision SDK `11.0.101` with runtime `11.0.1`. Point `DOTNET_ROOT` at its absolute installation directory, put that host first on `PATH`, and set `HOME`, `DOTNET_CLI_HOME` and `TMPDIR` to the worker's private locations. Use these settings **inside** that clean worker:

```bash
export ISLAMU_EXECUTION_PROFILE=constrained DOTNET_PROCESSOR_COUNT=2
export DOTNET_CLI_DO_NOT_USE_MSBUILD_SERVER=1 DOTNET_CLI_USE_MSBUILD_SERVER=0
export MSBUILDDISABLENODEREUSE=1 DOTNET_GCConserveMemory=5
export DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE=true
```

Run the [serial commands](../../PROJECTS.md#serial-verification) in order. With the workflow adapter, reserve a fresh absolute `RUNNER_TEMP` on private disk, run `bash eng/provision-linters.sh`, then prefix each SDK invocation with `bash eng/ci-worker.sh`. Keep the same worker storage through settlement. NuGet uses the repository's mapped source during locked provisioning with audit level `low` and mode `all`. Restore the laboratory, both fixtures and the test project (including Core), then deny network access for builds and trials. Do not bypass an audit failure to simulate an offline restore. For intentional dependency changes, generate the lock once without `--locked-mode` outside CI, inspect the complete graph, update notices and repeat the locked provisioning step.

`repository` reads the lock and resolved assets, queries the evaluated Release graph with a synthetic telemetry canary, and checks the laboratory has no product edge. It creates a separate project under `TMPDIR` with no package sources. A synchronous method and an `Async`-suffixed asynchronous method must compile; the misnamed asynchronous method, unsealed internal class and altered lock must produce `IDE1006`, `CA1852` and `NU1004` respectively. A nearer build import must be detected. A missing compiler, timeout or unrelated failure is not proof of refusal.

`producer` expects the evaluated Release outputs for both synthetic applications. It supplies private configuration, a new result directory and a separate body witness for each launch. Do not substitute `dotnet test` or enable extra reporters. See [the evidence decision](adr/ADR-003-verification-evidence.md) for what the trial can and cannot distinguish.

`discovery` uses the CLI built through the test project. The laboratory supplies an isolated local profile, checkout and caller decision. Its [Linux process witness](TESTING.md#static-cli-controls) requires the worker image's `/usr/bin/strace` and permission to trace its own children. It does not install a tool or use your own policy directory. For a repository-independent smoke check inside the same worker, run `bash eng/ci-worker.sh dotnet src/DevTools.Cli/bin/Release/net11.0/DevTools.Cli.dll --help`.

Finish with [Required cases](../../PROJECTS.md#required-cases). Discovery and settlement bracket a single unfiltered run. A pre-existing attempt, failed command or missing report stops the check. Keep the worker directories private for evidence review. Passing these trials does not establish hosted protection, a supported consumer matrix or an installable package.

[Testing strategy](TESTING.md) · [Documentation architecture](DOCUMENTATION_ARCHITECTURE.md)
