# CLI, terminal presentation and accessibility

## One public grammar

System.CommandLine owns public parsing and help. Parse before invoking a handler. Validate purpose, strength, identifiers and option combinations before giving any component permission to act. A token that looks like a misspelled mode must not fall through to a file audit. Reject unknown flags, repeated singleton options, unexpected response files, unsupported forwarding and path-shaped run IDs.

Translate a valid request into an internally selected Bullseye operation. Never forward the original token array. A target option that suppresses a dependency must not become an alternative route to test execution. Test both the parser and the installed entry point.

## Inspection and execution

One resolver supplies direct requests, help, completion, guided choice and automation. Keep the requested subject separate from its evidence owners. Check shorthand uniqueness against all matching alternatives, including unavailable ones. A hidden match can prevent selection but must not appear in suggestions or diagnostics. Validate a **whole** profile, target and environment combination. Do not select by readiness, current subdirectory or first match.

| Route | Enforced boundary |
|---|---|
| Static catalog queries, `explain`, ordinary `doctor`, `verify … --plan`, completion queries | Bounded reads of permitted declarations. No project evaluation, repository execution, probes, network, writes or automatic refresh. Unknown facts stay unknown. Historical reads inspect records, not live dependencies. |
| `compare membership` | Separate admission for whole-domain evaluation, builds and discovery. No focus filters, assertions, automatic approval or baseline updates. `explain compare membership` describes this operation without performing it. |
| `verify`, including explicit `--fast` | Re-evaluate authority, required roots, resources and input identity under custody. Both strengths require the same behavioral obligations and discovery barrier. Never upgrade advisory evidence. |
| `verify --interactive` | Explicit human entry, reversible choices, ordinary preview and default-No confirmation. Re-resolve before execution. Never prompt to repair an ambiguous unattended request. |

Use the [public example](../public/worked-examples.md#one-solution-three-requests) as a parity check. Start a machine client with no fixture IDs. It must discover candidates, distinguish an ambiguity from a missing prerequisite and obtain a complete selection. Bind each continuation to the same generation, visibility, filters and position. Truncation, mixed generations or a missing final page cannot support a decision.

`--expect-selection` checks equality with the preview's `selectionRef`; it is not authorization, source freshness or a recovery token. Test both a changed binding and a changed required input with the **same** selection. Keep the first rejection distinct from the second. For Bash, Zsh, Fish and PowerShell, check literal insertion and a safe empty result on timeout. A suggestion must never dispatch a command or edit a user's shell profile.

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
