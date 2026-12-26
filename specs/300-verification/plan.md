# 300-verification · Implementation plan

26 December 2026 · [Specification](spec.md) · [Tasks](tasks.md) · [Local constitution](constitution-part.md)

## Technical context

Create a C# class library and one xUnit project targeting `net10.0`. Use Shouldly, Microsoft.NET.Test.Sdk, a compatible JUnit reporter, DocFX, and simulated time for deterministic clock tests. Use NSubstitute for collaborators only where needed. Reuse .NET collections, text and binary operations and certificate APIs. There is no application host, persistent store, queue, HTTP service or deployment runtime to provision.

## Planned repository structure

| Path | Ownership |
| --- | --- |
| `CyberAus.Assurance.slnx` and `Directory.Build.props` | Solution and common build settings for exactly the two agreed projects. |
| `src/CyberAus.Assurance/CyberAus.Assurance.csproj` | Public library, XML output and MIT NuGet packaging. |
| `src/CyberAus.Assurance/Verification/` | Canary, coverage types and the conditional waiting helper only if required. |
| `src/CyberAus.Assurance/Certificates/CertificateFixture.cs` | Isolated test authority and certificates. |
| `tests/CyberAus.Assurance.Tests/CyberAus.Assurance.Tests.csproj` | Test dependencies, library reference, XML documentation and result reporting. |
| `tests/CyberAus.Assurance.Tests/Verification/` and `Certificates/` under the same test project | Verification and certificate cases respectively. |
| `docs/` | DocFX configuration, generated test reference and consumer guidance. |

Use the repository's CI configuration. Configure generation locally and in CI from the same project settings. Check package contents and evidence from a fresh build. The independent consumer lives in a temporary directory outside the solution.

## Implementation sequence

Follow the [12 design steps](../../design/Assurance-design.md#300-verification). Each test task must demonstrate the relevant failure. Avoid a general-purpose service abstraction for a pure comparison or marker.

| Step | Technical approach | Verification point |
| --- | --- | --- |
| 1 | Create the solution and both projects. Keep the reference direction from tests to production. | Restore, build and verify discovery with an actual test from the planned suite. |
| 2 | Configure XML documentation on both projects, missing-public-documentation diagnostics, test logging, DocFX metadata, NuGet and CI result publication. | Verify generated artifacts. A compiler warning policy alone cannot verify documentation content. |
| 3 | Record the public method shapes, validation and disposal semantics before implementing behaviour. | Confirm the [contract tables](spec.md#verification-methods) and resolve decisions below. |
| 4 | Write test-first data cases for Canary and coverage observations. | Check immutability, equality where defined, validation and any actual serialisation boundary. |
| 5 | Implement US1 using synthetic values and explicit text and byte comparisons. | V01, including a positive processing control independent of marker absence. |
| 6 | Implement the US2 comparison data object and establish the completeness truth table. | Expected difference collections remain visible independently. |
| 7 | Implement the US2 comparison algorithm with consistent default and caller-supplied equality. | V02, including an equal-count substitution and composite keys. |
| 8 | Evaluate existing waiting capability against US3. Implement only demonstrated gaps. | V03, including observer errors and the actual satisfying observation. |
| 9 | Implement US4 with disposable .NET certificate material. | V04, verified independently before 301. |
| 10 | Generate the developer and test reference from XML documentation. | Verify the rendered class, method, parameters and rationale for representative cases and check completeness across all public tests. |
| 11 | Produce both result forms and compare representative cases. | Preserve diagnostic and case attribution for US5. |
| 12 | Pack validated outputs and restore the exact package in a temporary consumer. | Verify the first package and hand off to 301. |

## Decisions and independent checks

**Coverage.** Before finalising `IsComplete`, specify the expected value for matches, substitutions, both inputs empty, one side empty and repeated identities on each side. Document how duplicates are represented. The library reports differences. Product coverage decisions remain with the caller. Derive expected differences from explicit fixture data, never by calling the production comparer.

**Waiting.** Measure an existing facility against both signatures' required behaviours. Check immediate completion, the first satisfying observation, bounded time, cancellation, propagation and safe diagnostics. If adequate, record how callers use it and retain the behavioural tests. Otherwise add only the required `Condition` surface. A transient observation must not be fetched a second time before returning.

**Certificate lifetime.** Use `CertificateRequest` and `X509Certificate2`. Establish subject, issuer, usages, hostname and dates independently. Avoid dependence on undeclared shared trust state. Document fixture-owned and caller-owned resources. Include exceptional cleanup. Future-dated test material may be generated directly by .NET without expanding the public fixture.

**Documentation and reporting.** Configure the chosen xUnit runner and compatible reporter after checking the project settings. Exercise unsuccessful reporting cases in an isolated invocation and retain the observed unsuccessful exit. The ordinary suite must not acquire a permanent deliberate failure. Inspect the selected reporter's actual trait preservation. Keep raw sensitive material outside published output.

## Parallel work and dependencies

After steps 1–4, US1, US2, US3 and US4 can proceed independently. The US2 data object precedes the comparison algorithm. One owner coordinates project files and common settings. US5 verifies the combined candidate. Complete the [300 acceptance checks](../acceptance.md#300-acceptance) before starting 301.

## Constitution check

Check before coding and again before packing. Keep the namespace and project names aligned, a single library, .NET 10 and no product or test-framework references in production. Require the red and green evidence, applicable real-resource checks, meaningful documentation and sanitised results in the [constitution](../../.specify/memory/constitution.md). Review the [local rules](constitution-part.md) against each story. An unresolved behaviour stays open in `handoff-300.md`.
