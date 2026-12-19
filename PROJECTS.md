# Repository map

**Current state:** [DevTools.slnx](DevTools.slnx) contains a standalone, nonpackable qualification executable and two synthetic native test applications. No consumer command, product assemblies or release workflow are available.

| Location | Responsibility | How to check it |
|---|---|---|
| [Independent laboratory](tests/DevTools.Conformance/DevTools.Conformance.csproj) | Observe effective SDK settings, dependency isolation and compiler refusals without referencing the product. | Run `repository` on a provisioned Linux x64 worker as described below. |
| [Alpha](tests/fixtures/DevTools.Alpha/DevTools.Alpha.csproj) and [Beta](tests/fixtures/DevTools.Beta/DevTools.Beta.csproj) | Deliberate adverse histories and ambiguous selections, with independent [body markers](tests/fixtures/Witness/BodyWitness.cs). | Use `producer` only. Never run these as ordinary suites. |
| [README](README.md) | Scope, release status and navigation | Follow the adopter and contributor paths from a clean clone. |
| [Public documentation](docs/public/README.md) | Guidance for consuming repositories and operators | Check examples against the stated release status. No dependency on private files. |
| [Internal documentation](docs/internal/index.md) | Architecture, assurance, ownership and operations | Trace a claim through a decision, counterexample, observable result and owner. |
| [Developer workbench](dev/README.md) | Local workstreams and research | Confirm the README anchors are visible and local records are ignored. |
| [Design responsibility review](islamic-value-sensitive-design/workstreams/i-vsd-devtools.md) | Who controls the package, its evidence and its use | Review the open findings separately from implementation or release claims. |
| [Brand assets](assets/images/adopters/ISLAMU/LICENSE.md) | ISLAMU wordmark and attribution | Check that the README renders and the attribution accompanies the assets. |
| [Third-party notices](THIRD-PARTY-NOTICES.md) | Provenance and redistribution terms | Reconcile against actual files and, later, the packed artifact. |

## Where a proposed change belongs

- A new capability or assertion for one application belongs in **that application**.
- A reusable behavior concerning CLI parsing, resource admission, native report interpretation or recovery belongs to **DevTools**.
- Product provisioning belongs to **Configurator**. Release credentials, signing and publication belong to the authorized **release owner**.

See the [architecture](docs/internal/ARCHITECTURE.md) for intended product responsibilities.

## Serial verification

Use the [constrained environment and admission requirements](docs/internal/GETTING_STARTED.md) first. From the repository root, provision this project with .NET SDK `11.0.101` and runtime `11.0.1`, then build and run it without another restore:

```bash
dotnet restore tests/DevTools.Conformance/DevTools.Conformance.csproj --disable-parallel -m:1 -nr:false --configfile NuGet.Config --locked-mode
dotnet restore tests/fixtures/DevTools.Alpha/DevTools.Alpha.csproj --disable-parallel -m:1 -nr:false --configfile NuGet.Config --locked-mode
dotnet restore tests/fixtures/DevTools.Beta/DevTools.Beta.csproj --disable-parallel -m:1 -nr:false --configfile NuGet.Config --locked-mode
dotnet build tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-restore -m:1 -nr:false
dotnet build tests/fixtures/DevTools.Alpha/DevTools.Alpha.csproj -c Release --no-restore -m:1 -nr:false
dotnet build tests/fixtures/DevTools.Beta/DevTools.Beta.csproj -c Release --no-restore -m:1 -nr:false
dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- repository
dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- producer
```

Stop on the first nonzero exit. `repository` builds disposable compiler probes serially. `producer` launches the built modules directly and compares discovery, original outcomes and independent markers. Neither is a solution-wide test command or an installation proof.
