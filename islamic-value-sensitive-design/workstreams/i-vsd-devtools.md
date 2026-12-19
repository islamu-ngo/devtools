# What an ISLAMU DevTools result may promise

Last Updated: 2026-12-19

## Review Metadata

- Mode: planning
- Subject: ISLAMU DevTools, from local verification to independent installation from a folder feed
- Workstream: devtools
- Report kind: provider responsibility and design risk · revision r2
- Report status: current
- Disposition: plan-aligned
- Evidence cutoff: 2026-12-19
- Reviewed input: devtools r3 plan, tasks and context; local handbook over `1155c04c9720242a00d665669ec6543bc410f12e`
- Supersedes: revision r1 of this report for current planning; retained below as historical evidence

## Executive Summary

Use a portable local feed for development. The person receiving the tool needs an answer to two different questions: **is this the package I agreed to evaluate, and did it actually check the required behavior?** A checksum next to an archive answers neither by itself. The package custodian must provide an independently reviewed identity, and the consuming team must verify it before restoring the tool. A successful local trial does not authorize adoption or publication.

The r3 plan assigns all six concerns to active work. That is what **plan-aligned** means. The tests, operational owners and outside evaluation still need evidence. This review does not authorize implementation, a change to any consumer repository or a registry upload.

A developer should be able to tell the difference between “the command finished” and “every required behavior was actually observed.” If a shared tool confuses the two, several teams can approve changes on the strength of the same error. Make the evidence check independent of both the terminal and the person proposing a smaller set of tests. Keep the first failure visible even after an apparent recovery.

The other people affected are less visible: a contributor whose files or identity appear in diagnostics, a colleague sharing the machine, and a user depending on a product's access checks. Keep default operation local, private, reversible where possible and usable without color, animation or a hosted account. Make distribution a separate trust decision. The assessment evaluates planned choices only; it cannot establish that the package works, that anyone approved a change, or that operators can meet a support promise.

## Scope

Local tool, native child processes, repository declarations, unprivileged CI, packaging, portable handoff, off-network operation, terminal and agent consumers, interruption and local withdrawal. NuGet.org staging, public or unlisted distribution, publisher access and permanent consumer changes are excluded. Resuming any of these requires a new decision and assessment. ISLAMU determines investment priorities; the MIT mandate does not limit users' rights by organization. No service business, billing, monetized ranking, content platform or autonomous decision maker is proposed.

## Claim Boundary

Design validation (level 2) against the cited intentions and historical observations. Source traceability here is to documents, not working controls. No religious ruling, legal opinion, certification, accessibility conformance, stakeholder approval or operational guarantee. All findings remain **open** until independently observed.

## Findings

### IVSD-F001 — A green ending can conceal a real failure

**Open · critical · design risk · E1/E2 · level 2.** A reviewer can lose a required denial without losing a single passing count. Even the right labels and identifiers can describe the wrong pairs. Truthfulness (Sidq) requires the provider to report what happened, not what the last screen suggests. The tool controls how it judges evidence; only the application reviewer can judge whether an assertion is meaningful.

**IVSD-M001 — evidence maintainer and independent quality reviewer:** compare required edges, discovery and the complete original histories by configured occurrence. Require a whole-selection barrier. Witness the late mismatch and the clean/retried pair independently. Refuse an unsupported observation and suspend a faulty support record before further reliance. This costs a discovery pass; shortening that pass cannot justify deleting it.

### IVSD-F002 — Review data can grant itself permission

**Open · critical · governance risk · E1/E3 · level 2.** A candidate could change the check, its expected answer and the mechanism that decides whether the change is acceptable. Trust (Amanah) requires the consumer to retain those decisions. A local result cannot confer CI privileges, application authority or release rights.

**IVSD-M002 — consumer and CI owners:** supply independent approved inputs, explicitly review the first baseline and compare later changes across all candidates. Separate the trusted job decision from the proposed changes. Remove one required check and its test together, then supply an advisory result for a mandatory job. Require rejection in both cases. Missing independent review blocks verified work, not static explanation.

**Local custody review (E6–E7).** The package producer controls the folder, not the consumer's permission to run it. A folder that can also choose its own expected identity would transfer that decision to the producer. Keep approval outside the folder and the candidate's write authority. Require a negative workflow fixture for an upload or publishing grant, and refuse a complete but unapproved package before restore. The custodian can offer a candidate; the consumer alone decides whether to evaluate it. Escalate a disputed approval to the consumer owner rather than substituting a local success.

### IVSD-F003 — Recovery can duplicate an effect or evict another worker

**Open · critical · operational risk · E1/E2 · level 2.** A terminal disappearing says nothing about a child still writing files. Restarting it or deleting its working directory can harm another developer. Non-harm (La Darar) applies to machine capacity and unfinished work as well as application data.

**IVSD-M003 — execution and host owners:** acquire exclusive custody, durably record intent before launch, reconcile children and streams, and stop on ambiguity. Race two resumes and interrupt local summary delivery. Require at most one eligible dispatch and no new work after a complete seal. Resolve uncertain ownership with the resource owner even if the developer must wait. A product transaction remains the product's responsibility.

### IVSD-F004 — A private failure can become a public profile

**Open · high · privacy risk · E2/E4 · level 2.** Native reports can contain paths, arguments, traces and people’s information. A child can emit its own CI summary without using DevTools' renderer. Avoiding unjustified monitoring (Tajassus) and respecting people's rights require limiting collection and destinations before launch, not merely removing a username on screen.

**IVSD-M004 — security and CI owners:** admit synthetic inputs and a minimal environment, isolate private evidence, block default telemetry, uploads and workflow channels. Check canaries in every outward sink and observe network attempts. Review retention on settlement and periodically while unresolved; no automatic removal of disputed evidence. A sharing service, new recipient, ranking or extended retention requires a new review. Suspected disclosure goes privately to [Security](../../SECURITY.md).

**Local custody review (E6–E7).** Moving a folder is a disclosure even without a network call. Inspect the archive and every other portable file, not just console output. A diagnostic path in a README or a private observation inside the package travels with every copy. Keep the producer's qualification record and consumer observations private. Exchange only approved package identity and file commitments separately; no raw reports, local paths, command history or personal identifiers. Require synthetic canary checks before handoff.

### IVSD-F005 — The only useful explanation can be inaccessible

**Open · high · design and access risk · E2/E4 · level 2.** Motion, color, cropped identifiers or directional control text can obscure a failed check for a screen-reader user or a contributor reading mixed Arabic and Latin text. Justice (Adl) means equivalent access to the facts, not identical decoration. A developer with a prepared disconnected machine should not have to create a hosted account to find out what failed.

**IVSD-M005 — terminal and onboarding owners:** keep a durable plain answer, stable machine semantics and one optional live view. Compare the purpose, original failure, omissions and safe next action across channels with assistive-technology users and a disconnected consumer. Preserve missing evidence if a human assessment is unavailable. Do not silently substitute a less demanding profile.

The local feed removes a hosted-account dependency, not the need to prepare the runtime, workloads and consumer dependencies. A missing input deserves an accessible explanation and an authorized provisioning route, not a network fallback. A warm-cache success is not a disconnected first installation (E6–E7).

### IVSD-F006 — A trusted name can hide a different package

**Open · critical · distribution and stewardship risk · E1/E3/E6–E7 · level 2.** A stale cache, alternate manifest or changed archive can distribute a different tool to every contributor. Promise-keeping and respect for authors' rights require checking the artifact people actually receive and the rights attached to its contents. A license label or a source-tree test cannot do this.

**IVSD-M006 — steward, local package custodian and independent consumer:** inspect provenance, permissions, notices and actual package closure. Keep the original unchanged. Compare the relocated archive, configuration, checksum list and instructions with a separately approved expectation. Reject replacement of both archive and adjacent digest, a stale pin or missing independent record. Restore from an empty isolated cache, verify command resolution before launch, and check the same originals after use. In a consenting outside repository prove a meaningful success, a denial and a separate controlled mismatch with no execution. Exercise withdrawal of the entire set, preserving historical records. Escalate unclear transfer rights before inclusion and unexplained bytes before use.

This costs storage and a separate approval step. It avoids having a developer trust the first executable merely because its name looks right. The producer's fixture proves neither another repository's acceptance nor the identity of any future public package. The former public-release checks remain relevant only if publishing is separately resumed.

## Recommendations

Reject an archive-only exchange, an adjacent checksum as the sole authority, and repacking at the destination. Each loses a link between the reviewed input and the command actually run. Reject remote staging as a prerequisite for testing: it would create an external transfer and a publisher role outside the approved local scope. Preserve the previous trusted set for rollback only while its approval remains valid; otherwise suspend use.

Prefer an honest refusal to a weaker silent fallback. Reject auto-approved inventories, last-attempt reporting, retry-on-disconnect, raw log bundling, color-only failure and global automatic upgrades. These reduce immediate friction at the cost of making a mistaken decision difficult to see or reverse. Provide a reason, an accountable owner and a safe next action instead.

## Common Overlooked Failures And Outcomes

A failed assertion plus failed cleanup are two facts. A correct run plus a broken output pipe is not a request to repeat it. No test body starting does not mean discovery was inert. A clean offline pass says nothing about a fresh installation. The positive outcome to seek is that a new contributor can identify the missing proof and challenge a decision without disclosing their workspace.

## Stakeholders

Contributors including volunteers and assistive-technology users; maintainers, downstream users, host operators, package authors, security responders, consumer reviewers and local package custodians. A future release owner has no active publishing role here. Agents consume the same bounded facts as people and acquire no authority. The affected application team can contest a classification with a synthetic reproducer; security concerns use the private channel. No interviews have been claimed.

## I-VSD Principles And Domains

Strategic: fund qualification and account-free access rather than lock-in. Design: Sidq and Adl in defaults and explanations. Technical: Amanah in identities, permissions and custody. Operational: non-harm during interruption and withdrawal. Governance: rights, independent review and escalation. Evaluation: excellence (Ihsan) means observing adverse cases, accessibility and incidents, not counting green runs. Financial contracts, religious guidance and moderation have no decision surface in this plan.

## Validation Gaps

Seek contributor walkthroughs, screen-reader and Arabic text checks, real host termination evidence, a monitored disconnected run and an independent restore. Before relying on the package, identify who controls the independent approval channel and demonstrate that changing the bundle cannot change that channel. Track complaints, missing controls and affected versions with owners; do not collect personal productivity scores. No level 4 or 5 evidence today.

## Escalation Needed

Steward and security review before a new execution authority, telemetry, disclosure or unsupported profile. Rights holder or counsel before disputed transfer. Consumer permission before an outside trial; separate consent before adoption. No staging, upload or publishing authority in r3. If resumed, revalidate the new recipients, publisher permissions, human approval and public readback before external writes. No scholarly determination is sought. Refer any future contested religious-legal conclusion to qualified Sunni scholars.

## Evidence Reviewed

- E1: founding strategy report, 18 December 2026, sections on original experiments, qualification, governance and trust. Historical results only; original private data not imported.
- E2: [Evidence contract](../../docs/internal/EVIDENCE_CONTRACT.md), [Execution and recovery](../../docs/internal/EXECUTION_AND_RECOVERY.md), [Security model](../../docs/internal/SECURITY_MODEL.md) and [Terminal guidance](../../docs/internal/CLI_AND_ACCESSIBILITY.md).
- E3: [Governance](../../docs/internal/GOVERNANCE.md), [Rights review](../../docs/internal/IP_GOVERNANCE.md), [Release policy](../../docs/internal/RELEASE_POLICY.md) and [Consumer qualification](../../docs/internal/CONSUMER_QUALIFICATION.md).
- E4: official TUnit guides on HTML reporting, aggregation and CI summaries; Spectre.Console live-display guidance. Documented possibilities, not observations of a selected build.
- E5: `dev/active/devtools/` r1, private planning inputs. SHA-256 at design review: `devtools-plan.md` `3691c0b08c498a8971f9fa171bad91be5287eb391ed4027ea5e53430ea0e8ae4`; `devtools-tasks.md` `db353cd338853526dcb3223ee4c4a845d7bfcda7719aa337cdc40be4078f2b73`; `devtools-context.md` `75dc4aeeabdae083b8c05c9fb70a4dda9c031033af747c54411f503a85d27d52`. Reviewed the request, independent approval, pre-launch and reporting defaults, recovery, release and additional host boundaries against each finding. A change to execution progress alone does not change this design review.

- E6: 19 December 2026 maintainer direction and design review. Local folder feed first, no registry work. Rechecked the [offline and privacy guide](../../docs/public/offline-and-privacy.md), [release checklist](../../docs/internal/RELEASE_CHECKLIST.md) and [shared-tool decision](../../docs/internal/adr/ADR-001-shared-developer-tool.md) against E2–E3. A local development exercise does not satisfy the public release milestone. The structural graph had no indexed product files; local inventory showed documentation and no executable DevTools project or workflow.
- E7: reviewed r3 working-tree files under `dev/active/devtools/` after alignment, SHA-256 below. These local planning records are not a published implementation. The review compared the observable scenarios, package handoff, required workflow, original-attempt and recovery controls, tasks, gates A/C and the paused scope with each finding.

| E7 reviewed input | SHA-256 |
|---|---|
| `devtools-plan.md` | `ad93859ad48831ca54c132462ffc00a77f56ffbf1fc12a02c4ae3150aea6970b` |
| `devtools-tasks.md` | `2df3849f21ead6ffa790884392c66c3f8b81b42193fb90b45625cbe9d2f5f467` |
| `devtools-context.md` | `9026894553a0dc6d63061c1166ebff0df9b4cc8321092bf7b7e282515875fbaf` |

**Revalidation result.** M001 still requires actual entry and original-attempt observations, not a package success code. M003 still forbids replay on lost custody; a failed handoff is not a reason to repeat uncertain work. M004 now explicitly includes the portable files and archive in the disclosure checks. M005 still requires equivalent plain explanations and independently observed offline access. M002 and M006 no longer depend on a publisher: phase 11 checks independent approval, original and relocated bytes, and prohibited outbound effects; phase 13 requires an authorized outside trial and withdrawal route. Changing only the destination copy must be detected even when the producer record is intact.

## Missing Evidence

No product, real reviewer authorization, support roster, qualified producer, accepted jurisdiction-specific retention rule, signed artifact, delivery witness, consumer cutover or operational incident record was demonstrated.

## Context Inventory

Dedicated MIT repository; native .NET execution; no service required after preparation. Developer controls requested work, consumer owns assertions and policies, DevTools owns reporting and recovery, and a local custodian preserves originals and segregates private evidence. The consumer controls reliance. Source material from another project is not authorized for incorporation by this assessment.

## Review Lifecycle

| Date | Previous status | New status | Trigger | Evidence |
|---|---|---|---|---|
| 2026-12-18 | None | draft | Planning intake | E1–E4 |
| 2026-12-18 | draft | current | Revalidated provider choices and §9 mappings against the completed r1 triad | E5; design aligned, operational controls unproved |
| 2026-12-19 | current | stale | r3 paused public delivery and changed custody, S25/S26 and M002/M006 ownership | E6; r1 no longer covered the changed decision |
| 2026-12-19 | stale | draft | Reassessed the local boundary and all six duties against the new scope | E6–E7 |
| 2026-12-19 | draft | current | Reconciled all six pairs against r3 §9 and active tasks, with no phase 12 dependency | E7; plan-aligned, all operational findings open |

## Planning Handoff

- Workstream: devtools · r3
- Status: current / plan-aligned
- Reviewed input: ISLAMU DevTools r3, local-only handoff and evidence packet E1–E7
- Findings and mitigations: IVSD-F001 → IVSD-M001; IVSD-F002 → IVSD-M002; IVSD-F003 → IVSD-M003; IVSD-F004 → IVSD-M004; IVSD-F005 → IVSD-M005; IVSD-F006 → IVSD-M006.
- Required plan mappings: §9 reconciled below. The status means the plan assigns each concern, not that any mitigation passed.
- Escalations required before: transfer, changes in authority, release and consumer adoption as described above.
- Refresh triggers: changed stakeholders, supported effects or hosts, evidence or retry semantics, retention, automated export, defaults, accessibility, release ownership, adoption authority or mitigation mappings.

| Pair | Behavioral evidence demanded | Owning tasks |
|---|---|---|
| IVSD-F001 / IVSD-M001 | S08–S12: late refusal with zero bodies and complete original history | 02.1–02.3, 07.1–07.3 |
| IVSD-F002 / IVSD-M002 | S03–S05, S18–S19, S25: independent policy, limited claims and no publisher authority | 03.2, 06.1–06.3, 09.1–09.2, 11.1–11.3 |
| IVSD-F003 / IVSD-M003 | S13–S17: exclusive ownership, uncertain work preserved across hosts | 04.1–04.3, 08.1–08.3, 14.1–15.3 |
| IVSD-F004 / IVSD-M004 | S21–S23: bounded output, private CI channels and monitored disconnection | 01.2, 04.2, 10.1–10.3, 11.3 |
| IVSD-F005 / IVSD-M005 | S20–S23, S28: equivalent access, clear limits and support evidence | 10.1–10.3, 13.2, 16.3 |
| IVSD-F006 / IVSD-M006 | S24–S26, S29: original identity, relocated cold restore, outside use and withdrawal | 11.1–11.3, 13.1–13.3; registry-specific proof paused |
