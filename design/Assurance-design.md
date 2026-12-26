# CyberAus Assurance design document

**CyberAus Working Group · MIT licence · C# · .NET 10**

Assurance is a reusable .NET library for writing fast, readable and reliable infrastructure tests. It gives test authors a consistent way to observe a running system, prepare controlled test conditions and compare expected and observed evidence.

**Delivery** — One production assembly, one xUnit test project and one NuGet package. Two features deliver the library in order, `300-verification` followed by `301-inspection`.

## Contents

- [Problem and intent](#problem-and-intent)
- [Solution and scope](#solution-and-scope)
- [Functional requirements](#functional-requirements)
- [Object model](#object-model)
- [Runtime requirements](#runtime-requirements)
- [Test requirements](#test-requirements)
- [Feature Decomposition](#feature-decomposition)
- [Implementation order](#implementation-order)
- [Completion criteria](#completion-criteria)

## Problem and intent

OpenWAF's Python test suites repeat work such as creating certificates, checking container settings, waiting for readiness and comparing evidence. Each implementation has to interpret what it observes. A mistake in that interpretation can give a passing result even when the required behaviour has never been exercised.

For example, a test that checks whether a readiness helper exists establishes only that the helper is present. To verify readiness under failure, the test must establish the failure condition and observe how the running service responds. Likewise, a container's configured user and the identity of its running process answer different questions.

The intention is to phase out Python and make it easy for a developer to write a short C# test that expresses the product requirement directly. The more difficult work of obtaining a dependable observation should be implemented once and verified independently.

### Goals

- Keep an ordinary test small enough to read the requirement, observation and expected outcome together.
- Make common checks quick to write and quick to execute.
- Distinguish a confirmed condition, a confirmed contrary condition and an inability to verify the condition.
- Let OpenWAF, Goat, Trex and other .NET projects reuse the same verification methods without inheriting another product's policies.
- Keep the library independent of individual security standards and reporting formats.
- Minimise custom code by using established .NET and test tooling.

## Solution and scope

Assurance supplies observations and fixtures. The consuming test decides what the product requires. For example, a gateway test can inspect the actual process identity and assert the required outcome with Shouldly.

```csharp
var identity = await containers.GetEffectiveUserAsync("gateway");

identity.UserId.HasValue.ShouldBeTrue(
    "The gateway process identity must be established before assessing its privileges.");

identity.UserId.ShouldNotBe(
    (uint?)0,
    "The gateway must run under a non-root identity.");
```

The first assertion matters. An unknown user ID supplies no evidence that the process is unprivileged. The example shows the body of a consuming test. Its XML documentation and requirement traits belong on the test method.

### Responsibility boundaries

| Responsibility | Owner |
| --- | --- |
| Obtain trustworthy observations, compare coverage, prepare certificate fixtures and generate synthetic markers | CyberAus.Assurance |
| Define the applicable requirement, choose the system under test and decide the expected result | Consuming project |
| Discover, organise and execute tests, including parameterised cases and shared fixtures | xUnit |
| Assert the expected behaviour and provide failure diagnostics | Shouldly |
| Manage disposable containers and other test dependencies | Testcontainers and the consuming test fixtures |
| Publish the XML comments as readable test documentation | DocFX |
| Produce interoperable JUnit XML | Compatible test runner or logger |
| Convert results to HDF, reconcile security standards and produce assessment reports | Trex and the applicable external tooling |

### Reuse before implementation

| Capability | Existing mechanism | Work for Assurance |
| --- | --- | --- |
| Container inspection | Existing Docker client | Interpret reported settings consistently and verify configured and effective state separately. |
| File and process inspection | `System.IO` and `System.Diagnostics.Process` | Establish ownership, identity and effective access in the relevant context. |
| Certificates | `CertificateRequest`, `X509Certificate2`, `X509Chain` and .NET TLS facilities | Create disposable test certificates and return useful observations from certificate checks. |
| Coverage | Generic collections, LINQ and equality comparers | Identify missing, unexpected and duplicate observations in a single comparison. |
| Disclosure checks | Text and byte operations | Create a unique marker and check supplied content for its presence. |
| Waiting | Existing waiting facilities, `TimeProvider` and `FakeTimeProvider` | Supply bounded waiting only where existing facilities do not meet the agreed contract. |
| HTTP, temporary directories, JSON and ordinary assertions | `HttpClient`, `Directory.CreateTempSubdirectory()`, `System.Text.Json` and Shouldly | Use directly in tests. |

### Deferred and excluded work

Image-layer inspection and platform-specific service management are deferred. The initial release also excludes a generic HTTP wrapper, bespoke log collection, general evidence evaluation, a custom assertion framework, a test runner, a Roslyn analyser, security framework mappings, HDF conversion and report generation.

The product repositories retain their own deployment policies, expected files, identity rules, gateway behaviour, recovery objectives and security control mappings. Replacing an appliance's Python tests is work in that appliance's repository.

## Functional requirements

| ID | Required behaviour | Feature |
| --- | --- | --- |
| FR01 | Create unique synthetic marker values and detect them in supplied text or bytes. | 300 |
| FR02 | Compare expected and observed collections and expose missing, unexpected and duplicate entries using the applicable equality semantics. | 300 |
| FR03 | Support bounded observation of an expected state with cancellation and useful timeout diagnostics. | 300 |
| FR04 | Establish disposable certificate authorities and client, server and expired certificate fixtures. | 300 |
| FR05 | Inspect a process identity and distinguish known identity information from unavailable information. | 301 |
| FR06 | Observe file permissions, ownership and effective access in the relevant identity and filesystem context. | 301 |
| FR07 | Obtain and evaluate certificate identity, hostname, trust, chain and validity information. | 301 |
| FR08 | Inspect container identity, runtime state, security settings, mounts and health. | 301 |
| FR09 | Verify the effective container process identity separately from configured user information. | 301 |
| FR10 | Publish XML documentation, generate JUnit output and verify the NuGet package from an independent consumer. | 300 and 301 |

## Object model

### Contract conventions

Use noun-based class names and verb-phrase methods. Prefer immutable observation records and existing .NET types. Introduce inspector interfaces only where required. The method tables give the C# parameter names, types and return types. A dash indicates no parameters.

Every method ending in `Async` takes an additional final parameter, `CancellationToken cancellationToken = default`. Where a method exposes an explicit `timeout`, the timeout bounds the wait. Cancellation, dependency failure and expiry of the wait must remain distinguishable.

A nullable property allows an individual value to be unknown. If an inspector cannot establish a required non-nullable value, report the failure explicitly. Do not manufacture a reassuring default, an empty collection or a successful observation. Concrete exception types were not specified.

### 300 · Verification classes

| Class | Purpose |
| --- | --- |
| `Canary` | Create a unique synthetic marker and recognise its presence in supplied content. |
| `CoverageComparison<T>` | Describe expected and observed collections and their differences. |
| `CoverageComparer` | Perform the comparison using the supplied identity semantics. |
| `Condition` | Provide the bounded wait contract if an existing facility is insufficient. |
| `CertificateFixture` | Create and dispose of certificate material for isolated tests. |

#### Verification methods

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

#### Verification data properties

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

#### Interpretation

- **Canary.** Presence testing operates on supplied content. The consuming test must establish that the marked record was processed and collection succeeded before asserting that its absence demonstrates protection.
- **Coverage.** The caller chooses what identifies an item. A requirement identifier alone may be insufficient if the same requirement applies to multiple assets, profiles or responsible parties. Assert each relevant difference explicitly. An empty expected set by itself establishes no assessment coverage.
- **Condition.** Wait for a state that is expected to change. Return the satisfying observation from the generic overload. Propagate observation exceptions and include a safe description of the last observed state on timeout. Do not repeatedly execute a failing security assertion until it passes.
- **CertificateFixture.** Implement `IDisposable`. Document ownership and cleanup of the fixture and the certificates it returns. Use existing .NET facilities for controlled validity periods, including future-dated test cases.

### 301 · Inspection classes

| Class | Purpose |
| --- | --- |
| `ProcessInspector` | Establish the identity of a specified running process. |
| `FileInspector` | Inspect permissions, ownership and effective access to a specified path. |
| `CertificateInspector` | Retrieve and evaluate certificates for a specified endpoint. |
| `ContainerInspector` | Observe Docker container state, configuration, security, health, mounts and effective identity. |

#### Inspection methods

| Class | Method | Parameters | Return type | Test |
| --- | --- | --- | --- | --- |
| `ProcessInspector` | `GetIdentity` | `int processId` | `ProcessIdentity` | I01 |
| `FileInspector` | `GetPermissions` | `string path` | `FilePermissions` | I02 |
| `FileInspector` | `GetOwnership` | `string path` | `FileOwnership` | I02 |
| `FileInspector` | `GetEffectiveAccess` | `string path` | `FileAccessObservation` | I02 |
| `CertificateInspector` | `GetCertificateAsync` | `Uri endpoint` | `Task<X509Certificate2>` | I03 |
| `CertificateInspector` | `GetChainAsync` | `Uri endpoint` | `Task<CertificateChain>` | I03 |
| `CertificateInspector` | `ValidateAsync` | `Uri endpoint`, `CertificatePolicy policy` | `Task<CertificateValidation>` | I03 |
| `CertificateInspector` | `GetRemainingLifetime` | `X509Certificate2 certificate` | `TimeSpan` | I03 |
| `CertificateInspector` | `MatchesHostname` | `X509Certificate2 certificate`, `string hostname` | `bool` | I03 |
| `ContainerInspector` | `GetContainerAsync` | `string nameOrId` | `Task<ContainerInformation>` | I04 |
| `ContainerInspector` | `GetSecurityAsync` | `string containerId` | `Task<ContainerSecurity>` | I05 |
| `ContainerInspector` | `GetEffectiveUserAsync` | `string containerId` | `Task<ProcessIdentity>` | I06 |
| `ContainerInspector` | `GetHealthAsync` | `string containerId` | `Task<ContainerHealth>` | I07 |
| `ContainerInspector` | `GetMountsAsync` | `string containerId` | `Task<IReadOnlyList<ContainerMount>>` | I08 |
| `ContainerInspector` | `WaitForHealthAsync` | `string containerId`, `TimeSpan timeout` | `Task<ContainerHealth>` | I07 |

The proposed `GetChainAsync` signature uses `CertificateChain` as the return-type name. Prefer the existing `X509Chain` where its lifetime and disposal semantics are suitable. The chain representation, the members of `CertificatePolicy` and the concrete state types are open contract details. Resolve them before freezing the public API. The certificate policy fields and exact state values remain unspecified.

#### Process and file data properties

| Class | Property | Type | Purpose |
| --- | --- | --- | --- |
| `ProcessIdentity` | `Name` | `string?` | Observed account name. |
| `ProcessIdentity` | `UserId` | `uint?` | Effective numeric user ID when available. |
| `ProcessIdentity` | `GroupId` | `uint?` | Numeric group ID when available. |
| `ProcessIdentity` | `Groups` | `IReadOnlyList<string>` | Observed group memberships. |
| `ProcessIdentity` | `IsElevated` | `bool?` | Elevated, unprivileged or unknown. |
| `FilePermissions` | `Path` | `string` | Inspected path. |
| `FilePermissions` | `UnixMode` | `UnixFileMode?` | Unix permission bits where applicable. |
| `FilePermissions` | `IsReadOnly` | `bool` | Read-only attribute of the inspected object. |
| `FilePermissions` | `IsSymbolicLink` | `bool` | Whether the path is a symbolic link. |
| `FileOwnership` | `Owner` | `string` | Owner name. |
| `FileOwnership` | `Group` | `string?` | Group name where available. |
| `FileOwnership` | `UserId` | `uint?` | Numeric owner identifier where available. |
| `FileOwnership` | `GroupId` | `uint?` | Numeric group identifier where available. |
| `FileAccessObservation` | `Path` | `string` | Path whose effective access was checked. |
| `FileAccessObservation` | `Identity` | `ProcessIdentity` | Identity under which access was established. |
| `FileAccessObservation` | `CanRead` | `bool?` | Read access allowed, denied or unknown. |
| `FileAccessObservation` | `CanWrite` | `bool?` | Write access allowed, denied or unknown. |
| `FileAccessObservation` | `CanExecute` | `bool?` | Execute access allowed, denied or unknown. |

A path-only call to `GetEffectiveAccess` must use the actual inspection context. A check made under the test runner's identity cannot establish another identity's access. For a container-specific claim, the observation must reflect the relevant identity and mount context.

#### Certificate data properties

| Class | Property | Type | Purpose |
| --- | --- | --- | --- |
| `CertificateValidation` | `IsTrusted` | `bool` | Trust result under the supplied policy. |
| `CertificateValidation` | `IsExpired` | `bool` | Whether the certificate has expired. |
| `CertificateValidation` | `IsNotYetValid` | `bool` | Whether the validity period is still in the future. |
| `CertificateValidation` | `MatchesHostname` | `bool` | Hostname verification result. |
| `CertificateValidation` | `Errors` | `SslPolicyErrors` | TLS policy errors observed during validation. |
| `CertificateValidation` | `ChainStatus` | `IReadOnlyList<X509ChainStatus>` | Individual chain validation observations. |

#### Container data properties

| Class | Property | Type | Purpose |
| --- | --- | --- | --- |
| `ContainerInformation` | `Id` | `string` | Docker container identifier. |
| `ContainerInformation` | `Name` | `string` | Container name. |
| `ContainerInformation` | `Image` | `string` | Configured image reference. |
| `ContainerInformation` | `ImageId` | `string` | Actual image identity. |
| `ContainerInformation` | `ConfiguredUser` | `string?` | Configured execution identity. |
| `ContainerInformation` | `State` | `ContainerState` | Observed lifecycle state. |
| `ContainerInformation` | `CreatedAt` | `DateTimeOffset` | Creation timestamp. |
| `ContainerInformation` | `StartedAt` | `DateTimeOffset?` | Most recent start time where available. |
| `ContainerInformation` | `RestartCount` | `int` | Recorded number of restarts. |
| `ContainerSecurity` | `IsPrivileged` | `bool` | Privileged execution setting. |
| `ContainerSecurity` | `HasReadOnlyRootFilesystem` | `bool` | Root filesystem write restriction. |
| `ContainerSecurity` | `PreventsPrivilegeEscalation` | `bool` | Observed no-new-privileges setting. |
| `ContainerSecurity` | `AddedCapabilities` | `IReadOnlyList<string>` | Explicit capability additions. |
| `ContainerSecurity` | `DroppedCapabilities` | `IReadOnlyList<string>` | Explicit capability removals. |
| `ContainerSecurity` | `SecurityOptions` | `IReadOnlyList<string>` | Applied security options. |
| `ContainerSecurity` | `UsesHostNetwork` | `bool` | Whether the host network namespace is shared. |
| `ContainerSecurity` | `UsesHostProcessNamespace` | `bool` | Whether the host process namespace is shared. |
| `ContainerMount` | `Source` | `string` | Mount source. |
| `ContainerMount` | `Destination` | `string` | Destination inside the container. |
| `ContainerMount` | `Type` | `string` | Mount type. |
| `ContainerMount` | `IsReadOnly` | `bool` | Whether the mount is read-only. |
| `ContainerHealth` | `Status` | `HealthStatus` | Current health state. |
| `ContainerHealth` | `ConsecutiveFailures` | `int` | Consecutive failed health checks. |
| `ContainerHealth` | `LastCheckedAt` | `DateTimeOffset?` | Most recent check time where available. |
| `ContainerHealth` | `IsConfigured` | `bool` | Whether a health check is configured. |

`GetContainerAsync` reports the configured user. `GetEffectiveUserAsync` establishes the runtime identity. A valid result from the first method cannot replace a missing result from the second.

### Earlier API candidates

The following signatures came up during object modelling but were absent from the final two-feature class list. They are included for reference only. They create no implementation tasks or new public types in this release.

| Class | Method | Parameters | Proposed return type |
| --- | --- | --- | --- |
| `ContainerInspector` | `GetNetworksAsync` | `string containerId` | `Task<IReadOnlyList<ContainerNetwork>>` |
| `ContainerInspector` | `GetPublishedPortsAsync` | `string containerId` | `Task<IReadOnlyList<PortBinding>>` |
| `ContainerInspector` | `GetProcessesAsync` | `string containerId` | `Task<IReadOnlyList<ProcessInformation>>` |
| `ProcessInspector` | `GetInformation` | `int processId` | `ProcessInformation` |
| `FileInspector` | `CompareAsync` | `string expected`, `string actual` | `Task<FileComparison>` |
| `CanaryInspector` | `Inspect` | `Canary canary`, `IEnumerable<ObservationSource> sources` | `CanaryObservation` |

## Runtime requirements

| Area | Requirement |
| --- | --- |
| Platform | Target `net10.0`. Document and verify the platforms actually supported by each inspector. |
| Distribution | Package `CyberAus.Assurance` as a single NuGet package. Keep test execution, documentation generation and reporting in their respective tools. |
| Language | Implement the library and its tests in C#. The verification methods must not require Python. |
| Execution | Keep observations independent of test order. Use bounded asynchronous operations, honour cancellation and avoid hidden retries. |
| Resources | Dispose of temporary certificates, containers and other fixture resources. Share expensive fixtures only where test state remains isolated. |
| Time | Use `TimeProvider` for time-dependent behaviour and simulated time for deterministic boundaries. Reserve elapsed-time integration tests for real runtime behaviour. |
| Performance | Avoid rebuilding an image for each test. Reuse immutable image observations only against the exact image identity. Refresh mutable observations after changes. |
| Diagnostics | Identify the failed operation and relevant condition without disclosing secrets. Avoid exposing sensitive actual or expected values through automatic assertion diagnostics. |
| Dependencies | Keep the library independent of OpenWAF, Goat, Trex, MITRE HDF and individual standards. Keep xUnit and Shouldly in the test project. |

## Test requirements

### Test-driven development

Apply the following cycle to each behaviour in both features.

1. Describe the observable requirement, its rationale and the conditions for success.
2. Establish a controlled fixture whose expected state is known independently of the method being tested.
3. Write the xUnit test and its XML documentation, traits and Shouldly assertions.
4. Run the test and confirm that it fails for the intended reason.
5. Implement the minimum behaviour required to satisfy the test.
6. Run the test again and confirm the expected outcome.
7. Verify the result independently against the known fixture or actual platform.
8. Refactor, rerun the regression suite and review the implementation and tests.
9. Retain the execution results and inspect the generated documentation.

For existing behaviour, demonstrate that a representative incorrect condition is detected. Preserve the test as a regression case. Do not count the presence of a method, a successful process exit or a mock response as proof of effective runtime behaviour.

### Reliability of observations

For each applicable verification method establish three cases.

| Case | Example for an effective identity check | Required interpretation |
| --- | --- | --- |
| Confirmed condition | The process runs under a known unprivileged identity. | Return the observed identity. |
| Contrary condition | The process runs as root. | Return the observed root identity so the consuming assertion can fail. |
| Indeterminate condition | The process is absent, inaccessible or its runtime cannot be queried. | Report unavailable information or the inspection failure. Never infer an unprivileged identity. |

Cover invalid input, boundary values, missing resources, denied access, unavailable dependencies, timeout and cancellation where applicable. For data objects, test construction, validation, equality, immutability and applicable serialisation behaviour. Verify that diagnostics remain useful and safe.

Use NSubstitute to isolate collaborators. Verify behaviour that depends on a process, filesystem, certificate exchange or Docker runtime against the actual dependency in a controlled environment.

### 300-verification test matrix

| Test | Capability | Required cases and evidence |
| --- | --- | --- |
| V01 | Canary | Unique markers, supplied prefix, presence, absence, multiple occurrences, empty content and binary content. Use a known processed record as a positive control for an end-to-end disclosure check. |
| V02 | Coverage | Exact match, missing items, unexpected items, duplicates, empty inputs, custom equality and composite identifiers. Check individual difference collections as well as completeness. Establish the expected handling of empty and duplicate input before fixing `IsComplete` semantics. |
| V03 | Conditional waiting | Immediate success, eventual success, exact returned observation, timeout, safe last-state diagnostics, cancellation, exception propagation and simulated time. Confirm a failing observation is not silently retried as a successful check. |
| V04 | Certificate fixture | Authority creation, intended client and server usage, valid, expired, future-dated, untrusted and hostname-mismatched cases. Verify controlled validity periods and disposal independently. |

### 301-inspection test matrix

| Test | Capability | Required cases and evidence |
| --- | --- | --- |
| I01 | Process identity | Known identity, elevated and unprivileged execution, missing process and inaccessible process. Compare with the identity established by the fixture. |
| I02 | Files and permissions | Known owner and group, readable, writable, executable, read-only, symbolic link, missing path and inaccessible path. Compare effective access with controlled operations under the relevant identity. |
| I03 | Certificates | Known endpoint certificate, valid chain, untrusted issuer, incomplete chain, expired and future-dated certificates, matching and mismatched hostnames and remaining lifetime at validity boundaries. Check retrieval separately from validation. |
| I04 | Container information | Locate the known container by name and ID. Compare configured image, actual image identity, state, user and lifecycle information to independently established fixture data. Include a missing container and unavailable runtime. |
| I05 | Container security | Privileged and unprivileged configurations, read-only and writable root filesystems, capability additions and removals, security options and host namespace settings. Compare observations with known configurations. |
| I06 | Effective container identity | Known root and non-root processes, different configured and effective identities and an unavailable identity. Verify that a configuration value cannot be returned as proof of the effective identity. |
| I07 | Container health | Healthy, unhealthy, starting, stopped and no health check. Exercise a real transition, timeout and cancellation. Verify state and last check details rather than only the presence of a probe. |
| I08 | Container mounts | Read-only and writable mounts, expected and unexpected mounts and a missing expected mount. Distinguish an observed empty list from a failed inspection. |

### Test organisation and documentation

- Organise tests by capability. Use descriptive noun-based class names and verb-phrase method names.
- Use Arrange, Act, Assert. Verify one logical behaviour per test. Use xUnit theories and typed data for variations of the same behaviour.
- Document every test class and method with XML comments suitable for DocFX. Explain what is verified, why the test exists, the originating requirement or security guidance, the verification method, expected result, failure impact and applicable remediation. Document parameters, return values and authoritative references where relevant.
- Use stable xUnit traits for `Requirement`, `Category` and `TestType`. Add `Component`, `Profile` and `Platform` where applicable. Assurance tests can reference library correctness requirements. Appliance tests carry the applicable product requirements and external guidance.
- Every security assertion must have a meaningful Shouldly message describing the required outcome and its significance. Do not repeat the expected and actual values or include sensitive content.
- Generate XML documentation and inspect the published DocFX reference. Verify that test classes, methods and parameterised cases are represented appropriately.
- Retain native execution results and produce JUnit XML. Verify that passed, failed, skipped and parameterised cases remain distinguishable. Preserve native metadata where the selected JUnit reporter omits traits. Keep conversion to HDF outside the library.

### Speed and isolation

Run independent in-memory tests in parallel. Share expensive setup through xUnit fixtures when doing so cannot change another test's observations. Use isolated disposable environments for state-changing cases. Wait for observable conditions instead of sleeping for a fixed period. A wait belongs around a genuine transition, never around an assertion whose failure should be recorded.

## Feature Decomposition

| Feature | Scope | Depends on | Completion gate |
| --- | --- | --- | --- |
| **300-verification** | Solution, projects, CI, verification primitives, certificate fixtures, XML documentation, DocFX, JUnit output and initial NuGet packaging. | No earlier feature. | V01–V04 demonstrated. Documentation and test output verified. An independent test project consumes the package. |
| **301-inspection** | Process, file, certificate and container observations, effective identity verification and final integration testing. | Accepted 300-verification. | I01–I08 demonstrated against controlled conditions. Supported platforms, published documentation and the final package are verified. |

Both features contribute to the same library and test project. Documentation, packaging and distribution are part of their completion gates.

## Implementation order

The order below describes dependencies. Within every capability, run the failing test before implementing the behaviour it verifies.

### 300-verification

| Step | Deliverable | Verification or dependency |
| --- | --- | --- |
| 1 | Create `CyberAus.Assurance.slnx`, the library and its xUnit test project. | Verify the solution builds and the test runner discovers tests. |
| 2 | Configure dependencies, XML documentation, DocFX, JUnit output, package settings and the initial CI workflow. | Verify the build produces the expected outputs. |
| 3 | Describe public contracts and data objects. | Identify inputs, expected observations and failure behaviour before implementation. |
| 4 | Establish the data object tests for the following capabilities. | Cover construction, validation, equality, immutability and applicable serialisation. Run each test before implementing the corresponding object. |
| 5 | Implement `Canary` using V01. | Independent of coverage and certificate work. |
| 6 | Implement `CoverageComparison<T>` using V02. | Establish the difference collections and completeness semantics. |
| 7 | Implement `CoverageComparer` using V02. | Depends on step 6. |
| 8 | Verify bounded waiting using V03. | Reuse existing facilities where adequate. Implement `Condition` only for a demonstrated gap. |
| 9 | Implement `CertificateFixture` using V04. | Independent of marker and coverage work. |
| 10 | Generate and inspect the test reference. | Verify the XML comments render in DocFX. |
| 11 | Verify native and JUnit test output. | Check outcomes, case identity and available trait metadata. |
| 12 | Build and consume the initial NuGet package. | Resolve dependencies, compile and run representative tests from an independent consumer. |

**Parallel development.** After steps 1–4, run the canary, coverage, waiting and certificate work independently. Keep steps 6 and 7 sequential. Combine the results before steps 10–12.

### 301-inspection

| Step | Deliverable | Verification or dependency |
| --- | --- | --- |
| 1 | Define the observation contracts. | Settle the chain representation, ownership, certificate policy and state types before dependent code. |
| 2 | Test and implement the observation data objects. | Cover nullable values, validation, equality and applicable serialisation. |
| 3 | Define inspector interfaces where required. | Establish dependencies and distinguish runtime failure from a contrary observation. |
| 4 | Establish controlled integration fixtures. | Confirm the expected states independently of the inspectors. |
| 5 | Implement process identity inspection. | I01. |
| 6 | Implement filesystem inspection. | I02. Use the agreed identity contract. |
| 7 | Implement certificate inspection. | I03. Reuse the verified 300 certificate fixtures. |
| 8 | Implement container configuration, state, health and mount inspection. | I04, I05, I07 and I08. |
| 9 | Implement effective container identity verification. | I06. Depends on steps 5 and 8. |
| 10 | Compare the observations with actual runtime conditions. | Confirm positive, contrary and indeterminate outcomes on supported platforms. |
| 11 | Run the combined integration and regression suites. | Repeat V01–V04 and I01–I08 against the assembled implementation. |
| 12 | Verify the final documentation and NuGet package. | Consume the packaged assembly independently and confirm the published API and documented platform coverage. |

**Parallel development.** After steps 1–4, process, filesystem, certificate and container inspection may proceed in parallel against the agreed contracts. Combine process and container work before step 9. Complete steps 10–12 on the integrated result.

### Repository layout

| Path | Purpose |
| --- | --- |
| `CyberAus.Assurance.slnx` | Solution containing the production and test projects. |
| `Directory.Build.props` | Shared build settings. |
| `src/CyberAus.Assurance/` | Single production library with verification, certificate, process, file and container capabilities. |
| `tests/CyberAus.Assurance.Tests/` | xUnit, Shouldly, fixtures and integration verification. |
| `design/Assurance-design.md` | Product and feature design. |
| `specs/300-verification/` | Verification feature specifications. |
| `specs/301-inspection/` | Inspection feature specifications. |
| `docs/` | Project and generated reference documentation. |
| `.specify/memory/constitution.md` | Repository constitution. |
| `AGENTS.md` and `status.md` | Agent instructions and implementation progress. |
| `LICENSE` | MIT licence. |

## Completion criteria

- [ ] Both feature gates are satisfied using recorded, repeatable tests.
- [ ] Each inspector demonstrates the expected condition, the contrary condition and inability to establish the result.
- [ ] Configuration and effective runtime behaviour are verified separately wherever they can differ.
- [ ] No unavailable observation is reported as a confirmed secure condition.
- [ ] Test documentation explains the originating requirement and is visible in the generated DocFX reference.
- [ ] Native and JUnit execution results agree for the representative cases. Missing metadata is accounted for.
- [ ] A separate .NET 10 consumer installs the NuGet package and runs representative tests without referencing the library's source project.
- [ ] Supported platforms and limitations are documented. The library requires no Python, appliance-specific dependency, security framework or HDF integration.
