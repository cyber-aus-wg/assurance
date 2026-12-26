# Assurance · Acceptance and traceability

[Design](../design/Assurance-design.md) · [Constitution](../.specify/memory/constitution.md) · [Status](../status.md)

Use this index when reviewing each candidate. Record actual results in the numbered handoff and feature checklist. This is a verification plan. No result is claimed.

## Requirements and implementation tasks

Requirement identifiers are the design's stable FR01–FR10 identifiers within Assurance. V and I identifiers are verification groups. Story, task and success criterion numbers are local to the feature. Steps 1–4 are prerequisites for the story ranges below.

| Feature | Requirement | Story | Group | Tasks | Outcome |
| --- | --- | --- | --- | --- | --- |
| [300](300-verification/tasks.md) | FR01 | US1 | V01 | T011–T013 | SC01 |
| [300](300-verification/tasks.md) | FR02 | US2 | V02 | T014–T015 | SC02 |
| [300](300-verification/tasks.md) | FR02 | US2 | V02 | T016–T017 | SC02 |
| [300](300-verification/tasks.md) | FR03 | US3 | V03 | T018–T020 | SC03 |
| [300](300-verification/tasks.md) | FR04 | US4 | V04 | T021–T023 | SC04 |
| [300](300-verification/tasks.md) | FR10 | US5 | Package | T024 | SC05 |
| [300](300-verification/tasks.md) | FR10 | US5 | Package | T025 | SC05 |
| [300](300-verification/tasks.md) | FR10 | US5 | Package | T026–T028 | SC05 |
| [301](301-inspection/tasks.md) | FR05 | US1 | I01 | T010–T011 | SC01 |
| [301](301-inspection/tasks.md) | FR06 | US2 | I02 | T012–T015 | SC02 |
| [301](301-inspection/tasks.md) | FR07 | US3 | I03 | T016–T019 | SC03 |
| [301](301-inspection/tasks.md) | FR08 | US4 | I04 I05 I07 I08 | T020–T025 | SC04 |
| [301](301-inspection/tasks.md) | FR09 | US5 | I06 | T026–T027 | SC05 |
| [301](301-inspection/tasks.md) | FR10 | US6 | Package | T028–T029 | SC06 |
| [301](301-inspection/tasks.md) | FR10 | US6 | Package | T030–T031 | SC06 |
| [301](301-inspection/tasks.md) | FR10 | US6 | Package | T032–T034 | SC06 |

## Verification cases

| ID | Capability | Evidence required |
| --- | --- | --- |
| V01 | Canary | Unique markers, supplied prefix, presence, absence, multiple occurrences, empty content and binary content. Use a known processed record as a positive control for an end-to-end disclosure check. |
| V02 | Coverage | Exact match, missing items, unexpected items, duplicates, empty inputs, custom equality and composite identifiers. Check individual difference collections as well as completeness. Establish the expected handling of empty and duplicate input before fixing `IsComplete` semantics. |
| V03 | Conditional waiting | Immediate success, eventual success, exact returned observation, timeout, safe last-state diagnostics, cancellation, exception propagation and simulated time. Confirm a failing observation is not silently retried as a successful check. |
| V04 | Certificate fixture | Authority creation, intended client and server usage, valid, expired, future-dated, untrusted and hostname-mismatched cases. Verify controlled validity periods and disposal independently. |
| I01 | Process identity | Known identity, elevated and unprivileged execution, missing process and inaccessible process. Compare with the identity established by the fixture. |
| I02 | Files and permissions | Known owner and group, readable, writable, executable, read-only, symbolic link, missing path and inaccessible path. Compare effective access with controlled operations under the relevant identity. |
| I03 | Certificates | Known endpoint certificate, valid chain, untrusted issuer, incomplete chain, expired and future-dated certificates, matching and mismatched hostnames and remaining lifetime at validity boundaries. Check retrieval separately from validation. |
| I04 | Container information | Locate the known container by name and ID. Compare configured image, actual image identity, state, user and lifecycle information to independently established fixture data. Include a missing container and unavailable runtime. |
| I05 | Container security | Privileged and unprivileged configurations, read-only and writable root filesystems, capability additions and removals, security options and host namespace settings. Compare observations with known configurations. |
| I06 | Effective container identity | Known root and non-root processes, different configured and effective identities and an unavailable identity. Verify that a configuration value cannot be returned as proof of the effective identity. |
| I07 | Container health | Healthy, unhealthy, starting, stopped and no health check. Exercise a real transition, timeout and cancellation. Verify state and last check details rather than only the presence of a probe. |
| I08 | Container mounts | Read-only and writable mounts, expected and unexpected mounts and a missing expected mount. Distinguish an observed empty list from a failed inspection. |

## Test conventions

1. Document every test class and method with XML for DocFX. Use `<summary>` and `<remarks>` for behaviour, rationale, originating requirement or guidance, verification method, expected result, failure impact and applicable corrective action. Include `<param>`, `<returns>` and authoritative references when relevant. Verify the generated output, including theories.
2. Use standard xUnit `Trait` attributes for `Requirement`, `Category` and `TestType`. Use the relevant design FR identifier for library correctness, for example `[Trait("Requirement", "FR01")]` on a canary test. Keep the product context when combining multiple test suites. Include `Component`, `Profile` or `Platform` where relevant. Never invent an external standard reference. Preserve stable IDs when renaming a test.
3. Keep one logical behaviour per test, with Arrange, Act and Assert. Use theories and typed data for variants. Use descriptive nouns for classes and verb phrases for methods. Add a meaningful Shouldly message explaining the required outcome and why it matters. Keep actual and expected values safe for automatic diagnostics.
4. Verify the test detects the intended contrary case. Establish independent expected values. Do not call the method under test to construct its own expected result. Record genuine negative observations separately from inability to inspect.
5. Retain native results and JUnit XML in separate files per execution. Compare test and case identities, counts, outcomes and assertion diagnostics. Retain native metadata when traits are missing from JUnit. Use a separate controlled reporting run for deliberate failed and skipped cases. A successfully generated report cannot override execution failure.

## 300 acceptance

- [ ] V01–V04 have red, green, regression and independent verification evidence. The coverage truth table and waiting decision are documented.
- [ ] Inspect the generated reference, test documentation and reporting cases. All mandatory verification has executed.
- [ ] Inspect the initial NuGet package, XML documentation and runtime dependencies. Record the exact tested source and package version.
- [ ] In a fresh temporary .NET 10 test consumer outside the solution, restore that package from the candidate output. Verify the resolved package path, no source project reference, successful compilation and representative execution. Retain sanitised evidence.
- [ ] Complete the [300 checklist](300-verification/checklist.md) and record the gate decision in `300-verification/handoff-300.md`. Update the [status record](../status.md).

## 301 acceptance

- [ ] I01–I08 each demonstrate the known positive, contrary and indeterminate conditions where applicable. Record the platform, runtime, fixture, expected and actual observations and errors. Distinguish real dependencies from substitutes.
- [ ] Confirm the independent configured-versus-effective identity case, file access context, certificate ownership, actual health transition and failed mount observation.
- [ ] Repeat V01–V04 against the combined library and inspect native and JUnit results, documentation and platform statements. Account for every mandatory case.
- [ ] Repeat the independent package check using the final version and representative methods from both features. Confirm a single production assembly and package with no test, product or HDF dependency.
- [ ] Verify confirmed defects were remedied, regression tests added and affected checks rerun on the candidate. Complete the [301 checklist](301-inspection/checklist.md), record `301-inspection/handoff-301.md` and update the [status record](../status.md).
