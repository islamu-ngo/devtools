# Third-Party Notices

ISLAMU DevTools' original material is covered by the [root MIT license](LICENSE). The following notices apply to material included in this repository. There is no vendored executable or binary release.

## 1. ISLAMU repository conventions

The README structure, developer workbench, contribution guidance, editor and Git settings adapt [ISLAMU Release Engineering](https://github.com/islamu-ngo/Release-Engineering). The original license notice follows.

```text
MIT License

Copyright (c) 2026 ISLAMU

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

## 2. ISLAMU brand assets

**Draft ISLAMU logo by Amir Akrari, copyright © 2026 Amir Akrari, licensed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).** The PNG and SVG versions of `islamu-logo-text-only-v2` in [the asset directory](assets/images/adopters/ISLAMU/LICENSE.md) are unmodified. The accompanying license lists the wider draft set. Its terms do not grant trademark rights or imply endorsement.

## 3. Community materials

The [Code of Conduct](CODE_OF_CONDUCT.md) uses ISLAMU's adaptation of [Contributor Covenant 3.0](https://www.contributor-covenant.org/version/3/0/), stewarded by the Organization for Ethical Source. It retains its attribution and [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) license.

## 4. Distribution boundary

The independent build laboratory uses the separately provisioned Microsoft .NET SDK `11.0.101` and runtime `11.0.1`. Its [NuGet lock](tests/DevTools.Conformance/packages.lock.json) has no direct or transitive packages for `net11.0`. Neither the SDK nor the runtime is redistributed here. Package names in rejection probes are synthetic data, not dependency references.

Technology names in the [architecture](docs/internal/ARCHITECTURE.md) describe design decisions, not redistributed dependencies. Research in the ignored local workbench is not part of this source distribution. Before shipping a package, reconcile every included component, transitive dependency, documentation asset and notice with the actual archive using the [IP governance guide](docs/internal/IP_GOVERNANCE.md).

## 5. CI-only tools

The following tools are provisioned on the Linux worker only. Their upstream licenses are MIT. The repository and local tool do not redistribute their source or binaries.

| Upstream | Role | Reviewed revision or Linux x64 archive SHA-256 |
|---|---|---|
| [actions/checkout](https://github.com/actions/checkout) v7.0.1 | Read the selected revision | `3d3c42e5aac5ba805825da76410c181273ba90b1` |
| [actions/setup-dotnet](https://github.com/actions/setup-dotnet) v6.1.0 | Install the SDK selected by `global.json` | `0f4a354dd5547a28c70b7853dbd95d5b67886e73` |
| [rhysd/actionlint](https://github.com/rhysd/actionlint) v1.7.12 | Check workflow syntax | `8aca8db96f1b94770f1b0d72b6dddcb1ebb8123cb3712530b08cc387b349a3d8` |
| [zizmorcore/zizmor](https://github.com/zizmorcore/zizmor) v1.33.1 | Audit workflow permissions and trust boundaries | `3e6a301c7a820a2501915f5a9de8c0486da82bdec7965f068477538a98743d43` |

## 6. Build and test dependencies

The [Core lock](src/DevTools.Core/packages.lock.json) and [Execution lock](src/DevTools.Execution/packages.lock.json) include [Microsoft.NET.ILLink.Tasks 11.0.1](https://www.nuget.org/packages/Microsoft.NET.ILLink.Tasks/11.0.1) from NuGet.org (MIT). This private SDK dependency supplies build-time analysis only. Core has no third-party runtime package. Execution references Bullseye directly; the CLI and Tests receive it transitively (section 8).

The [Tests](tests/DevTools.Tests/packages.lock.json), [Alpha](tests/fixtures/DevTools.Alpha/packages.lock.json) and [Beta](tests/fixtures/DevTools.Beta/packages.lock.json) locks share six test packages from NuGet.org. All six declare MIT in their package metadata. Only Tests also references Core and Execution and uses the schema packages below. These dependencies are restored for contributor checks, not vendored, shipped inside a tool or installed in consumer applications.

| Packages | Version | Purpose |
|---|---|---|
| [TUnit.Engine](https://www.nuget.org/packages/TUnit.Engine/1.95.8), [TUnit.Assertions](https://www.nuget.org/packages/TUnit.Assertions/1.95.8) | `1.95.8` | Direct runner and assertion references |
| [TUnit.Core](https://www.nuget.org/packages/TUnit.Core/1.95.8) | `1.95.8` | Transitive test model |
| [Microsoft.Testing.Platform](https://www.nuget.org/packages/Microsoft.Testing.Platform/2.5.3), [Microsoft.Testing.Platform.MSBuild](https://www.nuget.org/packages/Microsoft.Testing.Platform.MSBuild/2.5.3) | `2.5.3` | Native executable and SDK integration |
| [Microsoft.Testing.Extensions.TrxReport.Abstractions](https://www.nuget.org/packages/Microsoft.Testing.Extensions.TrxReport.Abstractions/2.5.3) | `2.5.3` | Transitive abstractions, not an installed TRX writer |

### Schema validation in DevTools.Tests only

The four packages below declare [Apache-2.0](https://www.apache.org/licenses/LICENSE-2.0). Their original packages and notices remain intact in NuGet's package directory. The assembly targets shown are the assets selected by the `net11.0` test project, not additional SDK requirements.

| NuGet package | Version | Attribution | Assembly target |
|---|---|---|---|
| [Corvus.Text.Json.Validator](https://www.nuget.org/packages/Corvus.Text.Json.Validator/5.8.15) | `5.8.15` | Copyright (c) Endjin Limited 2023. All rights reserved. | `net10.0` |
| [Corvus.Text.Json](https://www.nuget.org/packages/Corvus.Text.Json/5.8.15) | `5.8.15` | Copyright (c) Endjin Limited 2023. All rights reserved. | `net10.0` |
| [Corvus.Regex.Ecma262](https://www.nuget.org/packages/Corvus.Regex.Ecma262/1.0.15) | `1.0.15` | Copyright (c) Endjin Limited 2023. All rights reserved. | `net10.0` |
| [NodaTime](https://www.nuget.org/packages/NodaTime/3.3.1) | `3.3.1` | Jon Skeet and Noda Time contributors | `net8.0` |

`Corvus.Text.Json` also includes `THIRD-PARTY-NOTICES.txt` for data derived from the Unicode Character Database (Copyright © 1991–2026 Unicode, Inc.) and [regress](https://github.com/ridiculousfish/regress) (Copyright (c) 2020 ridiculous_fish). Retain that file and the applicable licenses with any redistribution of the upstream materials.

## 7. CLI dependency

The [CLI lock](src/DevTools.Cli/packages.lock.json) includes the private SDK analyzer dependency described above and [System.CommandLine 3.0.1](https://www.nuget.org/packages/System.CommandLine/3.0.1) from Microsoft. The `net11.0` CLI selects the `net10.0` System.CommandLine asset. System.CommandLine itself has no runtime package dependencies. The upstream package declares the MIT license. The MIT permission, inclusion condition and warranty disclaimer reproduced in section 1 apply to this component with its own copyright notice:

> © Microsoft Corporation. All rights reserved.

## 8. Bullseye

[Bullseye 6.3.0](https://www.nuget.org/packages/Bullseye/6.3.0) by the Bullseye contributors is used unmodified by DevTools.Execution for its target graph. The NuGet package declares [Apache License 2.0](https://www.apache.org/licenses/LICENSE-2.0). The selected `lib/net10.0/Bullseye.dll` has no runtime package dependencies. The archive contains no separate NOTICE file. Include this attribution and a copy of the Apache License 2.0 with any distribution of that assembly.

## 9. Separately provisioned Linux isolation

Bubblewrap is a host prerequisite, not a bundled library or tool. No part of its source or binary is redistributed here. The qualified worker's installation reports LGPL-2.1-or-later. Provision and verify it independently under the applicable host distribution terms.
