# Release Checklist

This is a reusable review checklist, not an active release record. For each applicable item, identify the owner, artifact, result and unresolved limitations. A missing required item remains open. Do not tick an item merely because a workflow exists.

## Candidate review

- [ ] Confirm intended version, package ID, source, command, owners and authority to publish.
- [ ] Bind the reviewed revision to the build environment and actual package dependency closure.
- [ ] Inspect archive contents, embedded assets, transitive components, license texts and notices.
- [ ] Exercise the installed candidate outside the source tree, including malformed requests and one ordinary consumer operation.
- [ ] Verify first-attempt, membership, late-discovery, cancellation and recovery controls on each advertised profile.
- [ ] Compare rich, plain and machine outputs. Confirm no secrets or unreviewed private artifacts are included.
- [ ] Check the supported-platform record, disconnected claims and known limits against actual observations.
- [ ] Match each advertised operation to its [support record](CONSUMER_QUALIFICATION.md#support-record). Exercise a wrong-host or weaker-profile substitution. Neither a supported build nor a lab receipt qualifies a consumer interaction.
- [ ] Review the public changelog, adoption guidance, internal contracts and any breaking changes together.

## Publication boundary

- [ ] Verify protected publication identity and permissions independently of the untrusted build input.
- [ ] Confirm the artifact selected for distribution is the approved one. Document any signing or registry transformation.
- [ ] Record the authorized publication outcome. Resolve ambiguous responses before considering another attempt.

## Post-publication acceptance

- [ ] Restore the exact package through its intended NuGet source from a clean consumer.
- [ ] Verify the actual resolved tool, not a globally installed or cached substitute.
- [ ] Record one meaningful consumer operation and a safe adverse control, with expected and observed behavior.
- [ ] Publish the supported combination, remaining exclusions and package identity in the [release record](../public/changelog/README.md).
- [ ] Communicate any withdrawal or upgrade requirements. Preserve evidence; consumer adoption remains a separate decision.

[Release policy](RELEASE_POLICY.md) · [Runbook](RELEASE_RUNBOOK.md)
