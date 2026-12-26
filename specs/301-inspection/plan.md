# 301-inspection · Implementation plan

26 December 2026 · [Specification](spec.md) · [Tasks](tasks.md) · [Local constitution](constitution-part.md)

## Entry and technical context

Confirm the 300 handoff and [acceptance record](../acceptance.md#300-acceptance) first. Extend the same C# .NET 10 projects. Preserve the validated package and API baseline for comparison. Reuse the 300 fixture and wait behaviour. Use .NET file, process and certificate APIs, a maintained Docker client and Testcontainers for disposable container fixtures. Use xUnit, Shouldly and the 300 documentation and result pipeline. No additional shipped assembly, database or service is required.

## Planned repository structure

Production paths are relative to `src/CyberAus.Assurance/`. Matching suites live below `tests/CyberAus.Assurance.Tests/`.

| Path | Production responsibility | Test responsibility |
| --- | --- | --- |
| `Processes/` | `ProcessInspector` and `ProcessIdentity` | Known process, identity and unavailable-process observations. |
| `Files/` | `FileInspector`, `FilePermissions`, `FileOwnership` and `FileAccessObservation` | Controlled file tree and effective access in the observed context. |
| `Certificates/` | `CertificateInspector` and `CertificateValidation` alongside the accepted fixture | Certificate endpoint, chain, dates, hostname and trust. |
| `Containers/` | `ContainerInspector`, `ContainerInformation`, `ContainerSecurity`, `ContainerHealth` and `ContainerMount` | Configuration, health, mounts and identity comparisons against a real disposable runtime. |

Use shared observation types in the library root namespace. Keep framework types where they represent the agreed semantics. Add only the inspector interfaces required by actual boundaries. Test-only fixtures stay in the test project. Keep the initial two-project solution.

## Implementation sequence

Follow the [12 design steps](../../design/Assurance-design.md#301-inspection). Resolve public contracts before dependent tests freeze them.

| Step | Approach | Verification point |
| --- | --- | --- |
| 1 | Resolve observation shapes, nullability, state and chain representations, certificate policy and ownership. | Compare with the [inspection signatures](spec.md#inspection-methods). Record each choice. |
| 2 | Define data tests, then implement immutable observations. | Construction, validation, unknowns, equality and applicable serialisation. |
| 3 | Select necessary interfaces and client seams. | Verify cancellation, errors and unavailable observations stay distinct. |
| 4 | Prepare isolated processes, file trees, endpoints and disposable containers. | Confirm every expected fixture state independently of the inspector. |
| 5 | Implement US1 for the process identified by `processId`. | I01, including missing and inaccessible processes. |
| 6 | Implement US2 for the supplied path in the actual inspection context. | I02. Cross-check effective access using independent operations. |
| 7 | Implement US3 against controlled TLS endpoints with isolated trust and controlled dates. | I03. Verify identity, chain, hostname and lifetime independently. |
| 8 | Implement US4 against the real Docker runtime. | I04, I05, I07 and I08. Distinguish state, actual image, security, availability, mounts and health. |
| 9 | Combine process and container identity work for US5. | I06. Include a known configured and effective identity mismatch. |
| 10 | Compare observations and independent expectations for every claimed platform. | Record positive, contrary and indeterminate evidence. |
| 11 | Run V01–V04 and I01–I08 in the integrated candidate. | No hidden skips, regression or fixture contamination. |
| 12 | Apply US6 documentation, JUnit and package checks to the final library. | Eligible for [301 acceptance](../acceptance.md#301-acceptance). |

## Decisions and independent checks

- **Process and file observations.** Establish known expected values from controlled fixture setup and actual access under that identity. Missing numeric IDs remain unknown where supported. Test each operation separately. If one property is unavailable, preserve that fact or return an explicit failure. Never silently compute another account's access.
- **Certificates.** Prefer `X509Chain` when its ownership and disposal support the proposed `GetChainAsync` operation. Confirm the selected return type and policy representation before coding. Verify the presenting endpoint against the issued certificate and independently set expected names, validity and trust state. Keep the clock controllable. Test a transport error separately from an observed certificate error.
- **Container client.** Check the chosen client's actual data for configured user, host restrictions, namespace options and image identity. Distinguish an absent mount list from a failed inspection. Compare with the independently specified disposable fixture and actual runtime observations. Avoid testing two translations of the same mistaken field.
- **Health.** Establish how the chosen state types express unconfigured health, no prior check and stopped or transitioning containers. Test actual transitions. A method's existence or a configured probe cannot establish runtime health.
- **Identity.** Obtain independent confirmation of the effective container process identity in the relevant context. Show that a mismatch remains visible when the configured identity can still be read. If it cannot be established, report that limitation.
- **Scope.** Record the actual tested platform combinations and unresolved limitations. Keep real-boundary evidence separate from isolated parser or client-double tests. Never imply cross-platform support based on compilation alone.

## Parallel work and dependencies

After step 4, process, file, certificate and Docker suites may use disjoint paths in parallel. The file worker uses the agreed identity contract. Prove its real-context result again after identity integration. Keep one owner for shared package settings and the container inspector. US5 requires US1 and US4. Steps 10–12 follow the combined change.

## Constitution check

At entry and after integration, check the [constitution](../../.specify/memory/constitution.md) and [local rules](constitution-part.md). Verify the single-package boundary, disposal, independent expected data, honest unknowns, bounded asynchronous behaviour, domain-independent API, real-runtime tests and preserved 300 behaviour. Record technical decisions and evidence in `handoff-301.md`.
