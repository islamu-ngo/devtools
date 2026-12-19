# Repository map

**Current state:** documentation and repository foundations. There is no solution, SDK pin, build project, command executable, published package, test project or configured release workflow in this checkout.

| Location | Responsibility | How to check it |
|---|---|---|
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

See the [architecture](docs/internal/ARCHITECTURE.md) for intended responsibilities. They are not existing project names. Add actual project paths, native build and test commands and supported platforms here as executable surfaces arrive.
