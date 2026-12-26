# 300-verification · Verification primitives and fixtures

**Feature specification · 26 December 2026 · Planned**

[Design](../../design/Assurance-design.md) · [Feature constitution](constitution-part.md) · [Plan](plan.md) · [Tasks](tasks.md) · [Checklist](checklist.md)

## Purpose

A .NET test author should be able to create a synthetic disclosure marker, compare evidence sets, wait for a real state change and prepare certificate material without rebuilding these mechanisms for each appliance. This feature also establishes the solution, CI, documentation, JUnit output and first NuGet consumer check.

The initial feature has no dependency on 301. It must work without application services, external standards, a running appliance or HDF. It does not collect product logs, determine compliance, implement certificate inspection or prescribe appliance policy.

## User scenarios

### US1 · Detect a synthetic marker · P1

A test author needs to recognise a marker in text and binary observations. This is the basis of a disclosure test. Verify it independently with controlled content containing the marker and an equivalent clean sample.

1. **Given** two independently created markers with the same prefix, **when** their identities and values are compared, **then** they remain distinguishable and preserve the prefix.
2. **Given** text or bytes containing the marker once or repeatedly, **when** checked, **then** presence is reported. Empty or unrelated content reports absence.
3. **Given** a missing processing confirmation or failed collection, **when** the consumer checks for disclosure, **then** a negative search alone cannot produce a passing conclusion.

### US2 · Reconcile coverage · P1

A developer needs to see exactly which entries are missing, unexpected or duplicated. A count by itself cannot identify a substitution. Verify the comparison with independently specified expected differences.

1. **Given** the same identities in both collections, **when** compared, **then** the difference collections are empty.
2. **Given** two equally sized collections containing different identities, **when** compared, **then** both the missing and unexpected entries are visible.
3. **Given** observations repeated under one identity or a caller-defined composite key, **when** compared, **then** the configured equality rule governs all differences and duplicates.
4. **Given** empty inputs, **when** compared, **then** the observed collections and differences match the documented comparison semantics. The comparison cannot certify an assessment.

### US3 · Wait for an observable transition · P1

A developer needs deterministic waiting without repeatedly executing a security assertion. Test with a controlled clock and observations that change at known points. The behaviour is required whether supplied by an existing facility or by the proposed helper.

1. **Given** a predicate already satisfied, **when** waiting begins, **then** the call completes without an arbitrary sleep.
2. **Given** a sequence that first satisfies the predicate on a particular observation, **when** the generic wait completes, **then** it returns that observation.
3. **Given** timeout, cancellation or an observer exception, **when** the operation ends, **then** each outcome remains distinguishable. A timeout provides safe last-state information.

### US4 · Prepare repeatable certificate conditions · P1

A test author needs disposable certificate material whose intended state is verified independently before certificate inspection begins. Verify the fixture with existing .NET certificate facilities.

1. **Given** an isolated test authority, **when** client and server certificates are created, **then** the expected identity, purpose and validity period can be established independently.
2. **Given** an expired certificate, future validity period, untrusted issuer or wrong hostname, **when** the fixture is checked, **then** the intended condition is demonstrable without using a 301 inspector.
3. **Given** completed or interrupted test setup, **when** disposal runs, **then** owned fixture resources are cleaned up without depending on a later test.

### US5 · Consume and document the package · P2

An independent .NET developer needs to install the tested package and read the test rationale. This is required before 301 starts. Verify the package from a separate temporary .NET 10 project, with no project reference to the source library.

1. **Given** a clean consumer, **when** it restores the candidate and executes representative tests, **then** the public methods are usable with the documented dependencies.
2. **Given** documented parameterised tests and controlled reporting examples, **when** documentation and results are produced, **then** test intent is readable, each case is identifiable and failures remain failures.

## Functional requirements

| ID | Required behaviour | Feature |
| --- | --- | --- |
| FR01 | Create unique synthetic marker values and detect them in supplied text or bytes. | 300 |
| FR02 | Compare expected and observed collections and expose missing, unexpected and duplicate entries using the applicable equality semantics. | 300 |
| FR03 | Support bounded observation of an expected state with cancellation and useful timeout diagnostics. | 300 |
| FR04 | Establish disposable certificate authorities and client, server and expired certificate fixtures. | 300 |
| FR10 | Publish XML documentation, generate JUnit output and verify the NuGet package from an independent consumer. | 300 and 301 |

## Classes and contracts

| Class | Purpose |
| --- | --- |
| `Canary` | Create a unique synthetic marker and recognise its presence in supplied content. |
| `CoverageComparison<T>` | Describe expected and observed collections and their differences. |
| `CoverageComparer` | Perform the comparison using the supplied identity semantics. |
| `Condition` | Provide the bounded wait contract if an existing facility is insufficient. |
| `CertificateFixture` | Create and dispose of certificate material for isolated tests. |

### Verification methods

| Class | Method | Parameters | Return type | Test |
| --- | --- | --- | --- | --- |
| `Canary` | `Create` | — | `Canary` | V01 |
| `Canary` | `Create` | `string prefix` | `Canary` | V01 |
| `Canary` | `IsPresentIn` | `string content` | `bool` | V01 |
| `Canary` | `IsPresentIn` | `ReadOnlyMemory<byte> content` | `bool` | V01 |
| `CoverageComparer` | `Compare<T>` | `IEnumerable<T> expected`, `IEnumerable<T> observed`, `IEqualityComparer<T>? comparer = null` | `CoverageComparison<T>` | V02 |
| `Condition` | `WaitAsync` | `Func<CancellationToken, Task<bool>> predicate`, `TimeSpan timeout`, `TimeSpan interval` | `Task` | V03 |
| `Condition` | `WaitAsync<T>` | `Func<CancellationToken, Task<T>> observe`, `Func<T, bool> predicate`, `TimeSpan timeout`, `TimeSpan interval` | `Task<T>` | V03 |
| `CertificateFixture` | `CreateAuthority` | `string name` | `X509Certificate2` | V04 |
| `CertificateFixture` | `CreateServerCertificate` | `string hostname`, `TimeSpan lifetime` | `X509Certificate2` | V04 |
| `CertificateFixture` | `CreateClientCertificate` | `string name`, `TimeSpan lifetime` | `X509Certificate2` | V04 |
| `CertificateFixture` | `CreateExpiredCertificate` | `string hostname` | `X509Certificate2` | V04 |
| `CertificateFixture` | `Dispose` | — | `void` | V04 |

### Verification data properties

| Class | Property | Type | Purpose |
| --- | --- | --- | --- |
| `Canary` | `Id` | `Guid` | Identity of the synthetic marker. |
| `Canary` | `Value` | `string` | Synthetic value supplied to the system under test. |
| `CoverageComparison<T>` | `Expected` | `IReadOnlyCollection<T>` | Items the test expected to observe. |
| `CoverageComparison<T>` | `Observed` | `IReadOnlyCollection<T>` | Items actually supplied for comparison. |
| `CoverageComparison<T>` | `Missing` | `IReadOnlyCollection<T>` | Expected items absent from the observations. |
| `CoverageComparison<T>` | `Unexpected` | `IReadOnlyCollection<T>` | Observed items outside the expected set. |
| `CoverageComparison<T>` | `Duplicates` | `IReadOnlyCollection<T>` | Repeated entries identified by the comparison. |
| `CoverageComparison<T>` | `IsComplete` | `bool` | Completeness of the comparison under the agreed collection semantics. |

### Interpretation

- **Canary.** Presence testing operates on supplied content. The consuming test must establish that the marked record was processed and collection succeeded before asserting that its absence demonstrates protection.
- **Coverage.** The caller chooses what identifies an item. A requirement identifier alone may be insufficient if the same requirement applies to multiple assets, profiles or responsible parties. Assert each relevant difference explicitly. An empty expected set by itself establishes no assessment coverage.
- **Condition.** Wait for a state that is expected to change. Return the satisfying observation from the generic overload. Propagate observation exceptions and include a safe description of the last observed state on timeout. Do not repeatedly execute a failing security assertion until it passes.
- **CertificateFixture.** Implement `IDisposable`. Document ownership and cleanup of the fixture and the certificates it returns. Use existing .NET facilities for controlled validity periods, including future-dated test cases.

Append `CancellationToken cancellationToken = default` to each asynchronous signature. Keep input and output types consistent with the design. The two wait signatures express the required behaviour if a helper is needed.

## Edge cases and decision boundaries

- **NEEDS CLARIFICATION · V02.** Settle `IsComplete` on empty and duplicate inputs, including how repeated entries are represented. Record the agreed truth table in the handoff and tests before making it public.
- **NEEDS CLARIFICATION · V03.** Demonstrate the existing waiting facility against the acceptance cases first. Implement only the missing behaviour.
- Document the byte representation used for canary tests and ownership of returned certificates. A future-dated fixture can use existing .NET facilities. No additional public creation method has been specified.

## Success criteria

| ID | Story | Observable outcome |
| --- | --- | --- |
| SC01 | US1 | Known marker and clean samples yield the correct results for both content types. The consumer example checks processing and collection. |
| SC02 | US2 | All differences agree with independent expectations for exact, substituted, duplicate, empty and composite-key examples. |
| SC03 | US3 | The satisfying value is returned once. The timeout, cancellation and dependency-failure cases remain distinct. |
| SC04 | US4 | Each planned certificate condition is demonstrated with independent evidence and resources are disposed. |
| SC05 | US5 | A separate consumer restores and uses the package. Published test documentation and native and JUnit outcomes have been verified. |
