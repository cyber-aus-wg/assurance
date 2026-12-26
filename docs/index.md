# CyberAus Assurance

One MIT-licensed .NET 10 library that obtains trustworthy observations. The
caller chooses the expected outcome; the library has no product policy,
security-standard or test-runner dependency.

## Contents

- [Verification primitives](xref:CyberAus.Assurance.Verification.Canary) — synthetic
  canaries, coverage comparison and bounded waiting.
- [Certificate fixtures](xref:CyberAus.Assurance.Certificates.CertificateFixture) —
  disposable certificate material for isolated tests.
- [Inspection](inspection.md) — process, file, certificate and container
  observations with explicit unknowns and failures.
- [Test reference](api/tests/toc.yml) — documented test intent for the
  verification and inspection suites (V01–V04, I01–I08).

See the [design](https://github.com/cyber-aus-wg/assurance/blob/main/design/Assurance-design.md)
for scope and the
[acceptance index](https://github.com/cyber-aus-wg/assurance/blob/main/specs/acceptance.md)
for requirement traceability.
