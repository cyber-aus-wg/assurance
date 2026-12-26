# 301-inspection · Handoff

## Scope and owner

- **Feature:** 301-inspection — process, file, certificate and container
  inspection.
- **Owner:** Maryanne Lynch (26 December 2026).
- **Prerequisite verified:** 300 gate passed 26 December 2026 — 79/79 tests,
  package `CyberAus.Assurance` 0.1.0 verified by an independent consumer.
  See `specs/300-verification/handoff-300.md`.
- **Starting revision:** no commits yet on `main`.
- **Supported environment (so far):** Linux (Ubuntu, kernel 7.0.0-56),
  .NET SDK 10.0.116, Docker 29.10.2 daemon running, user in the `docker`
  group. Non-Linux platforms are untested and claimed nowhere.

## Decisions

### T002 — inspection contracts (26 December 2026)

- **Namespaces** match folders, as in 300: `CyberAus.Assurance.Processes`,
  `.Files`, `.Certificates`, `.Containers`. (The plan's "library root
  namespace" phrase yields to the established folder-matching precedent.)
- **GetChainAsync returns `X509Chain`** — built and validated, caller owns
  disposal. Revocation checking is disabled (`NoCheck`) for offline
  determinism and the system trust store is used (the signature carries no
  policy). `GetChainAsync` never hides a retrieval failure behind a chain
  result: transport errors propagate.
- **CertificatePolicy** is a record with `Hostname` (string?) and
  `TrustedRoots` (IReadOnlyList<X509Certificate2>, empty = system trust).
  Validation uses the system clock. `MatchesHostname` is true when `Hostname`
  is null (no requirement); `IsTrusted` means the chain builds successfully.
  `CertificateValidation.Errors` carries the TLS policy errors captured
  during retrieval; `ChainStatus` carries the individual chain statuses.
- **ContainerState** enum: `Created`, `Restarting`, `Running`, `Paused`,
  `Dead`, `Exited`, `Removing`, `Unknown` (unrecognised Docker status).
  **HealthStatus** enum: `Starting`, `Healthy`, `Unhealthy`, `None` (no
  health check configured), `Unknown`.
- **ProcessInspector (Linux).** Reads `/proc/{pid}/status` (Uid, Gid, Groups)
  and resolves names from `/etc/passwd` and `/etc/group`. An absent process
  returns an all-null identity with empty groups — distinguishable from a
  present process by `UserId` being null. `pid <= 0` throws
  `ArgumentOutOfRangeException`. `IsElevated` is `UserId == 0`. Non-Linux
  platforms throw `PlatformNotSupportedException`.
- **FileInspector (Linux).** `GetPermissions` uses `File.GetUnixFileMode`,
  `FileAttributes` and link resolution; a missing path throws
  `FileNotFoundException`. `GetOwnership` uses `lstat` P/Invoke for numeric
  IDs and `/etc/passwd` / `/etc/group` for names. `GetEffectiveAccess` is
  established under the current process identity (the inspection context):
  read/write by non-mutating open attempts, execute by mode-bit evaluation
  for the current identity class; `UnauthorizedAccessException` → false,
  other I/O failures → null (unknown). Non-Linux throws
  `PlatformNotSupportedException`.
- **CertificateInspector.** Retrieval uses `TcpClient` + `SslStream` with a
  validation callback that captures `SslPolicyErrors` and accepts the
  certificate, so retrieval stays distinct from validation. Transport
  failures propagate unwrapped. `GetRemainingLifetime` is `NotAfter − UtcNow`
  and may be negative. `MatchesHostname` checks SAN `dNSName` entries
  (case-insensitive, `*.` wildcard) and falls back to the CN only when no
  SAN extension is present.
- **ContainerInspector.** Uses **Docker.DotNet 3.125.15** (client from
  `DOCKER_HOST` or the default socket); constructor accepts an optional
  `IDockerClient` seam. Test fixtures also use Docker.DotNet directly —
  deviation from the plan's Testcontainers preference, because the security
  and health fixtures need HostConfig-level control that Testcontainers
  abstracts away. `GetEffectiveUserAsync` execs `id` in the container;
  `WaitForHealthAsync` reuses the 300 `Condition` (500 ms interval).
  A missing container surfaces the Docker client's not-found exception;
  an unavailable runtime surfaces a connection failure — never an empty
  or safe default.
- **Observation records.** Sealed records with explicit constructors and
  defensive copies; value equality is defined. Null numeric/boolean values
  stay unknown — never coerced to an affirmative observation. All async
  signatures end with `CancellationToken cancellationToken = default`.
- **Platform scope.** Linux only is claimed. Windows/macOS behaviour is
  untested and unclaimed; inspectors throw `PlatformNotSupportedException`
  there rather than fabricating observations.

## Changes

- T003–T004 observation records; T010–T013 `ProcessInspector`,
  `FileInspector` metadata; T014–T015 effective access (adds denied-owner,
  directory and untraversable-parent cases).
- T016–T019 `CertificateInspector` (`CertificateInspectorTests`, loopback
  TLS endpoints serving `CertificateFixture` certificates, `FakeTimeProvider`
  for boundaries). `IsTrusted` means no chain status other than
  `NotTimeValid`, so time is reported separately (`IsExpired`,
  `IsNotYetValid`); this refines the earlier "chain builds successfully"
  wording. `Errors` is computed from the library's own evaluation
  (chain errors, name mismatch). Optional `TimeProvider` constructor added.
- T005–T009, T020–T027 `ContainerInspector` over Docker.DotNet 3.125.15
  (`ContainerInspectorTests`, 10 tests, real daemon, `alpine:3.21`,
  force-removed on dispose). **Decision change:** `GetEffectiveUserAsync`
  reads `/proc/1/status` (init process) via exec instead of running `id`, so
  an entrypoint privilege drop shows as a configured/effective difference.
  Names come from the container's `/etc/passwd` and `/etc/group`, else
  numeric only. Test fixtures use Docker.DotNet directly (as decided in T002).
- Fix: `FileInspector` `lstat` struct layout replaced by `statx` (hang).
- T032 `docs/inspection.md`, toc and index. Package version 0.2.0.
- The package now has one dependency: Docker.DotNet 3.125.15 (no test, product
  or HDF dependency). `CertificateFixture` is a deliberate public 300 type.

## Evidence

Linux (Ubuntu), .NET SDK 10.0.116, Docker 29.x local daemon.

- `dotnet test tests/CyberAus.Assurance.Tests` — 135 passed, 0 failed, 0
  skipped (134 with TRX+JUnit logging for the final package build); each of
  the Processes, Files, Certificates and Containers classes also passes alone.
  Containers: 0 leftover `assurance-test-*` containers after runs.
- T031: `tools/compare-test-results.py` on the final run — 134 cases in TRX
  and JUnit, identities and outcomes agree; traits only in JUnit (597–602
  properties), none in TRX (known metadata gap from 300). The deliberate
  failure-preservation exercise was verified in 300 with the same tooling and
  was not repeated here.
- T032: `dotnet docfx docs/docfx.json` — 0 warnings, 0 errors; inspector
  types and test classes rendered.
- T033: `dotnet pack -c Release` → `artifacts/CyberAus.Assurance.0.2.0.nupkg`
  (single `lib/net10.0` assembly, XML docs 149 members, README; 1 dependency:
  Docker.DotNet). Independent consumer `/tmp/assurance-consumer301`
  (package only, local feed) restored 0.2.0 and ran process, file, certificate
  and container methods: exit 0 (SC06).
- Red observations: ownership/effective-access tests hung before the
  `statx` fix. The T014 and T016–T027 tests were written after the
  implementations existed, so their red state was **not** observed.

## Open work

- **Red evidence missing** for T014 and T016–T027 (tests passed on first run
  against existing implementations). CHK010 stays open; mutation checks or a
  reviewer decision are needed before closing.
- CHK012 (deliberate reporting failure on the combined suite) and CHK014
  (artifact reconciliation) remain open for the reviewer.
- Hosted CI not run. Windows/macOS unverified and unclaimed.
- T034 open pending the above; status is Awaiting verification.
- Not covered: inaccessible process (permission-denied `/proc`) case; the
  other-identity effective-access context (the observation names the current
  identity only).

## Resume

- **First unmet task:** T034 — review remaining checklist items CHK010,
  CHK012, CHK014; decide on retroactive red evidence; then close 301 and
  update `status.md`.
