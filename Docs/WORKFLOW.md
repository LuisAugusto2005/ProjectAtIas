# Agent workflow

How a coding agent (Claude, Codex, anyone) picks up work on ProjectAtIas and hands it off again.

## 1. Pick up

1. Read `CLAUDE.md` (repo root), then [PROGRESS.md](PROGRESS.md) to find the current checkpoint and its open items.
2. Read only the sections of [HANDOFF_MESOPOTAMIA.md](HANDOFF_MESOPOTAMIA.md) that the checkpoint needs (section numbers are listed in PROGRESS.md).
3. Check the branch: `git status`, `git log --oneline -5`. Each checkpoint group has its own branch (listed in PROGRESS.md). Ask the user before creating, merging or pushing branches.
4. Re-read every file you will change. The handoff describes code as it was on 2026-11-03; the code wins if they disagree, and you tell the user.

## 2. Work

1. One checkpoint at a time. Keep the change to what the checkpoint needs.
2. Data first, behaviour second: pure logic goes in `Atlas.Core` with EditMode tests; MonoBehaviours stay thin.
3. Scene changes: prefer an editor menu (`Atlas/...`) that sets the scene up, so the change is reproducible and reviewable. Say in the summary exactly which scene objects were added.
4. Player-facing text in PT-BR, everything else in English. No invented history.

## 3. Verify

1. Compile and run EditMode and PlayMode tests (command in `CLAUDE.md`). Unity must be closed for batch mode.
2. For visual work, describe what you could not see. Ask the user to check it in the editor.
3. Never claim something works without the test output or a play-mode check.

## 4. Hand off

1. Update [PROGRESS.md](PROGRESS.md): tick finished items, add what is stubbed, what needs the user, and any gotcha found.
2. A gotcha that will bite the next agent goes into `CLAUDE.md` under "Rules for this repo".
3. Summarize for the user: what works now, how to try it, what is not verified. Do not commit without the user's approval.

## Flow of the level (summary)

```
start -> (optional explore.*) -> city_gate -> hub
hub -> line_a (writing, east) | line_b (barley, northeast) | line_c (sky, west)   [any order]
3 fragments -> eanna_gate -> courtyard -> final_puzzle -> battle -> ending
pause menu: available everywhere
```

Node ids and the story per node: handoff sections 3 and 4.
