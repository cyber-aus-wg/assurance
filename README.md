# CyberAus Assurance

One MIT-licensed .NET 10 library that obtains trustworthy observations. The
caller chooses the expected outcome; the library has no product policy,
security-standard or test-runner dependency.

## Contents

- **Verification primitives** (`CyberAus.Assurance.Verification`): synthetic
  canaries for disclosure tests, coverage comparison with caller-selected
  identity semantics, and bounded waiting for observable state changes.
- **Certificate fixtures** (`CyberAus.Assurance.Certificates`): disposable
  certificate authorities and client, server and expired certificate material
  for isolated tests.

## Install

```sh
dotnet add package CyberAus.Assurance
```

## Documentation

Generated reference documentation is produced with DocFX from `docs/`; see
the [design](design/Assurance-design.md) for scope and
[acceptance index](specs/acceptance.md) for requirement traceability.

## Licence

MIT — see [LICENSE](LICENSE).
