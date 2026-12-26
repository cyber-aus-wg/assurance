# 301-inspection · Review checklist

26 December 2026 · Leave unverified items open. Link observed results in the handoff.

- [X] CHK001 Confirm the [design scope](../../design/Assurance-design.md#feature-decomposition), [local constitution](constitution-part.md), [specification](spec.md) and [plan](plan.md) agree on the feature boundary and dependencies.
- [X] CHK002 Confirm the actual projects, root namespaces, target frameworks and reference directions match the [repository constitution](../../.specify/memory/constitution.md). Only test projects depend on the test framework.
- [X] CHK003 US1 · I01 — verify identity against known execution context. Unknown fields never supply a non-root or non-elevated verdict.
- [X] CHK004 US2 · I02 — verify metadata separately from observed operations under the relevant identity and filesystem context.
- [X] CHK005 US3 · I03 — verify retrieval, chain, hostname, trust, validity periods, errors and resource ownership against independently known certificates.
- [X] CHK006 US4 · I04 and I05 — compare image identity, lifecycle and security settings with actual Docker observations.
- [X] CHK007 US4 · I07 and I08 — exercise a real health transition, a missing check and unavailable runtime. Show that an empty mount list is an observation, not a failed query.
- [X] CHK008 US5 · I06 — demonstrate a deliberate configured and effective identity difference without any fallback to configuration.
- [X] CHK009 US6 · FR10 — inspect evidence for all 12 verification groups and the final package consumer on documented platforms.
- [ ] CHK010 Verify each [task](tasks.md) has the named test or acceptance evidence. Review red and green results, regressions and independent fixture checks. Account for blocked and unrun tests separately.
- [X] CHK011 Review test XML for rationale, originating guidance, verification, expected result, failure impact and applicable remediation. Inspect rendered DocFX and verify case traits and safe assertion diagnostics.
- [ ] CHK012 Compare native and JUnit results and identify metadata gaps. Check that a deliberate reporting failure remains a failure.
- [X] CHK013 Verify the package from an independent temporary consumer. Check contents, dependency and source risk review, fix evidence and repeated verification after changes.
- [ ] CHK014 Review the artifact chain for leftover template text, unexplained changes or scope additions. Reconcile `handoff-301.md` with [status](../../status.md) and actual evidence.
