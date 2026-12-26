# Evidence Contract

**Purpose:** decide whether a local verification claim is justified, independently of target completion and presentation. This is the intended semantic contract, not a published JSON schema.

## 1. The claim

For the admitted inputs and permitted environment, each required occurrence was bound to a discovered test before execution, observed with a complete original outcome, and accounted for when the invocation settled. No required original attempt failed.

This says nothing about whether the assertion was well designed, whether an unselected environment works or whether a maintainer may publish. Those claims require other owners.

## 2. Keep three observations separate

| Layer | Authority | Examples of acceptable evidence | Insufficient substitute |
|---|---|---|---|
| Required | Independent consumer review | Named scenario, meaningful semantic occurrence, owner, profile, exclusions | The current discovered count |
| Discovered | Native test module in the admitted build | Module identity, opaque native UID, safe occurrence labels and filter context | Source text, display name or array position |
| Executed | Matching native invocation | Complete per-case history, original outcome, report identity and process disposition | Final green summary, exit code or stale report with a plausible name |

The membership projection is review data, not a generator's permission to drop a requirement. A current file matching the current commit proves consistency at most. Compare policy and membership changes with an independently selected trusted revision; report when that reference is unavailable.

### Local membership comparison

The [candidate domain](../../src/DevTools.Execution/Membership/CandidateDomain.cs) comes from external provisioning. Under the machine lease, match the bounded directory inventory, every declared project and every configured test owner to reviewed inputs. Build all admitted modules before discovery. Recheck the input generation and runtime bindings before release and settlement. No property prefilter, assertion action, consumer-selected arguments or baseline writer participates.

`compare membership` launches each evaluated entry in its own namespace with a read-only runtime closure, `--list-tests json --no-banner`, an explicit private empty `--config-file` and a private writable `--results-directory`. Require exit zero, closed streams, no stderr, no unexpected result artifact and a nonempty strict discovery document of at most 32 MiB. Check the assembly against the actual entry metadata. Do not collapse duplicate UIDs, method identities, occurrence keys or trait pairs. Compare distinct scenario edges in both directions, including shared rows. Refuse an unsupported tuple rather than presenting a partial domain as complete.

The [projection](../../schemas/membership.schema.json) is compact UTF-8 without BOM, followed by one LF. `generation` hashes the concatenated raw SHA-256 values of the repository and requirements documents in that order. Sort claims by configuration ID and owners by project, framework, profile and occurrence, ordinally. Emit a primary scenario first, followed by sorted secondary scenarios. Record required outcomes, omissions, prerequisites, aggregate members, defaults and short-name collisions. The projection deliberately excludes native UIDs, display names, line numbers, timestamps and run IDs.

For each successful discovery the private intent identifies the build run and runtime digest. The receipt binds `payload/discovery.json`. The final discovery also binds the canonical `payload/membership.json` and `payload/changes.json`, including previous and current claim data, exact added and removed bindings, and separate local and reference digests. The public `proposalDigest` identifies the proposed membership bytes, not the change report. A successful discovery settlement alone is **not** an unchanged comparison. Require the complete domain, matching obligations and matching bytes on both sides. A missing reference outside explicit bootstrap is unavailable, not initial. The tool never installs its proposal as the reference.

Before sealing a discovery and when checking a prior run, [RunStore](../../src/DevTools.Execution/Journal/RunStore.cs) opens the referenced build as a sibling in the same store. Verify its own seal, records and settlement without following any further discovery link. Require `BuildInspected` and `Passed`. The repository, policy and declaration generation, producer, sandbox, selection, configuration and profile must agree, as must the project, solution, SDK, target axes, working directory, output type and complete input map. Require the build's `outputBinding` to equal the discovery's `runtimeDigest`. Individually consistent hashes cannot establish that relationship. A missing or contradictory source leaves the store unresolved.

## 3. Reconcile relationships, not just sets

Consider two required cases, `accept` and `deny`. Discovery binds `accept` to `u1` and `deny` to `u2`. A report associates `accept` with `u2` and `deny` with `u1`. Both lists contain the correct names and both contain the correct IDs. **The pairings are wrong.**

Resolve each required occurrence to exactly one row within its configured batch and every expected row to one complete outcome history. Reject unexpected rows, duplicate identities, cross-module substitutions and ambiguous histories. Distinct scenarios may intentionally share an occurrence. That sharing must be reviewed and counted once, not mistaken for two executions. The same test under two configurations is two separate observations.

The configured identity includes at least the consumer, module, target, binary and invocation. A method rename can alter a UID. Never derive a permanent global identity from a runner UID or translate between native and TRX identifiers by guessing their encoding.

For a focused request, distinguish **unrelated discovered cases** from **unexpected executions**. Match the required edges against the complete admitted discovery, preserving repeated trait pairs. Account for other candidates under the approved domain rules. Do not execute every discovered case just because its module contributes one required row. After the whole selection reconciles, freeze the nonempty bound set for each batch. An additional execution is not benign: checking the report afterwards cannot undo its effects.

The [mixed solution controls](CONSUMER_QUALIFICATION.md#mixed-solution-controls) distinguish a missing owner, an extra execution and intentionally shared coverage. The [local producer observations](#7-local-producer-observations) limit when an exact UID can safely identify a reviewed row. The former are requirements; the latter are not proof that the full barrier already exists.

## 4. Why first attempts matter

**Historical observation, not DevTools qualification:** an Event trial on SDK 10.0.405, TUnit 1.63.0 and MTP/TRX 2.3.3 compared clean and synthetic retry histories. Both returned zero and two final TRX passes. The TUnit JSON companion distinguished the failed original assertion and later pass. A separate body witness confirmed the difference.

That result is evidence about one combination of producers. It does not establish that later versions, different data sources or additional reporters supply equivalent information. A platform retry setting also cannot rule out a framework retry.

- A known original failure remains a failure, even if a later record is successful.
- Missing, skipped, cancelled, truncated or contradictory evidence cannot support a verified pass.
- If an original failure and incomplete cleanup coexist, preserve both. Do not replace the first failure with a generic finalization error.
- Version-qualified readers may use a secondary report to corroborate a fact, but must state which fact and why the primary source is insufficient.

## 5. Result dimensions

Keep purpose, requested strength, observed outcome, completeness, settlement, authority and delivery status separate. A comparison can complete successfully without running a body. A failed operation can be fully settled. A terminal can fail after the result is durable. A public result should expose enough bounded information to distinguish these cases.

The private journal can contain more evidence than the public projection. Do not export raw parameters, private paths or process arguments. Reject malformed or ambiguous data before interpretation: enforce schema, size and nesting limits, duplicate-field policy, sensible counts, expected filenames and valid relationships. Hash exact bytes or a specified canonical representation, never an unspecified reserialization.

### Admitted suite evidence

The local `test` route supports a single approved suite configuration in the qualified portable Linux profile. Select exact configured owners, not just the subject project. Discover their full modules first and compare to approved rows, including unselected rows. An unreviewed same-count substitution prevents **every** assertion start. Collapse shared observations only after checking all edges. The private command is a nonempty `--filter-uid` list, never a property query or an unfiltered fallback. Limit the ASCII UID argument budget to 32 KiB per module. Use a private configuration, a new results directory and one active test at a time.

Retain the original companion in the run payload. Require the precise assembly, runtime and producer, a fresh publication generation, matching invocation window, exact UID list and trait relationships, group and total counters, a closed process and matching trace evidence. A row is not a clean original if a retry, an override over a body exception, suppression, a second publication, a missing body span or an unreported cancellation could account for it. Never use an HTML summary or a consolidated replacement to recover coverage.

Keep two identities separate. The top-level `selection` identifies the configured module throughout the build, discovery and assertion. For a reviewed suite, the build and discovery intents also seal `authorizedSuite` from the parent request before any assertion starts. A membership comparison has no such parent and cannot supply an assertion's authorization.

After the freeze, each assertion intent binds `assertion.selection`, its physical UID batch and the source discovery run and digest. At settlement and recovery, [RecoveredRun](../../src/DevTools.Execution/Journal/RecoveredRun.cs) requires the assertion's suite reference to match the separately sealed discovery and that discovery's parent to match the sealed build. Neither a well-formed replacement nor the module reference suffices. The discovery also identifies the assembly, configured module and trait mapping. [Assertion recovery](../../src/DevTools.Execution/Journal/AssertionRecovery.cs) checks the sealed discovery rows and re-evaluates the exact companion, not a rehashed decision. A missing or contradictory link stops further work; it does not authorize relaunch.

## 6. Producer changes

Requalify discovery, filters, original attempts, report identity, terminal states and cleanup when relevant producers change. A matching schema number alone is not a qualification record. Where two required histories cannot be distinguished, preserve a minimal synthetic witness and withhold the affected claim. Do not assume the immediate answer is a new observer.

## 7. Local producer observations

The [producer decision](adr/ADR-003-verification-evidence.md#producer-decision--19-december-2026) covers the exact synthetic combination exercised by `producer`. Run the [serial commands](../../PROJECTS.md#serial-verification) with private storage. The direct application receives an explicit empty `--config-file`, a fresh results directory, bounded worker count and reporter suppression. Discovery must exit successfully without body entries. The sidecar schema and discovery schema are separately checked at version `1`.

| Observation | Evidence used | Insufficient substitute |
|---|---|---|
| Row | Discovery `uid`, assembly, type, method, display and complete `traits` multiset compared to `groups[].tests[].id`, class, method, display and `customProperties` within one module | Array order, collapsed duplicate keys or equal counts |
| Attempt | Ordered `attempts[].status`, final `status`, `retryAttempt`, `summary` and independent entries | A final pass, a clean replacement under `merged/` or a trace presumed to be the last attempt |
| Override | For a single passing attempt, join row `traceId` and `spanId` to one `test case` with the matching `tunit.test.node_uid`, then the child `test body` by `traceId` and `parentSpanId`. The failed assertion retained `Error` and an exception event after its result was replaced. | Passed row with missing, ambiguous or contradictory body evidence |
| Completeness | Fresh `publicationGeneration`, actual process exit, separate streams, expected rows and counters | `ReportResult=false` omitted a witnessed body; disabled JSON still allowed a zero exit |
| Cancellation | A cooperative cancellation produced `cancelled`; an unlinked cancellation exception produced `error`. Both were incomplete. | The common exit `2` |

These are producer tests, not the production evidence reader. Decline configurations with ambiguous data sources, command-line injection through test configuration, dynamic extension manifests or unknown reporting ownership. In the approved module, `--info` attributed both HTML options to TUnit. The [TUnit reporting contract](https://tunit.dev/docs/guides/html-report/) assigns those options elsewhere when the Microsoft HTML extension is present. The lab rejects that assembly marker before launch; it does not install or qualify the competing extension.

[Testing strategy](TESTING.md) · [Recovery](EXECUTION_AND_RECOVERY.md) · [Public interpretation](../public/verification-and-trust.md)
