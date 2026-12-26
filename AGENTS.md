# CyberAus Assurance · Agent instructions

Build one MIT-licensed .NET 10 library that obtains trustworthy observations. The caller chooses the expected outcome. The library has no product policy, Python, HDF, security-standard or test-runner dependency.

## Start or resume

1. Read [status.md](status.md) and the [constitution](.specify/memory/constitution.md). Inspect the actual checkout and any more specific repository instructions. Preserve existing work.
2. For `implement`, resume the unfinished feature you own, otherwise take the first eligible feature. Start with 300. A named feature restricts work to that folder's scope. **301 depends on verified 300 acceptance.**
3. Read the selected folder's `handoff-NNN.md` if present, then `constitution-part.md`, `spec.md`, `plan.md`, `tasks.md` and `checklist.md`. NNN is the three-digit number. For 301 also read the 300 handoff. Consult the relevant [design](design/Assurance-design.md) sections and [acceptance index](specs/acceptance.md) as needed.
4. Use the command in the status row if available. Otherwise follow the same task list directly. Confirm recorded work against code and test results. Resume at the earliest unmet dependency. Record discrepancies in the handoff.
5. Claim your row and create its numbered handoff when implementation starts. Record verified results at each checkpoint and before pausing. Follow the [handoff format](status.md#handoff-format). Mark only verified tasks complete. With `implement`, continue into the next eligible feature until both are complete or genuinely blocked.

## While implementing

- Prove the intended failure before implementing each behaviour. Run green, refactor and rerun. Fix the cause. Never weaken, discard or skip a test to claim completion.
- Use the smallest existing .NET facility that satisfies the contract. Separate declared configuration from effective behaviour. Never treat failure to observe as evidence of a safe condition.
- Include XML comments, stable requirement traits and meaningful, sanitised Shouldly messages. Preserve native and JUnit results, including failures.
- Work in parallel only on independent tasks with disjoint paths. Coordinate shared contracts, project files and package changes through one owner.
- Before staging, merge private guidance, prompts, local settings, raw evidence and build-output exclusions into the checkout's ignore rules. Check already-tracked files too. Keep the public design, specs and sanitised fixtures available.
- Keep planning, implementation and verification distinct. A required platform check that could not run remains open. Finish the checklist and package verification before advancing [status.md](status.md).
