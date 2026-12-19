# What an ISLAMU DevTools result may promise

Last Updated: 2026-12-19

## Review Metadata

- Mode: planning
- Subject: ISLAMU DevTools, discoverable local verification, offline completion, guided selection, cross-platform custody and independent installation from a portable folder feed
- Workstream: devtools
- Report kind: provider responsibility and design risk · revision r3
- Report status: current
- Disposition: plan-aligned
- Evidence cutoff: 2026-12-19
- Reviewed input: devtools r5 plan, tasks and context (E8); local `main` baseline `b999ad41196906a4c8d3ff9bf286f97527622949` (over foundation `fee9e622d52b46189beafe3fab0aa9aea3b58960`)
- Supersedes: revision r2 of this report (r3/E7) for current planning; r1 and r2 history retained below in Evidence Reviewed and Review Lifecycle

## Executive Summary

When a developer or an automated agent asks ISLAMU DevTools whether a change is safe, three separate questions must never blur into one: **did the tool understand the exact claim I meant, did the required behaviors actually execute cleanly on the first attempt, and is the installed tool itself the exact artifact I agreed to run?** In revision r5, DevTools expands from a basic local verifier into a full discoverable CLI with resource catalogs, exact multi-owner selection, versioned JSON pagination, four offline shell completions (Bash, Zsh, Fish, PowerShell), opt-in guided interactive selection, two-tier policy provisioning (protected CI versus local developer workstation), declarative test-trait binding, and OS-native process custody and crash durability across Linux, Windows, and macOS.

This planning-mode revalidation assesses **devtools r5** (evidence packet **E8**) across all six provider-responsibility duties (`IVSD-F001` through `IVSD-F006`). The core recommendation is to preserve strict **fail-closed truthfulness, explicit consumer authority, non-harm to shared machines, pre-launch confidentiality, equivalent access, and independent supply-chain trust** across every new surface—so that neither a convenient shorthand, a `<TAB>` keypress, a helpful interactive menu, a local workstation policy, nor a green final summary can silently narrow obligations, start unintended work, or promote local checks into CI or release authority.

The people affected go beyond the developer typing a command. Downstream users of ISLAMU applications depend on authorization and denial tests actually running; teammates sharing a workstation or CI worker suffer if a crashed or concurrent run deletes files or exhausts memory; contributors who rely on screen readers, non-color/non-motion terminals, mixed Arabic/Latin scripts, or offline environments are excluded if rich UI or hosted accounts become mandatory; and open-source maintainers' rights are violated if licenses, notices, or package identities drift.

**Status and confidence boundary:** Revision **r3** is **`current / plan-aligned`** for **devtools r5 (E8)** at **validation level 2 (design validation)**. That means every material provider-controlled risk introduced in r4 and r5—including selection defaults, aggregate narrowing, agent JSON pagination, shell completion disclosures, guided confirmation, two-tier `authority: local` provisioning, TUnit/MTP 2.5 reporting traps, and cross-platform custody/durability—now has an assigned owner, mitigation, scenario (`S01–S42`), and verification task in the plan triad. **Plan-aligned is not runtime proof, implementation authorization, CTO sign-off, legal opinion, accessibility conformance, or religious-legal certification.** All six findings remain **open** until independently witnessed on real builds and hosts, and a fresh bound Senior CTO review remains required before `TOOL` can become `Ready`.

## Scope

In scope: the standalone MIT-licensed .NET 10 local tool (`ISLAMU.DevTools` / `islamu`), its three production assemblies (`DevTools.Core`, `DevTools.Execution`, `DevTools.Cli`) and independent conformance harness (`DevTools.Conformance`), resource identity and deterministic selection (`02R`), static inspection and bounded paginated machine discovery (`03a`/`03b`), four offline shell completion adapters (`03c`), two-tier `approval.json` provisioning (protected CI versus local developer workstation), declarative native test-trait binding, single-pass MSBuild evaluation and build isolation (`05`), independent membership comparison (`06`), MTP 2.5 / TUnit 1.95 original-outcome evidence and optional TRX corroboration (`02`/`07`), Bullseye 6.3 typed orchestration, System.CommandLine 3.0 parser/signal hardening, Spectre.Console 0.57 accessible delivery and opt-in guided verification (`10a`/`10b`), OS-native custody and crash durability across Linux (`04`/`08`), Windows (`14`), and macOS (`15`), portable local folder-feed packaging (`11`), and independent consumer/profile qualification (`13`/`16`).

Out of scope (paused or separately owned): NuGet.org staged or public publishing (Phase 12 / Gate B remains paused; resuming requires fresh re-planning and I-VSD revalidation), permanent consumer repository edits or cutovers (Event's pause remains independent), hosted accounts or analytics services, monetization, content moderation, and religious-legal rulings.

## Claim Boundary

Design validation (level 2) against the exact r5 triad (`E8`), the committed foundation handbook (`E2–E3`), historical Event/Configurator/Release Engineering observations (`E1`), and primary official documentation (`E4`, `E8`). No product code, executable tests, real reviewer approvals, accessibility walkthroughs, host-termination receipts, or independent consumer cutovers exist yet. All six findings remain **open** until independently observed. I-VSD assesses software provider responsibility and design risk; it issues no religious ruling (`halal`/`haram`/`wajib`), legal opinion, or Sharia/security certification.

## Findings

### IVSD-F001 — A Green Ending or Narrowed Selection Can Conceal a Real Failure

A reviewer can trust a green verification check even when a required security denial disappeared, was silently excluded by a project filter, was built from mismatched inputs, or failed on its first attempt before passing on a retry or an overridden test hook. In a shared tool used across multiple ISLAMU repositories, a single flaw in selection, build binding, or evidence interpretation multiplies across every consuming team and puts downstream application users at risk.

The provider controls how DevTools resolves obligations into work, binds evaluated MSBuild outputs to test inputs, interprets native discovery and execution reports, and classifies failure precedence. The consuming team remains responsible for authoring meaningful positive and negative assertions and deciding which scenarios matter for its product.

In **r5**, three new failure paths are closed alongside the original evidence barrier. First, `ResourceCatalog` and `SelectionResolver` (`02R`, `S31–S34`, `S37`) distinguish an ambiguous short name from an explicit multi-owner aggregate (`shared.access`) and reject project narrowing (`would-narrow-claim`) before any child launches—so passing one member can never certify an aggregate whose other member owns the denial. Second, single-pass post-build MSBuild evaluation (`-restore -target:Build -getProperty:... -getItem:... -getResultOutputFile:...`, `05.2`, `S06`) binds evaluated properties, `CopyToOutputDirectory != "Never"` items, and emitted binaries to the exact build graph that ran, closing evaluation-versus-build drift. Third, Phase `02` and `07` explicitly test TUnit 1.95 / MTP 2.5 traps—`TestContext.Execution.OverrideResult(...)` flipping failures to green, `ReportResult = false` suppressing emission, MTP 2.4+/2.5+ experimental retry report consolidation, MTP 2.3+ `--filter-uid`/`--treenode-filter` mutual exclusion, and strict TRX validation requiring **all non-core `<Counters>` attributes equal to `0`**, `<InnerResults>` rejection, and timezone-qualified timestamps when TRX is retained.

This directly operationalizes **Truthfulness (Sidq)**: a provider must report what actually occurred and what was actually tested rather than presenting a convenient final count or narrowed subset as full proof. The trade-off is an upfront discovery pass, explicit aggregate naming, and withholding verified status whenever a producer tuple cannot distinguish clean from retried or overridden histories—an intentional cost that cannot be traded away for speed.

| Traceability field | Preserved and updated r3/E8 value |
| --- | --- |
| Finding / lifecycle / severity | `IVSD-F001` / open / critical |
| Claim type | Design risk (unproved until runtime witness) |
| Principles / domains | Truthfulness (Sidq) / technical, design and evaluation |
| Stakeholders | Reviewers, downstream application users, maintainers |
| Controlled decision | Scope-to-evidence binding, build evaluation parity and original-attempt acceptance |
| Evidence / validation level | `E1`, `E2`, `E8` (design traceability, level 2; no runtime proof yet) |
| Mitigation | `IVSD-M001`: whole-selection freeze barrier, non-narrowable aggregates, single-pass MSBuild `-getResultOutputFile`, independent clean-vs-retry/override/consolidation probes and strict TRX/JSON readers (`S06`, `S08–S12`, `S34`, `S37`) |
| Owner / next validation | Evidence maintainer and independent quality reviewer; `02.1–02.3`, `02R.3–02R.4`, `05.2`, `07.1–07.3` |
| Escalation | Suspend affected producer tuple and escalate to steward if clean and retried/overridden histories collapse |

### IVSD-F002 — Review Data, Defaults, Local Policy or Agent Output Can Grant Unapproved Permission

A pull request, an implicit CLI default, a helpful prompt, an AI agent misreading prose, or a developer's own workstation configuration could weaken a required obligation or authorize work that no accountable reviewer approved. For example, removing a test and its requirement entry together leaves a self-consistent diff; silently choosing the first ready project hides an ambiguous claim; a default-Yes confirmation or unpinned preview turns exploration into execution after files changed; and mistaking a developer's local workstation policy for protected CI authority bypasses independent governance.

DevTools controls parser strictness, directive rejection, default-selection rules, Bullseye invocation isolation, preview-to-dispatch binding, and how local versus protected CI approval inputs are distinguished. The consuming repository and CI owners control what obligations are required, who may approve changes, and which checks protect branches or releases.

**r4 and r5** harden every authorization seam:
- **Parser and executor isolation (`03.4`, `04.3`):** `RootCommand.Directives.Clear()` removes System.CommandLine's default `SuggestDirective`, `ResponseFileTokenReplacer = null` disables `@file` expansion, `EnablePosixBundling = false` stops bundled switches, and `Bullseye.Targets.RunWithoutExitingAsync` accepts only typed `IOptions` (never raw user `args`), making `--skip-dependencies`, `--dry-run`, or `--parallel` unreachable.
- **No silent defaults or narrowing (`02R`, `03.2`):** More than one matching subject always stops with `ambiguous-resource`; defaults apply only as a single reviewed whole row inside an already-unique subject with recorded provenance (`explicit`, `unique`, `declared-default`, `required-member`); and `selectionRef` (`--expect-selection`) blocks dispatch on generation or policy drift.
- **Explicit two-tier `approval.json` boundary (`03.2`, `11.3`):** Protected CI requires an externally mounted read-only policy root outside candidate control; local workstations may use a user-owned read-only policy root outside the checkout binding repository identity, trusted Git base ref, and approved digests, explicitly labeled **`authority: local`**. Protected CI gates must reject `authority: local`, ensuring local ergonomics never impersonate independent reviewer sign-off.
- **Guided consent and agent boundaries (`03.4`, `10.4–10.5`):** `verify --interactive` is opt-in on foreground TTYs only, shows the canonical command and exact preview before a separate **default-No** confirmation, and sends the typed request and `selectionRef` through ordinary admission; machine JSON exposes typed `nextActions` and `complete: false` pagination cursors so partial pages or prose descriptions never authorize work.
- **Local package custody (`11.1–11.3`):** Approval of a local folder feed lives outside the movable folder; neither the producer nor the handoff can bless itself, and negative workflow fixtures reject any remote package upload or publishing grant.

This upholds **Trust / Responsible Stewardship (Amanah)**: authority entrusted to reviewers, consumers, and CI operators must never be silently transferred to candidate files, local defaults, or automated guesses. The cost is explicit disambiguation when names collide, separate confirmation in guided mode, and explicit approval records outside the checkout.

| Traceability field | Preserved and updated r3/E8 value |
| --- | --- |
| Finding / lifecycle / severity | `IVSD-F002` / open / critical |
| Claim type | Governance and authorization design risk (unproved until tested) |
| Principles / domains | Trust and responsible stewardship (Amanah) / governance, design and technical |
| Stakeholders | Consumer maintainers, CI owners, reviewers, contributors, AI-agent operators |
| Controlled decision | Policy admission, selection defaults, two-tier authority labeling, parser/executor isolation, guided consent and local handoff approval |
| Evidence / validation level | `E1`, `E3`, `E6`, `E7`, `E8` (design traceability, level 2) |
| Mitigation | `IVSD-M002`: independent policy roots with explicit `authority: local` rejected by protected CI, `RootCommand.Directives.Clear()`, typed Bullseye `IOptions`, unique-claim-before-defaults, `selectionRef` drift stop, default-No guided confirmation and external handoff approval (`S03–S05`, `S18–S19`, `S25`, `S31–S34`, `S37`, `S40`) |
| Owner / next validation | Consumer, CLI and CI owners; `02R.1–02R.4`, `03.2`, `03.4`, `04.3`, `06.1–06.3`, `07.3`, `09.1–09.2`, `10.4–10.5`, `11.1–11.3` |
| Escalation | Escalate disputed approvals, new execution authority or resumed public publishing to consumer owner and steward |

### IVSD-F003 — Recovery, Static Queries, Tab Completion or Termination Can Duplicate Work or Harm Shared Workers

A lost terminal, a rushed cancellation, a stray `<TAB>` keypress, or an unsafe recovery can leave orphaned child processes writing to disk, exhaust memory on a shared machine, delete files belonging to another session, or silently replay an operation whose first attempt already mutated state. In r4/r5, two new operational risks emerge alongside crash recovery: **inert inspection/completion accidentally launching repository code** and **OS/framework termination mismatches silently aborting cleanup or corrupting journals**.

DevTools controls static-path inertness, signal ownership, exclusive leases, process containment, stream draining, atomic journal persistence, and recovery eligibility. Host operators own machine provisioning and cgroup/worker delegation; application teams retain responsibility for business-level idempotency and transaction safety.

**r4 and r5** address these across all three supported OS families:
- **Inert inspection and completion (`03.5–03.6`, `S35`, `S38–S39`):** Help, `list`, `describe`, `explain`, `doctor`, `verify --plan`, and `completion query` never invoke MSBuild, SDK restore, Git, test hosts, or network calls; completion enforces a hard 1 s deadline returning empty candidates on failure rather than falling back to file execution.
- **Signal and drainage ownership (`03.4`, `04.1–04.2`):** Setting System.CommandLine's `InvocationConfiguration.ProcessTerminationTimeout = null` and handling POSIX/Windows signals explicitly prevents a 2-second default kill from aborting bounded child drainage and settlement.
- **Linux custody and durability (`04`, `08`):** `LinuxCustody.cs` uses exclusive `flock(2)`, `/proc/meminfo` + `/sys/fs/cgroup` v2 `memory.max`/`memory.current` walks, `pidfd_open(2)` + `(boot_id, pid, starttime)` incarnation binding (capturing `ObservedExit` cleanly on 0 ms fast-exiting children so Linux `Process.StartTime` reap races do not cause false `interrupted` states), cgroup v2 `cgroup.kill`/`cgroup.events` containment where delegated, atomic `FileMode.CreateNew` → `Flush(flushToDisk: true)` → `File.Move` → **parent-directory `fsync(2)`**, and rejection of **leftover unpublished temp staging files** alongside stray receipts. Optional pre-runtime worker exclusion remains available for constrained CI/agent hosts without forcing a mandatory Bash wrapper on workstations.
- **Windows custody (`14`):** Atomic process containment at creation via `PROC_THREAD_ATTRIBUTE_JOB_LIST` + `CREATE_SUSPENDED` (unnamed Job Object with `JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE`, breakaway disabled, non-inheritable handle, explicit `PROC_THREAD_ATTRIBUTE_HANDLE_LIST`), confirmed with `IsProcessInJob` before `ResumeThread` (closing the post-create `AssignProcessToJobObject` race), plus `FlushFileBuffers`.
- **macOS custody (`15`):** `fcntl(fd, F_FULLFSYNC)` rather than plain `fsync(2)` (per Apple's power-loss write-cache warning, documenting physical-storage limits honestly), `proc_pidinfo` (`PROC_PIDTBSDINFO` start timestamps), and APFS case/Unicode normalization defenses.

This upholds **Non-Harm (La Darar)**: protecting teammates' shared workers, avoiding unowned file deletion, and refusing to replay uncertain operations even when waiting for an operator to inspect a stranded intent is less convenient than auto-retrying.

| Traceability field | Preserved and updated r3/E8 value |
| --- | --- |
| Finding / lifecycle / severity | `IVSD-F003` / open / critical |
| Claim type | Operational and concurrency design risk (unproved until real host trials) |
| Principles / domains | Non-harm (La Darar) / operations and technical |
| Stakeholders | Contributors sharing machines, host operators, maintainers |
| Controlled decision | Inert inspection/completion, signal handling, exclusive leases, OS-native containment, crash-durable journals and safe continuation |
| Evidence / validation level | `E1`, `E2`, `E8` (design traceability + official OS docs, level 2; no real host crash proof yet) |
| Mitigation | `IVSD-M003`: zero-effect static/Tab paths, `ProcessTerminationTimeout = null`, Linux `flock`/cgroup v2/`pidfd_open`/fast-exit/parent-dir `fsync`/leftover-temp checks, Windows atomic `PROC_THREAD_ATTRIBUTE_JOB_LIST`, macOS `F_FULLFSYNC`/`proc_pidinfo` and fail-closed resume (`S13–S17`, `S35`, `S37–S39`) |
| Owner / next validation | Execution and host platform owners; `03.5–03.6`, `04.1–04.3`, `08.1–08.3`, `14.1–15.3` |
| Escalation | Operator resolves stranded intents or uncertain ownership; escalate unsupported OS/filesystem containment to host owner |

### IVSD-F004 — Private Failures, Pre-Enter Input, Agent Text or Child Reporters Can Leak Outward

Sensitive local paths, credentials, test parameter values, command fragments typed before Enter during `<TAB>` completion, raw child diagnostics, or unredacted failure traces can escape through console output, machine JSON, shell history, moved local handoff folders, or a test framework's own automatic CI reporters. Conversely, hostile text inside repository descriptions or child output could attempt terminal escape injection or AI-agent prompt injection.

DevTools controls its child environment allowlist, static/completion input framing, safe projection and sanitization, compile-time JSON strictness, private run storage permissions, and what enters the portable handoff archive. Consuming repositories control their own test data and must never place customer PII or secrets into test traits or repository declarations.

**r4 and r5** extend pre-launch and multi-channel confidentiality:
- **Complete child CI-reporter suppression (`01.2`, `02.2`, `04.2`, `10.3`):** Beyond `DOTNET_CLI_TELEMETRY_OPTOUT=1`, `TESTINGPLATFORM_TELEMETRY_OPTOUT=1`, `TUNIT_DISABLE_ARTIFACT_UPLOAD=true`, and `TUNIT_AGGREGATE_REPORTS=off`, r5 adds **`TUNIT_DISABLE_GITHUB_REPORTER=true`**, **`TUNIT_DISABLE_JUNIT_REPORTER=true`**, and **`TUNIT_DISABLE_LOGO=true`** to the child allowlist, preventing TUnit's built-in GitHub/JUnit reporters from emitting private failure annotations or summaries—backed by synthetic canary checks and worker-level egress denial.
- **Pre-Enter shell completion privacy (`03.5–03.6`, `11.4`):** `completion query` accepts only the current command's bounded literal tokens over stdin (`v1`, max 128 tokens / 16 KiB), never reads shell history, never logs arguments, never evaluates shell text, and outputs safe literal ASCII identifiers only (no paths, descriptions, run keys, or file fallbacks).
- **Safe declarations, JSON and agent channels (`03.2–03.4`, `10.1–10.5`):** Declarative test traits (`repository.json`) restrict keys/values to safe ordinal ASCII tokens (rejecting `|`, `\r`, `\n`, control chars, and raw test arguments); compile-time `JsonSerializerContext` enforces `AllowDuplicateProperties = false` and `UnmappedMemberHandling = Disallow`; reviewed descriptions are isolated from executable tokens and tested against synthetic prompt-injection and bidi/escape canaries; and Bullseye's `outputWriter`/`diagnosticsWriter` are isolated from stdout/stderr.
- **Portable handoff hygiene (`11.3`):** Moving a local folder is itself a disclosure boundary; synthetic canary checks inspect both the `.nupkg` archive and all four portable `handoff/` files to guarantee zero local paths, private qualification receipts, or raw observations travel in the bundle.

This honors **Confidentiality and Avoidance of Unjustified Surveillance (Tajassus / Privacy Rights)**: limiting collection, suppressing ambient telemetry and CI uploads before launch, retaining failure evidence privately with explicit review deadlines (7-day review policy without silent auto-deletion of disputed runs), and keeping personal productivity metrics out of scope.

| Traceability field | Preserved and updated r3/E8 value |
| --- | --- |
| Finding / lifecycle / severity | `IVSD-F004` / open / high |
| Claim type | Privacy and disclosure design risk (unproved until canary trials) |
| Principles / domains | Confidentiality and anti-surveillance (Tajassus) / privacy, security and technical |
| Stakeholders | Contributors, reviewers, security responders, downstream users whose data must stay out of logs |
| Controlled decision | Child allowlist, completion framing, safe projections, prompt/terminal sanitization, private storage and portable handoff contents |
| Evidence / validation level | `E2`, `E4`, `E6`, `E7`, `E8` (design traceability + TUnit official env-var docs, level 2) |
| Mitigation | `IVSD-M004`: minimal child env allowlist including `TUNIT_DISABLE_GITHUB_REPORTER`/`JUNIT_REPORTER`/`LOGO`, stdin-framed ASCII-only completion, isolated Bullseye writers, safe trait tokens, canary checks across terminal/JSON/archive/handoff and 7-day retention review (`S21–S23`, `S35–S36`, `S38–S41`) |
| Owner / next validation | Security and CI owners; `01.2`, `02.2`, `03.3–03.6`, `04.2`, `10.1–10.5`, `11.3–11.4` |
| Escalation | Suspected disclosure goes privately via [SECURITY.md](../../SECURITY.md); any future telemetry, sharing service or extended retention requires fresh I-VSD and security review |

### IVSD-F005 — The Only Useful Explanation Can Exclude Assistive, Multilingual, Local or Disconnected Contributors

If the clearest failure diagnosis only appears in an animated ANSI dashboard, relies on color or narrow icons, breaks with Arabic/Latin mixed text, forces a hosted cloud account, or blocks solo local developers behind CI-only policy mounts, contributors are treated unequally and pushed toward unsafe shortcuts.

DevTools controls output-mode selection, Spectre.Console configuration, plain/JSON/rich semantic parity, guided interaction ergonomics, offline operability after preparation, and clear local workstation provisioning. Consuming repositories control their own translated/reviewed descriptions and offline dependency mirrors.

**r4 and r5** strengthen equitable access across every channel:
- **Deterministic channel parity (`03.4`, `10.1–10.3`, `S20–S22`, `S41`):** `IAnsiConsole` is constructed explicitly via `AnsiConsole.Create(new AnsiConsoleSettings { Ansi, ColorSystem, Interactive, Out, In, ExclusivityMode, EnvironmentVariables })` rather than mutating static globals. Plain output is the default in CI, pipes, redirects, and unknown terminals, respecting `--format plain`, `NO_COLOR`, and `--no-motion` independently; narrow terminals and mixed Arabic/Latin scripts preserve copyable canonical identifiers, purpose, first failure, omissions, and safe next actions identically across rich, plain, and JSON channels.
- **Accessible opt-in guided selection (`10.4–10.5`, `S40–S41`):** `verify --interactive` provides labelled numbered text input alongside keyboard navigation, Back/Help/Cancel without timing or color dependence, ends prompt ownership cleanly before live display or child terminal control, and keeps a full noninteractive command equivalent for every step.
- **Responsive offline completion (`03.5–03.6`, `11.4`, `S38–S39`):** Direct verified-shim invocation and reflection-free `JsonSerializerContext` keep four-shell completion genuinely usable offline (warm p95 ≤ 250 ms measured inside open shell sessions, cold p95 ≤ 1 s) without requiring a daemon, hosted account, or global installer.
- **Practical workstation and disconnected access (`03.2`, `11.3`, `13.2`, `16.3`, `S23`, `S28`):** The two-tier provisioning contract gives local developers an honest, documented `authority: local` route without sysadmin CI mounts, while disconnected local handoffs fail honestly with clear provisioning remedies rather than silently dialing NuGet.org or downgrading a demanding profile.

This fulfills **Justice (Adl)**: giving assistive-technology users, multilingual contributors, solo workstation developers, and disconnected teams equivalent access to the exact same factual truth—not cosmetic uniformity. Automated PTY checks do not substitute for real human screen-reader and Arabic/Latin walkthroughs, which remain explicit open validation requirements at Gates A and C.

| Traceability field | Preserved and updated r3/E8 value |
| --- | --- |
| Finding / lifecycle / severity | `IVSD-F005` / open / high |
| Claim type | Design and accessibility risk (unproved until human and offline walkthroughs) |
| Principles / domains | Justice (Adl) / UX, accessibility, portability and onboarding |
| Stakeholders | Assistive-technology users, multilingual/Arabic-script contributors, disconnected developers, workstation contributors |
| Controlled decision | Explicit `AnsiConsoleSettings`, plain/rich/JSON semantic parity, opt-in accessible guided mode, offline completion budgets and local workstation provisioning |
| Evidence / validation level | `E2`, `E4`, `E6`, `E7`, `E8` (design traceability + Spectre.Console docs, level 2; no human accessibility witness yet) |
| Mitigation | `IVSD-M005`: explicit `AnsiConsoleSettings`, non-color/non-motion durable plain & JSON parity, numbered/keyboard opt-in guided flow, open-shell offline completion budgets, documented local workstation provisioning and explicit profile omissions (`S20–S23`, `S28`, `S36`, `S38–S41`) |
| Owner / next validation | Terminal and onboarding owners; `03.2`, `03.4–03.6`, `10.1–10.5`, `11.4`, `13.2`, `16.3` plus human assistive-technology walkthrough at Gates A and C |
| Escalation | Preserve missing accessibility evidence honestly if human witness is unavailable; never substitute an automated pass for human comprehension |

### IVSD-F006 — A Trusted Name, Shell Binding or Portable Copy Can Hide a Different Package or Unreviewed Rights

A warm NuGet cache, an ambient `dotnet-tools.json` in a subdirectory, a global decoy binary on `PATH`, a tampered archive paired with a regenerated adjacent checksum, a consumer-referenced extension silently hijacking report options, or unverified third-party code could cause contributors to execute unreviewed software or distribute material without clear rights.

DevTools controls clean-room MIT provenance, exact dependency/notice accounting, local package archive verification, portable handoff structure, verified-shim completion binding, and withdrawal/rollback verification. Package custodians retain private originals and qualification receipts; independent consumers verify expected identities outside the movable folder before restore and after use.

**r4 and r5** tighten four provenance and trust seams:
- **Verified-shim shell completion binding (`03.6`, `11.4`, `S39`):** Because r5 invokes the pre-verified installed tool entry shim directly for `<TAB>` completion instead of ambient `dotnet tool run` lookup from the typing directory, it eliminates ambient manifest hijacking during completion—*contingent on* verifying the shim and package closure at provisioning and invalidating the binding on withdrawal or replacement (`11.4` tests decoy rejection on the installed pin).
- **Independent local handoff verification (`11.1–11.3`, `13.1–13.3`, `S24–S26`, `S29`, `S42`):** The four-file portable handoff (`feed/`, `NuGet.Config`, `packages.sha256`, `README.md`) travels separately from the consumer's independent expected digests; replacing both archive and adjacent digest fails before restore, and post-use settlement rechecks the relocated copy separately from the producer's originals.
- **Producer extension boundary & clean-room MIT discipline (`01.2`, `02.2`, `11.1`):** Phase `02` explicitly checks `Microsoft.Testing.Extensions.HtmlReport` option-ownership conflicts; compile-time `JsonSerializerContext` keeps runtime closure inspectable and free of dynamic loading; Event code/tests/schemas remain cleanly excluded (only public docs and behavioral counterexamples informed r5); and `THIRD-PARTY-NOTICES.md` is the single authoritative inventory (duplicate singular `THIRD-PARTY-NOTICE.md` removed at `b999ad4`), reconciled with every direct, transitive, development, and packed dependency.
- **Paused public publishing preserved (`Phase 12`):** No registry credentials, uploads, or public release claims exist in TOOL or PORTFOLIO; resuming NuGet.org publication later triggers mandatory re-planning and fresh I-VSD review.

This upholds **Promise-Keeping, Stewardship (Amanah) and Respect for Authors' Rights**: ensuring people run the exact reviewed artifact they agreed to evaluate, with honest license boundaries and reversible withdrawal.

| Traceability field | Preserved and updated r3/E8 value |
| --- | --- |
| Finding / lifecycle / severity | `IVSD-F006` / open / critical |
| Claim type | Distribution, supply-chain and stewardship risk (unproved until cold relocated install) |
| Principles / domains | Trust/stewardship (Amanah) and authors' rights / governance, distribution and security |
| Stakeholders | Package authors, local package custodians, independent consumers, maintainers |
| Controlled decision | Clean-room MIT provenance, verified-shim completion binding, archive/notice auditing, independent handoff approval and withdrawal/rollback drills |
| Evidence / validation level | `E1`, `E3`, `E6`, `E7`, `E8` (design traceability + .NET 10 tool/NuGet docs, level 2; no packed archive or outside receipt yet) |
| Mitigation | `IVSD-M006`: independent pre-restore and post-use verification of original and relocated copies, zero decoy starts on cold isolated restore and verified-shim Tab binding, explicit license/notice closure and full-set withdrawal drills (`S24–S26`, `S29`, `S39`, `S42`) |
| Owner / next validation | Steward, local package custodian and independent consumer; `03.6`, `11.1–11.4`, `13.1–13.3` (registry-specific proof paused) |
| Escalation | Escalate unclear rights/provenance before inclusion, unexplained bytes before use, and any future resumption of Phase 12 publishing for fresh I-VSD review |

## Recommendations

1. **Preserve full quality-first scope without shortcuts:** Keep all 42 scenarios (`S01–S42`), four-shell completion (`03c`), bounded cursor pagination (`DiscoveryCursor.cs`), guided selection (`10b`), and OS-native custody (`04`/`08`/`14`/`15`) intact as planned in r5, letting DevTools achieve long-term architectural quality independently of Event's pause.
2. **Enforce strict separation between `authority: local` and protected CI:** Keep the new local developer workstation policy tier ergonomic and documented, while proving in `03.2` and `11.3` that protected CI gates unconditionally reject `authority: local`.
3. **Prove native TUnit 1.95 / MTP 2.5 behavior before building readers:** Execute Phase `02` against real synthetic `OverrideResult`, `ReportResult = false`, retry-consolidation, `[Property]` trait, `HtmlReport` ownership, and CI-reporter suppression probes before locking Phase `07` readers.
4. **Enforce verified-shim binding and OS-native crash durability:** Keep completion bound to the pre-verified installed shim (never ambient `dotnet tool run` from the typing directory), keep System.CommandLine `Directives.Clear()` and `ProcessTerminationTimeout = null`, keep typed Bullseye `IOptions` with isolated writers, and require real OS-native durability (`fsync` parent dir on Linux, `PROC_THREAD_ATTRIBUTE_JOB_LIST` + `CREATE_SUSPENDED` on Windows, `fcntl(F_FULLFSYNC)` on macOS).
5. **Complete the bound CTO check and remaining tool setup before Ready:** Install `actionlint` (`sudo pacman -S actionlint shellcheck`), run the fresh Senior CTO review bound to r5 + I-VSD r3 (E8), and obtain explicit execution authorization before Phase `01`.

### Rejected Alternatives

- **Porting Event's AGPLv3 `PR-LOOP` C# implementation or Bash `eng/verify` launcher:** Rejected because ~70% is coupled to Event's layout, Linux `/proc`, and deprecated TUnit 1.63 / MTP 2.3.3, while clean-room design preserves spotless MIT provenance and clean `Core`/`Execution`/`Cli` boundaries while retaining every behavioral counterexample.
- **Auto-resolving ambiguous short names by first sorted match, nearest directory, or ready provider:** Rejected because it silently hides newly added owners or mandatory denials behind plausible green results (`IVSD-F001`, `IVSD-F002`).
- **Implicit prompting on TTYs or default-Yes confirmation in guided mode:** Rejected because unattended terminals, pipes, and screen-reader workflows can accidentally trigger execution (`IVSD-F002`, `IVSD-F005`).
- **Running `dotnet tool run` ambient manifest search or a persistent background daemon for `<TAB>` completion:** Rejected because ambient lookup risks directory-controlled hijacking and slow UX (`IVSD-F006`), while a daemon introduces cross-session state leakage and stale-generation risks (`IVSD-F003`, `IVSD-F004`).
- **Plain `fsync(2)` on macOS, post-create `AssignProcessToJobObject` on Windows, or default 2 s `ProcessTerminationTimeout`:** Rejected because each leaves documented crash, orphan-child, or mid-drainage failure windows (`IVSD-F003`).
- **Archive-only exchange, adjacent checksum as sole trust anchor, or repacking at the consumer:** Rejected because each breaks independent verification between reviewed bytes and executed binaries (`IVSD-F006`).
- **Requiring NuGet.org remote staging before local validation:** Rejected because remote uploads expand trust boundaries and publisher permissions outside the approved local scope.

## Common Overlooked Failures And Outcomes

- **Two-tier authority confusion:** A passing `authority: local` workstation run looks green to a developer; treating it as equivalent to protected CI approval silently bypasses independent review.
- **Pre-Enter disclosure:** A `<TAB>` completion callback runs before the user commits to a command; touching ambient manifests, logging partial arguments, or falling back to file listing leaks private context before Enter.
- **Test-hook masking:** `TestContext.Execution.OverrideResult(...)`, `ReportResult = false`, or experimental MTP retry report consolidation can turn a genuine assertion failure into an apparently clean green report unless explicitly probed.
- **Implicit framework defaults:** System.CommandLine's default `SuggestDirective` and 2-second `ProcessTerminationTimeout`, TUnit's built-in GitHub/JUnit reporters, and Bullseye's string-arg CLI switches can quietly bypass DevTools' guarantees unless explicitly disabled or isolated.
- **OS durability illusions:** `File.Move` without parent-directory `fsync` on Linux, plain `fsync(2)` without `F_FULLFSYNC` on macOS, and post-create `AssignProcessToJobObject` on Windows leave subtle crash/orphan windows; conversely, a 0 ms child exiting before Linux `Process.StartTime` is read can falsely look like an interruption.
- **Compound failure preservation:** A failed assertion plus failed cleanup are two distinct facts; a clean run plus a broken output pipe (`exit 11`) must preserve the settled verdict without re-executing work; no test body starting does not prove discovery was inert; and a warm-cache pass proves nothing about a cold disconnected restore.
- **Positive outcome to seek:** Any contributor—sighted or screen-reader user, English or mixed Arabic/Latin reader, local workstation or disconnected machine, human or agent—can discover the exact unambiguous claim, understand what is blocked or omitted without leaking private workspace data, and independently verify both the tool bytes and the original test outcomes.

## Stakeholders

Contributors (including volunteers, solo workstation developers, multilingual/Arabic-script readers, and assistive-technology users), repository maintainers, downstream users of ISLAMU applications, shared-host and CI operators, upstream package authors, security responders, consumer reviewers, local package custodians, and AI-agent operators (who consume bounded machine replies without acquiring human decision authority). A future public release owner has no active publishing role while Phase 12 stays paused. No stakeholder interviews have been conducted or claimed.

## I-VSD Principles And Domains

- **Truthfulness (Sidq) — technical, design and evaluation:** Exact claim resolution, non-narrowable aggregates, single-pass MSBuild build binding, original-attempt evidence, and honest reporting of omissions and hardware/OS limits.
- **Trust and Responsible Stewardship (Amanah) — governance, distribution and security:** Independent approval outside candidate control, clear `authority: local` versus protected CI separation, explicit opt-in consent, verified-shim bindings, clean-room MIT rights hygiene, and reversible withdrawal.
- **Non-Harm (La Darar) — operations and technical:** Inert static/Tab paths, explicit signal ownership, exclusive leases, OS-native process containment and crash durability across Linux/Windows/macOS, and refusal to replay uncertain work.
- **Confidentiality / Anti-Surveillance (Tajassus) — privacy and security:** Pre-launch suppression of telemetry and CI reporters, bounded ASCII-only completion, isolated stdout/stderr writers, private evidence storage with 7-day review policy, canary checks on handoff archives, and zero developer-productivity tracking.
- **Justice (Adl) — UX, accessibility, portability and onboarding:** Equivalent factual access across rich, plain, JSON, guided, narrow-terminal, mixed-script, local-workstation, and disconnected environments without hosted-account lock-in.
- **Excellence (Ihsan) — evaluation:** Proving adverse negative controls, red-first worst-break trials, and real host/accessibility witnesses rather than counting green runs.

Financial contracts, monetization, content moderation, and religious-legal determinations have no decision surface in this plan.

## Validation Gaps

1. Real MTP 2.5 / TUnit 1.95 lab observations (Phase `02`), including `OverrideResult`, `ReportResult = false`, retry consolidation, `[Property]` traits, `HtmlReport` option ownership, and full CI-reporter suppression.
2. Independent human accessibility walkthroughs (screen-reader comprehension, keyboard-only guided flow, and mixed Arabic/Latin narrow-terminal layout at Gates A and C).
3. Real four-shell offline completion latency and insertion measurements (Bash, Zsh, Fish, PowerShell inside open shell sessions on the verified installed shim).
4. Real OS process-termination, crash-durability, and contention witnesses across Linux (`pidfd_open`/cgroup v2/parent-dir `fsync`), Windows (`PROC_THREAD_ATTRIBUTE_JOB_LIST`), and macOS (`F_FULLFSYNC`/APFS normalization).
5. Monitored disconnected cold restore from the relocated portable handoff in a consenting independent consumer repository, plus full-set withdrawal/rollback drill.
6. Explicit owner confirmation of the independent approval channel and installation of `actionlint` before workflow verification (`01b`).

No level 3, 4, or 5 validation evidence exists today.

## Escalation Needed

- **Steward and security review:** Required before introducing any new execution authority, telemetry, external sharing service, automated retention deletion, unsupported host profile, or resumption of paused Phase 12 (NuGet.org staged/public publishing).
- **Consumer owner and host operator:** Required before outside repository trials, live adoption cutovers, disputed approval overrides, or resolving stranded execution custody.
- **Rights holder / legal counsel:** Required before any disputed source transfer or non-permissive dependency admission (none proposed; clean-room MIT policy maintained).
- **Qualified Sunni scholarly authority:** No religious-legal determination is sought or issued here; refer any future contested religious-legal conclusion to qualified Sunni scholars.

## Evidence Reviewed

- **E1:** Founding strategy report (`dev/report/islamu-devtools-dotnet-ecosystem-and-verification-strategy.md`), 18 December 2026, covering Event/Configurator/Release Engineering observations, build-time dominance (83.5%), and original behavioral counterexamples. Historical design witnesses only; no Event source imported.
- **E2:** Internal handbook contracts — [Evidence contract](../../docs/internal/EVIDENCE_CONTRACT.md), [Execution and recovery](../../docs/internal/EXECUTION_AND_RECOVERY.md), [Security model](../../docs/internal/SECURITY_MODEL.md), [Architecture](../../docs/internal/ARCHITECTURE.md), and [Terminal guidance](../../docs/internal/CLI_AND_ACCESSIBILITY.md).
- **E3:** Governance and distribution contracts — [Governance](../../docs/internal/GOVERNANCE.md), [IP governance](../../docs/internal/IP_GOVERNANCE.md), [Release policy](../../docs/internal/RELEASE_POLICY.md), [Release checklist](../../docs/internal/RELEASE_CHECKLIST.md), [Consumer qualification](../../docs/internal/CONSUMER_QUALIFICATION.md), and [Configuration reference](../../docs/public/configuration-reference.md).
- **E4:** Official TUnit HTML/aggregation/CI-summary guides and Spectre.Console live-display documentation (18 December 2026 intake).
- **E5:** Historical `dev/active/devtools/` r1 triad SHA-256 bindings (18 December 2026): `devtools-plan.md` `3691c0b08c498a8971f9fa171bad91be5287eb391ed4027ea5e53430ea0e8ae4`; `devtools-tasks.md` `db353cd338853526dcb3223ee4c4a845d7bfcda7719aa337cdc40be4078f2b73`; `devtools-context.md` `75dc4aeeabdae083b8c05c9fb70a4dda9c031033af747c54411f503a85d27d52`.
- **E6:** 19 December 2026 maintainer direction pivoting to local-only portable folder feed (pausing Phase 12 / Gate B) and handbook cross-check against `1155c04c9720242a00d665669ec6543bc410f12e`.
- **E7:** Historical r3 working-tree triad SHA-256 bindings (19 December 2026): `devtools-plan.md` `ad93859ad48831ca54c132462ffc00a77f56ffbf1fc12a02c4ae3150aea6970b`; `devtools-tasks.md` `2df3849f21ead6ffa790884392c66c3f8b81b42193fb90b45625cbe9d2f5f467`; `devtools-context.md` `9026894553a0dc6d63061c1166ebff0df9b4cc8321092bf7b7e282515875fbaf`.
- **E8:** 19 December 2026 planning-mode revalidation against finalized **devtools r5** triad over local `main` baseline `b999ad41196906a4c8d3ff9bf286f97527622949`, incorporating r4 discoverable CLI/selection/completion/guided-consent scope (`S31–S42`, `INV-DT-11`) and r5 primary official documentation lookups (Microsoft Learn `.NET 10` RID/AOT tools, `JsonSourceGenerationOptionsAttribute.AllowDuplicateProperties`, `System.CommandLine` `Directives`/`ProcessTerminationTimeout`, MSBuild `-getResultOutputFile` post-build semantics, MTP 2.3–2.5 CLI/reports, Win32 `PROC_THREAD_ATTRIBUTE_JOB_LIST`; NuGet Gallery Dec 2026 package versions; TUnit env vars/filters/HTML report/TestContext; Bullseye 6.3 `Targets.RunWithoutExitingAsync`; Spectre.Console `AnsiConsoleSettings`; Linux kernel `cgroup-v2`/`pidfd_open(2)`; Apple `fsync(2)`/`F_FULLFSYNC`). Exact byte-for-byte r5 triad hashes:

| E8 reviewed input (r5 finalized triad) | SHA-256 |
| --- | --- |
| `dev/active/devtools/devtools-plan.md` | `d5e3ab8a9e33c3203cdfb9828653bf43605f2acaa120bd6081edfeec93be7e18` |
| `dev/active/devtools/devtools-tasks.md` | `8349b737603d3e2f5bc266e1628348852d872a0366cb0f11c69a323bb9405248` |
| `dev/active/devtools/devtools-context.md` | `6aac9d450673af4d5f9147de28b90bddb80a387917268cc4b3fdb5793a73f2f2` |

**E8 revalidation result:** All r4 behavioral expansions (`S31–S42`, `02R`, `03b` pagination, `03c` four-shell completion, `10b` guided selection) and all r5 technical hardenings (compile-time JSON strictness, two-tier `authority: local` versus protected CI approval, declarative trait binding, `RootCommand.Directives.Clear()`, `ProcessTerminationTimeout = null`, direct verified-shim completion, full TUnit CI-reporter suppression, MTP 2.5/TUnit 1.95 probes, typed Bullseye `IOptions`, single-pass MSBuild `-getResultOutputFile`, and Linux/Windows/macOS native custody and crash durability) are mapped to owners, negative controls, and verification tasks across `IVSD-F001–F006` / `IVSD-M001–M006` with zero orphaned duties and zero weakening of authority, truthfulness, privacy, or access boundaries.

## Missing Evidence

No product assemblies, executable tests, qualified MTP 2.5 / TUnit 1.95 lab receipt, real reviewer authorization, support roster, human screen-reader or Arabic/Latin walkthrough, four-shell measured latency dataset, real host-termination/crash evidence, independent outside consumer receipt, signed artifact, or bound r5 Senior CTO review exists yet.

## Context Inventory

Dedicated MIT-licensed repository (`islamu-ngo` portfolio scope); standalone .NET 10 local tool (`ISLAMU.DevTools` / `islamu`); offline after preparation with zero hosted accounts or product runtime references; quality-first full scope (`S01–S42`) independent of Event's intentional pause; local portable folder-feed distribution (Phase 12 NuGet.org publishing paused); clean-room implementation excluding Event source/tests/schemas. Contributor controls explicit intent; consumer owns test assertions, declarations, and approval authority; DevTools owns selection, custody, original-outcome evidence, and safe presentation; local custodian preserves originals separately from consumer expectations.

## Review Lifecycle

| Date | Previous status | New status | Trigger | Evidence/replacement |
| --- | --- | --- | --- | --- |
| 2026-12-18 | None | draft | Planning intake | E1–E4 |
| 2026-12-18 | draft | current | Revalidated provider choices and §9 mappings against completed r1 triad | E5; design aligned, operational controls unproved |
| 2026-12-19 | current | stale | r3 paused public delivery and changed custody, S25/S26 and M002/M006 ownership | E6; r1 no longer covered changed decision |
| 2026-12-19 | stale | draft | Reassessed local boundary and all six duties against r3 scope | E6–E7 |
| 2026-12-19 | draft | current | Reconciled all six pairs against r3 §9 and active tasks, no Phase 12 dependency | E7; plan-aligned (r2), all operational findings open |
| 2026-12-19 | current | stale | r4 expanded selection, defaults, machine pagination, 4-shell completion and guided consent (`S31–S42`); r5 added two-tier local provisioning, verified-shim completion, TUnit/MTP 2.5/CLI/Bullseye hardening and OS custody contracts | E8 intake; r2/E7 no longer covered r4/r5 |
| 2026-12-19 | stale | draft | Planning-mode reassessment of all six duties across r4 behavioral delta and r5 technical hardening | E8 |
| 2026-12-19 | draft | current | Reconciled all six pairs (`IVSD-F001–F006` / `IVSD-M001–M006`) against finalized r5 §9 and active tasks | E8; plan-aligned (r3), all operational findings open; bound r5 CTO review pending |

## Planning Handoff

- Workstream: devtools · r5 (I-VSD r3)
- Status: current / plan-aligned
- Reviewed input: ISLAMU DevTools r5 finalized triad and evidence packet E1–E8
- Findings and mitigations: `IVSD-F001 -> IVSD-M001`; `IVSD-F002 -> IVSD-M002`; `IVSD-F003 -> IVSD-M003`; `IVSD-F004 -> IVSD-M004`; `IVSD-F005 -> IVSD-M005`; `IVSD-F006 -> IVSD-M006`.
- Required plan mappings: All six pairs mapped in `devtools-plan.md §9` to `S01–S42` and active tasks across `TOOL` (`01–11` including `02R`) and `PORTFOLIO` (`13–16`), with registry-specific publishing proof explicitly paused (`Phase 12`). Plan alignment confirms design assignment only; no mitigation has passed operationally.
- Escalations required before: planning approval (bound Senior CTO check on r5 + I-VSD r3); implementation (steward/owner confirmation of baseline SHA, `actionlint` installation, dependency rights and host workers); release/adoption (consumer consent, independent approval channel, security review on any disclosure/telemetry change, and fresh I-VSD review before resuming Phase 12).
- Refresh triggers: changed stakeholders, scope or supported hosts/profiles; changes to selection defaults, aggregate semantics, guided consent, completion framing/shim binding, two-tier `authority: local` boundaries, evidence/retry/override semantics, retention, telemetry/CI-reporter allowlists, OS custody/durability contracts, accessibility commitments, or resumption of paused NuGet.org publishing.

| Pair | Behavioral evidence demanded | Owning tasks |
| --- | --- | --- |
| `IVSD-F001` / `IVSD-M001` | `S06`, `S08–S12`, `S34`, `S37`: late refusal with zero bodies, non-narrowable aggregates, single-pass MSBuild evaluation parity, complete original history (`OverrideResult`/`ReportResult`/consolidation/strict TRX) | `02.1–02.3`, `02R.3–02R.4`, `05.2`, `07.1–07.3` |
| `IVSD-F002` / `IVSD-M002` | `S03–S05`, `S18–S19`, `S25`, `S31–S34`, `S37`, `S40`: independent policy with `authority: local` rejected in protected CI, cleared directives, typed Bullseye `IOptions`, unique-claim-before-defaults, `selectionRef` drift stop, default-No guided confirmation and external handoff approval | `02R.1–02R.4`, `03.2`, `03.4`, `04.3`, `06.1–06.3`, `07.3`, `09.1–09.2`, `10.4–10.5`, `11.1–11.3` |
| `IVSD-F003` / `IVSD-M003` | `S13–S17`, `S35`, `S37–S39`: inert static/Tab paths, `ProcessTerminationTimeout = null`, exclusive ownership, OS-native containment and crash durability across Linux, Windows and macOS, uncertain work preserved | `03.5–03.6`, `04.1–04.3`, `08.1–08.3`, `14.1–15.3` |
| `IVSD-F004` / `IVSD-M004` | `S21–S23`, `S35–S36`, `S38–S41`: bounded safe output, full TUnit CI-reporter suppression, ASCII-only stdin completion, isolated Bullseye writers, safe trait tokens, canary containment across terminal/JSON/archive/handoff and monitored disconnection | `01.2`, `02.2`, `03.3–03.6`, `04.2`, `10.1–10.5`, `11.3–11.4` |
| `IVSD-F005` / `IVSD-M005` | `S20–S23`, `S28`, `S36`, `S38–S41`: explicit `AnsiConsoleSettings`, plain/rich/JSON semantic parity, accessible opt-in guided flow, open-shell offline completion budgets, ergonomic local workstation provisioning and explicit support limits | `03.2`, `03.4–03.6`, `10.1–10.5`, `11.4`, `13.2`, `16.3` |
| `IVSD-F006` / `IVSD-M006` | `S24–S26`, `S29`, `S39`, `S42`: clean-room MIT provenance, original identity, relocated cold restore, verified-shim completion binding without decoy launch, outside consumer use and full-set withdrawal | `03.6`, `11.1–11.4`, `13.1–13.3`; registry-specific proof paused |
