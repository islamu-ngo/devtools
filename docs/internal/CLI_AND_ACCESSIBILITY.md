# CLI, terminal presentation and accessibility

## One public grammar

Decode the registered SDK version and framework moniker before inspecting a selection. Malformed host metadata prevents binding the catalog: inspection reports `invalid-catalog`, execution reports `unavailable`, and both return `3` without launching work. A well-formed registration with an unsupported discovery profile is instead a scoped `unsupported-build` decision.

The `verify` option inventory publishes `requires: "--plan"` on `--fast`. The command route supplies this dependency to binding, inventory and completion. When replacing a token, offer `--fast` only if the retained tokens include the plan flag and no execution pin.

Plain `verify` and `test` summaries distinguish sandbox starts, successful discoveries and released assertion batches. A membership mismatch after discovery must show work already performed even when there is no assertion run to inspect.

`PolicySnapshot.Prerequisites` checks authorization, selected build registrations in ordinal order, then membership. Plan, scoped doctor and execution use that same order. A missing comparison registration does not hide a blocked build on an execution host. If the builds qualify, scoped inspection reports `membership-unknown` without a comparison registration, but `membership-unavailable` and `blocked` for an initial-only registration or a missing or mismatched checkout copy. Keep `compare membership` available to produce an initial proposal or report a difference.

Discovery cursor positions count one slot per exclusion, or one for a resource with none. Reject tokens from the earlier resource-only position format. Prefer complete resources. Only when an individual resource exceeds the page budget, emit a contiguous slice with `exclusionOffset` and `exclusionTotal` and repeat its ID on continuation. Check both rendered sizes before accepting a slice; if even one item with its metadata cannot fit, refuse rather than omit it. No execution decision uses this pagination.

Direct verification acquires the store lease and reconciles prior runs before checking result capacity. The check precedes the first new intent or launch. Use the same selection and renderer, reserving room for a run ID, the longest failure metadata and maximum-width counters. Keep the 256 KiB budget including the final LF even for plain requests. An already blocked request can use the exact size of its known answer. An oversized answer before launch yields the bounded `usage` refusal `result-too-large` with a `list` route, not a delivery failure. Never substitute that refusal for an operation that started.

Direct verification projects a resolution problem as `purpose: usage`, `operation: verify`, using the same choices, conflicts and reason as static inspection. Do not resolve the request again. A matched request blocked by a required build retains the verification scope and identifies the separate build configuration. Scoped doctor, plan and direct verification check the host's build registrations as well as policy approval and effect permissions. Missing registration produces `unregistered-build`; an incompatible discovery profile produces `unsupported-build`. Check the declared SDK, moniker, output type, runtime and effects without probing the SDK. Neither refusal starts work.

`SdkBuild.Describe` validates the declared project, solution, helpers, required `global.json` and `NuGet.Config`, and allowed input paths. An unsupported input map names the build. In ordinal configuration order, reject the first selected build whose registered digest conflicts with a previous owner's digest for the same path. This comparison cannot determine which registration matches the checkout. If there is no matching build row at all, `missing-build` names the verification configuration that requires the owner. Never synthesize a configuration key. Reading actual inputs, checking their digests and resolving the SDK remain execution work.

System.CommandLine owns public parsing and help. Parse before invoking a handler. Validate purpose, strength, identifiers and option combinations before giving any component permission to act. A token that looks like a misspelled mode must not fall through to a file audit. Reject unknown flags, repeated singleton options, unexpected response files, unsupported forwarding and path-shaped run IDs.

The [command model](../../src/DevTools.Cli/Grammar/CommandModel.cs) clears default directives and actions, disables response-file replacement and bundling, and checks parser errors before invocation. An implicit Boolean option result is not an explicit switch. Count occurrences, not just distinct values. Only the presentation hint for a refusal can survive a rejected forwarding delimiter.

For a standalone `audit` or `build`, [LocalExecution](../../src/DevTools.Execution/Operations/LocalExecution.cs) registers one Bullseye target named by the operation and its selection reference. [ExecutionGraph](../../src/DevTools.Execution/Operations/ExecutionGraph.cs) requires that target to finish with a passing outcome before reporting success. The graph receives typed options and isolated writers, never the public argument array. Inspection, including `explain audit` and `explain build`, does not enter the graph.

## Local inspection profile

The trusted launcher supplies a private user profile, a pinned host and the original invocation directory. On Linux x64, [LocalProvisioning](../../src/DevTools.Execution/Policy/LocalProvisioning.cs) opens `.config/islamu/devtools/host.json` beneath that profile. Use directory mode `0700` and file mode `0600`. The directory must be outside and disjoint from the checkout. Never source the launcher environment from a candidate. This profile always means **local**, never protected CI.

The [synthetic profile](../../tests/fixtures/Inspection/host.json) illustrates the version 1 input. A provisioner replaces the unbound root with a canonical absolute directory. It supplies repository and trusted base identity, reviewer, producer, revocation-age ceiling in seconds, memory and time ceilings, and allowed effects per configuration. Only one root is provisioned per profile. The inspection fixture registers no checker. Execution needs a separate [audit host registration](EXECUTION_AND_RECOVERY.md#local-declaration-audit). The optional sibling `approval.json` must independently match the actual directory identity, declarations, host and validity window. The host bytes contribute their own generation and are rechecked with the other inputs.

Without current review the tool may expose declared keys and structural relationships, but withholds labels, descriptions and locators. A reviewed record does not make display text executable. Escape or withhold terminal and workflow control text. A list or description returns at most 64 items per page and a smaller page if either representation would exceed 256 KiB. Continuations bind the declaration and policy generations, disclosure state, purpose, collection, name, ordinal filters and offset. A cursor is a consistency check, not a credential.

## Completion transport

[The command model](../../src/DevTools.Cli/Grammar/CommandModel.cs) registers `completion script` and `completion query`. Scripts are [embedded UTF-8 resources](../../src/DevTools.Cli/Adapters/) exported without substituting paths or application text. PowerShell uses literal AST nodes; Unix adapters pass literal words. They must not evaluate substitutions, dispatch another command from the buffer, or search for a tool under the typing directory.

The adapter removes the registered invocation prefix. Stdin starts with `v1 <index> <bytes>` and LF, then one UTF-8 token and LF per line. `index` is zero-based; `bytes` counts the prefix inside the active token, not UTF-16 code units. An empty active token needs its own LF. [CompletionFrame](../../src/DevTools.Cli/Completion/CompletionFrame.cs) bounds the entire frame to 16 KiB, at most 128 tokens, rejecting invalid UTF-8, split characters, control text and truncated frames. Each request is independent.

The [query](../../src/DevTools.Cli/Completion/CompletionQuery.cs) removes the edited slot and parses the other selectors on both sides without invoking an action. `SelectionResolver.Inspect` returns whole rows without choosing defaults or expanding work. Prefix filtering and ordinal ordering happen after compatibility. Scripts accept only literal ASCII insertions. Do not return labels, raw paths, shell commands or ambient filename candidates.

When editing the command itself, the query parses each candidate with the remaining tokens against the registered grammar. A [completion scope](../../src/DevTools.Cli/Completion/CompletionScope.cs) shares one policy snapshot across the alternatives for that edit. An operation must have a compatible row for the retained subject and filters. A resource kind must fit the retained name and relationships. Never reuse that snapshot on the next Tab.

The shells differ in what their completion callbacks can see. Fish supplies only the prefix during generation, so its opt-in Tab binding reads the whole edit buffer before completing a token in the middle. Zsh must preserve an existing separator. PowerShell's native completer must explicitly return null on refusal: a bare return may offer local files instead. Reserve time inside the one-second user deadline for shell processing and child settlement. A timed-out process must never contribute partial output.

## Inspection and execution

One resolver supplies direct requests, help, completion, guided choice and automation. Keep the requested subject separate from its evidence owners. Check shorthand uniqueness against all matching alternatives, including unavailable ones. A hidden match can prevent selection but must not appear in suggestions or diagnostics. Validate a **whole** profile, target and environment combination. Do not select by readiness, current subdirectory or first match.

| Route | Enforced boundary |
|---|---|
| Static catalog queries, `explain`, ordinary `doctor`, `verify … --plan`, completion queries | Bounded reads of permitted declarations. No project evaluation, repository execution, probes, network, writes or automatic refresh. Unknown facts stay unknown. Historical reads inspect records, not live dependencies. |
| `audit` | One registered check under exclusive custody. Busy exits `4`, explicit checker failure `5`, inconsistent history `8` and review drift `9`. See [audit exits](../public/cli-reference.md#run-a-registered-audit). |
| `build` | One admitted configured root plus SDK dependencies. [Build-only results](../public/cli-reference.md#build-a-configured-project) cannot satisfy test requirements. |
| `compare membership` | Separate admission for whole-domain evaluation, builds and discovery. No focus filters, assertions, automatic approval or baseline updates. `explain compare membership` describes this operation without performing it. |
| `verify` | Re-evaluate authority, required roots, resources and input identity under custody. Only verified execution is available. `--fast` requires `--plan` until advisory execution is qualified. Never upgrade advisory evidence. |
| `verify --interactive` | Explicit human entry, reversible choices, ordinary preview and default-No confirmation. Re-resolve before execution. Never prompt to repair an ambiguous unattended request. |

Use the [public example](../public/worked-examples.md#one-solution-three-requests) as a parity check. Start a machine client with no fixture IDs. It must discover candidates, distinguish an ambiguity from a missing prerequisite and obtain a complete selection. Bind each continuation to the same generation, visibility, filters and position. Truncation, mixed generations or a missing final page cannot support a decision.

Interactive selection remains a design requirement. `--expect-selection` checks equality with the preview's `selectionRef` on execution only; it is not authorization, source freshness or a recovery token. Test both a changed binding and a changed required input with the **same** selection. Keep the first rejection distinct from the second. For Bash, Zsh, Fish and PowerShell, check literal insertion and a safe empty result on timeout. A suggestion must never dispatch a command or edit a user's shell profile.

## One result, three presentations

| Mode | Content | Deliberate exclusions |
|---|---|---|
| Rich terminal | Spectre.Console tables, activity and a durable summary | No evidence decisions or ownership changes in render callbacks |
| Plain | Append-only lines, explicit stage and reason, omissions and safe next action | No cursor control, prompts, implicit color meaning or animation |
| Machine | Versioned structured result, complete final disposition and bounded fields | No decorative text, diagnostic prefixes or raw child output on the result channel |

An interactive terminal can belong to an automated caller. Support explicit plain output even when ANSI is available. Redirection, unattended operation or an unknown capability should favor stable text. Removing color alone does not remove motion.

## Safe rendering

Use one owner for live presentation. Child readers must continue draining even if the display is slow. Progress observations can be coalesced; evidence records cannot. Use factual denominators, identify provisional work and avoid guessed completion percentages.

Never pass arbitrary test names or paths through markup interpretation. Escape formatting syntax and handle terminal control sequences, line injection and workflow-command interpretation separately. Distinguish user-facing descriptions from literal identifiers. Preserve significant identifiers in a copyable, non-truncated view.

## Accessibility checks

- Read the final result with no color, no animation, a narrow terminal and a screen reader. Can the reader identify purpose, original failure, omitted work and the next safe action?
- Exercise Arabic and Latin text together, wide characters, combining marks, long project names and small terminal widths. Do not depend on a colored column or symbolic glyph alone.
- Run a terminal application inside a dedicated pseudo-terminal. Ensure the outer renderer does not compete with the application for focus, input or cursor ownership.
- Interrupt during progress and close a redirected pipe. Verify that a display error cannot create a pass, conceal a child or trigger a repeat execution.

[Public command descriptions](../public/cli-reference.md) · [Testing strategy](TESTING.md)
