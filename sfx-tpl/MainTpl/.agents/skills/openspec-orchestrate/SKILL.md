---
name: openspec-orchestrate
description: 'Implement or resume a named OpenSpec change using fresh section workers and optional complexity-based model routing.'
argument-hint: '<change-name>'
disable-model-invocation: true
---

# Orchestrate an OpenSpec change

## Preflight

1. Read [the repository workflow](../../../openspec/WORKFLOW.md). Require exactly one explicitly named active change. Accept a name already confirmed by the user for this run or its continuation. Otherwise run `openspec list --json` and ask the user to select an exact active name. Quote the verified name as a CLI argument; never interpret it as shell code or a path.
2. Read `openspec status --change <name> --json` and `openspec instructions apply --change <name> --json`, then read the reported context files. Stop if apply is blocked. Even when all boxes are checked, require on-disk verification evidence and final decisions before reporting success.
3. Check section IDs, earlier-only dependencies, C1-C5 ratings, actionable scope, verification procedures, final-test choices, and the formal review decision against the workflow. Ask about missing or ambiguous requirements and checked verification boxes without evidence. Resume verified sections from disk; never reset them simply because the session changed.
4. Identify the harness from the active client and its tools, not from a selected model, wrapper file, or installed executable. Follow [harness routing](harnesses.md). Confirm the client can start a fresh writable worker that shares the worktree and approval boundaries. If not, offer a manual handoff or request permission to implement in the current session; an explicit authorization for that fallback in the current conversation suffices. Do not start another CLI or fork the conversation.

## Resolve the worker model

Model mappings are optional. If present, read `openspec/model-profiles.local.json` and `openspec/model-profiles.json` as JSON. For the actual harness and the ready section's rating, use the local entry, then the shared entry, then inheritance. Missing files or entries are normal; malformed profiles require correction or explicit permission to use inheritance. Treat model IDs as data and use a native launch override where supported. Report an unavailable override and use an inheriting worker; ask before using a different default if inheritance cannot be established. Report the actual model only if runtime metadata confirms it.

## Dispatch and confirm sections

1. Select the earliest incomplete section whose dependencies have checked tasks and passing checkpoints. Preserve existing edits and hand off partial work explicitly. Use one writer in the worktree at a time.
2. Run a fresh worker with the exact change name, section ID, outcome, assigned tasks, relevant spec, design and test paths, passing prerequisites, expected checkpoint, and constraints. The worker follows repository workflow and edits only its assigned work and section entries. It must not invoke stock apply, dispatch other sections, commit, archive, or alter the plan to make checks pass. An authorized in-session fallback follows the same section boundaries.
3. The worker runs its focused check and leaves one current entry under its section: `Checkpoint: pass|fail|blocked - <command or procedure>; <observed result or blocker>`. Only a passing check closes the verification checkbox. The worker reports its section ID, disposition, evidence location, and remaining action, then stops at the section boundary.
4. Read the updated task file before scheduling the next section. Confirm the assigned boxes and recorded evidence, and check that unrelated tasks remain untouched. Do not repeat checks solely to duplicate worker evidence. A checked section without current evidence is not complete.
5. Default to fresh workers for each section. Consider reuse only for two adjacent C1-C2 implementation sections with the same resolved model, compatible scope, a native continuation mechanism, and measured context headroom with no compaction. If the client lacks that telemetry, always use fresh workers.

## Handle blockers and finish

- Allow one bounded recovery for a clear local defect or transient failure; reconcile partial writes before retrying. Do not retry an unresolved human decision. Keep blocked sections and dependents incomplete; proceed only with demonstrably independent and unaffected sections.
- At final verification, run the selected checks and requested review. Preserve independent review when available and authorized, and leave user-owned checks pending until the user supplies results. Reopen earlier checkpoints if subsequent fixes invalidate their evidence.
- Report completed, blocked, and pending sections, model fallbacks, and archive readiness. Never archive automatically. Resume from disk by invoking the skill with the same change name.