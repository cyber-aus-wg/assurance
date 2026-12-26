# Inspecting processes, files, certificates and containers

The inspectors report what was actually observed. A value that could not be
established is unknown (`null`) or the call fails explicitly; a failure to
observe is never reported as a safe condition. The caller decides the
expected outcome.

## Verified platform support

| Capability | Linux | Windows / macOS |
| --- | --- | --- |
| `ProcessInspector` | Verified (reads `/proc`, `/etc/passwd`, `/etc/group`) | Throws `PlatformNotSupportedException`; unverified |
| `FileInspector` | Verified (`statx`, Unix file modes, real access attempts) | Throws `PlatformNotSupportedException`; unverified |
| `CertificateInspector` | Verified over loopback TLS | Not verified |
| `ContainerInspector` | Verified against a local Docker daemon over the default socket or `DOCKER_HOST` | Not verified |

Verification environment: Ubuntu Linux, .NET SDK 10.0.116, Docker 29.x.

## Processes and files

- `ProcessInspector.GetIdentity(pid)` returns user, group, memberships and
  elevation. An absent process returns an identity with every value unknown
  (`UserId` is `null`).
- `FileInspector.GetPermissions` and `GetOwnership` report metadata only. A
  missing path throws `FileNotFoundException`.
- `FileInspector.GetEffectiveAccess` is established by real operations
  (opening, listing, creating a probe file) under the **current process
  identity**, and the observation records that identity. It never describes
  another account's access. A failed probe is `false` (denied) or `null`
  (unknown), never `true`.

## Certificates

- `GetCertificateAsync` returns the certificate the endpoint serves and the
  caller owns it. `GetChainAsync` returns a built `X509Chain` against the
  system trust store; the caller disposes it and reads `ChainStatus`. Both
  accept any certificate during the handshake so it can be observed.
- `ValidateAsync` evaluates trust (policy roots or system store), host name
  and time separately. A trusted but expired certificate is `IsTrusted` and
  `IsExpired`. Revocation is not checked.
- Transport failures (`SocketException`, TLS `AuthenticationException`)
  propagate; they are never turned into a certificate result.
- Time comes from an optional `TimeProvider`, which controls boundary cases.

## Containers

- `GetContainerAsync` reports the **configured** user. `GetEffectiveUserAsync`
  reads the identity of the container's init process from
  `/proc/1/status` and fails when the container is not running or the
  identity cannot be read; the configured user is never substituted. The two
  differ when an entrypoint drops privileges.
- A missing container throws `DockerContainerNotFoundException`; an
  unavailable runtime throws the client's connection failure. An empty mount
  list means the container genuinely has no mounts.
- `WaitForHealthAsync` polls every 500 ms and returns on the first healthy
  observation. It throws `TimeoutException` (including when unhealthy),
  `OperationCanceledException` on cancellation and
  `InvalidOperationException` when no health check is configured.

## Cancellation and unavailable results

Every asynchronous method takes a trailing `CancellationToken`. Cancellation
raises `OperationCanceledException`. Unavailable results are exceptions or
`null` / `HealthStatus.None` values documented on each member.
