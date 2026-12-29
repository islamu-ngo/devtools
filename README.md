<a name="readme-top"></a>

<div align="center">

<img src="assets/images/adopters/ISLAMU/islamu-logo-text-only-v2.png" alt="ISLAMU logo" width="200" />

# ISLAMU DevTools

Shared, offline-first .NET developer tooling built as **internal open-source infrastructure for all ISLAMU (`islamu-ngo/*`) repositories**.

Find the checks a change needs, run them with native .NET tools, and understand exactly what the results prove.

> 🏛️ **Scope — Open-Source for Trust, Strictly ISLAMU-Internal:** This repository is public and **MIT-licensed** so self-hosters, adopters, and security auditors can inspect every line of ISLAMU's developer tooling (and fork freely under MIT). However, **it is designed, scoped, and maintained exclusively for ISLAMU's own repositories** — we do not build general-purpose build systems or unbounded features outside what ISLAMU projects actually need.

> 🚧 **Contributor build only:** The [CLI](docs/public/cli-reference.md) supports inspection, previews, registered audits, package-free builds, [membership comparison](docs/public/cli-reference.md#compare-test-membership), [reviewed suites](docs/public/cli-reference.md#run-a-reviewed-suite) and [capability verification](docs/public/cli-reference.md#verify-a-capability) on provisioned Linux. Use `verify … --plan` for a preview; without `--plan`, verification can run tests. A suite pass cannot verify a capability. There is no package to install yet. NuGet.org staging and publication are paused.

[![GitHub License][github-license-shield]][github-license-link]
[![GitHub Repo Stars][github-stars-shield]][github-stars-link]
[![GitHub Last Commit][github-last-commit-shield]][github-last-commit-link]
[![Contributors][github-contributors-shield]][github-contributors-link]
[![Discord][discord-shield]][discord-link]
[![Documentation][docs-shield]][docs-hub-link]
[![Donate via Stripe][stripe-shield]][stripe-donation-link]

[**Documentation Hub**](docs/README.md) · [**Consumer Quick Start**](docs/public/getting-started.md) · [**Configuration Reference**](docs/public/configuration-reference.md) · [**Verification & Trust**](docs/public/verification-and-trust.md) · [**Developer Guide**](docs/internal/DEVELOPER_GUIDE.md) · [**Sponsor**](#sponsorship)

</div>

## About ISLAMU DevTools

An API developer, a Blazor contributor and a desktop maintainer can all get a green test run and still have the same unanswered question: **did the required behavior actually run?**

DevTools is being built to answer that question consistently across ISLAMU. Each repository describes its own requirements. The shared tool will resolve which checks belong to them, coordinate native builds and tests, and explain what was observed, what failed first and what was left out.

For example, suppose a change replaces a required denial test with another success case. Ten tests passed yesterday and ten pass today. A count cannot reveal the substitution. DevTools is designed to compare the reviewed cases with native discovery **before** starting assertions, then reconcile those cases with their original outcomes.

### Explicit Scope Boundary

- **ISLAMU DevTools** owns the contributor experience, operation ordering, evidence interpretation and safe recovery.
- **The consuming repository** owns its business requirements, fixtures, security policies, authorized environments and required CI checks.
- **ISLAMU Release Engineering** owns release preparation and trust mechanisms. A local DevTools result cannot publish a package, sign a release or approve a merge.

## ✨ Who It Serves

### Repository Maintainers & Contributors

- Use the same vocabulary across ASP.NET Core, Blazor, Avalonia, Terminal.Gui, Spectre.Console and library projects.
- Explain the expected checks, their cost and the environments they require before running them.
- Add ordinary capabilities through reviewed declarations and test metadata rather than editing a shared runner.

### Self-Hosters & Downstream Adopters

- Pin the tool version validated by each repository.
- Prepare an offline environment without needing a proprietary test service.
- Distinguish a missing prerequisite from a product failure without sharing sensitive logs.

### Reviewers & Automation

- See the difference between a quick advisory check, a verified local result and required CI evidence.
- Consume structured output without scraping a progress bar.
- Inspect an interrupted run without automatically repeating work.

## 🏛️ Platform Architecture

```text
Repository requirements + reviewed membership + selected profile
                            │
                 ISLAMU DevTools CLI
                            │
              Bullseye target dependencies
                            │
       .NET SDK / MSBuild / NuGet → MTP / TUnit
                            │
         Reconcile original outcomes and settle
                            │
          Terminal  ·  Plain text  ·  JSON
```

The diagram describes the [selected architecture][architecture], not an implementation inventory. The same result must drive every output. A presentation failure cannot turn a failed assertion into a pass.

## 🧰 Selected Open-Source Toolchain

| Responsibility | Selected technology | What DevTools adds |
|---|---|---|
| Commands and validation | System.CommandLine | One public grammar and explicit operation boundaries |
| Target orchestration | Bullseye | Dependencies derived from the admitted work |
| Interactive presentation | Spectre.Console | Accessible progress, diagnostics, plans and summaries |
| Restore and compilation | NuGet, .NET SDK and MSBuild | Repository-specific inputs, profiles and output identity |
| Discovery and testing | Microsoft.Testing.Platform (MTP) and TUnit | Matching required cases to what actually ran |
| Structured results | System.Text.Json | Stable meaning for consumers, without raw test data |

These are design choices, not a list of installed packages. See [Third-Party Notices][notices] for what this checkout actually distributes.

## 🛡️ Security & Verification Requirements

The intended verification contract requires every selected module to finish discovery before the first assertion starts. A hidden earlier failure, missing row, unsupported report or unknown child exit cannot become a verified pass. Interrupted work must not be replayed just because a terminal closed.

Read [Verification & Trust][verification] for the limits of these claims and [Security & Threat Model][security-model] for how they must be tested.

## 🚀 Quick Start

### For ISLAMU Repositories

**Before v0.1:** keep using your repository's existing build, test and review instructions. Do not install a similarly named package or change your CI requirements based on this README.

1. Read the [local evaluation and adoption guide][getting-started].
2. Identify one behavior your repository needs to prove and one outcome it must reject.
3. Use the [configuration reference][configuration] to distinguish repository policy from generated membership.
4. Evaluate a future local candidate only in an authorized disposable checkout. Check the [release record][changelog] before adopting any public version.

### For Developers & Contributors

Follow [Local Getting Started](docs/internal/GETTING_STARTED.md) to run the independent repository checks with .NET SDK `11.0.101`. They check the build settings, dependency graph and compiler behavior, not a consumer's application. Reading the design requires no SDK or credentials.

### Contributor Onboarding Path

1. Review our [Contribution Guidelines](CONTRIBUTING.md) and [Developer Guide](docs/internal/DEVELOPER_GUIDE.md).
2. Check the authoritative [Quick Reference (Invariants)](docs/internal/QUICK_REFERENCE.md), [Architecture](docs/internal/ARCHITECTURE.md), and [Security Model](docs/internal/SECURITY_MODEL.md).
3. Review the [Testing Strategy](docs/internal/TESTING.md) and [Governance Standards](docs/internal/GOVERNANCE.md).
4. Review the [repository map](PROJECTS.md) and follow [`AGENTS.md`](AGENTS.md).

---

## 🤝 Contributing

There are many ways you can contribute to ISLAMU DevTools:

**Non-Technical:**
- 🐛 [Report bugs][github-issues-link]
- 💡 [Suggest improvements needed by ISLAMU repositories][github-issues-link]
- 📖 [Improve verification and onboarding guides](docs/public/README.md)

**Technical:**
- 💻 Build and harden DevTools commands and verification contracts
- 🧪 Author adversarial invariant-breaker tests (`TUnit`) for discovery, evidence and recovery
- 🔒 Audit process ownership, offline operation and privacy boundaries
- 📦 Strengthen NuGet packaging and cross-platform support required by `islamu-ngo/*` repositories

---

## 📚 Documentation: Public Guides vs. Internal Specifications

### 🌐 1. Public Consumer & Adopter Documentation (`docs/public/`)

| Guide | What you will learn |
|---|---|
| [Getting Started][getting-started] | What is available today and how adoption will be verified |
| [CLI reference](docs/public/cli-reference.md) | The intended operations, side effects and output channels |
| [Configuration reference][configuration] | Who defines required behavior and who reviews changes |
| [Verification & Trust][verification] | How to interpret a result without overstating it |
| [Offline operation](docs/public/offline-and-privacy.md) | What must be provisioned and what stays private |
| [Troubleshooting](docs/public/troubleshooting.md) | Safe next steps after missing evidence, drift or interruption |
| [Changelog][changelog] | Release status and how to identify supported versions |

### 🛠️ 2. Internal Engineering Specifications (`docs/internal/`)

| Engineering concern | Authoritative in-repository Markdown file |
|---|---|
| Developer mental model | [Developer Guide][developer-guide] |
| Decisions and constraints | [Quick Reference][quick-reference] · [Decision Records](docs/internal/adr/README.md) |
| Ownership and dependency direction | [Architecture][architecture] · [Governance](docs/internal/GOVERNANCE.md) |
| Evidence and interruption | [Evidence Contract](docs/internal/EVIDENCE_CONTRACT.md) · [Execution & Recovery](docs/internal/EXECUTION_AND_RECOVERY.md) |
| User experience | [CLI & Accessibility](docs/internal/CLI_AND_ACCESSIBILITY.md) |
| Cross-platform verification | [Testing][testing] · [Consumer Qualification](docs/internal/CONSUMER_QUALIFICATION.md) |
| Supply chain | [Security Model][security-model] · [IP Governance](docs/internal/IP_GOVERNANCE.md) |
| Releases | [Release Policy](docs/internal/RELEASE_POLICY.md) · [Release Checklist](docs/internal/RELEASE_CHECKLIST.md) · [Release Runbook](docs/internal/RELEASE_RUNBOOK.md) |

## 🏗️ Technology Stack

The intended distribution is an independently versioned **.NET local tool through NuGet**. It belongs in the engineering environment, not the application runtime. The tool runtime, the SDK selected by a consumer and the frameworks its tests target are separate choices.

## Community

Join the ISLAMU community on [Discord][discord-link]. We follow a [Code of Conduct][code-of-conduct] in all our community channels.

Feel free to ask questions, report bugs, participate in discussions, share ideas, request features, or showcase your development workflows. We would love to hear from you.

> Give us a Star ⭐️

## 🛡️ Security Disclosure

If you discover a security vulnerability in ISLAMU DevTools, please report it responsibly instead of opening a public issue. We take all legitimate reports seriously and will investigate them promptly. See the [Security Policy][security-policy] for full details.

To disclose security issues privately, email us at [security@openislamu.org][security-email].

## Contributors

### Core Maintainer

| Amir Akrari |
| :---: |
| <img src="https://github.com/amirakrari.png" width="200px" alt="Amir Akrari" /> |
| <a href="https://github.com/amirakrari"><img src="https://api.iconify.design/devicon:github.svg" width="25px" alt="GitHub"></a> <a href="https://bsky.app/profile/amirakrari.dev"><img src="https://api.iconify.design/simple-icons:bluesky.svg" width="25px" alt="Bluesky"></a> |

I am deeply grateful to all contributors who help strengthen ISLAMU's open-source developer tooling.

[![Contributors Image][contributors-image]][contributors-link]

<a name="sponsorship"></a>

## 💖 Sponsors

Support ISLAMU's ongoing open-source development, infrastructure, and mission by becoming a financial sponsor.

* **Monthly Support:** [👉 Support Monthly via Stripe][stripe-monthly-link]

* **One-Time Contribution:** [👉 Donate Once via Stripe][stripe-oneoff-link]

> 💼 To discuss corporate sponsorship, custom invoicing, or enterprise partnerships, email us at [contact@openislamu.org][contact-email].

## ISLAMU Solutions

- [ISLAMU Event][event-repo-link]: Self-hostable Event Discovery & Management Platform.
- [ISLAMU Configurator][configurator-repo-link]: Universal, Offline-first Software Configuration Assistant.
- [ISLAMU Release Engineering][release-repo-link]: Shared Cryptographic Release Automation & Supply-Chain Platform.
- [I-VSD][ivsd-repo-link]: Islamic Value Sensitive Design: A Framework for Provider-Mediated Software Solutions.
- [SecretKit][secretkit-repo-link]: Unified Secret Management SDK for .NET.
- [ISLAMU Control Plane][control-plane-repo-link]: Open-source operator platform and fleet orchestrator for the ISLAMU self-hosted software family (in development).
- [ISLAMU PaaSKit][paaskit-repo-link]: PaaS adapter library for ISLAMU Control Plane (in development).

## 🙏 Acknowledgement

Thanks to the maintainers of [.NET](https://dotnet.microsoft.com/), [Bullseye](https://www.nuget.org/packages/Bullseye), [Spectre.Console](https://spectreconsole.net/) and [TUnit](https://tunit.dev/), and to the ISLAMU projects whose workflows inform this design.

## 🌱 Sustainability

ISLAMU is built by one person — **Amir Akrari** — entirely on personal free time and personal funds.

**ISLAMU (ASBL en formation)** (Association Sans But Lucratif — a non-profit association in formation in Belgium) is being established as the operational and legal steward of all ISLAMU open-source projects and charitable activities. Once formally registered with legal personality, ISLAMU ASBL will assume full legal stewardship.

### How ISLAMU sustains itself

ISLAMU does not lock its open-source software behind proprietary SaaS paywalls. Instead, sustainability is built on:

- **Fundraising & Grants:** Crowdfunding campaigns, foundation grants, and public-interest funding for open-source digital infrastructure.
- **Sponsorships:** Ranked sponsorship tiers — sponsors receive recognition and visibility; every euro goes back into the non-profit.
- **Official Partnerships:** Organizations offering ISLAMU software as a hosted service can become **Official ISLAMU Partners**, vetted and promoted by ISLAMU rather than competed against.
- **Consultation & Support:** Professional consulting around ISLAMU software deployment, customization, and integration.

If you are a company or institution that wants to support this work, reach out at [contact@openislamu.org][contact-email] or start a conversation in our [Discord][discord-link].

## 📞 Contact

For any question or problem reporting, please open a [new issue][github-issues-link], send an email to [contact@openislamu.org][contact-email], or join our [Discord Server][discord-link].

## Privacy Policy

You can find details [here][privacy-policy].

## 📄 License

ISLAMU-authored source code and technical documentation in this repository are licensed under the **[MIT License][license-link]**.

The MIT license applies only to material that ISLAMU owns or is authorized to license. Third-party tools, libraries, brand assets, and adopted community texts (such as the Contributor Covenant 3.0 Code of Conduct under `CC BY-SA 4.0` and the draft ISLAMU logo assets under `CC BY 4.0`) retain their respective licenses and attribution notices. See [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) and [`docs/internal/IP_GOVERNANCE.md`](docs/internal/IP_GOVERNANCE.md) for the complete inventory and license boundaries.

Draft ISLAMU logo by Amir Akrari, licensed under [CC BY 4.0](assets/images/adopters/ISLAMU/LICENSE.md).

<div align="right">

[![Back to top][back-to-top]][back-to-top-link]

</div>

<!-- LINK GROUP -->

[back-to-top]: https://img.shields.io/badge/-BACK_TO_TOP-151515?style=flat-square
[back-to-top-link]: #readme-top
[docs-hub-link]: docs/README.md
[code-of-conduct]: CODE_OF_CONDUCT.md
[security-policy]: SECURITY.md
[privacy-policy]: https://openislamu.org/privacy
[license-link]: LICENSE
[contact-email]: mailto:contact@openislamu.org
[security-email]: mailto:security@openislamu.org

[github-repo-link]: https://github.com/amirakrari/devtools
[github-issues-link]: https://github.com/amirakrari/devtools/issues/new
[github-contributors-link]: https://github.com/amirakrari/devtools/graphs/contributors

[github-license-shield]: https://img.shields.io/github/license/amirakrari/devtools?color=594ae2&logo=github&style=flat-square
[github-license-link]: https://github.com/amirakrari/devtools/blob/main/LICENSE
[github-stars-shield]: https://img.shields.io/github/stars/amirakrari/devtools?color=594ae2&style=flat-square&logo=github
[github-stars-link]: https://github.com/amirakrari/devtools/stargazers
[github-last-commit-shield]: https://img.shields.io/github/last-commit/amirakrari/devtools?color=594ae2&style=flat-square&logo=github
[github-last-commit-link]: https://github.com/amirakrari/devtools
[github-contributors-shield]: https://img.shields.io/github/contributors/amirakrari/devtools?color=594ae2&style=flat-square&logo=github
[discord-shield]: https://img.shields.io/discord/1357505436479131668?color=%237289da&label=Discord&logo=discord&logoColor=%237289da&style=flat-square
[discord-link]: https://discord.gg/wrkY824Yv5
[docs-shield]: https://img.shields.io/badge/Docs-Repository_Hub-3884FF?style=flat-square&logo=readthedocs&logoColor=white
[stripe-shield]: https://img.shields.io/badge/Donate-Stripe-635BFF?style=flat-square&logo=stripe&logoColor=white

[contributors-image]: https://contrib.rocks/image?repo=amirakrari/devtools
[contributors-link]: https://github.com/amirakrari/devtools/graphs/contributors

[stripe-monthly-link]: https://donate.stripe.com/bJeeVeesc9kIdpCbMPaR201
[stripe-oneoff-link]: https://donate.stripe.com/14A6oIesc0Oc2KYg35aR200
[stripe-donation-link]: https://donate.stripe.com/bJeeVeesc9kIdpCbMPaR201

[event-repo-link]: https://github.com/islamu-ngo/Event
[configurator-repo-link]: https://github.com/islamu-ngo/Configurator
[ivsd-repo-link]: https://github.com/islamu-ngo/Islamic-Value-Sensitive-Design
[secretkit-repo-link]: https://github.com/islamu-ngo/SecretKit
[control-plane-repo-link]: https://github.com/islamu-ngo/Control-Plane
[paaskit-repo-link]: https://github.com/islamu-ngo/PaaSKit

[getting-started]: docs/public/getting-started.md
[configuration]: docs/public/configuration-reference.md
[verification]: docs/public/verification-and-trust.md
[changelog]: docs/public/changelog/README.md
[developer-guide]: docs/internal/DEVELOPER_GUIDE.md
[architecture]: docs/internal/ARCHITECTURE.md
[testing]: docs/internal/TESTING.md
[quick-reference]: docs/internal/QUICK_REFERENCE.md
[security-model]: docs/internal/SECURITY_MODEL.md
[documentation-architecture]: docs/internal/DOCUMENTATION_ARCHITECTURE.md
[contributing]: CONTRIBUTING.md
[notices]: THIRD-PARTY-NOTICES.md

[release-repo-link]: https://github.com/islamu-ngo/Release-Engineering
