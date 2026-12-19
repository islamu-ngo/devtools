# Operations Reference

Use this guide to review a proposed invocation or investigate an interrupted one. No operational commands are installed by this checkout.

## Admission

Identify the trusted checkout and policy reference, requested effect, permitted environment, current owner, applicable resource budget and expected input boundary. Decide which checks must occur before any SDK process starts. Do not assume a process inside the tool can enforce a condition that precedes its own launch.

The effective budget is the one available to this operation, not the physical core count. Account for nested build workers, framework concurrency, browser sessions, memory, scratch space, ports and shared providers. A serial outer loop is not proof of exclusive child execution.

## Investigation record

| Keep in restricted evidence | Include in a safe handoff |
|---|---|
| Exact invocation and allowed environment facts | Operation purpose, profile and repository revision |
| Process identity, timestamps and stream dispositions | Last confirmed stage and any live or unknown owner |
| Original native reports and bindings | Required versus observed cases and first failure class |
| Actual inputs and artifact commitments | What changed, what remains stable and which claims are unavailable |
| Cleanup disposition and ownership | Resources still held and who can release them |

Do not capture credentials to make a record look complete. Record missing authority as a limitation. A lost session is not proof of termination and a monitor identifier is not authorization.

## Incident triage

1. Stop automatic dispatch if there is evidence of false success, uncertain resource ownership or unauthorized effects.
2. Establish what started, what exited, what was observed and what was merely displayed. Distinguish a missing child record from a failed assertion.
3. Check whether other operations could share the same faulty producer, package or policy. Preserve the original facts.
4. Identify the owning team. Escalate suspected exposure privately. Never use a fresh run to replace evidence of an unresolved incident.
5. Record what restores trust: a corrected reader, an independently verified package, an application owner's reconciliation or a decision that a claim cannot be made.

## Retention

Set a purpose, owner and review point for private evidence. Keep only the material needed for the active decision. Resolve unresolved work before retiring its evidence. Removal of protected or shared records requires owner authorization.

[Recovery decision table](EXECUTION_AND_RECOVERY.md#recovery-decisions) · [Security reporting](../../SECURITY.md)
