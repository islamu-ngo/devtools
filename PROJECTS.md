# Repository map

**Current state:** [DevTools.slnx](DevTools.slnx) contains the catalog, selection, policy and execution layers, the CLI, tests, an independent qualification executable and three fixture applications. Registered audits, selected package-free builds, membership comparison, admitted suites and focused or aggregate capability verification can execute. Qualification is limited to synthetic Linux fixtures. No installable tool or release workflow is available.

| Location | Responsibility | How to check it |
|---|---|---|
| [Core](src/DevTools.Core/DevTools.Core.csproj) | Validate immutable resource identities, whole configurations and evidence relationships without I/O. | Built through the test project. The `repository` trial checks compiler policy, analyzers and runtime isolation. |
| [Execution](src/DevTools.Execution/DevTools.Execution.csproj) | Bind policy, admit the worker, dispatch registered checks, configured builds and module discovery through Bullseye, settle and record each operation. | Built through Tests. Its only project reference is Core. |
| [CLI](src/DevTools.Cli/DevTools.Cli.csproj) | Bind the [grammar](docs/public/cli-reference.md) and render one decision in plain text or [JSON](schemas/result.schema.json). | Built through Tests without copying or referencing its executable. `discovery` drives the evaluated Release entry. |
| [Tests](tests/DevTools.Tests/DevTools.Tests.csproj) | Exercise [selection](tests/DevTools.Tests/SelectionCorpus.json) and [policy](tests/DevTools.Tests/PolicyCorpus.json) against synthetic inputs. | Run the three commands in **Required cases** below in order. |
| [Independent laboratory](tests/DevTools.Conformance/DevTools.Conformance.csproj) | Observe effective SDK settings, dependency isolation and compiler refusals without referencing the product. | Run `repository` on a provisioned Linux x64 worker as described below. |
| [Alpha](tests/fixtures/DevTools.Alpha/DevTools.Alpha.csproj) and [Beta](tests/fixtures/DevTools.Beta/DevTools.Beta.csproj) | Deliberate adverse histories and ambiguous selections, with independent [body markers](tests/fixtures/Witness/BodyWitness.cs). | Use `producer` only. Never run these as ordinary suites. |
| [Child](tests/fixtures/DevTools.Child/DevTools.Child.csproj) | Standalone, package-free synthetic audit checker. | Build before `Required cases`. Only [custody tests](tests/DevTools.Tests/Custody/CustodyTests.cs) provision it; never run it as a suite. |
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
dotnet restore tests/fixtures/DevTools.Child/DevTools.Child.csproj --disable-parallel -m:1 -nr:false --configfile NuGet.Config --locked-mode
dotnet restore tests/DevTools.Tests/DevTools.Tests.csproj --disable-parallel -m:1 -nr:false --configfile NuGet.Config --locked-mode
dotnet build tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-restore -m:1 -nr:false
dotnet build tests/fixtures/DevTools.Alpha/DevTools.Alpha.csproj -c Release --no-restore -m:1 -nr:false
dotnet build tests/fixtures/DevTools.Beta/DevTools.Beta.csproj -c Release --no-restore -m:1 -nr:false
dotnet build tests/fixtures/DevTools.Child/DevTools.Child.csproj -c Release --no-restore -m:1 -nr:false
dotnet build tests/DevTools.Tests/DevTools.Tests.csproj -c Release --no-restore -m:1 -nr:false
dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- repository
dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- producer
dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- discovery
```

Stop on the first nonzero exit. `repository` builds disposable compiler probes serially. `producer` launches the built modules directly and compares discovery, original outcomes and independent markers. `discovery` provisions a temporary [static fixture](tests/fixtures/Inspection/) and follows machine replies from inventory to preview. None is a solution-wide test command or an installation proof.

### Shell completions

Use the [worker adapter](eng/ci-worker.sh) with the same private `RUNNER_TEMP` throughout. The test build above includes the CLI. After an adapter edit, rebuild the CLI before preparing the read-only entry. Do not reuse a receipt for changed inputs.

```bash
bash eng/ci-worker.sh dotnet build src/DevTools.Cli/DevTools.Cli.csproj -c Release --no-restore -m:1 -nr:false
bash eng/ci-worker.sh dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- shells prepare
bash eng/ci-worker.sh dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- shells
```

The [shell trial](tests/DevTools.Conformance/Shells/ShellTrial.cs) requires actual interactive Bash, Zsh, Fish and PowerShell sessions. A missing shell is a failure. Follow [the measurement protocol](docs/internal/TESTING.md#native-shell-completions) before interpreting results.

### Native contract

After shell completion, run the [independent configured-build trial](tests/DevTools.Conformance/Builds/NativeTrial.cs) before starting the required test application. It includes a [membership comparison](tests/DevTools.Conformance/Membership/ComparisonTrial.cs) and [suite trial](tests/DevTools.Conformance/Suites/SuiteTrial.cs) with synthetic projects, an excluded helper and the fixture packages restored earlier in this worker. Only this laboratory step launches the fixture builds; never build a project from a TUnit test.

```bash
bash eng/ci-worker.sh dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- native &&
bash eng/ci-worker.sh dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- native verification &&
bash eng/ci-worker.sh dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- native interruptions &&
bash eng/ci-worker.sh dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- native publications
```

### Required cases

Continue in the same private worker. Use the [workflow](.github/workflows/_build-test.yml) adapter for each command; the paths below are **inside** its private mount, not the machine's shared temporary directory. The first command checks discovery before any assertions. The second runs the full test application once. The last checks the original report without running the tests again.

```bash
bash eng/ci-worker.sh dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- cases discover &&
bash eng/ci-worker.sh dotnet run --project tests/DevTools.Tests/DevTools.Tests.csproj -c Release --no-build -- --no-banner --config-file /tmp/required-cases/config.json --results-directory /tmp/required-cases/results --maximum-parallel-tests 1 &&
bash eng/ci-worker.sh dotnet run --project tests/DevTools.Conformance/DevTools.Conformance.csproj -c Release --no-build -- cases
```

A class filter is for development only. It cannot satisfy the [required inventory](docs/internal/TESTING.md#required-case-inventory).
