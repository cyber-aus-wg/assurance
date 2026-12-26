# 301-inspection · Feature constitution

[Repository constitution](../../.specify/memory/constitution.md) · [Design](../../design/Assurance-design.md#301--inspection-classes)

1. Preserve configured and effective identities independently. Never infer a process identity from an image setting or substitute the test runner's privileges.
2. Bind effective file access to the identity and filesystem context actually inspected. An inaccessible path is different from confirmed denial of a particular operation.
3. Keep certificate retrieval, hostname, dates, trust and chain observations distinct. An unavailable endpoint cannot establish any of them.
4. Inspect the actual container and correct configuration fields. A missing health check, stopped container, unavailable runtime and observed unhealthy state are distinguishable conditions.
5. Verify every supported platform using controlled known states. Tests of parsing, mocks and declared configuration alone do not demonstrate effective runtime behaviour.

Preserve the accepted 300 contracts and rerun their tests on the final combined package. Record observed limitations in `handoff-301.md`.
