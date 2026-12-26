# 301-inspection · System and container inspection · Tasks

[Specification](spec.md) · [Plan](plan.md) · [Review checklist](checklist.md) · [Acceptance](../acceptance.md)

**Prerequisite.** Read `specs/300-verification/handoff-300.md` and confirm the [300 gate](../acceptance.md#300-acceptance). Remain Waiting if evidence is missing.

## Working rules

- Steps below follow the design. Follow the dependency notes before running marked `[P]` work. Parallelism applies across disjoint workstreams, never between a red test and its implementation.
- Each `Red` task includes fixture setup, the expected result, test execution and confirmation of the intended failure. Each `Green` task includes the implementation, targeted rerun, refactoring and regression rerun. If existing behaviour passes, prove sensitivity with a deliberately contrary fixture. Record the actual result.
- For every test include DocFX XML comments, requirement, category and test type traits, applicable component, profile and platform traits and meaningful, safe Shouldly assertion messages. Follow the [test conventions](../acceptance.md#test-conventions). Preserve case identity across outputs.
- Use `S/` for `src/CyberAus.Assurance/` and `T/` for `tests/CyberAus.Assurance.Tests/` in paths below. Record commands and sanitised evidence alongside the task IDs in `specs/301-inspection/handoff-301.md`. Check work off only when verified.

## Step 1 · Settle inspection contracts

Check the accepted library before extending its public surface.

- [X] T001 Claim 301 in `status.md` and create or resume `specs/301-inspection/handoff-301.md`. Record the starting revision and verify the accepted package's public contracts and the V01–V04 baseline.

- [X] T002 Review the method and property tables in `spec.md`. Settle chain return type and disposal, certificate policy, and concrete container and health states. Document what is unknown, what fails explicitly and what each supported platform can establish. Do not add deferred API candidates.

## Step 2 · Test observation data

Test the records independently of the runtime APIs.

- [X] T003 Red — in `T/Processes/`, `T/Files/`, `T/Certificates/` and `T/Containers/` cover observation construction, defined equality, nullable values, failed required observations, meaningful validation and immutability. Round-trip only applicable serialised data. Assert unknown numeric and Boolean values cannot be mistaken for affirmative observations.

- [X] T004 Green — implement the agreed observation records under the matching `S/` paths with all properties in `spec.md`, using existing types where agreed. Rerun the data tests before depending on those records.

## Step 3 · Verify the inspector boundaries

Keep dependencies minimal. Introduce interfaces only where required.

- [X] T005 Review the required provider calls, choose the maintained Docker client to test, and keep fixture management separate from production client calls. Keep the default cancellation token last on every asynchronous signature. Record client and platform choices.

- [X] T006 Red — write boundary tests under `T/` for the applicable invalid arguments, inaccessible resources, unavailable dependencies, cancellation and timeout cases. Use substitutes for interactions where useful. Demonstrate the correct failure before implementing each method in steps 5–9.

## Step 4 · Prove controlled starting conditions

Use the verified 300 facilities. Capture expected data before calling the inspectors.

- [X] T007 Establish independently known process identities and isolated file ownership and access conditions under `T/Processes/` and `T/Files/`. Include a case where metadata and effective access differ.

- [X] T008 Establish controlled certificate endpoints under `T/Certificates/`. Verify the serving certificate, expected issuer, hostname and validity dates with independent fixture information.

- [X] T009 Prepare disposable Docker test environments under `T/Containers/`. Establish known identity, image, mounts, health, user and security settings. Verify the fixtures themselves and cleanup. Document actual platform limitations before interpreting results.

## Step 5 · Establish effective process identity · US1 · FR05 · I01

After step 4 this group can proceed alongside steps 6–8 in disjoint files.

- [X] T010 [P] [US1] Red — in `T/Processes/ProcessInspectorTests.cs` cover `GetIdentity` against known unprivileged and elevated processes, absent and inaccessible processes, unavailable identifiers and a known account with observed memberships.

- [X] T011 [US1] Green — implement `S/Processes/ProcessInspector.cs`. Preserve identity and elevation uncertainty. Verify SC01 against the independently established process identity and rerun the boundary tests.

## Step 6 · Observe files and permissions · US2 · FR06 · I02

Use the shared identity contract. Cross-check with real process identity after step 5.

- [X] T012 [P] [US2] Red — in `T/Files/FileInspectorTests.cs` exercise `GetPermissions` and `GetOwnership` with independent owner, group, mode, read-only, symbolic link, absent and inaccessible path expectations.

- [X] T013 [US2] Green — implement the metadata operations in `S/Files/FileInspector.cs`. Confirm they report the observed context without inferring write authority from a single attribute.

- [X] T014 [US2] Red — cover `GetEffectiveAccess` for read, write and execute in isolated contexts with known grants, denials and indeterminate observations. Establish the expected results with independent controlled operations.

- [X] T015 [US2] Green — implement the effective-access observation. Verify SC02 by comparing identity, path and access under the correct account and mount. Confirm the runner's own access never establishes a different identity's result.

## Step 7 · Inspect certificate observations · US3 · FR07 · I03

Use 300 fixtures independently of process, file and Docker development.

- [X] T016 [P] [US3] Red — in `T/Certificates/CertificateInspectorTests.cs` exercise `GetCertificateAsync` and `GetChainAsync` for a known endpoint, missing chain information, unavailable transport and cancellation. Check the agreed lifetime and disposal behaviour.

- [X] T017 [US3] Green — implement retrieval and chain handling in `S/Certificates/CertificateInspector.cs`. Compare the observed identity and chain with the independently known fixture.

- [X] T018 [US3] Red — exercise `ValidateAsync`, `GetRemainingLifetime` and `MatchesHostname` with a trusted and untrusted issuer, valid and incomplete chain, matching and mismatched hostnames, controlled clock boundaries and future and expired certificates.

- [X] T019 [US3] Green — implement the remaining methods with .NET TLS and certificate facilities. Verify SC03 by checking trust, names, time and reported errors separately. Confirm the absence of a certificate never yields a successful validation.

## Step 8 · Inspect container configuration and health · US4 · FR08 · I04 I05 I07 I08

One worker coordinates `S/Containers/ContainerInspector.cs`. The test suites can progress independently once step 4 passes.

- [X] T020 [P] [US4] Red — I04 in `T/Containers/ContainerInformationTests.cs`. Query `GetContainerAsync` by known name and identifier, covering image reference and identity, configured user, lifecycle times, restart count, missing container and unavailable runtime.

- [X] T021 [P] [US4] Red — I05 in `T/Containers/ContainerSecurityTests.cs`. Exercise `GetSecurityAsync` for contrasting privilege, read-only root, added and dropped capabilities, security options, no-new-privileges and host namespace settings.

- [X] T022 [P] [US4] Red — I07 in `T/Containers/ContainerHealthTests.cs`. Cover `GetHealthAsync` and `WaitForHealthAsync` for starting, healthy, unhealthy, stopped and unconfigured states. Include an actual transition, failure counts, optional check timestamps, timeout and cancellation.

- [X] T023 [P] [US4] Red — I08 in `T/Containers/ContainerMountTests.cs`. Check `GetMountsAsync` for read-only, writable, expected, unexpected, absent and genuinely empty mounts. Distinguish inspection failure from an observed empty collection.

- [X] T024 [US4] Green — implement I04 and I05 observations in `S/Containers/ContainerInspector.cs`. Compare actual values with the fixture and independent runtime evidence. Confirm configured user data and host restrictions are read from their respective sources.

- [X] T025 [US4] Green — implement I07 using the accepted waiting behaviour and I08 using the agreed mount representation. Verify SC04 with disposable containers and inspect the actual resulting state. Confirm failures do not become empty or safe defaults.

## Step 9 · Distinguish configured and effective identity · US5 · FR09 · I06

Depends on both steps 5 and 8. Use the same container inspector owner.

- [X] T026 [US5] Red — in `T/Containers/EffectiveUserTests.cs` check `GetEffectiveUserAsync` for known root, non-root, configured versus effective mismatch and an inaccessible runtime identity with readable configuration. Demonstrate that substituting the configured user would fail.

- [X] T027 [US5] Green — implement effective identity in `S/Containers/ContainerInspector.cs`. Verify SC05 against independent runtime observations in the correct context. Do not accept a missing numeric ID as a successful non-root observation.

## Step 10 · Verify actual platform behaviour · US6 · FR10

Combine steps 5–9 before verifying the release candidate.

- [X] T028 [US6] For each supported combination, record expected and observed conditions for I01–I08. Include unavailable observations, permissions, host versus container context, cancellation, timeouts and safe diagnostics. Identify any unsupported combination explicitly.

- [X] T029 [US6] Exercise fixture isolation, cleanup on failure and refreshed mutable observations. Verify that sharing setup has not introduced test-order dependence or hidden a real runtime change.

## Step 11 · Run the full regression suite · US6 · FR10

Keep the accepted 300 checks in the same test project.

- [X] T030 [US6] Run V01–V04 and I01–I08 from the combined build. Review real-dependency evidence separately from substitutes. Repair regressions and repeat the relevant execution. Record skipped, failed and unexecuted cases honestly.

- [X] T031 [US6] Reconcile native results with JUnit for the combined suite. Recheck failure diagnostics, case identity, parameterised cases and any metadata retained only in native output. Preserve failed execution status.

## Step 12 · Verify the final package · US6 · FR10

Apply [301 acceptance](../acceptance.md#301-acceptance) to the assembled candidate.

- [X] T032 [US6] Update `docs/` with verified platform support, limitations, actual certificate ownership, cancellation and unavailable-result behaviour. Regenerate DocFX and inspect the published XML documentation for both features.

- [X] T033 [US6] Review dependency, source and package contents. Fix confirmed issues, add regression cases and rerun affected verification. Pack the tested library output. Verify a fresh, independent .NET 10 consumer can restore and run representative cases from both features. Record SC06.

- [ ] T034 [US6] Review `specs/301-inspection/checklist.md`. Update `handoff-301.md` and `status.md` with exact candidate, commands, results, diagrams or documentation locations where applicable, unverified cases and remaining decisions. Close only after all mandatory evidence exists.

## Story and requirement traceability

| Story | Requirement | Verification | Tasks | Outcome |
| --- | --- | --- | --- | --- |
| US1 | FR05 | I01 | T010–T011 | SC01 |
| US2 | FR06 | I02 | T012–T015 | SC02 |
| US3 | FR07 | I03 | T016–T019 | SC03 |
| US4 | FR08 | I04 I05 I07 I08 | T020–T025 | SC04 |
| US5 | FR09 | I06 | T026–T027 | SC05 |
| US6 | FR10 | Package | T028–T029 | SC06 |
| US6 | FR10 | Package | T030–T031 | SC06 |
| US6 | FR10 | Package | T032–T034 | SC06 |
