# 300-verification · Feature constitution

[Repository constitution](../../.specify/memory/constitution.md) · [Design](../../design/Assurance-design.md#300--verification-classes)

1. A canary detects a synthetic marker in supplied content. It cannot establish that processing occurred or that collection succeeded. A disclosure test must verify both separately.
2. Coverage depends on caller-selected identity semantics. Preserve independent missing, unexpected and duplicate observations. An empty expected set is no proof of assessment.
3. Wait only for a legitimate transition. Return the satisfying observation rather than fetching a different value afterwards. Never hide an observer exception behind a retry.
4. Keep certificate authorities, issued material and trust arrangements isolated to tests. Define ownership and disposal explicitly. Verify the fixture independently of the future 301 inspector.
5. A documented, tested existing implementation of waiting may fulfil FR03. Do not require a new wrapper solely for naming consistency. Keep the fixture and comparison capabilities independent of consumers.

Record the verified public surface and package consumption results in `handoff-300.md` before unlocking inspection.
