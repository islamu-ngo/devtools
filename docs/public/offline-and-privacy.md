# Offline operation and privacy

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

## What may leave the machine?

| Usually suitable for a reviewed report | Keep private unless specifically reviewed |
|---|---|
| Tool version, operating system family and synthetic scope name | Usernames, machine paths, internal endpoints and tenant identities |
| Safe counts, elapsed time and bounded reason code | Raw discovery JSON, test parameters, TRX, HTML, screenshots and dumps |
| What was and was not checked | Environment variables, process arguments, private evidence directories and binlogs |

An opaque identifier can still allow correlation. Do not publish a run ID if it identifies a person, environment or private support case. Never submit credentials, protected configuration answers or customer records.

## Asking for help

Replace a sensitive case with synthetic input. Explain the goal and first unexpected observation. Use [Support](../../SUPPORT.md) for ordinary questions and the private security channel for disclosure concerns. If the run is unresolved, preserve its local evidence; do not delete it to make a repeat possible.
