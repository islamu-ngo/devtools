# Offline operation and privacy

The [local audit](cli-reference.md#run-a-registered-audit) and [configured build](cli-reference.md#build-a-configured-project) require an independently provisioned Linux worker, including a pinned Bubblewrap executable. The package does not supply or download it. Without the required isolation, the operation must not run. Keep source and declaration copies, build artifacts, scratch directories, run records and child diagnostics private. Share only the bounded result; a lost response does not imply the operation never started.

[Public documentation](README.md) · [Security reporting](../../SECURITY.md)

**Design objective:** a prepared environment can perform its admitted local checks without contacting a hosted testing service. This does not mean every machine has the necessary files, or that all application integration tests can run offline. No disconnected environment has been certified for DevTools yet.

## Prepare before disconnecting

Prepare the selected behavior's full build and test dependencies, not every workload mentioned in a solution. Include linked resources, generated inputs and any required helper. A .NET app can depend on browser assets or native files. If you cannot establish what a required check needs, stop rather than using a different profile or treating a partial run as complete.

- Identify the exact trusted package and its runtime. Keep the approved tool manifest and package sources available.
- Provision the consuming SDK, workloads, package closure and any browser, font or platform fixture needed for the selected profile.
- Establish the reviewed requirements and comparison revision locally. An unavailable comparison base is a missing prerequisite.
- Confirm what locally cached security information is acceptable and when it expires. Do not bypass a security policy to obtain an offline pass.
- Test a representative operation without network access. A successful run with internet access and a warm cache is not equivalent.

If an input is missing, record **which class of input** is unavailable, not private file contents. Provision through an authorized route. Never switch silently to an unknown feed or a global installation.

## Bind an offline completion session

Completion is optional and should be enabled only inside an admitted offline worker. Use a disposable shell first. The current qualification targets the contributor build, not a restored package.

1. Independently approve the absolute `dotnet` host, runtime, CLI entry and dependency directory. Keep them outside writable checkouts and protect them against replacement. Neither `PATH`, a nearby manifest nor `toolResolverCache` can supply this authority.
2. The trusted launcher supplies `ISLAMU_DOTNET` and `ISLAMU_ENTRY` (absolute regular files) and the independently expected lowercase SHA-256 values `ISLAMU_DOTNET_SHA256` and `ISLAMU_ENTRY_SHA256`. Never generate expected values from unreviewed local bytes. Do not source environment variables from the repository. Use a private, trusted home and the same resource limits and isolation as the approved invocation.
3. Use that host and entry to export `completion script <shell>` to a new private file. Review its bytes against the approved adapter. Never pipe output into a shell. Source the reviewed file in Bash, Fish or Zsh (after `compinit`); in PowerShell dot-source the reviewed `.ps1`. Only the registered `islamu` command should use this adapter. Do not overwrite another registration.
4. To withdraw, remove the binding values and the opt-in source line, close the session and start a clean shell. Remove only the adapter copy you provisioned. Closing the session also removes PowerShell's session-local native completer. After a tool change or withdrawal, start over with new independent approval rather than reusing a stale file.

By default only `islamu` is registered. To exercise `dotnet tool run islamu --` in a dedicated shell **without another `dotnet` completer**, set `ISLAMU_LOCAL_TOOL_PREFIX=1` before loading the adapter. This opts into registration for `dotnet` in that session. Only the exact prefix is removed. Tab still calls the verified entry directly; it does not run the local-tool resolver. Close the session to remove both registrations.

The Fish adapter installs a session-local Tab binding for cursor edits. Do not load it over a custom binding. The Unix transports require the worker's absolute `/usr/bin/sha256sum`, `/usr/bin/env` and `/usr/bin/timeout`; Fish also needs `/usr/bin/wc`. Each transport gives the query process 750 ms. A timeout discards its output, even if a candidate was already available.

The command buffer can include private selectors. Send only the current request, never history, credentials or other commands. Keep worker traces and terminal captures private. See the [CLI reference](cli-reference.md#opt-in-shell-completion).

## What may leave the machine?

| Usually suitable for a reviewed report | Keep private unless specifically reviewed |
|---|---|
| Tool version, operating system family and synthetic scope name | Usernames, machine paths, internal endpoints and tenant identities |
| Safe counts, elapsed time and bounded reason code | Raw discovery JSON, test parameters, TRX, HTML, screenshots and dumps |
| What was and was not checked | Environment variables, process arguments, private evidence directories and binlogs |

An opaque identifier can still allow correlation. Do not publish a run ID if it identifies a person, environment or private support case. Never submit credentials, protected configuration answers or customer records.

## Asking for help

Replace a sensitive case with synthetic input. Explain the goal and first unexpected observation. Use [Support](../../SUPPORT.md) for ordinary questions and the private security channel for disclosure concerns. If the run is unresolved, preserve its local evidence; do not delete it to make a repeat possible.
