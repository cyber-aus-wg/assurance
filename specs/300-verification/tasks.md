# 300-verification · Verification primitives and fixtures · Tasks

[Specification](spec.md) · [Plan](plan.md) · [Review checklist](checklist.md) · [Acceptance](../acceptance.md)

**Prerequisite.** No prior feature. This is the first implementation increment.

## Working rules

- Steps below follow the design. Follow the dependency notes before running marked `[P]` work. Parallelism applies across disjoint workstreams, never between a red test and its implementation.
- Each `Red` task includes fixture setup, the expected result, test execution and confirmation of the intended failure. Each `Green` task includes the implementation, targeted rerun, refactoring and regression rerun. If existing behaviour passes, prove sensitivity with a deliberately contrary fixture. Record the actual result.
- For every test include DocFX XML comments, requirement, category and test type traits, applicable component, profile and platform traits and meaningful, safe Shouldly assertion messages. Follow the [test conventions](../acceptance.md#test-conventions). Preserve case identity across outputs.
- Use `S/` for `src/CyberAus.Assurance/` and `T/` for `tests/CyberAus.Assurance.Tests/` in paths below. Record commands and sanitised evidence alongside the task IDs in `specs/300-verification/handoff-300.md`. Check work off only when verified.

## Step 1 · Establish the solution

Read the starting status before editing shared files.

- [X] T001 Claim 300 in `status.md`. Create or resume `specs/300-verification/handoff-300.md`. Record the starting revision and existing project and CI settings. Check private files and tracked paths.

- [X] T002 Set up `CyberAus.Assurance.slnx`, `Directory.Build.props`, `S/CyberAus.Assurance.csproj` and `T/CyberAus.Assurance.Tests.csproj`. Target .NET 10. Keep a single test-to-library project reference. Verify restore and build. Confirm discovery with the first real test in step 4.

## Step 2 · Configure repeatable verification

Keep production free of test and documentation dependencies.

- [X] T003 Configure xUnit, Shouldly and Microsoft.NET.Test.Sdk under `T/`. Add only applicable simulated-time, substitute and compatible JUnit reporting support. Record selected compatible versions.

- [X] T004 Enable XML documentation on both projects and missing-public-documentation diagnostics. Configure DocFX under `docs/` to include test assemblies and public library APIs. Configure MIT package metadata and XML inclusion.

- [X] T005 Prepare the CI workflow to restore and build once per candidate, inspect source and dependencies, collect native and JUnit results on success and failure, generate docs and pack validated output. Preserve failed exit status. Exercise each stage with the real suites in steps 10–12.

## Step 3 · Agree the public contracts

Block only the work dependent on an unresolved contract. Record decisions before exposing the corresponding public methods.

- [X] T006 Compare the verification signatures and eight properties in `spec.md` with `design/Assurance-design.md`. Record applicable input constraints, optional comparer, byte representation, cancellation and certificate ownership. Keep all framework identifiers out of runtime logic.

- [X] T007 Settle the V02 truth table for empty inputs, exact and substituted sets, repeated observations and repeated expected identities. Record duplicate representation and completeness separately from an assessment verdict. Resolve ambiguity before freezing those cases.

- [X] T008 Define the observable V03 contract and identify an existing .NET waiting facility to test first. Keep the proposed helper conditional. Plan independent trust, time and disposal checks for V04.

## Step 4 · Prove the observation data contracts

Write the first real tests before dependent implementations. Stage the smallest compilable contract needed to show each behavioural failure.

- [X] T009 Red — in `T/Verification/CanaryTests.cs` and `T/Verification/CoverageComparisonTests.cs` describe construction, observable properties, immutability, equality where defined and validation. Exercise applicable serialisation only where a boundary exists. Confirm xUnit discovers the cases and record the expected failures.

- [X] T010 Record the independent expected data for the following tests. Keep the production comparison out of fixture generation. Complete each data object's green step with its corresponding implementation below.

## Step 5 · Create and inspect synthetic markers · US1 · FR01 · V01

Independent of steps 6–9 after step 4.

- [X] T011 [P] [US1] Red — in `T/Verification/CanaryTests.cs` cover `Create()`, `Create(prefix)`, uniqueness, prefix preservation and both `IsPresentIn` overloads. Use empty, unrelated, single and repeated markers in text and byte fixtures.

- [X] T012 [US1] Green — implement `S/Verification/Canary.cs` with `Id` and `Value`. Rerun data and presence checks for the same known inputs without exposing inspected content in failures.

- [X] T013 [US1] Verify SC01 with a positive processing control, successful collection and a known clean observation. Demonstrate that a missing processing confirmation cannot support a consumer's absence claim.

## Step 6 · Define the difference collections · US2 · FR02 · V02

Independent of the marker, waiting and certificate work. Complete this step before step 7.

- [X] T014 [P] [US2] Red — in `T/Verification/CoverageComparisonTests.cs` verify the expected and observed collections, each independent difference collection, the recorded completeness truth table and immutable behaviour.

- [X] T015 [US2] Green — implement `S/Verification/CoverageComparison.cs` with all six specified properties. Check each difference and the aggregate separately.

## Step 7 · Compare coverage · US2 · FR02 · V02

Consumes the step 6 result type.

- [X] T016 [US2] Red — in `T/Verification/CoverageComparerTests.cs` exercise `Compare<T>` with optional and custom equality, same-count substitutions, missing and unexpected identities, repeated entries, both and one side empty, and a composite identifier.

- [X] T017 [US2] Green — implement `S/Verification/CoverageComparer.cs`. Apply the same equality semantics throughout. Verify SC02 with manually specified expected differences independent of the implementation.

## Step 8 · Prove bounded waiting · US3 · FR03 · V03

Independent after step 4. Assess the existing facility before adding production code.

- [X] T018 [P] [US3] Red — in `T/Verification/ConditionTests.cs` exercise boolean `WaitAsync` and value-returning `WaitAsync<T>` waits. Use simulated time for immediate and eventual success, transition boundaries, timeout and cancellation. Verify exceptions propagate and the returned value is the first satisfying observation with no extra fetch.

- [X] T019 [US3] Run both sets of cases against the candidate facility. Document each behavioural gap or prove existing support. Include safe diagnostics on timeout and a distinct cancellation path.

- [X] T020 [US3] Green — reuse the existing facility if adequate. Otherwise implement the necessary `WaitAsync` and `WaitAsync<T>` behaviour in `S/Verification/Condition.cs`. Pass the token through the observer. Verify SC03 and document the selected usage under `docs/`.

## Step 9 · Create certificate fixtures · US4 · FR04 · V04

Independent after step 4. Keep verification independent of the future certificate inspector.

- [X] T021 [P] [US4] Red — in `T/Certificates/CertificateFixtureTests.cs` cover `CreateAuthority`, `CreateServerCertificate`, `CreateClientCertificate` and `CreateExpiredCertificate` with known names, purposes and periods. Exercise `Dispose` including exceptional cleanup.

- [X] T022 [US4] Green — implement `S/Certificates/CertificateFixture.cs` using .NET certificate APIs and the agreed resource ownership rules. Keep trust material isolated to the fixture.

- [X] T023 [US4] Verify SC04 independently with valid, expired, future-dated, untrusted and wrong-host fixtures. Use existing .NET facilities to supply conditions outside the four public creation methods. Confirm cleanup and absence of private material in outputs.

## Step 10 · Inspect the published reference · US5 · FR10

Wait for steps 5–9. Use the combined candidate.

- [X] T024 [US5] Generate XML documentation and DocFX from built outputs using the configuration under `docs/`. Inspect representative class, method and theory pages. Check every public test is represented and review originating requirement, guidance and failure impact. Correct omissions and rerun.

## Step 11 · Reconcile execution results · US5 · FR10

Use the same build as step 10.

- [X] T025 [US5] Run `T/` and retain native and JUnit outputs. Exercise passing, failing, skipped and parameterised reporting cases in a controlled separate invocation. Compare counts, case IDs, assertion diagnostics and available traits. Preserve missing metadata in native evidence. Verify failed execution remains unsuccessful.

## Step 12 · Verify the first package · US5 · FR10

Complete [300 acceptance](../acceptance.md#300-acceptance) before opening 301.

- [X] T026 [US5] Review source, dependencies and staged package inputs. Fix confirmed issues, add regression coverage and rerun affected checks. Pack the validated `S/` output without rebuilding. Inspect contents, XML documentation and dependency list.

- [X] T027 [US5] Verify SC05 in a temporary .NET 10 consumer outside the solution. Restore the exact package without a source reference, compile and run representative marker, coverage, wait and fixture cases. Record the package identity, commands and observed outcomes.

- [X] T028 [US5] Review `specs/300-verification/checklist.md`. Update `handoff-300.md` and `status.md` with resolved contracts, evidence and open checks. Set 301 Ready only after the complete 300 gate passes.

## Story and requirement traceability

| Story | Requirement | Verification | Tasks | Outcome |
| --- | --- | --- | --- | --- |
| US1 | FR01 | V01 | T011–T013 | SC01 |
| US2 | FR02 | V02 | T014–T015 | SC02 |
| US2 | FR02 | V02 | T016–T017 | SC02 |
| US3 | FR03 | V03 | T018–T020 | SC03 |
| US4 | FR04 | V04 | T021–T023 | SC04 |
| US5 | FR10 | Package | T024 | SC05 |
| US5 | FR10 | Package | T025 | SC05 |
| US5 | FR10 | Package | T026–T028 | SC05 |
