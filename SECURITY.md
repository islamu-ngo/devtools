# Security Policy

ISLAMU DevTools is intended to run developer and CI operations across repositories. A false verified result, unauthorized execution or disclosure of private evidence can be a security problem even when the tool never handles a production request.

## Reporting a Vulnerability

If you have identified a security vulnerability — including supply-chain tampering, GitHub Actions script injection, misleading verification, unauthorized execution, evidence substitution, path traversal, or PII leakage into published release artifacts — please report it privately instead of opening a public issue:

- **GitHub Security Advisories (when enabled):** [Report a vulnerability privately](https://github.com/amirakrari/devtools/security/advisories/new)
- **Email:** [security@openislamu.org](mailto:security@openislamu.org) or [contact@openislamu.org](mailto:contact@openislamu.org)

Ensure your report includes reproduction steps, the affected commit SHA, release tag, CLI version, or affected operation, and any sanitized logs or proof-of-concept inputs needed to verify the issue.

To ensure a responsible and effective disclosure process, please adhere to the following:

- Maintain confidentiality and refrain from publicly disclosing the vulnerability until we have had the opportunity to investigate, remediate, and publish a patched release.
- Refrain from running automated vulnerability scans or triggering unauthorized workflow runs against ISLAMU infrastructure without prior consent.
- Do not exploit any discovered vulnerabilities to publish forged artifacts, modify releases, or access private credentials.
- Do not engage in physical security attacks, social engineering, denial-of-service attacks, or attacks on third-party services as part of your testing.

## Out of Scope

While we appreciate all efforts to improve security, the following categories are generally out of scope unless paired with a concrete exploit path in this repository:

- Vulnerabilities requiring physical access to an operator's workstation or hardware security key.
- Compromised upstream GitHub Actions runner hosts or Sigstore/Fulcio infrastructure outside this repository's control.
- Third-party issues outside DevTools should go to their upstream maintainers. Notify us privately about any impact on ISLAMU consumers.
- Web-application headers that do not apply to a local command-line tool.

## Supported versions

This checkout has no published DevTools release or supported binary line. Reports about repository contents, misleading installation instructions, package impersonation or unsafe design are welcome. Future supported versions belong in the [public release record](docs/public/changelog/README.md).

## What to report

Examples include results accepted for a different revision, checks silently omitted, execution outside the admitted profile, duplicate dispatch after an interruption, sensitive output in a machine-readable result, or a mismatch between a distributed package and its expected publisher.

For a problem in an upstream dependency, follow that project's private reporting process and notify ISLAMU privately if the integration is affected. For a consumer-specific product problem, contact the affected project's security owner.

## Supply-Chain & Verification Invariants

The [security model](docs/internal/SECURITY_MODEL.md) defines the requirements for implementation. A package, build or local result must not grant authority over a consumer. Unknown child state must not cause replay. Keep private reports, environment variables, credential material and identifying data out of diagnostics.

Do **not** email secrets, complete dumps, customer data, raw test reports or unredacted logs. Ask for a suitable secure transfer route if private artifacts are indispensable. If a credential may have escaped, notify its owner immediately; do not wait for a software fix.

## Our Commitment

At ISLAMU DevTools, we are committed to transparent and collaborative communication throughout vulnerability resolution:

- **Response Time:** We will acknowledge receipt of your report as quickly as single-maintainer capacity permits and share an investigation status and remediation plan.
- **Legal Protection:** We will not initiate legal action against good-faith security researchers who adhere to these responsible disclosure guidelines.
- **Confidentiality:** Your report will be handled confidentially; we will not share personal details with third parties without your consent.
- **Recognition:** With your permission, we are happy to credit your discovery in the security advisory and release notes once a fix is published.
- **Coordinated Remediation:** Because a fix in this repository can affect every downstream ISLAMU project, we coordinate package, lockfile and trust updates across affected repositories before public disclosure.

Thank you for helping protect the integrity of ISLAMU's open-source developer tooling.
