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

## Greece scene: stairs, theater fix, boss arena (branch `feat-greece`, 2026-11-10, built and rendered in batch mode)
- The builder (`Assets/_Atlas/Editor/Greece/`, restored by the team; still untracked) did not compile after the Navin change: removed `navigatorName`/`navigatorPersonaPrompt` and the Clio text. Rebuild: **Atlas > Greece > Build Greece Scene**, or batch `-executeMethod Atlas.EditorTools.Greece.GreeceSceneBuilder.BuildBatch`. It now re-applies the Greek player model at the end (`PlayerVisualSetup.UseGreekModel`).
- Parthenon floating fix: the theater sat too close to the hill and the terrain carved for its seats reached the plateau, leaving the Parthenon over a hole. Theater moved down the south slope (`TheaterCenter` 20,106); roads, NPCs and cypresses near it follow `TheaterCenter`.
- Acropolis: the terrain ramp is now a marble stair (4 flights x 25 steps of 0.2 m, 3 landings, parapets) on a broad grassy spur, ending at the Propylaea. Stairs are `StairPiece` lists: the same data carves the terrain under each step and builds the mesh (`StairSteps`, `StairWalls`; walls rise to retain the ground where it is higher). Note: in the classical period the approach was a ramp; the monumental stair is Roman (1st century AD). Kept for readability.
- Boss arena (from the team's concept drawing): flat-topped mountain (36 m) west of the crossroads, in a valley cut into the western range, reached by a road and a zigzag stair (6 flights x 30 steps) on a buttress of its east face. On top: stone platform 52 x 26 m with a monumental doorway near the stair, broken colonnades, fallen drums, rubble; drums also on the slopes. `BossArena` wired like Mesopotamia and **disarmed** (`armed = false`): trigger over the platform, a stone slab buried in the top landing that rises 6.3 m to close the stair, `Barreiras da Luta` around the platform, `Ponto do Chefe` / `Ponto do Jogador`. No POI or level node for it yet (no story).
- Builder now keeps GUIDs: meshes and the terrain asset are overwritten in place (no more `.meta` churn on every rebuild); meshes no longer generated are deleted at the end.
- Terrain painting was being lost: the TerrainData was saved after painting, so every build showed plain grass. Fixed (asset created before painting); roads, sand and rock now show. Rock layer changed to pale limestone (`Terrain Sand` texture, grey tint) on cliffs and high peaks only.
- `GreeceViewCapture.cs` (**Atlas > Greece > Capture Views To Logs**, or batch `CaptureBatch -captureDir <folder> [-captureOnly <name part>]`): renders fixed viewpoints to PNG without opening the editor. Used to check this work.
- `Levels/Greece.asset` texts: "rampa" -> "escadaria", base context mentions the mountain with the ruins.

## Player outfits and locomotion (branch `feat-greece`, 2026-11-14, tested in batch mode)
Replaces the 2026-11-09 `RetargetedVisual` setup (copying Mixamo placeholder rotations onto the Greek rig looked "uncanny": different proportions, feet sliding at 3.5 / 7 m/s, skin weight leaks). `RetargetedVisual.cs` is deleted.
- **One skeleton, humanoid**: every outfit is the base body with other clothes. `Tools/Blender/` (see its README) builds `Greek/Body/PlayerGreek.fbx` from the artist's `Greece.fbx` and `Meso/Body/PlayerMeso.fbx` from `Meso.glb` (which had **no rig**: it gets the Greek skeleton and weights). Both are in metres, face +Z, feet on the origin. Fixed on the way: Greek hip/skirt vertices skinned to the left foot (up to 38%), tight clothes vs body weights, skin poking through the shorts, mirrored parts that would render inside out.
- **New clips** (`Animations/PlayerLocomotion.fbx`, generated procedurally, Breath of the Wild-like): Idle (4 s), Walk 1.15 m/s, Run 3.5 m/s (= `walkSpeed`, no Shift), Sprint 7 m/s (= `runSpeed`, Shift). Stride matches speed: planted feet move < 2% of body speed in the clips, ~4% in game. The placeholder intro ("getting up") is baked to a humanoid clip (`PlayerIntro.anim`, keeps `EndIntro`).
- **Run rework (2026-11-15)** after the team found it still "uncanny": matched pose by pose to the team's BotW run GIF (18 frames tracked by colour: boots, belt gem, head). Changes: swing foot keyed like an animator (drifts back and up after toe-off, shin level, held, whips forward heel tucked, paws back), foot down ~36% of the cycle with a short flight, 0.6 s cycle, ±4 cm bounce lowest a third into stance, chest ~20° ahead, head forward, arms ±50° with the front elbow opening. Sprint is the same shape, bigger. Side-by-side video: `Logs/PlayerQA/link_vs_greek_run.mp4` (local, not in git). The ArtStation link in the request blocks automated fetches; the Elliot Wenzel page has no pose breakdown.
- `AtlasPlayer.controller`: Intro -> Idle <-> Locomotion (1D blend on `MoveSpeed` in m/s, thresholds = clip speeds; state speed `LocoSpeed` keeps feet planted below walk / above sprint). Built by `Editor/Player/PlayerCharacterAssets.cs`, which also sets the humanoid import (explicit bone map), URP materials and clip settings. **Atlas > Player > Rebuild Player Animation Assets** / batch `Atlas.EditorTools.PlayerAssetsBatch.Rebuild`.
- `PlayerCharacterVisual` (`Atlas.Exploration`, on the outfit root under the player): own Animator; hides the placeholder renderers and disables its Animator; relays `EndIntro`; feeds `MoveSpeed` from the real ground speed; leans into turns (~8 deg at run speed); mounts the spear / sword on the back; per-outfit pause close-up values (wrist pose directions, camera offset, head pieces hidden in first person).
- `PlayerController.Animator` is the outfit's Animator when there is one. `WristPose` finds bones through the humanoid Animator and rolls the forearm so the tablet faces the eyes. `PauseMenuController` takes the camera offset from the outfit.
- **Atlas > Player > Use Greek / Use Meso Model In Open Scene**, **Restore Placeholder**; batch `Atlas.EditorTools.PlayerVisualSetup.SetUpLevelsBatch` (Greek in Greece, Meso in Mesopotamia). The Greece builder still calls `UseGreekModel()`.
- Tests: `Tests/PlayerEditMode/PlayerAnimationAssetTests` (avatars, clips, controller, planted-foot speed per clip after retargeting); `Tests/PlayMode/PlayerOutfitTests` (Greece + Mesopotamia: intro releases control, gamepad walk, run, turn lean, sprint, stop to Idle, pause raises the outfit arm with the tablet up). Set `ATLAS_PLAYER_CAPTURE=<folder>` to save frames.
- `Levels/Greece.asset`: removed the leftover `navigatorName`/`navigatorPersonaPrompt` lines (Clio) and the "Clio explicou" text in the `start` context (now Navin).

## Feudal Japan level (branch `feat-japan`, 2026-11-17, built and rendered in batch mode)
Full spec, map, myth references of the arena, fact sources and recommended free models: [JAPAN.md](JAPAN.md).
- Builder `Assets/_Atlas/Editor/Japan/` (same pattern as Greece; reuses Greece's `MeshBuilder`, Mesopotamia's shaders and particle textures). **Atlas > Japan > Build Japan Scene** / batch `Atlas.EditorTools.Japan.JapanSceneBuilder.BuildBatch`. Output: `CulturalScenes/Japan.unity` (added to build settings), `Environment/Japan/` (terrain, meshes, materials, POIs, dialogues), `Levels/Japan.asset` (start + 16 `explore.*` nodes reached by POIs, like Greece).
- Early Edo period. Zones: crossroads with cherry trees and Jizo; castle town (machiya street, market, fire tower, forge, samurai houses); castle on a hill with moat, concave stone walls, 5-roof keep, turrets, east stair and gate; Inari shrine on a hill (torii tunnel, haiden, honden, chozuya, foxes, Noh stage, lookout facing Fuji); Buddhist temple (pagoda, hondo, bell tower, karesansui with 15 rocks); tea garden (pond, red arched bridge, tea house); bamboo grove; rice village (~70 paddies, canal, water wheel, minka); fishing village (piers, boats, harbour lantern); river with a red arched bridge; Mount Fuji backdrop.
- 16 POIs and 8 dialogue NPCs (samurai, miko, monk, tea master, farmer, fisherman, swordsmith, Noh actor) + silent residents. Facts in `JapanContent.cs`; the ones not checked against a source are listed in JAPAN.md for team review.
- Boss arena for Susanoo (no battle): storm island at sea, long bridge through a sea torii (Itsukushima), zigzag stair in a ravine, octagonal stage with the eightfold fence and a sake vat at each of its 8 gates (Yamata no Orochi), sacred rock with a shimenawa. Storm: clouds, rain, sea spray, lightning (`Scripts/Environment/LightningFlash.cs`) and a local post-processing volume that darkens the island. `BossArena` wired like Greece and **disarmed**.
- Player: `Japan.glb` -> `Models/Player/Japanese/Body/PlayerJapan.fbx` (`build_player_outfits.py -- --only Japan`; hakama trousers-like with `LegsJ`, a black scabbard added to the bare katana, tablet and strap moved 32 cm back up the forearm to where the Greek and Meso outfits wear them), `PlayerCharacterAssets.Japan` (katana through the obi at the left hip), **Atlas > Player > Use Japan Model In Open Scene**; the builder applies it. `PlayerCharacterVisual.hideInFirstPerson` gained `Hat` and `Mask`.
- `JapanViewCapture` (**Atlas > Japan > Capture Views To Logs**) simulates the particle systems before rendering (edit mode does not run them).
- Planet menu: **Atlas > Japan > Link Region Menu To Japan Scene** pointed the "Japão" hotspot at `Japan` (was `POIScene`).
- Verified: EditMode 50/50 (new `PlayerJapan.fbx` avatar case), PlayMode 22/22 (new `PlayerOutfitTests.JapanOutfitInJapan`: intro, walk, run, sprint, turn lean, stop, pause close-up with the tablet facing the eyes); 28 batch captures of the level checked by eye over four builds. Not verified: walking the stairs at real frame rate, the storm and petals in motion in the editor, the Gemini narration of the new POIs with a key.

## Navin speech bubble restyle (branch `feat-japan`, 2026-11-17, tested in batch mode)
Inspired by the non-pausing Navi bubbles of the 2026 Ocarina of Time remake (previews only describe them as discreet passive bubbles that appear and fade while Navi floats beside Link; no visual spec was found, so the look follows Navin's own palette).
- `SpeechBubble` is now a **screen space overlay** (sorting order 10, under dialogue 50 and pause 100, no raycaster). It was world space with a grey sprite: white text on mid grey had poor contrast, and Mesopotamia's depth of field blurred it.
- Look, procedural (no textures) and deliberately plain after team feedback ("overdesigned", no name tag): `NavigatorBubbleGraphic` draws a navy gradient panel, thin pale cyan rim, faint blue glow, soft shadow and a tail that leans toward Navin. Font: Varela Round (OFL, `Fonts/VarelaRound`, static TMP asset with Latin-1, falls back to LiberationSans).
- Behaviour: pops out of Navin and shrinks back into him; sized to the text (max 520 px wide at 1080p); letters fade and rise in; three-dot wave while thinking; hides while paused or when Navin is behind the camera; grows away from the screen centre and flips or clamps to stay on screen; body follows the non-bobbing `Navig` root so the text stays steady.
- `NavigatorBrain` passes `poi.displayName` to `Say(text, keyword)`: matching words are gold (whole words, accent-insensitive; falls back to each 4+ letter word, e.g. "Acrópole e Partenon").
- **Atlas > Navigator > Rebuild Speech Bubble** (`NavigatorBubbleSetup`) rebuilds `Navig.prefab` and `POIScene`'s own copy and resets the `SpeechBubble` tuning to code defaults. `Models/Navig/NaviTextBox.png` is no longer used.
- Verified: full PlayMode suite passes (22 tests); throwaway captures in Greece and Mesopotamia (thinking, reveal, full line, short line, near the right edge, Navin on the left). Not checked: feel of the animation at real frame rate in the editor.

## Scene changes
- `Japan.unity` (2026-11-17): new, fully generated by **Atlas > Japan > Build Japan Scene** (do not hand-edit; rebuilds overwrite it).
- `SampleScene.unity` (2026-11-17): the "Japão" `RegionHotspot.sceneToLoad` changed from `POIScene` to `Japan` (one field, set by **Atlas > Japan > Link Region Menu To Japan Scene**).
- `Navig.prefab` / `POIScene.unity` (2026-11-17): the bubble `Canvas` children were replaced by `Bubble` (Body, Text) with **Atlas > Navigator > Rebuild Speech Bubble**. `Greece.unity` / `Mesopotamia.unity` get it through the prefab (their only override on it is the old world camera, now unused).
- `Greece.unity` / `Mesopotamia.unity` (2026-11-14): `Greek Visual` / `Meso Visual` (outfit FBX instance + `PlayerCharacterVisual`) added under the player with **Atlas > Player > Use ... Model In Open Scene**; the 16 cube-guy renderers are disabled as prefab overrides. `Player.prefab` is untouched.
- `Mesopotamia.unity`: one new root object `Level Session` (`LevelSession` + `PauseMenuController`), added with **Atlas > Pause Menu > Add To Current Scene**. Same menu works for other scenes; it assigns the `LevelDefinition` named like the scene.

## Open items / next
- [ ] Japan: walk the castle stair, the torii path (~19 degrees) and the island zigzag in play mode; tune the katana mount and the storm by eye.
- [ ] Japan: Susanoo's battle, then arm `BossArena` on the island; team review of the facts flagged in JAPAN.md.
- [ ] Greece: walk the Acropolis stair and the arena zigzag in play mode (geometry checked only in renders; steps are 0.2 m, CharacterController step offset is 0.3 m).
- [ ] Greece: arena story, boss and battle; then arm `BossArena` (`Gatilho da Luta`) and hook `onFightStarted` / `Clear()`.
- [ ] Commit the restored builders (`Editor/Greece`, `Editor/Mesopotamia`) or decide to keep them out of git.
- [x] Greek player model: new skeleton-native locomotion, intro, spear on the back, pause close-up (2026-11-14).
- [ ] Player: play it in the editor and tune by eye (clip feel, `PlayerCharacterVisual` lean and prop mounts, pause framing). Checked so far in batch-mode captures and tests only.
- [ ] Player: optional next clips on the same pipeline: run-stop / pivot turn, jump, interact. Any humanoid clip (Mixamo) also works now: import it as Humanoid.
- [ ] Check the pause menu in play mode in the editor (camera framing and arm pose were checked only in batch-mode renders).
- [ ] Ask the team: remove the old `Guide NPC` in the market (overlaps with Navin)?
- [ ] Checkpoint group 2 (handoff section 7): dialogue flags/events, Gate Guard question, Eanna gate, tracker UI.
- [ ] `TODO(facts)`: Enkidu bread-and-beer episode and the lapis lazuli tablet in the prologue are not yet confirmed (handoff section 10); left out of the level data.
- [ ] Save/load of `QuestState` (state resets when leaving the level).

## Gotchas found
- The cube-guy clips (`Models/Player/Placeholder/*.anim`) are Generic on `mixamorig:*` paths and only drive the placeholder (NPCs, `Player.prefab` without an outfit). Outfits use `AtlasPlayer.controller` (humanoid).
- An animation-only FBX needs a skinned mesh too: with the armature alone Unity merges it into the root and uses the first frame as the default pose, which breaks the humanoid conversion (`PlayerLocomotion.fbx` keeps the base body and copies the Greek avatar).
- Skinned meshes on the outfits use `updateWhenOffscreen`: bind-pose bounds got the raised forearm (tablet) culled in the pause close-up.
- Gait speeds live in three places: `build_player_animations.py`, `PlayerCharacterAssets` (blend thresholds) and `PlayerAnimationAssetTests`.
- Serialized fields keep the values from when the component was added. Changing a default in code does not change `Mesopotamia.unity`; edit the `Level Session` object.
- uGUI `Outline` on a filled `Image` tints the whole quad; the hologram draws edges as thin boxes instead.
- Batch-mode tests need Unity closed; a throwaway PlayMode test that renders `Camera.main` to a PNG is a cheap way to check visuals. `WaitForEndOfFrame` does not run in batch mode, and overlay canvases are not in `Camera.Render`: switch the canvas to Screen Space Camera just past the near plane for the preview. In that mode post processing (Mesopotamia's depth of field) blurs the UI, which the real overlay never gets: turn off `renderPostProcessing` on the camera for the capture. Greece's camera needs ~9 s after load to settle behind the player.
- The cube-guy hand is a rigid block rolled 90° in the idle pose; `WristPose` rolls it palm-down or it stands up vertically and looks like a bent wrist.
- Static fields of a partial class initialise per file in textual order, but the order between files is not defined: a field in `JapanSceneBuilder.Places.cs` that reads one from `JapanSceneBuilder.cs` must be lazy (see `Turrets`).
- Edit-mode captures (`Camera.Render` from an editor script) show particle systems empty unless they are `Simulate`d first.
- A long skirt or hakama weighted to both legs splits into two half tubes: the far leg's inner side shows through the gap when the legs part. Hide or recolour the skin it covers (`LegsJ`) instead of widening the blend between the legs, which uncovers the shin.
