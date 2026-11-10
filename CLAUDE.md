# ProjectAtIas

Unity 6000.3.2f1, URP, new Input System only (code reads `Keyboard.current` / `Gamepad.current`), uGUI + TextMeshPro, Gemini for NPC/Navigator text.

## Current plan: Mesopotamia level flow

The full spec lives in [Docs/HANDOFF_MESOPOTAMIA.md](Docs/HANDOFF_MESOPOTAMIA.md) (story, decision tree, node ids, pause menu, battle, historical notes).
Every agent working on this follows [Docs/WORKFLOW.md](Docs/WORKFLOW.md) and updates [Docs/PROGRESS.md](Docs/PROGRESS.md) at the end of each checkpoint.

Short version of the plan, in order:
1. Pause menu (Esc / Start) with holographic wrist popup and Navigator chat grounded in level progress. **(in progress, branch `feature/pause-menu`)**
2. Quest state driving a tracker, dialogue flags, conditional gates (city gate, Eanna gate).
3. Line puzzles (writing, barley, sky) and the final cone mosaic.
4. Turn-based "memory duel" battle against Gilgamesh, then the ziggurat ending.

## Rules for this repo

- Code, comments, identifiers and commits in English. Player-facing text in Brazilian Portuguese.
- Do not invent historical facts: use `PointOfInterestData.facts` or section 10 of the handoff; otherwise leave `TODO(facts)`.
- The Navigator is Navin in every level. His persona lives only in `Atlas.Core.NavigatorPersona`; do not add persona text to scenes, prefabs or level assets.
- Never commit a Gemini key. It comes from `GEMINI_API_KEY` or `UserSettings/GeminiSettings.json` (git-ignored).
- Prefer prefabs and editor setup menus over hand edits to `.unity` files; describe any scene change in the PR.
- Anything that must run while paused uses `Time.unscaledDeltaTime` / `WaitForSecondsRealtime`.
- Changing a serialized field's default in code does not update scenes that already have the component; edit the scene object too.
- Editor code: use `TryGetComponent`, not `GetComponent<T>() ?? ...` (Unity's fake null breaks `??`).

## Assemblies

| asmdef | Folder | Notes |
|---|---|---|
| `Atlas.Exploration` | `Assets/_Atlas/Scripts/Player` | player, camera, NPC dialogue |
| `Atlas.Gemini` | `Assets/_Atlas/Scripts/Gemini` | `GeminiService.Chat(system, user, history, onDone)` |
| `Atlas.Core` | `Assets/_Atlas/Scripts/Core` | level data, quest state, Navigator context builder (EditMode-testable) |
| `Atlas.Navigator` | `Assets/_Atlas/Scripts/Navigator` | POI narration; refs Core |
| `Atlas.UI` | `Assets/_Atlas/Scripts/UI` | pause menu, wrist pose, chat |

## Running tests from the command line

Unity must be closed (the project gets locked otherwise):

```bash
"/c/Program Files/Unity/Hub/Editor/6000.3.2f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/editmode.log
```

Use `-testPlatform PlayMode` for PlayMode tests.
