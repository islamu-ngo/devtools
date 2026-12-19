# Intellectual Property & Clean-Room Governance

**ISLAMU DevTools** is distributed under the **[MIT License](../../LICENSE)** so every ISLAMU repository — whether AGPLv3 (`ISLAMU Event`) or MIT (`ISLAMU Configurator`, `SecretKit`, `Control-Plane`, `PaaSKit`) — can consume it without licensing friction, while keeping ISLAMU's entire developer tooling open for independent public inspection, auditing, and optional MIT forking.

---

## 1. License Boundaries

1. **ISLAMU-Authored Material (MIT):** The existing root license names Amir Akrari. Original code and documentation submitted for this project follow the [contribution terms](../../CONTRIBUTING.md).
2. **Material from another repository:** An ISLAMU project name does not establish a right to relicense another project's code. Review authorship, rights and terms before any transfer. The local historical research report is not shipped with the repository or package.
3. **Third-Party Assets Retain Their Own Licenses:**
   - [`CODE_OF_CONDUCT.md`](../../CODE_OF_CONDUCT.md) is Contributor Covenant 3.0 under **`CC BY-SA 4.0`** with full attribution preserved.
   - [`assets/images/adopters/ISLAMU/`](../../assets/images/adopters/ISLAMU/LICENSE.md) are draft ISLAMU brand assets under **`CC BY 4.0`** (no trademark rights granted).
   - Complete notices live in [`THIRD-PARTY-NOTICES.md`](../../THIRD-PARTY-NOTICES.md).

---

## 2. Permissive Dependency & Toolchain Policy

Before admitting a package or tool, record its exact identity and source, the role it plays, the declared license, the actual files redistributed and any notices, attribution or patent conditions.

- **Allowed Redistributed Runtime Licenses:** MIT, Apache-2.0, BSD-2-Clause, BSD-3-Clause, ISC, Zlib, Unlicense, CC0-1.0.
- **No vendored third-party implementation:** Evaluate permitted packaged dependencies rather than copying source. Escalate missing or conflicting provenance instead of assuming permission.

A package installed for development may be absent from the shipped archive. A transitive package, embedded resource or generated report asset may be present even without a direct reference. Verify both inventories separately and preserve each applicable license. The name of a planned dependency is not a distributed component.

---

## 3. Clean-Room Implementation Rules

- Never copy proprietary, copyleft, or unverified third-party code snippets, scripts, workflows, schemas, tests, or assets into this repository.
- When evaluating external open-source tools, document high-level functional behavior and architectural trade-offs only — never ingest external source code into implementation prompts or copy code into `src/`.
- Every PR adding or updating a NuGet package or external binary must verify its SPDX license and update [`THIRD-PARTY-NOTICES.md`](../../THIRD-PARTY-NOTICES.md).
