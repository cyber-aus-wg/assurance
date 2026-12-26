# Assurance implementation status

300 verified and closed 26 December 2026 (package `CyberAus.Assurance` 0.1.0, 79/79 tests, independent consumer green). 301 is awaiting verification (package candidate 0.2.0).

| Feature | Command | State | Owner | Next | Prerequisite | Handoff within feature folder |
| --- | --- | --- | --- | --- | --- | --- |
| [300-verification](specs/300-verification/tasks.md) | `/speckit-implement 300-verification` | Complete | Maryanne Lynch | — | None | `handoff-300.md` |
| [301-inspection](specs/301-inspection/tasks.md) | `/speckit-implement 301-inspection` | Awaiting verification | Maryanne Lynch | T034 | 300 accepted | `handoff-301.md` |

Use Waiting, Ready, In progress, Awaiting verification, Blocked or Complete. Work on one feature row at a time. Promote 301 to Ready when the [300 gate](specs/acceptance.md#300-acceptance) is evidenced. Close 301 against the [final gate](specs/acceptance.md#301-acceptance). Package verification is part of each feature.

For a new session, `implement` resumes at the first unmet prerequisite. Compare the cursor, checked tasks, handoff and actual code before changing anything. If a platform or environment is missing, preserve the blocked check and continue independent work within the active feature.

## Handoff format

Create the named file beside `tasks.md` when implementation starts. Refresh it at each verified checkpoint and before stopping.

- **Scope and owner** — feature, owner, date, working revision, supported environment and package candidate where applicable.
- **Decisions** — public contracts, agreed behaviours, choices resolved by tests, alternatives reused, downstream dependencies and exclusions.
- **Changes** — files affected, completed task IDs and corresponding design requirements and tests.
- **Evidence** — commands, red and green observations, independent checks, platform and runtime, generated documentation, native and JUnit results and sanitised package verification references.
- **Open work** — failures, checks not run, blockers, deferred decisions and effects on consumers.
- **Resume** — first unmet task, exact next action and needed inputs. When complete, identify downstream work and evidence that unlocks it.
