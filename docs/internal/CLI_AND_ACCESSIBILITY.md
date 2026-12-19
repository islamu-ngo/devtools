# CLI, terminal presentation and accessibility

## One public grammar

System.CommandLine owns public parsing and help. Parse before invoking a handler. Validate purpose, strength, identifiers and option combinations before giving any component permission to act. A token that looks like a misspelled mode must not fall through to a file audit. Reject unknown flags, repeated singleton options, unexpected response files, unsupported forwarding and path-shaped run IDs.

Translate a valid request into an internally selected Bullseye operation. Never forward the original token array. A target option that suppresses a dependency must not become an alternative route to test execution. Test both the parser and the installed entry point.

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
