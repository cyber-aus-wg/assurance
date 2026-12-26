# 300-verification · Handoff

## Scope and owner

- **Feature:** 300-verification — verification primitives and fixtures.
- **Owner:** Maryanne Lynch (implementation sessions, 26 December 2026).
  T009–T023 were implemented by a background agent and finished by the main
  session after the agent was stopped; T024–T028 were completed by the main
  session.
- **Starting revision:** no commits yet on `main`; planning baseline of
  26 December 2026 (all planning files untracked). Remote:
  `https://github.com/cyber-aus-wg/assurance.git`.
- **Supported environment:** Linux, .NET SDK 10.0.116. NuGet reachable.
- **Package candidate:** `CyberAus.Assurance` 0.1.0
  (`artifacts/CyberAus.Assurance.0.1.0.nupkg` + `.snupkg`), Release build,
  BCL-only, XML documentation included.
- **Gate decision:** 300 acceptance passed on 26 December 2026. 301 is
  promoted to Ready.

## Decisions

Recorded at T006–T008 (26 December 2026). Public contracts follow `spec.md`
and `design/Assurance-design.md` unless a decision below states otherwise.

### T006 — public contracts

- **Canary.** `Create()` uses the default prefix `CYBERAUS-CANARY`. `Value` is
  `prefix + "-" + Id.ToString("N")` with `Id = Guid.NewGuid()`. `Create(prefix)`
  throws `ArgumentException` for null, empty or whitespace prefixes; the prefix
  is preserved verbatim at the start of `Value`. `IsPresentIn(string)` throws
  `ArgumentNullException` for null and searches ordinally. `IsPresentIn(
  ReadOnlyMemory<byte>)` searches the UTF-8 byte encoding of `Value` as an
  ordinal byte subsequence. Empty content reports absence.
- **CoverageComparison<T>.** Public constructor taking the six specified
  collections; null arguments throw `ArgumentNullException`. Properties are
  defensively copied into `IReadOnlyCollection<T>` arrays, so later mutation of
  the source collections cannot change an instance. Value equality is not
  defined: it is a report, not a value; tests assert property-level behaviour.
  No serialisation boundary exists for this type, so none is invented.
- **CoverageComparer.Compare<T>.** Null `expected`/`observed` throw
  `ArgumentNullException`. A null comparer means `EqualityComparer<T>.Default`.
  Inputs are materialised once; the same equality semantics govern missing,
  unexpected and duplicates. See the T007 truth table.
- **Condition.** No base-class-library facility provides a bounded
  predicate-wait that returns the first satisfying observation with
  cancellation and timeout diagnostics (`Task.Delay` is a primitive,
  `PeriodicTimer` is not predicate-based). Decision: implement `Condition`.
  Both overloads take an optional trailing `TimeProvider? timeProvider = null`
  before the final `CancellationToken` (constitution III: deterministic
  boundaries via simulated time). Evaluation is immediate — no initial sleep.
  The first satisfying observation is returned without re-fetching. Observer
  exceptions propagate unwrapped. Cancellation raises
  `OperationCanceledException`. Expiry raises `TimeoutException` naming the
  timeout and a safe description of the last observed state (last predicate
  result for the bool overload; observation type and value for the generic
  overload — caller-controlled type, documented). `timeout < 0` or
  `interval <= 0` throw `ArgumentOutOfRangeException`.
- **CertificateFixture.** Implements `IDisposable` and owns every
  `X509Certificate2` it returns (including private keys); callers must not
  dispose returned certificates. `Dispose` disposes all created certificates
  and is idempotent; creation after disposal throws `ObjectDisposedException`.
  All material is RSA 2048 / SHA-256. `CreateAuthority(name)` is a self-signed
  CA (`CN=<name>`, `NotBefore` now−1 day, `NotAfter` now+1 year).
  `CreateServerCertificate(hostname, lifetime)` is issued by the authority
  with SAN `dNSName=hostname`, server-authentication EKU, `NotBefore` now−1
  day, `NotAfter` now+`lifetime`. `CreateClientCertificate(name, lifetime)`
  carries `CN=<name>` and client-authentication EKU. `CreateExpiredCertificate
  (hostname)` is server-authentication material issued by the authority with
  `NotAfter` about one day in the past (see deviation below). Future-dated
  material has no public creation method: tests build it directly with
  `CertificateRequest`.

### T007 — V02 completeness truth table

`IsComplete` is true exactly when `Missing`, `Unexpected` and `Duplicates` are
all empty. It is a property of the comparison, not an assessment verdict: the
both-empty case is complete as a comparison but certifies no assessment, so
consumers asserting assessment coverage must separately require a non-empty
`Expected`.

| Expected | Observed | Missing | Unexpected | Duplicates | IsComplete |
| --- | --- | --- | --- | --- | --- |
| [A,B] | [A,B] | ∅ | ∅ | ∅ | true |
| [A,B] | [A,C] | [B] | [C] | ∅ | false |
| [A,B] | [A] | [B] | ∅ | ∅ | false |
| [A] | [A,B] | ∅ | [B] | ∅ | false |
| [] | [] | ∅ | ∅ | ∅ | true (comparison only) |
| [A,B] | [] | [A,B] | ∅ | ∅ | false |
| [] | [A] | ∅ | [A] | ∅ | false |
| [A,A] | [A] | ∅ | ∅ | [A] | false |
| [A] | [A,A] | ∅ | ∅ | [A] | false |
| [A,B] | [A,A,B] | ∅ | ∅ | [A] | false |
| [A,A] | [A,A] | ∅ | ∅ | [A, A] | false |

`Missing`/`Unexpected` use first-occurrence identity in input order. `Duplicates`
lists each occurrence beyond the first for an identity — expected-side extras
first, then observed-side extras, in encounter order. Custom equality governs
all three collections identically (e.g. a composite key comparer).

## Changes

- **T001–T008** — claimed 300; root `.gitignore`; `CyberAus.Assurance.slnx`,
  `Directory.Build.props` (net10.0, nullable, implicit usings, XML
  documentation, CS1591 as error); BCL-only library project with MIT NuGet
  metadata; test project pinned to xunit 2.9.3, xunit.runner.visualstudio
  3.1.5, Microsoft.NET.Test.Sdk 18.13.0, Shouldly 4.3.0, NSubstitute 6.2.0,
  Microsoft.Extensions.TimeProvider.Testing 10.11.1, JunitXml.TestLogger 8.1.0;
  DocFX 2.82.0 local tool with `docs/docfx.json`; CI workflow
  (`.github/workflows/ci.yml`).
- **T009–T023** — `Canary`, `CoverageComparison<T>`, `CoverageComparer`,
  `Condition` and `CertificateFixture` with 79 tests (V01–V04), full XML
  documentation, requirement/category/test-type traits and Shouldly messages.
  `docs/waiting.md` documents the waiting usage.
- **T024** — DocFX metadata fixed to the per-entry `src` base form; full build
  with 0 warnings; rendered library and test reference inspected.
- **T025** — `tools/compare-test-results.py` reconciles TRX and JUnit.
- **T026** — package inspected with `tools/inspect-package.sh`; added root
  `README.md` and `LICENSE` and wired the readme into the package.
- **T027** — independent consumer in `/tmp/assurance-consumer` (package only,
  no project reference) ran 4 representative cases green.

## Evidence

- **Suite:** `dotnet test` — Passed 79, Failed 0, Skipped 0, twice consecutively
  (26 December 2026, Linux, SDK 10.0.116).
- **Red evidence observed:** `CertificateFixture` stub stage — 12 tests failed
  with `NotImplementedException` (67 passing at that point); `Condition` stub
  stage failed until implemented. The background agent's per-task evidence
  file was not written before it was stopped; green state was re-verified
  independently by the main session.
- **T025:** `dotnet test` with TRX + `junit` loggers — 79 cases in both
  formats, identities and outcomes agree (`tools/compare-test-results.py`
  exit 0). **Metadata gap:** TRX carries 0 trait elements; JUnit carries 341
  trait properties. Trait attribution must be read from JUnit. A controlled
  isolated exercise (`/tmp/reporting-check`: pass, deliberate failure, skip,
  parameterised theory) preserved exit code 1 with Failed 1 / Passed 4 /
  Skipped 1 / Total 6 in both formats.
- **T026:** `dotnet pack` (Release) produced `CyberAus.Assurance.0.1.0.nupkg`
  containing `lib/net10.0/CyberAus.Assurance.dll`, `CyberAus.Assurance.xml`
  (31 documented members), `README.md`; **0 dependency entries**.
  `dotnet list` confirms the library has no package or project references.
- **T027:** consumer restored `CyberAus.Assurance/0.1.0` from the local
  candidate source with no project references; 4/4 representative tests
  (canary, coverage, wait, certificate fixture) passed.
- **T024:** `dotnet docfx docs/docfx.json` — 0 warnings, 0 errors; Canary,
  CoverageComparison, CoverageComparer, Condition, CertificateFixture and all
  five test classes render with documented rationale.
- **CI:** `.github/workflows/ci.yml` exercises the same restore/build/test/
  document/pack stages; not executed on a hosted runner in this session —
  recorded as an open check below.

## Open work

- **Deviation recorded:** `CreateExpiredCertificate` uses the authority's own
  `NotBefore` as its start, not now−2 days. `.NET` refuses issuance with a
  `NotBefore` earlier than the issuer's; the authority is fixed at now−1 day
  by its own test bounds. `NotAfter` is about one day in the past, satisfying
  the expired-condition tests.
- **Not run:** hosted CI execution (no GitHub runner available locally);
  the workflow mirrors the locally verified commands.
- **301 unlocked:** the 300 gate is evidenced above; 301 may start. It must
  reuse the verified 300 fixtures (V01–V04) and repeat them against the
  combined library.

## Resume

- **300 complete.** Downstream: `/speckit-implement 301-inspection`
  (status.md now shows 301 as Ready, next T001). The 301 handoff should
  reference this file for the verified public surface and package 0.1.0.
