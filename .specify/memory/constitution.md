# CyberAus Assurance constitution

**Version 1.0.0 · Proposed 26 December 2026 · CyberAus Working Group · MIT**

## I. Trustworthy observations

Assurance provides technical observations and controlled fixtures. Consuming tests own requirements and expected values. Keep a confirmed condition, its contrary and an inability to observe distinct. Preserve unknown property values where the contract permits them. If required information is unavailable, fail the observation explicitly. Never substitute a reassuring default, empty result or fabricated state.

Interpret each observation at its proper boundary. A configured user does not establish the effective identity. A file attribute does not establish access under a different account. Missing output does not establish that a sensitive value was protected. Verify the fixture and the observation independently.

## II. Small public surface

Deliver one `CyberAus.Assurance` library, one `CyberAus.Assurance.Tests` test project and one NuGet package. Both projects target `net10.0` as specified in the [design](../../design/Assurance-design.md). Match project directories, project files, assembly names and root namespaces. Use the production root namespace for shared data objects. Use noun-based types, verb-phrase methods and the `Async` suffix for asynchronous calls.

Prefer .NET facilities and existing clients. Introduce a type, interface or adapter only to meet a demonstrated contract. Keep observations immutable where practical. Apply meaningful validation at the boundary, including applicable Data Annotations and their execution. Guard other invariants. Do not invent input limits or new identifiers. Where serialisation applies, use System.Text.Json and test round-trips. Preserve actual external identifiers and nullability.

The test project references the library. The library must not depend on its tests, xUnit, Shouldly, consuming products, HDF or individual security standards. Implement the library and its tests in C#. Keep application hosting, database, orchestration and reporting infrastructure outside the package. The separate package consumer is temporary verification work, not another shipped project.

## III. Deterministic and economical execution

Every asynchronous method accepts a final optional `CancellationToken cancellationToken = default`. Honour cancellation and bound waits. Propagate dependency failures separately from a wait expiring. Do not retry failed assertions. Use `TimeProvider` and simulated time for deterministic boundaries. Use elapsed-time integration checks only for actual runtime behaviour.

Share expensive setup through xUnit fixtures when mutable state is isolated. Dispose of owned resources. Reuse immutable observations only against the exact image identity. Refresh mutable observations after changes. Keep diagnostics useful without disclosing keys, secrets, credentials or sensitive fixture data.

## IV. Test-driven development

Specify the observable behaviour and establish independent expected data. Write the test first, show the intended failure, implement the smallest correct behaviour, run green, refactor and rerun. For existing behaviour use a deliberately contrary fixture to demonstrate detection. A missing reference or unrelated build failure does not demonstrate the intended failure.

Use xUnit, Shouldly and Microsoft.NET.Test.Sdk. Use NSubstitute for isolated collaborators when needed. Prove real-boundary behaviour with the actual dependency in controlled environments. Use Testcontainers where applicable. Test valid, contrary and indeterminate cases as well as relevant access, boundary, invalid input, timeout and cancellation paths. Keep failures and unavailable verification visible.

## V. Published test intent and evidence

Document every test class and method in C# XML for DocFX. State what is checked, why it exists, the originating requirement or guidance, the method of verification, expected outcome, impact of failure and applicable corrective action. Document parameters, return values and applicable references. Use meaningful standard XML elements. Check rendered docs as well as compilation.

Use xUnit `Requirement`, `Category` and `TestType` traits. Include `Component`, `Profile` and `Platform` where relevant. Use the stable requirement IDs in the [acceptance index](../../specs/acceptance.md), preserving parameterised cases independently. Use explicit Shouldly failure messages explaining the required outcome and its significance. Avoid assertion operands whose automatic diagnostics expose sensitive information.

Collect native and JUnit results even on failure where possible. Compare outcomes, case identities and available metadata. Retain missing metadata in native evidence and identify any conversion gap. Do not make JUnit conversion into HDF a library responsibility.

## VI. Delivery and governance

Implement 300 before 301. The [feature decomposition](../../design/Assurance-design.md#feature-decomposition) defines the boundaries. A local constitution adds invariants within its feature. The [agent instructions](../../AGENTS.md) and [status record](../../status.md) govern execution and handoff.

For each candidate restore once, build once, check dependency and source risks, run tests, collect results, generate documentation and package the tested outputs. Verify the resulting NuGet package independently. Fix confirmed defects, add regression tests and repeat affected checks against the rebuilt candidate. Record the actual revision, supported platforms, limitations and results. An outstanding mandatory test precludes completion.

For changes to a settled contract, record the rationale, affected consumers and verification impact. Update the design, affected specifications, implementation plan, tasks and acceptance checks together. Keep open decisions explicit until supported by evidence. Never add an earlier API candidate merely to fill a template.
