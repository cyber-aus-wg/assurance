# 301-inspection · System and container inspection

**Feature specification · 26 December 2026 · Planned**

[Design](../../design/Assurance-design.md) · [Feature constitution](constitution-part.md) · [Plan](plan.md) · [Tasks](tasks.md) · [Checklist](checklist.md)

## Purpose and entry

A developer needs to verify the state of a real process, path, certificate or container in a short test. The library must preserve the difference between an observed state, its contrary and a failed inspection.

Start only after [300 acceptance](../acceptance.md#300-acceptance). Reuse its verified fixtures and waiting behaviour. Keep the existing solution and package. This feature excludes image-layer content inspection, service management, network enumeration, product policies and all [earlier API candidates](../../design/Assurance-design.md#earlier-api-candidates).

## User scenarios

### US1 · Establish process identity · P1

A test author needs evidence of the account under which a process is running. Use an isolated process with an independently established identity. Container identity verification depends on this work.

1. **Given** known elevated and unprivileged fixtures, **when** their identities are inspected, **then** available account, user, group and elevation information matches the known conditions.
2. **Given** an absent or inaccessible process, **when** queried, **then** the unavailable observation or dependency failure is explicit. A missing user ID cannot pass a non-root check.

### US2 · Verify effective file access · P1

An operator needs evidence of a specific identity's actual access. Compare an isolated file tree's known permissions and controlled file operations against the inspector.

1. **Given** known ownership and permissions, **when** inspecting files, **then** attributes, ownership, symbolic-link status and effective access are distinguishable.
2. **Given** a path accessible under one identity or mount and restricted under another, **when** inspected in each actual context, **then** the result names the relevant identity and reflects that context.
3. **Given** missing information, **when** access cannot be established, **then** the test cannot treat the result as a confirmed denial.

### US3 · Examine certificate identity, validity and trust · P1

A developer needs to inspect a known endpoint and distinguish retrieval from validation. Use the accepted 300 fixtures and independently verified endpoints.

1. **Given** an endpoint serving a known certificate, **when** inspected, **then** identity, hostname, chain and remaining lifetime agree with independent expectations.
2. **Given** a wrong hostname, untrusted or incomplete chain, expired or future-dated certificate, **when** evaluated, **then** the corresponding observations are available without conflating all conditions.
3. **Given** unavailable transport or cancelled retrieval, **when** no certificate is obtained, **then** no validation success can be inferred.

### US4 · Inspect container configuration and runtime state · P1

A developer needs to verify actual container settings, mounts and health without hand-parsing every inspection result. Exercise disposable containers with independently known configuration and state.

1. **Given** the same container name and identifier, **when** resolved independently, **then** both observations identify the same container and image.
2. **Given** contrasting security options and mount modes, **when** inspected, **then** the reported values agree with the controlled configurations.
3. **Given** a starting, healthy, unhealthy or stopped container or one without a health check, **when** observed, **then** the states remain distinguishable. A wait can complete, time out or be cancelled.
4. **Given** an unavailable runtime or absent container, **when** queried, **then** the result cannot masquerade as no mounts, a safe configuration or a healthy container.

### US5 · Verify effective container identity · P1

A developer needs to check who actually runs the workload. Verify a fixture where the configured user differs from the observed process identity.

1. **Given** known root and non-root processes, **when** inspected, **then** the result follows the independently established runtime identity.
2. **Given** conflicting configured and observed identities, **when** both methods are called, **then** each reports its own source.
3. **Given** a readable configuration but inaccessible runtime identity, **when** the effective user is requested, **then** the configuration is never substituted.

### US6 · Verify the combined package · P2

An independent consumer must be able to use both features from the same package. Run the original verification suite alongside the inspection suite, inspect the published reference and consume the final package on documented platforms.

1. **Given** the assembled library, **when** the full suite runs, **then** the original 300 behaviours still hold and every claimed inspection capability has real-boundary evidence.
2. **Given** a separate .NET 10 consumer, **when** it installs the final package, **then** it can execute representative verification and inspection tests without accessing the source project.

## Functional requirements

| ID | Required behaviour | Feature |
| --- | --- | --- |
| FR05 | Inspect a process identity and distinguish known identity information from unavailable information. | 301 |
| FR06 | Observe file permissions, ownership and effective access in the relevant identity and filesystem context. | 301 |
| FR07 | Obtain and evaluate certificate identity, hostname, trust, chain and validity information. | 301 |
| FR08 | Inspect container identity, runtime state, security settings, mounts and health. | 301 |
| FR09 | Verify the effective container process identity separately from configured user information. | 301 |
| FR10 | Publish XML documentation, generate JUnit output and verify the NuGet package from an independent consumer. | 300 and 301 |

## Classes and contracts

| Class | Purpose |
| --- | --- |
| `ProcessInspector` | Establish the identity of a specified running process. |
| `FileInspector` | Inspect permissions, ownership and effective access to a specified path. |
| `CertificateInspector` | Retrieve and evaluate certificates for a specified endpoint. |
| `ContainerInspector` | Observe Docker container state, configuration, security, health, mounts and effective identity. |

### Inspection methods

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

Append `CancellationToken cancellationToken = default` to all asynchronous signatures. Required non-nullable observations must fail explicitly when unavailable.

### Process and file data properties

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

### Certificate data properties

| Class | Property | Type | Purpose |
| --- | --- | --- | --- |
| `CertificateValidation` | `IsTrusted` | `bool` | Trust result under the supplied policy. |
| `CertificateValidation` | `IsExpired` | `bool` | Whether the certificate has expired. |
| `CertificateValidation` | `IsNotYetValid` | `bool` | Whether the validity period is still in the future. |
| `CertificateValidation` | `MatchesHostname` | `bool` | Hostname verification result. |
| `CertificateValidation` | `Errors` | `SslPolicyErrors` | TLS policy errors observed during validation. |
| `CertificateValidation` | `ChainStatus` | `IReadOnlyList<X509ChainStatus>` | Individual chain validation observations. |

### Container data properties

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

## Edge cases and decision boundaries

- **NEEDS CLARIFICATION · I03.** Settle the chain return type, its lifetime and ownership, and the applicable certificate policy fields before implementing dependent code. Use the existing framework type if suitable. Do not introduce both forms.
- **NEEDS CLARIFICATION · I04 and I07.** Settle concrete state representations against the tested client and document how stopped and unconfigured conditions remain distinguishable.
- Record the supported platform and runtime combinations actually exercised. An untested combination is an open verification gap, not an implicit support claim.
- Keep access limitations, runtime absence, cancellation and timeouts distinct from an observed negative state.

## Success criteria

| ID | Story | Observable outcome |
| --- | --- | --- |
| SC01 | US1 | All controlled process identity cases agree with the independent reference, including unavailable information. |
| SC02 | US2 | Declared permissions and effective access are demonstrably independent. The inspection context accompanies the access result. |
| SC03 | US3 | Each certificate condition is detected for the intended reason. Missing transport cannot report successful validation. |
| SC04 | US4 | Identity, security, mounts and health agree with controlled Docker conditions. Unavailable dependencies do not create reassuring defaults. |
| SC05 | US5 | The configured and effective identities remain distinct for the deliberately mismatched fixture. |
| SC06 | US6 | All original and new groups have evidence on claimed platforms. The independent package consumer, documentation and output checks succeed. |
