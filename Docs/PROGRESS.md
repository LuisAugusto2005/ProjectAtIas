# Progress

Update this file at the end of every checkpoint (see [WORKFLOW.md](WORKFLOW.md)). Newest status on top of each section.

## Branches

| Branch | Base | Content |
|---|---|---|
| `feature/pause-menu` | `main` (includes the Gemini stack) | checkpoints 1 to 5 below |

## Checkpoints (handoff section 9)

### 1. Core data and context builder: done (2026-11-03)
- `Assets/_Atlas/Scripts/Core` (`Atlas.Core`): `LevelDefinition` (nodes inline, no separate `QuestGraph` asset), `QuestNodeDefinition`, `QuestState`, `ProgressSummary`, `NavigatorContextBuilder`, `LevelSession`.
- Nodes can be reached by entering a POI (`triggerPoiId`) once their `requiredNodes` are reached. `LevelSession.ReachNode(id)` is the hook for dialogue, puzzles and battle.
- EditMode tests: `Tests/CoreEditMode/NavigatorContextTests.cs` (only reached nodes and visited POIs in the prompt; missing fragments; events).

### 2. Pause menu: done, needs a look in the editor
- `Assets/_Atlas/Scripts/UI/PauseMenuController.cs`: Esc / Start, `timeScale 0`, audio paused, player, camera orbit and NPC interaction blocked, cursor state restored. Builds its own UI at runtime (no prefab needed).
- First-person close-up: the camera moves in front of the face (`ThirdPersonCameraController.BeginFocusShot`, near clip lowered while paused) and frames the bracelet at `braceletScreenHeight` of the screen.
- Holographic panel: screen-space overlay, so it always draws over the arm; about 76% of the screen height; unfolds upward from just above the forearm, with a light beam from the bracelet point; dark glass, cyan edges, moving scanlines, flicker.
- `WristPose.cs`: direct pose (no clip): upper arm forward, forearm horizontal across the body, hand straightened palm-down, head tilted. Mixamo bone names. `BraceletTarget` is where the future bracelet model goes (80% along the forearm).
- Chat "thinking" state: three pulsing, hopping dots after the Navigator's name.
- Esc priority: open NPC dialogue closes first (pause does not open); while the chat input is focused, Esc only leaves the input.
- "Sair do nível" has an in-panel confirmation, then loads `LevelDefinition.levelSelectScene` (`SampleScene`).
- Tuning lives on the `Level Session` object in the scene (`cameraOffset`, `braceletScreenHeight`, `screenFill`, `screenRaise`, `holoColor`) and on `WristPose` (added to the player at runtime; arm directions are code defaults).
- PlayMode test: `Tests/PlayMode/PauseMenuTests.cs`.

### 3. Navigator chat: done (basic)
- `NavigatorChat.cs`: free questions go to Gemini with `NavigatorContextBuilder` as system prompt and the last 8 turns of history; one request at a time; input capped at 300 chars.
- Quick buttons ("O que faço agora?", "O que está faltando?", "O que já aprendi?") answer from `ProgressSummary`; Gemini only rephrases them.
- Without a key or network: quick buttons still work, and free questions about progress get a keyword-matched answer (`ProgressSummary.AnswerOffline`), otherwise a fixed fallback line.

### 4. Mesopotamia data: done (partial tree)
- `Assets/_Atlas/Levels/Mesopotamia.asset`: base context, 17 nodes, 3 fragments. No persona here: levels only add context.
- Reachable today only through POIs: `start`, `explore.harbor/walls/date_palms`, `city_gate` + `hub` (entering the market, a stand-in until the Gate Guard question exists), `line_a/b/c.contact` (Casa das Tábuas, irrigation fields, White Temple), `courtyard` (Eanna, after `eanna_gate`).
- Not reachable yet: `*.complete`, `eanna_gate`, `final_puzzle`, `battle`, `ending` (need puzzles, gates and battle). Not created yet: `access_quest`, `explore.brickworks`, `*.investigate/puzzle/decision`, `side.*`.

### 5. One Navigator persona: done (changed 2026-11-09)
- Navin is the guide in every level. `Atlas.Core.NavigatorPersona` (name + prompt) is the only place the persona is written.
- POI bubble prompt = persona + `NavigatorBrain.NarrationRules`; chat prompt = persona + `NavigatorContextBuilder.GroundingRules` + level context.
- Removed: the `systemPrompt` field on `NavigatorBrain` and the per-level `navigatorName` / `navigatorPersonaPrompt`. Old `systemPrompt:` lines still in `Navig.prefab` and `POIScene.unity` are ignored by Unity and vanish when those files are next saved.
- POI entries are recorded in `QuestState` by `PointOfInterestTrigger`.

## Scene changes
- `Mesopotamia.unity`: one new root object `Level Session` (`LevelSession` + `PauseMenuController`), added with **Atlas > Pause Menu > Add To Current Scene**. Same menu works for other scenes; it assigns the `LevelDefinition` named like the scene.

## Open items / next
- [ ] Check the pause menu in play mode in the editor (camera framing and arm pose were checked only in batch-mode renders).
- [ ] Ask the team: remove the old `Guide NPC` in the market (overlaps with Navin)?
- [ ] Checkpoint group 2 (handoff section 7): dialogue flags/events, Gate Guard question, Eanna gate, tracker UI.
- [ ] `TODO(facts)`: Enkidu bread-and-beer episode and the lapis lazuli tablet in the prologue are not yet confirmed (handoff section 10); left out of the level data.
- [ ] Save/load of `QuestState` (state resets when leaving the level).

## Gotchas found
- Serialized fields keep the values from when the component was added. Changing a default in code does not change `Mesopotamia.unity`; edit the `Level Session` object.
- uGUI `Outline` on a filled `Image` tints the whole quad; the hologram draws edges as thin boxes instead.
- Batch-mode tests need Unity closed; a throwaway PlayMode test that renders `Camera.main` to a PNG is a cheap way to check visuals. `WaitForEndOfFrame` does not run in batch mode, and overlay canvases are not in `Camera.Render`: switch the canvas to Screen Space Camera just past the near plane for the preview.
- The cube-guy hand is a rigid block rolled 90° in the idle pose; `WristPose` rolls it palm-down or it stands up vertically and looks like a bent wrist.
