# CLI reference

[Public documentation](README.md) · [Getting started](getting-started.md) · [Troubleshooting](troubleshooting.md)

**Proposed interface, not executable instructions.** `islamu` is an illustrative command name. No public binary, option spelling, exit-code table or output schema is released here. Check the [release record](changelog/README.md) before scripting any operation.

## Choose an operation

| Proposed invocation | What it should tell you | What it must not imply |
|---|---|---|
| `islamu doctor` | Which prerequisites are known, missing, incompatible or unavailable to inspect | That a missing dependency was installed, a service was started or tests passed |
| `islamu verify <scope> --plan` | Expected owners, purpose, prerequisites, effects and omissions | That discovery has occurred or that every case exists |
| `islamu verify <scope> --plan --compare-membership` | How native discovery differs from the reviewed case list | Approval of the proposed change; this can build and discover, but must not run assertions |
| `islamu build <profile>` | Whether the configured outputs built | That those outputs were tested |
| `islamu test <suite>` | What a named, admitted test suite observed | That it covered all requirements of a business capability |
| `islamu verify <scope> --fast` | Explicitly advisory feedback using the agreed scope | Verified input freshness, resumability or eligibility for a required gate |
| `islamu verify <scope>` | Whether the required behaviors were observed on admitted inputs and the run settled | Release approval, permission to merge or proof about unselected environments |
| `islamu status` | What runs are known and may need attention | That a historical result describes today's checkout |
| `islamu evidence <run>` | The recorded result and any limitations that can be validated | A new execution, a repair or a fresh result |
| `islamu resume <run>` | Whether the next unstarted operation or final publication is safe | Permission to replay a failed or uncertain child |

## Inspecting a request

Imagine a repository declares `configuration-validation`. A useful preview would identify the test owners, say that a synthetic workspace is used, and explicitly exclude native UI and protected storage. If you intended to test a real save, change the scope. Do not treat the cheaper preview as an equivalent result.

Invalid combinations must fail before unintended work. Examples include comparison without preview, duplicate mode flags, a path where a run identifier is expected, or raw runner switches after the scope. A misspelled command must never be treated as a successful empty audit.

## Reading the output

- **Interactive terminal:** progress may change while work is running. Look for the durable final statement, not an animation or a completed build row.
- **Plain text:** use an ordered, non-animated summary for redirected output, screen readers and review. Color must not be required.
- **Structured output:** consume the versioned result for the intended purpose. Do not scrape human output. A truncated document, unsupported version or missing final result is not success.

An operation can succeed at its own purpose without establishing a verified result. A successful preview is the simplest example. See [Worked examples](worked-examples.md).
