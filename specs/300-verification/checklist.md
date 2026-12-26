# 300-verification · Review checklist

26 December 2026 · Leave unverified items open. Link observed results in the handoff.

- [x] CHK001 Confirm the [design scope](../../design/Assurance-design.md#feature-decomposition), [local constitution](constitution-part.md), [specification](spec.md) and [plan](plan.md) agree on the feature boundary and dependencies.
- [x] CHK002 Confirm the actual projects, root namespaces, target frameworks and reference directions match the [repository constitution](../../.specify/memory/constitution.md). Only test projects depend on the test framework.
- [x] CHK003 US1 · V01 — verify both creation overloads, both detection forms and the independent positive processing control.
- [x] CHK004 US2 · V02 — inspect the empty and duplicate truth table, custom equality, composite keys and equal-count substitution.
- [x] CHK005 US3 · V03 — confirm an existing facility was assessed, waiting is bounded, failures stay distinct and no assertion retry is hidden.
- [x] CHK006 US4 · V04 — verify actual certificate identity, purpose, time, trust and cleanup independently of any 301 code.
- [x] CHK007 US5 · FR10 — verify the initial package has no product-specific or reporting dependencies and the 300 gate is complete.
- [x] CHK008 Verify each [task](tasks.md) has the named test or acceptance evidence. Review red and green results, regressions and independent fixture checks. Account for blocked and unrun tests separately.
- [x] CHK009 Review test XML for rationale, originating guidance, verification, expected result, failure impact and applicable remediation. Inspect rendered DocFX and verify case traits and safe assertion diagnostics.
- [x] CHK010 Compare native and JUnit results and identify metadata gaps. Check that a deliberate reporting failure remains a failure.
- [x] CHK011 Verify the package from an independent temporary consumer. Check contents, dependency and source risk review, fix evidence and repeated verification after changes.
- [x] CHK012 Review the artifact chain for leftover template text, unexplained changes or scope additions. Reconcile `handoff-300.md` with [status](../../status.md) and actual evidence.
