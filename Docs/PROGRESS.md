# Progress

Update this file at the end of every checkpoint (see [WORKFLOW.md](WORKFLOW.md)). Newest status on top of each section.

## Branches

| Branch | Base | Content |
|---|---|---|
| `feature/pause-menu` | `main` (includes the Gemini stack) | checkpoints 1 to 5 below |
| `feat--quest` | `main` | first quest system, **also upgraded the editor to 6000.6.3f1**; superseded, do not merge |
| `feat-quest2` | `main` | checkpoint 6 below: the same quest system on 6000.3.2f1, plus quest UI |
| `feat-items` | `main` | checkpoints 10 to 12 below: the nine narrative items and the three decision flags |
| `feature/mesopotamia_narrative` | `main` + `feat-items` | the narrative team's base; spec `Docs/MESOPOTAMIA_NARRATIVE_SPEC.md` |
| `claude/meso-content-14f8f5` | `feature/mesopotamia_narrative` | checkpoint 13 below, content half |
| `claude/meso-systems-8f66d9` | `feature/mesopotamia_narrative` | checkpoint 14 below, systems half |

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

### 6. Quest grouping, tracker and quest POIs: written, not verified (2026-11-17, branch `feat-quest2`)
- `LevelDefinition.quests[]` groups nodes into quests and subquests; `QuestDefinition` / `SubQuestDefinition` are data only. Status is always derived from `QuestState`, never stored (`Atlas.Core.QuestProgress`).
- `LevelDefinitionEditor` draws a **Quests** section in the inspector of a level asset.
- Tracked quest: `QuestState.TrackedQuestId` + `TrackQuest(id)` + `TrackedQuestChanged`, reached through `LevelSession.TrackQuest(id)` — the entry point for NPCs, dialogue and the pause menu. `QuestProgress.Tracked` falls back to the first active quest, so no UI decides this on its own.
- Walking into a POI that reaches a node also tracks that node's quest (`LevelSession.VisitPoi` → `QuestProgress.QuestContaining`), which is what "the NPC sets the tracker" means until dialogue has its own hooks.
- `QuestTrackerUI`: top-right HUD with the current subquest of the tracked quest only; builds its own canvas at runtime (`sortingOrder 10`, below the pause hologram).
- `PauseMenuController`: new **Quests** tab (row 1, between Continuar and Navegador) listing active quests with their current objective and a **Rastrear** button per quest.
- `mesopotamia_{writing,irrigation,sky}_quest` POI assets exist and `Mesopotamia.asset` points `line_*.complete` at them, so the lines still complete by walking to a place — no puzzle system yet.
- EditMode tests: `Tests/CoreEditMode/QuestProgressTests.cs` (subquest/quest status, current node, active quests, tracked-quest fallback, `QuestContaining`, `ReachNodesTriggeredBy` return).
- Dialogue now drives the three fragment lines: `NpcDialogue` raises `ConversationStarted` / `ConversationEnded` (it stays quest-agnostic), and `QuestNpcTrigger` (Atlas.Navigator, next to `PointOfInterestTrigger`) reaches a list of node ids on talk and tracks that quest. Escriba, Agricultor and Sacerdote de Anu each reach `line_*.contact` **and** `line_*.complete`, so one conversation gives the fragment — by decision, no puzzle. Side effect: the three quest POIs no longer gate anything, they only narrate, and the subquest's second step never shows in the HUD.

### 7. Memory duel (boss fight), Mesopotamia: done, tested in batch (2026-11-20)
- Design change asked by the user: the questions are not a "Perguntar" action any more. Gilgamesh asks them **between his phases** (2 questions at 66% and at 33% of the Medo bar) and once more when the bar empties (the final blow). A right answer hits hard (30) and restores 10 Determinação; a wrong one teaches the answer (Navin explains it from the POI facts). Questions about POIs the player visited come first.
- Rules: `Atlas.Core.BattleModel` (pure, `Tests/CoreEditMode/BattleModelTests.cs`, 14 tests). Content: `BattleDefinition` asset `Assets/_Atlas/Levels/MesopotamiaBattle.asset` (bars, 3 phases, moves, the 3 fragments with their quest flags, 3 items, 24 questions, all PT-BR). Edit it in the inspector.
- Scene side: `Atlas.Battle` (`Scripts/Battle`): `BattleController` (flow, camera, player lock, quest connection), `BattleHud` (painted-ink HUD built at runtime, like the pause menu), `BattleVfx`, `BossPuppet` (procedural boss motion; fires Animator triggers Attack/Cast/Hit/Stagger/Defeat if a future model has them), `BattleCamera`, `BattleInk` (procedural brush textures), `BattleInput` (keyboard 1-3 / arrows / Enter / Esc, gamepad A/X/Y / D-pad / B, mouse).
- Quest connection: the fight unlocks when the required nodes of the level node `battle` are reached (today `final_puzzle`), and winning reaches `battle`. While the quests are not done, **`ignoreQuestRequirements` (on)** unlocks it from the start. Fragments and items come from `QuestState.items`, decisions from the flags `memoria_fiel`, `partilha`, `ouviu_os_dois`; **`grantTestRewards` (on)** gives all fragments and items for testing. Turn both off on `Duelo de Memória` when the quests exist. Quests can also call `BattleController.Unlock()`.
- Testing: walk into the arena, or press **F9** anywhere (editor / development builds), or tick `startOnPlay`, or the component's context menu **Start Battle Now**.
- Boss placeholder: `GilgameshFate.glb` (rigged, T-pose) -> `Tools/Blender/build_boss_placeholder.py` -> `GilgameshPlaceholder.fbx` (arms lowered, static mesh, 1.8 m) -> prefab `Prefabs/Bosses/Gilgamesh (Placeholder).prefab` (scaled to 3.6 m, `BossPuppet`). To swap the model, replace the child of that prefab (keep `BossPuppet` on the root).
- Fonts: Cinzel (titles) and EB Garamond (text), both OFL, in `Assets/_Atlas/Fonts`, as static TMP assets.
- Small changes elsewhere: `BattleStatus` (Core) stops the pause menu from opening, hides `QuestTrackerUI` and mutes POI triggers during a fight; `PlayerController.ScriptedControl`; `PlayerCharacterVisual.ScriptedSpeed`; `BossArena.Arm()`; the `battle` node's Navigator context now describes the duel as built.
- PlayMode: `Tests/PlayMode/BattleFlowTests.cs` (win, lose and respawn, fragments and items). The look was checked with batch-mode frame captures of the real scene, not in the editor.

### 8. Feudal Japan map redesign: done, tested in batch (2026-11-22)
- User feedback: the map's shape looked like Greece and it felt big and empty. New layout (details in [JAPAN.md](JAPAN.md)): a compact valley closed by mountains to the west, north and east and open to the sea in the south, with a bay (fishing village at its head) and a cape (bridge to Susanoo's island). Playable area 560 m instead of 800 m; the terrain is 840 m and its outer band is only a backdrop of peaks.
- Denser: lanterns, Jizo pairs, hokora and benches along the roads (`BuildRoadside`), a tea field and a farmstead with vegetable plots (`BuildFarmland`), more paddies, small woods, pines along the coast and the cape road, more (silent) NPCs placed along the way.
- Mount Fuji: a saddle in the northern hills and a tree-free cone keep it visible from the shrine lookout.
- `JapanContent`: Navin's map context and the objective texts describe the new directions. `Levels/Japan.asset` was deleted and regenerated (builders only create level data when it is missing).
- Fix: `Japan Sea.mat` and `Japan River.mat` had become material variants of `Vegetation` and `Moss` (committed like that in "Mapping"), so the water rendered white. The builder now restores a generated material whose shader or parent changed.
- Tests: EditMode 80/80, PlayMode 26/26 (includes `JapanOutfitInJapan`). Look checked with `JapanViewCapture` (40 viewpoints), not in the editor.
- Fix (user report: player spawned under the ground): the backdrop-peak ramps started 10 m inside the barriers on a distance clamped at zero, so they lifted the whole valley by 1-3 m while the spawn stays at `GroundY`. They now use signed distances, and the builder logs an error if the terrain at the spawn is not at `GroundY`. PlayMode 26/26 again.

### 9. Ancient Greece map redesign: done, tested in batch (2026-11-22)
- User feedback: same problem as Japan (too big and empty) and the models looked odd. Whole level rebuilt; zones and coordinates in [design/GREECE.md](design/GREECE.md) section 1.
- Shape (unlike Japan's south-facing valley and the old Greece, which had a straight east coast): an hourglass between a gulf to the west and mountains to the east. The crossroads sits at the narrow waist; Athens fills the plain to the north, the harbour of Piraeus is on the gulf west of the crossroads with the Long Walls going up to a south-west gate of Athens, Sparta's villages are in the Eurotas valley to the south under the Taygetus, and the arena is on a mesa east of the crossroads. Playable area x +-250, z +-280 (was 800 x 800); the terrain is 860 m and its outer band is a backdrop of peaks.
- Code split like Japan: `GreeceSceneBuilder.cs` (layout, terrain, water, limits, systems), `.Athens.cs` (walls, gatehouses, Acropolis, agora, Pnyx, street-lined houses, Long Walls, Piraeus), `.Sparta.cs` (villages, agoge, mess hall, sanctuaries, arena), `.Countryside.cs` (farmland, roadside, trees, ground cover, POIs, NPCs), `.Visuals.cs` (birds, gulls, smoke, pollen, the procedural `Textures/Limestone.png`).
- Models (`GreeceArchitecture`): courtyard town houses (stone base, side wing, walled yard, tiled roofs with antefixes, some with an upper floor and gallery), country houses with dry-stone yards, crenellated wall towers and two-tower gatehouses, a human-shaped Athena (peplos, helmet, spear, shield), fountain houses, kilns, wells, carts, stelae, wayside shrines, hives, threshing floors, fishing boats, warehouses, a quay wall; vegetation redone (twisted olives, slender cypresses, umbrella pines, plane trees, scrub, oleanders, limestone boulders, vines, wheat, grass and flowers).
- The Acropolis is now a flat rock with cliffs and a rim wall (plus the temple of Athena Nike and an altar); the theater is set into a bank so its seats sit in a slope; the arena is reached by a straight 6-flight stair up a ridge (the zigzag read as a solid block) and is 24 m high; its fight wiring (gate slab, blockers, points, disarmed `BossArena`) is kept.
- Terrain layers renamed (`Greece Meadow/Earth/Limestone/Beach/Scrub/Gravel/Field`); the four old `.terrainlayer` files were deleted. `GreeceContent`: base context, the Pnyx/Piraeus/Artemis objectives, the `athens_walls` fallback ("a sudoeste") and the potter's line about the Pnyx follow the new layout; `Levels/Greece.asset`, `POI/athens_walls.asset` and `Dialogue/Potter.asset` were deleted and regenerated. `LoadOrCreateMaterial` repairs changed materials like Japan's, and the build logs an error if the spawn is not at `GroundY`.
- Tests: EditMode 80/80, PlayMode 26/26 (includes `GreekOutfitInGreece`). Look checked with `GreeceViewCapture` (38 viewpoints), not in the editor.
### 10. Items and decision flags: tests green, Itens tab not seen on screen (2026-11-19, branch `feat-items`)
- **Items are visual only.** Owning one is a string in `QuestState.items`; the icon in the pause menu is the whole representation. No 3D prop, no world pickup, no inventory logic — by decision.
- `KeyItem` gained `description`, `icon` (Sprite) and `narrativeOnly`. The field is still called `keyItems`: renaming it would drop the fragments already serialized. The bool is `narrativeOnly`, **not** `countsForObjective`, so entries written before the field existed deserialize as `false` and the three fragments stay objective items with no edit to any asset.
- `ProgressSummary`: new `ObjectiveItems` / `OwnedNarrativeItems`; `MissingItems` / `OwnedItems` now skip narrative items, and `WhatsMissing` counts objectives instead of `keyItems.Length` (it used to answer "faltam 3 de 12"). `Block` prints display names — it was leaking raw ids like `item.stylus` straight into the Gemini prompt.
- `FlagToken.TryParse`: `"partilha"` sets true, `"memoria_fiel=false"` sets false. Used by `QuestNodeDefinition.setsFlags` **and** by dialogue choices, so there is one syntax. A decision taken against is recorded as present-and-false, which is what the battle (handoff section 5) reads.
- `QuestState.Apply(level, QuestEffects)`: flags, then items, then nodes — a `NodeReached` listener already sees the decision that caused the node.
- **Dialogue choices now carry effects.** `DialogueChoice` gained `setsFlags`, `grantsItems`, `reachesNodes` as opaque strings (Atlas.Exploration does not reference Atlas.Core, so dialogue cannot hold a quest type). `DialogueSession.LastChoice` survives `Close()`; `NpcDialogue.ChoiceMade` relays it; `QuestNpcTrigger.ApplyChoice` interprets it. `NpcDialogue` is still quest-agnostic.
- **Two paths were closing a line with no decision at all, both now shut:** the three NPCs reached `line_*.contact` *and* `line_*.complete` on conversation start, so saying hello finished the line; and `line_*.complete` still had `triggerPoiId`, so walking into the quest POI finished it too. **Atlas > Mesopotamia > Rewire Quest NPCs** leaves only the contact node; **Setup Items** clears the three `triggerPoiId`. The three quest POIs are now pure narration, which closes the "second step never shows in the HUD" side effect of checkpoint 6.
- The nine items, per line — tool on `*.contact`, then the reward shape:

  | Linha | ferramenta | recompensa | variante |
  |---|---|---|---|
  | A · escrita | `item.stylus` | `item.clay_tokens` | `item.false_tablet` **substitui**, em `memoria_fiel=false` |
  | B · cevada | `item.shaduf_bucket` | `item.scimitar` | `item.reed_mat` **extra**, em `partilha` |
  | C · céu | `item.eanna_ember` | `item.star_sign` | `item.inanna_bundle` **extra**, em `ouviu_os_dois` |

  The rule, in data and not in code: **an unconditional reward lives on the node's `grantsItems`; a reward that depends on the decision lives on the dialogue choice.** Line A's node therefore grants only `fragment_a`, so "replace" needs no removal mechanic.
- Decision text written in `MesopotamiaContent.cs` (the source of truth) for Escriba, Agricultor and Sacerdote de Anu, each a new node plus two branch endings, regenerated with **Atlas > Mesopotamia > Update NPC Dialogues**.
- Icons generated by code: `MesopotamiaItemIcons.cs` paints nine 128×128 flat silhouettes with a dark outline to `Environment/Mesopotamia/Textures/Items/`, imported as Sprites. Load-or-create, so dropping a real PNG at the same path wins.
- Pause menu: new **Itens** tab (rail row 2; Navegador and Sair moved down). Fragments show as slots even when missing; a narrative item the player does not have **is not drawn at all** — a locked grid would give away how many items each line has and that variants exist.
- EditMode: `Tests/CoreEditMode/QuestItemTests.cs` (18 tests: flag tokens, narrative items excluded from objectives, no raw id in the prompt, order of `Apply`, and both reward shapes) plus 4 new `DialogueSessionTests`. Whole suite **85/85 EditMode and 22/22 PlayMode**, both run against the open Editor. `PauseMenuTests` and `DialogueInteractionTests` cover the two files this checkpoint changed most, so the rail renumbering and the report-before-EndDialogue ordering are exercised — but nothing asserts on the Itens tab's own layout.

### 11. Mission items, three HUDs and the interaction verb: tests green, nothing seen on screen (2026-11-19, branch `feat-items`)

Checkpoint 7 was tested and the verdict was "ainda bem cru": nothing to do, no feedback, placeholder UI, empty world. The direction taken: **travel becomes the puzzle**, and the item is the reason to travel. This checkpoint builds the machinery; the three lines are the content poured into it later.

- **Items are mission material now, 9 → 4.** `item.water_jar`, `item.stylus`, `item.shaduf_bucket`, `item.eanna_ember`. One at a time: granted on `line_*.contact`, taken back by `removesItems` on `line_*.complete`. The six trophies of checkpoint 7 (`clay_tokens`, `false_tablet`, `scimitar`, `reed_mat`, `star_sign`, `inanna_bundle`) are gone from the asset and from the dialogue choices — **the decisions survive in their flags**, which is what handoff section 5 reads.
- `QuestState`: `CarriedItem`, `GrantItem` (routes mission material to the hand, refuses a second with `CarryRefused`), `RemoveItem`, `Has`, events `ItemCarried` / `ItemDropped`. `Level` is set by `LevelSession` and is what tells the two kinds apart — a state without it keeps everything, which is what the EditMode tests without a level assert.
- `KeyItem.narrativeOnly` → `missionItem` with `[FormerlySerializedAs]`. `removesItems` added to `QuestNodeDefinition`, `QuestEffects` and `DialogueChoice`. Order inside `Reach`/`Apply` is flags → removes → grants → nodes, so a node that ends one mission and starts the next frees the hands first instead of being refused.
- **`HoloStyle`** (`Scripts/UI/HoloStyle.cs`): the accent, the alpha ladder, the three rich-text hexes, `Box`/`Border`/`Stretch`/`Label`/`Panel`, and the scanline texture **cached** (it used to allocate one `Texture2D` per component). Lifted out of `PauseMenuController`, where the helpers were private statics with no instance state.
- **Three HUDs, one look.** `QuestTrackerUI` rewritten on `HoloStyle` (frame, border, scanlines, and a flash when the objective changes) — it was a flat slab before. New `FragmentHud` top-centre (3 slots, empty ones shown on purpose: Navin announces the fragments anyway) and `CarriedItemHud` bottom-right (one slot, hidden when the hands are empty, and it renders the refusal line). All three at `sortingOrder 20`; the tracker used to sit at 10 and collide with Navin's bubble. **Atlas > Quest Tracker > Add To Current Scene** now adds all three.
- **`InteractableTarget`**, the verb the game did not have. `NpcDialogue` is now a subclass of it (keeping the body-turning, which a brazier must not do) and `PropInteractable` is the other, so a brazier, a sluice or a pile of bricks can be an E target with a one-node dialogue. `PlayerDialogueInteractor`, `DialogueView` and `QuestNpcTrigger` are retyped to the base; the prompt bubble now asks the target what it says ("conversar" vs "usar"). `Atlas.Exploration` still does not reference `Atlas.Core`, so the targets stay quest-agnostic.
- EditMode 91/91, run against the open Editor.

### 12. Line C, the ember: the first puzzle made of walking (2026-11-20, branch `feat-items`)

The first line that is not "talk to an NPC, then talk again". The route is the puzzle and the item is the reason to walk it.

- **The Sacerdote de Anu grants nothing.** That is the point: there is no fire left in his district, and the only live coals in Uruk are in the Eanna courtyard, 95 m down the terrace. `line_c.contact` no longer has `item.eanna_ember` in `grantsItems`, and `MesopotamiaItemSetup.Tools` deliberately lists only lines A and B — the menu used to re-add the ember on every run.
- `PropInteractable` on the Eanna brazier → "Encher o pote de brasas" grants the ember. `Altar de Anu`, a new object beside the priest, takes it: `removesItems` + `setsFlags: fogo_aceso` + reaches the new node **`line_c.lit`**, which `line_c.complete` now requires. Without it the player could decide about a temple that is still dark.
- **`CarriedItemClock`** (Atlas.Navigator) burns the carried item down — 75 s walking, **3× while running**, because air kills a coal. On expiry it removes the item and sets `world.brasa_apagou`; the player walks back to the brazier. This is what turns 190 m of empty ground into the content: the right way to cross Uruk is to walk and look at it.
- **Conditional choices.** `DialogueChoice.requiresItems` plus `DialogueSession.VisibleChoices()`, and `Choose(index)` now indexes the *visible* list — a hidden option can never be selected. `QuestChoiceGate` (Atlas.Navigator) installs the predicate, because `Atlas.Exploration` still cannot see `QuestState`. Rule for authors: **every node needs one unconditional exit**, or the player is stranded.
- `QuestState.CarriedRemaining01` carries the burn fraction from the clock (Atlas.Navigator) to the HUD (Atlas.UI). It lives on the shared state instead of making Atlas.UI depend on Atlas.Navigator for one float. The bottom-right icon cools to grey and pulses under 25%.
- New menu **Atlas > Mesopotamia > Setup Line C Puzzle**: wires the brazier, creates the altar beside the priest, and adds the clock and the gate to `Level Session`. Idempotent. The altar lives under a root `Puzzles (Setup)` so it survives **Build Map**; the brazier is generated geometry, so a rebuild drops its components and this menu has to run again.
- EditMode **95/95** and PlayMode **22/22**, both against the open Editor. New tests: a hidden choice is not visible, `Choose` indexes the visible list (not the raw one), an index past the visible ones is rejected, and the burn fraction resets on every handover.


### 13. Mesopotamia narrative content (2026-11-23, branch `claude/meso-content-14f8f5`)

Content half of `Docs/MESOPOTAMIA_NARRATIVE_SPEC.md` (sections 1-5); the systems half (kept-item kind, `requiresNodes`/`requiresFlags`, `navigatorLine`, gates, relocators, minigames, portal) is on `claude/meso-systems-8f66d9`.

- **One source.** `Editor/Mesopotamia/MesopotamiaContent.cs` holds every node (27, spec section 3, PT-BR title/objective/two hints/context; optional nodes keep `objectiveText` empty), Navin's fixed lines, 21 dialogues and 15 POI texts. **Atlas > Mesopotamia > Update All Content** writes `Levels/Mesopotamia.asset` (items, nodes, tracker quests `entrance` / `fragments` / `tablet`), the dialogue assets and the POI assets.
- **Routes.** Every line is contact -> route node -> decision: clay from the city canal to the Scribe's desk (`line_a.clay`, then the receipt minigame), the reed village's bucket to the silted sluices (`line_b.water`), embers from the generated brazier **outside** the Eanna gate, at (2, 101) beside the Guarda do Eanna, to the Anu altar (`line_c.lit`). The old wiring already used that brazier; only text and docs called it a courtyard brazier. No tool is given on contact. Decisions show only after the route node, each node keeps one unconditional exit.
- **Gate and access quest.** The Gate Guard asks about the wall (right: sun-dried mud brick, Gilgamesh by tradition); wrong or "Não sei" sends you to the Boatman, who needs the bitumen pot from the east pier and tells the answer (Urshanabi echo, no name).
- **Items.** Mission: bitumen, clay, bucket, ember, water jar. Kept: scimitar (back on `line_b.complete`), dates, brick, cylinder seal. Stylus and shaduf bucket retired. Side quests: Apprentice, brick mould, resident with dates, the Merchant's water jar for the Gate Guard (seal). Icons regenerated: `MesopotamiaItemIcons` used `Mathf.SmoothStep` as GLSL smoothstep and drew every icon as a solid square.
- **Ending** on the ziggurat top beside the portal: Gilgamesh points at the wall and invites the Boatman (our paraphrase); the tablet back in its box; Navin's close.
- **Facts.** No shaduf, quffa or edubba in any text; proto-cuneiform tablets found in the Eanna; baked-brick casing only for Ur-Nammu's ziggurats; new Olaria POI. Duel question about the shaduf replaced.
- **Scene.** **Atlas > Mesopotamia > Setup Content In Scene** wires 10 NPCs and 8 route objects (placeholder cubes under `Puzzles (Setup)`, the clay bank and the reed bucket on the nearest free terrain), gives the ember dialogue to the generated brazier by the Eanna gate (and unhooks any other brazier still carrying it), and places `POI - Olaria`. Ran in batch on the real scene; the scene is not committed (spec D4).
- **Visual check.** `MesopotamiaContentCapture` (batch, GPU, no `-nographics`) runs the setup in memory, renders a close and a wide view of every placed NPC and prop plus `report.txt` (gap to the ground, overlapping colliders), and saves nothing. A review subagent read the images: fixed the bucket on the Mudhif roof, the clay bank on the canal bridge, the brick mould over the drying bricks, a duplicate brazier, and three icons (the bucket body was empty because `Triangle` filled only one winding). Not changed: the generated Aprendiz overlapping the scribe desk and NPC facing (they turn to the player when talked to). NPCs render in T-pose in batch (Animator not ticked), so poses were not judged.
- EditMode **112/112** in batch on the worktree after every task. PlayMode not run (no runtime code changed here). Nothing seen in the editor.

### 14. Mesopotamia narrative systems (2026-11-23, branch `claude/meso-systems-8f66d9`, reviewed: 80ff479, 9f4cb57, 9f2e2fd, 151868c)

Summary written by the content session from the reviewer's approval; details in that branch's own notes.

- Built: kept items (`KeyItem.keptItem`), `DialogueChoice.requiresFlags` / `requiresNodes`, `QuestGate` (city and Eanna gates), `QuestNodeRelocator` (Sacerdotisa into the courtyard; Gilgamesh and Barqueiro to the ziggurat top), receipt and cone-mosaic minigames with `MinigameStatus`, fragment and carried-item HUDs hidden in battle, `LevelExitPortal` on `ending`, `QuestNodeDefinition.navigatorLine`, and **Atlas > Mesopotamia > Setup Systems** (which also turns off the duel's `ignoreQuestRequirements` / `grantTestRewards`).
- EditMode **148/148**, PlayMode **31/32** (the failure, `JapanOutfitInJapan`, is unrelated).
- Not seen in the editor: door and blocker fit, and whether the Eanna courtyard can be entered around its gate; Gilgamesh's static pose and the arena `BossPuppet` still standing after the win; line of sight to the wall from the top terrace; the mosaic station against the Priestess's courtyard spot; minigame layout and sprites.

## Scene changes
- `Mesopotamia.unity` (2026-11-23), integration of the narrative branches, all by menu in batch, no hand edits: **Atlas > Mesopotamia > Setup Content In Scene** (`MesopotamiaPuzzleSetup.SetupContentBatch`: 10 NPCs wired, 8 placeholder route objects under `Puzzles (Setup)`, ember dialogue on the brazier outside the Eanna gate, `POI - Olaria`, `QuestChoiceGate` + `CarriedItemClock` on `Level Session`), then **Atlas > Mesopotamia > Setup Systems** (`MesopotamiaSystemsSetup.SetupMesopotamia`: `QuestGate` on the 4 city gates and the Eanna gate, relocator targets for the Sacerdotisa (courtyard) and Gilgamesh / Barqueiro (ziggurat top, y 18.98), `Gilgamesh (Muralha)`, receipt and mosaic stations, exit portal, duel test switches off). Rerun both after any **Build Map** / **Rebuild Objects**.
- `Greece.unity` (2026-11-22): regenerated by **Atlas > Greece > Build Greece Scene** (batch `BuildBatch`); no hand edits.
- `Japan.unity` (2026-11-22): regenerated by **Atlas > Japan > Build Japan Scene** (batch `BuildBatch`); no hand edits.
- `Mesopotamia.unity` (2026-11-20), added by **Atlas > Battle > Setup Mesopotamia Battle (open scene)** (batch: `-executeMethod Atlas.EditorTools.BattleSetup.SetupMesopotamia`): `Duelo de Memória` (BattleController) and the `Gilgamesh (Placeholder)` prefab at `Ponto do Chefe`, both under the Eanna group; `Arena do Chefe` events wired (onFightStarted -> Begin; onVictory -> Clear; onDefeat -> ResetArena; onUnlocked -> Arm). `duelDistance` set to 9 by hand. The save also wrote the `Meso Visual` fields that were missing from the scene (wrist and pause camera defaults).
- `Mesopotamia.unity`, done by hand in the `.unity` file (the editor could not be opened: package resolution fails offline): three quest POI triggers under the POI container, `QuestTrackerUI` on `Level Session`, and a `QuestNpcTrigger` on `Escriba`, `Agricultor` and `Sacerdote de Anu`. The script `QuestNpcTrigger.cs.meta` carries a hand-written guid (`c288b190...`), which is what the scene references.
- `Mesopotamia.unity`, alternative path: **Atlas > Quest > Setup Mesopotamia Quest POIs** adds three trigger objects under the POI container — `POI - Casa das Tábuas - Recibo` (59, 1.985, 95), `POI - Comportas do Canal` (132.62, 1.964, 180) and `POI - Templo Branco Topo - Quest Templo` (-76.558, 12.34, 150.142). Each one is deliberately clear of its line's contact POI: overlapping boxes would reach the contact node and the fragment node in a single walk-through. The writing and irrigation positions were derived from the Mesa do Escriba and the Shaduf, not seen in the editor — check the gizmos. **Atlas > Quest Tracker > Add To Current Scene** adds `QuestTrackerUI` to `Level Session`; it has not been run yet either.
- `Mesopotamia.unity`: one new root object `Level Session` (`LevelSession` + `PauseMenuController`), added with **Atlas > Pause Menu > Add To Current Scene**. Same menu works for other scenes; it assigns the `LevelDefinition` named like the scene.

## Open items / next
- [x] Integration of the narrative branches (2026-11-23): both merged into `feature/mesopotamia_narrative`, reflection replaced by direct field assignment, Update All Content + Setup Content In Scene + Setup Systems run in batch, scene saved. EditMode 148/148, PlayMode 32/32 (+4 Explicit capture tests skipped).
- [ ] Walk the ember route (brazier outside the Eanna gate at (0, 101) to the Anu altar, about 90 m) against the 75 s burn; check the clay bank and the bitumen pot are reachable on foot (their height comes from the first raycast hit). The Mercador is a copy of a resident; the "Moradora das Tâmaras" is the resident nearest the market.
- [ ] Check in the editor where the placeholder cubes landed (heights come from a downward raycast) and the `POI - Olaria` box (y assumes ground near 0).
- [ ] `TODO(facts)`: baked-brick facing on the Uruk city wall (left out); Enkidu's bread and beer used without numbers.
- [ ] Japan: walk the new layout in play mode (coast and bay barriers, cape road, castle stair, torii path, island zigzag).
- [ ] Greece: walk the new layout in play mode (Acropolis stair and rim, harbour barriers and piers, Long Walls gate, arena stair, the slopes of the Pnyx and the Spartan acropolis). The very steep mountain faces still show stretched texture streaks (terrain has no triplanar mapping). The artifact and `Docs/img/grecia-*.png` linked from design/GREECE.md show the old layout.
- [ ] Play the duel in the editor (camera shots, menu position beside the player, timing, balance). With 3 fragments a player who answers half the questions right wins narrowly; all wrong usually loses.
- [ ] Pause during a fight is blocked (Esc is "back" in the battle menus); add a battle-aware pause if the team wants "Sair do nível" mid-fight.
- [ ] Turn off `ignoreQuestRequirements` and `grantTestRewards` on `Duelo de Memória` once `final_puzzle`, the fragments, the decision flags and the side-quest items exist.
- [x] Ending content written (checkpoint 13): the king and the Boatman on the ziggurat top; the portal and relocators are systems' work.
- [ ] `feat-quest2` has not been compiled or tested yet: the EditMode run failed before compiling, with `ETIMEDOUT` against `packages.unity.com` while reverting the packages to the `main` versions (the `Library/` in the working copy was built by 6000.6.3f1). Needs network, or delete `Library/` and let 6000.3.2f1 rebuild.
- [ ] Run the two editor menus listed under "Scene changes" and check the three POI gizmos in the Scene view.
- [x] `line_*.complete` no longer fires by walking into a POI, nor by saying hello (checkpoint 7). It now comes from the decision in dialogue. The real completion is still handoff section 7 item 4 (`PuzzleBase` with a `Solved` event calling `LevelSession.ReachNode`): the decision is the stand-in until the puzzles exist, and the puzzle will slot in ahead of it.
- [ ] Checkpoint 7 was never seen in play mode. Check in the editor: the **Itens** tab (five tiles per row, captions, the detail text under the grid), that the three decisions appear in each NPC's dialogue, and that line A's lie branch gives the false tablet **instead of** the tokens. The rail now has five buttons — confirm the last one is not clipped.
- [ ] `Mesopotamia.asset` was rewritten by Unity on first save (quotes dropped, layout canonical), so its diff in `feat-items` is much larger than the item change itself. Review it with whitespace/quote noise in mind, or split the reformat into its own commit.
- [ ] Check the pause menu in play mode in the editor (camera framing and arm pose were checked only in batch-mode renders).
- [ ] Ask the team: remove the old `Guide NPC` in the market (overlaps with Navin)?
- [ ] Checkpoint group 2 (handoff section 7): dialogue flags/events, Eanna gate, tracker UI. The Gate Guard question is written (checkpoint 13).
- [x] Enkidu's bread and beer and the prologue's lapis lazuli tablet confirmed for use (spec section 5, 2026-11-23); bread and beer without numbers.
- [ ] Save/load of `QuestState` (state resets when leaving the level).

## Gotchas found
- `Mathf.SmoothStep(from, to, t)` interpolates between `from` and `to`; it is not GLSL `smoothstep(edge0, edge1, x)`. Used as an edge mask it returns ~1 everywhere.
- A worktree with `Library/` copied from another checkout: in `-executeMethod`, `LoadAssetAtPath<LevelDefinition>` is null (stale MonoScript records). One launch that reimports `Assets/_Atlas/Scripts` with `ForceUpdate` fixes it. Run Unity outside the shell sandbox: `packages.unity.com` times out and resolution stalls.
- Dragging a material onto another one in the Project window turns it into a variant of that material (it inherits the shader). That is how the Japan water ended up with the vegetation shader.
- Do not disable `PlayerController` to freeze the player: the intro clip's `EndIntro` event turns it back on (and then it calls `Move` on a disabled CharacterController). Use `PlayerController.ScriptedControl`.
- URP: a disabled camera draws nothing with `Camera.Render()`; enable it for the call. A camera's RenderTexture read later came back empty, so the battle portrait is copied to a Texture2D right after rendering. A character just teleported still has stale skinned bounds and gets culled: wait, or widen `Camera.cullingMatrix`.
- `DestroyImmediate` is not allowed inside trigger callbacks; the arena starts the fight from `OnTriggerEnter`, so anything built in that call stack uses `Destroy` or built-in meshes.
- A batch PlayMode test that loads a scene leaves it loaded for the next test in the run; run scene-loading tests separately.
- Adding a `bool` to a `[Serializable]` class that is already saved in an asset: the existing entries have no key for it, so they load as `false` — **not** as the C# initializer. Pick the field whose false side is what the old data should mean (`narrativeOnly`, never `countsForObjective`), or shipped data silently flips meaning with no compile error.
- Tests and compiles no longer need Unity closed. With the Editor open, `unity recompile` reports compile errors and `unity command run_tests --mode EditMode` runs the suite in place, in seconds. PlayMode needs `--async_tests true` and then polling `unity command test_status`, because entering play mode reloads the domain and kills the synchronous request.
- `unity command menu --path ...` defaults to a 30 s timeout and **Update NPC Dialogues** exceeds it while reimporting; pass `--timeout 180` or the menu silently does not run.
- Serialized fields keep the values from when the component was added. Changing a default in code does not change `Mesopotamia.unity`; edit the `Level Session` object.
- uGUI `Outline` on a filled `Image` tints the whole quad; the hologram draws edges as thin boxes instead.
- Batch-mode tests need Unity closed; a throwaway PlayMode test that renders `Camera.main` to a PNG is a cheap way to check visuals. `WaitForEndOfFrame` does not run in batch mode, and overlay canvases are not in `Camera.Render`: switch the canvas to Screen Space Camera just past the near plane for the preview.
- The cube-guy hand is a rigid block rolled 90° in the idle pose; `WristPose` rolls it palm-down or it stands up vertically and looks like a bent wrist.

## Narrative v2: content (2026-11-23, branch `claude/funny-mclean-01905f`)
- [x] W2 quest tree with side quests, W3 state matrix for 21 talkers, props and stations, W4 `journalText` plus lore and decision nodes, W5 Navin lines and ember-out lines, W6 ending variants, recap card text and duel question tags, W7 tone fixes. Code: `MesopotamiaContent.Nodes/Journal/Talk/People/Places/Recap.cs`, check in `MesopotamiaContentCheck.cs` (`Atlas > Mesopotamia > Check Content`; batch `MesopotamiaContentCheck.UpdateAndCheckBatch`).
- Scene changes (not run in the scene yet): `MesopotamiaPuzzleSetup.WorldReactions` adds placeholder reactions under `Puzzles (Setup)/Reações do Mundo` (altar flame and light, clay on the desk, mud and water at the sluices) and wires `QuestNodeActivator` for them and for `Fumaça dos Telhados`; `MesopotamiaQuestPoiSetup` deletes the three stale quest POIs from the scene.
- [x] **v2 integration (2026-11-24):** systems (`claude/festive-kalam-97a412`, through `ec93949`) and content (`claude/funny-mclean-01905f`, through `d16290f`) merged into `feature/mesopotamia_narrative`; Update All Content + Update Battle Content + Check Content (53 nodes, 8 quests, 29 questions, 21 dialogues, 105 matrix rows, 0 errors), Setup Content In Scene, Setup Systems, scene saved. EditMode 198/198, PlayMode 35/35 (+11 Explicit capture tests skipped). Fixed at integration: the content setup looked up `Atlas.Navigator.QuestNodeActivator` by name, but the Navigator assembly has no namespace, so the 5 world reactions were skipped; now a direct call. `SetField` reflection now throws on a missing field instead of skipping.
- [ ] Not verified: the scene reactions (never run in the scene), text length in the speech bubble, any capture of the new lines. The visual review of `WorldReactions` and of the bubble text runs at integration, after the systems branch is merged.
- [ ] Navin's fragment lines are per node (`line_a/b/c.complete`, each about its own fragment, no counting); a count-aware line would need conditions on `navigatorLine`. `world.brasa_apagou` is set only by `CarriedItemClock` when the ember burns out; systems must keep it out of Navin's Decisões.
- [ ] `MesopotamiaMapBuilder.Places.cs` got a 3-line hook (`MesopotamiaContent.Apply`) so dialogue assets receive their openers.

## Merging the two parallel rebuilds of Uruk (2026-11-24, branch `feat-merge`)

Two branches rebuilt the same level from the same spec at the same time, which made this a choice
and not a merge of two halves. `feature/mesopotamia_narrative` carried 55 commits against
`feat-merge`'s 7, and its scope was a superset: the mission bag, the quest tree with real side
quests, dialogue that answers from the player's state, Navin's journal and memory, a world that
reacts to nodes, a duel and an ending that pay off the three decisions, and the final cone mosaic.
Its W1 also reverses the one-hand item rule on purpose, from a playtest that got stuck holding the
water jar with no way to take the clay. **So narrative v2 is the trunk**, decided with the user.

Fifty-one paths conflicted, and four of them could never have been resolved by hand: the scene, the
quest graph, `MesopotamiaContent` and the twelve dialogues are each regenerated wholesale by their
own generator, so a line-level merge would produce a graph matching neither one. Every file both
sides touched is now byte-identical to their branch; what crossed over from `feat-merge` is only
what has no equivalent there.

- **The canal (`Atlas.Puzzles`).** Line B was one dialogue choice that cleared the mud. It is now
  three gates and a shaduf on the irrigation canal, worked in the order the water allows:
  `Comporta da Cabeceira` (138, 120) → `Shaduf` (132.6, 162.5) → `Comportas Assoreadas`
  (132.6, 178), about sixty metres of canal, with `Comporta da Aldeia` (128, 215) off the solution
  (`order: 0`) so the `partilha` decision has something to be about. Rules in
  `Atlas.Core.Puzzles.SluiceNetwork`, scene side in `SluiceGate` / `ShadufWaterPuzzle`, content in
  `Sluice Puzzle.asset`. Working one out of turn refuses in the gate's own prompt, counts a mistake
  and changes nothing — no reset, no lock, and no panel: the plank turning and the water running are
  the whole interface. That is what keeps line B a route with a puzzle in it instead of a minigame
  at the end of one.
- `DialogueChoice.opensPuzzle`, one more opaque string on the carrier their schema already uses, so
  `Atlas.Exploration` still does not see `Atlas.Core`. Authored through `C(..., opens: "line_b")`.
- **Colour means dialogue, and nothing else does.** Forty-six mute residents wore the same six
  robes as the eleven speakers, so finding someone to talk to meant pressing E on everyone.
  **Atlas > Mesopotamia > Color Speaking NPCs** gives each speaker a deliberate robe (the two
  guards share ochre and read as a uniform, Anu's clergy share white, the Guide keeps his own blue)
  and puts everyone mute in `Robe Plain`: 11 dyed, 46 in linen, 848 material references rewritten.
  An NPC is the `Animator` of its animated model, never its `CapsuleCollider` — the first version
  filtered on the collider and painted 560 date palms beige.
- **The scene wiring tests**, rewritten for the merged world and widened. They assert invariants and
  never names, which is the only reason they survived at all: every talker whose dialogue reaches a
  node has a `QuestNpcTrigger`, every node named in the scene exists, every step with an
  `objectiveText` is reachable, every world reaction watches something real, every gate reports to
  the shaduf. The reach set knows all six routes a node can arrive by — dialogue choices, dialogue
  **openers**, `MinigameStation`, `PuzzleBase`, the duel, the portal and `triggerPoiId` — plus the
  level's first node, which `LevelSession` reaches by itself.
- `Tools/unity-tests.sh`, and the `CLAUDE.md` section on reading a test result honestly.
- The `Build Map` prohibition, re-verified against the merged scene: its root is still named
  `Mesopotamia` and there is still no `(Gerado)` root, so a run would build a second map beside the
  first. `TheSceneHasNoGeneratedDuplicateOfItself` now fails if it happens.

Dropped as superseded: the `Sexagesimal` receipt and its surface (their `ReceiptPuzzle` is better
sourced — proto-cuneiform counting signs, CDLI system S — and already wired), the
`line_*.investigate` / `line_*.decision` graph shape, the Mercador setup menu (their scene already
has him), `MemoryToast`, the one-hand `CarriedItem` with `CarryRefused`, and the tests of all of it.

EditMode **220/220**. Check Content clean: 24 dialogues, 119 matrix rows, 0 errors.

### Still open after the merge
- [ ] **Nothing of line B has been played.** The three gates and the shaduf exist and the tests say
      they are wired, but nobody has walked the canal: whether the placeholder cubes sit where a
      player can reach them (their height comes from a downward raycast into a dug canal bed),
      whether the plank's turn reads at all, and whether sixty metres is the right distance.
- [ ] `PlayerOutfitTests.JapanOutfitInJapan` trips on a stray particle log ("Particle Velocity
      curves must all be in the same mode"). The merge touches nothing under `Japan`, and the
      velocity modules in both Mesopotamia scenes are identical, so it is not the merge's doing —
      but it passed on `feat-merge` and fails here, and why is not established. PlayMode was not
      run to completion after the canal landed.
- [ ] The village gate is a placeholder in two senses: a cube, and a branch with no canal mesh
      behind it. The `shareA` / `shareB` lines describe water going down a reed-village canal that
      the map does not draw.
- [ ] `Atlas.Puzzles` now holds only the canal; `PuzzleDefinition` was trimmed to the gates. The
      receipt fields it used to carry are orphaned in `Sluice Puzzle.asset` until Unity rewrites it.

### Visuals and the Escriba's receipt, after the merge (2026-11-24)
- The merge took their `HoloStyle`, which had no `Holo` surface: both gameplay HUDs were drawing
  `Panel`, with a frame, and the bag **scaled** on every pickup. Restored `HoloEdge`, `WashGlass`,
  `Ghost`, `Holo`, `GradientTexture` and `HoloGlitch`, and repointed `QuestTrackerUI` and
  `CarriedItemHud` at the frameless surface: a glass wash, one 2 px tick, slow scanlines, a
  chromatic ghost behind the text, and a change that darkens and returns to full with a glitch
  instead of growing. The burn clock keeps its pulse — a timer running out informs.
- **The Escriba opens the receipt himself.** `MinigameStation` gained `ownsTarget` and
  `opensOnChoice`: with `ownsTarget = false` it stops switching its target off (on a person that
  muted the NPC before and after the line), and it opens only when a choice carrying that
  `opensPuzzle` was picked. "Já posso refazer o recibo?" now carries `opens: "line_a"` and the
  station lives on the Escriba; `Estação: Recibo` is destroyed by `Setup Systems` if an older run
  left one. The player no longer has to work out that talking to him was not enough.
- The clay moved off the mouth of the bridge to the side of it: the canal POI sits **on** the
  bridge, and 3.5 m along it put the pickup in the path of anyone crossing. Now (3.2, 0, 13) from
  the POI — less into the water, much further along the canal — which lands it at
  (86.2, -0.9, 152.8) against the bridge POI at (81.5, 139.8).
- Not run: no tests this pass, at the user's request. Nothing here has been seen on screen.

## Polimento: o Escriba, a quest de água e a ordem dos diálogos (2026-11-25)

O usuário pediu três coisas: reposicionar os NPCs da quest do Escriba, reposicionar o da quest de
água e **trocar** essa quest, e uma regra nova para toda lista de opções de diálogo.

### As distâncias, que eram o problema
Medido na cena, antes e depois:

| trajeto | antes | depois |
|---|---|---|
| Escriba → argila | 71 m (ida) | **22,9 m** |
| balde → shaduf | 265 m (ida) | **18,5 m** |

A argila estava amarrada ao `POI - Canais da Cidade`, que mora numa ponte a nordeste. O canal da
cidade também passa por (72, 95), na altura da Casa das Tábuas: a margem oeste fica em x ≈ 68, à
vista de quem sai da mesa. O balde estava na aldeia de junco, a oeste, e o canal a nordeste —
meio quilômetro de ida e volta antes de o puzzle começar; agora fica no posto da estrada que sai
do portão leste, com o shaduf e o Agricultor visíveis do mesmo ponto.

### Linha A
- **A argila** veio para a margem do canal ao lado da Casa das Tábuas, e todo texto que mandava o
  jogador "a nordeste" agora diz "logo ali a leste".
- **O Aprendiz saiu.** Ele sentava na mesma mesa repetindo o que o Escriba diz. Saíram com ele o
  diálogo `Apprentice`, o nó `side.apprentice`, o eco `echo.apprentice.a`, a side quest
  `apprentice`, as linhas de matriz e o `Sitting Idle` que só ele usava. Nada obrigatório se
  perdeu: o eco de `memoria_fiel` continua na Moradora (`echo.resident.a`). As duas falas boas
  dele viraram o nó `years` do Escriba, com o lore novo `lore.scribe_years`.
- **A mesa cresceu** de 1,6 m para 2,4 × 1,1. A malha é um asset gerado, então o menu novo a
  regrava com `CopySerialized` (GUID preservado, a cena pega sozinha), e a `BoxCollider` cresce
  junto. O Escriba é afastado se o tampo maior alcançá-lo.

### Linha B: fora o canal, entra o shaduf
As três comportas, o `SluiceNetwork`, o `SluiceGate`, o `ShadufWaterPuzzle`, o `PuzzleBase`, o
`PuzzleDefinition` e a assembly `Atlas.Puzzles` inteira saíram — o `ShadufWaterPuzzle` era a única
subclasse de `PuzzleBase`, e o `PuzzleDefinition` só servia ao canal. Saíram também o
`Sluice Puzzle.asset`, os diálogos `Head Sluice` / `Sluices` / `Village Sluice` e os 14 pares de
matriz deles.

No lugar, **`MinigameKind.Balance`**: `Atlas.Core.WaterBalancePuzzle` (regras puras, sem Unity, no
molde de `ReceiptPuzzle`) e `BalanceBoard` (`HoloStyle`, sem botão nenhum — uma viga não se
clica, se segura). A viga cai para um lado, o lado troca a cada 1,6 s, e um empurrão é duas vezes
mais rápido que a queda: segurar uma direção o tempo todo joga a viga para fora do outro lado, que
é o jogo. Sair da faixa entorna o que já subiu e zera o relógio — custa tempo, nunca a missão,
como o recibo. A estação mora no próprio `Shaduf`, com `ownsTarget = false` e
`opensOnChoice = "line_b"`, porque ele tem fala antes e depois da linha.

O `partilha` não mudou de sentido: a aldeia de junco continua rio abaixo e continua seca. Só a
frase "a aldeia, que te emprestou o balde" saiu. As reações do mundo (`Lama`/`Água nas Comportas`)
viraram `Sulco Seco` / `Água no Sulco`, ancoradas no shaduf — **do lado dos campos** (`-forward`;
a viga aponta para o canal, e do outro lado a água era desenhada por cima do próprio canal).

### A ordem das opções
Progresso no topo, informação no meio, sair embaixo, em todo diálogo. A ordenação é de **autoria**:
`Ch` ganhou um `ChKind` (`C` → Progress, `Info` → Info, `Bye` → Exit) e `Talk.Node` faz um
`OrderBy` estável — estável porque o nó de decisão tem de manter "a verdade" antes de "o que o rei
mandou". Não dá para ordenar em tempo de execução: o único sinal seria `nextNode == -1`, e isso
pegaria errado uma escolha de progresso que encerra a conversa (`C("Eu levo.", null, grants:
item.water_jar)`). `MesopotamiaContentCheck.OutOfOrder` e `DialogueChoiceOrderTests` guardam a
regra nos assets gerados. De quebra, `C("Agora não.", null)` do Mercador virou `Bye("Agora não.")`,
que é o que ela sempre foi.

### O menu novo
**Atlas > Mesopotamia > Place Quest Props** (`MesopotamiaPlacementSetup`), chamado no fim de
`Setup Content In Scene`. Existe porque `Build Map` é proibido nesta cena: mudar uma coordenada no
builder não mexe na cena que existe. Ele aposenta por nome o que o nível não tem mais (o Aprendiz,
as três comportas, a lama e a água delas e seus ativadores), regrava as malhas que mudaram de
forma e afasta o Escriba da mesa maior. Idempotente.

### Verificado
- EditMode **217/217**, PlayMode **37/37**. Check Content limpo: 20 diálogos, 0 erros.
- Testes novos: `WaterBalancePuzzleTests` (6), `DialogueChoiceOrderTests` (2), dois casos de
  equilíbrio em `MinigameStationTests`. `SluiceNetworkTests` (10) e os dois testes de canal em
  `MesopotamiaSceneWiringTests` saíram; `EveryMinigameStation_IsAuthoredAndSolvesARealNode` virou
  um `switch` (com `if/else` a estação de equilíbrio cairia no ramo do mosaico) e ganhou
  `TheShaduf_CarriesTheBalanceStation_AndItIsWhatClosesLineB`.
- `MesopotamiaContentCapture`: nada flutuando nem enterrado (folga ≤ 4 cm em tudo que mudou,
  nenhum collider sobreposto), e as fotos confirmam a mesa grande sem o Escriba dentro dela, a
  argila na margem ao lado da ponte, e o balde no descampado com o shaduf à vista.
- **Não jogado ainda.** O minijogo foi exercitado pelas regras e pela estação, não com as mãos:
  falta sentir se 6 s de equilíbrio, faixa 0,22 e queda 0,55 são o ajuste certo.

## Nada trancado atrás de uma conversa (2026-11-25)

Três travas saíram, a pedido do usuário.

### A cidade fica aberta
Os quatro portões da muralha carregavam um `QuestGate` em `city_gate`, e `hub` exigia `city_gate`:
a fase inteira ficava atrás de uma conversa com o Guarda do Portão. Agora `SetupCityGates` só
levanta a grade que alguns modelos trazem (ela sozinha barra um jogador de 2 m) e não cria mais
bloqueio nenhum; `Place Quest Props` apaga os quatro `Portão da Cidade N` que já estavam na cena;
`hub` depende de `start` e é alcançado ao entrar no POI do mercado.

O guarda não some: ele continua perguntando de que é feita a muralha, e responder certo continua
alcançando `city_gate`. O que mudou é o que isso vale — o respeito dele, não a passagem. As falas
foram reescritas para não prometerem o que não é mais verdade ("Entre, viajante, o portão fica
aberto... mas eu tenho uma pergunta"), e errar manda ao Barqueiro sem barrar ninguém.

### O Eanna abre com um fragmento
`eanna_gate` exigia `line_a.complete`, `line_b.complete` e `line_c.complete`; agora exige só `hub`,
e quem decide é o Guarda do Eanna: basta **um** pedaço na mão. Como as condições são ANDadas e não
existe "qualquer um destes", a opção está escrita três vezes, e cada uma exige também **não** ter
os fragmentos listados acima dela (`items: A("fragment_b", "!fragment_a")`) — assim exatamente uma
aparece, qualquer que seja a combinação. Quem chega com os três ganha uma saudação própria
(`whole`), mas a ação é a mesma. O opener que alcançava `eanna_gate` no "olá" saiu: entregar é uma
escolha, como manda a regra dos nós de contato.

Com isso o duelo fica alcançável depois de uma linha só. O `BattleModel` já lida com isso: memórias
e itens dependem do que a quest deu, então entrar cedo é entrar mais fraco, não entrar quebrado.

### A HUD dos fragmentos só aparece com o primeiro
`FragmentHud` desenhava as três vagas desde o começo. Três vagas vazias na primeira hora são um
placar de zero, não um objetivo. `ShowOrHide` liga o canvas só fora do duelo **e** com ao menos um
fragmento; a partir daí ela fica, e as vagas vazias passam a dizer o que falta — que é o que Navin
anuncia no primeiro minuto de qualquer jeito. O comentário da classe, que defendia o contrário,
foi reescrito.

### Verificado
- EditMode **219/219**, PlayMode **40/40**. Check Content limpo: 20 diálogos, 0 erros.
- Testes novos: `MesopotamiaSceneWiringTests.TheCityIsOpen_AndTheMarketDoesNotWaitForTheGuard` e
  `TheEanna_OpensForOneFragment` (este monta um `QuestState` com uma linha só e exige que
  `CanReach(eanna_gate)` dê true, para as três linhas), e `FragmentHudTests` (3 casos: escondida
  com zero, aparece no primeiro e fica, sai no duelo e volta).
- Cena salva com os quatro bloqueios apagados; só sobrou o `QuestGate` do Eanna.
- **Não jogado.** Falta andar da plataforma até o mercado sem falar com ninguém, e entrar no Eanna
  com um fragmento só, com as mãos.

## Duas missões, o portão de volta, e uma suíte do tamanho certo (2026-11-26)

### O rastreador agora tem duas missões
Eram três (`entrance`, `fragments`, `tablet`), e a primeira era "A cidade de Uruk (0/2) — escolha um
caminho: o portão da cidade / o mercado", que é um menu, não uma missão. Agora:

1. **`discovery` — "Descubra o que está acontecendo em Uruk".** Um passo só, o nó novo `uruk.news`,
   e **qualquer** pessoa com fala o alcança ao começar a conversa. Não existe a pessoa certa.
2. **`tablet` — "Pegue os 3 fragmentos e derrote Gilgamesh".** A fase inteira em oito passos:
   mercado, as três linhas em qualquer ordem, portão do Eanna, pátio e mosaico, duelo, convite.

`MesopotamiaPuzzleSetup` ganhou `SpreadTheNews()`: além dos nove NPCs das tabelas de conteúdo, ele
varre a cena e dá `uruk.news` a **todo** `NpcDialogue`, porque "fale com alguém" quer dizer alguém.
Isso pegou dois que estavam de fora: o Gilgamesh do zigurate e o `Guide NPC`, sobra da demo antiga
de diálogo. E pegou um defeito junto: o Guide alcançava `city_gate` e `hub` ao ser cumprimentado —
um NPC de demonstração parado no mercado que abria o portão da cidade pelas costas do guarda.
Quem não é do conteúdo agora fica só com a notícia; progresso só sai das tabelas.

### O portão da cidade voltou
Tinha sido destrancado de manhã; o usuário o quis de volta, com uma diferença: **sem missão**. Os
quatro bloqueios voltaram em `SetupCityGates`, o Guarda do Portão volta a abrir ao ser respondido, e
as falas dele voltaram ao tom de quem barra. O que não voltou foi o passo no rastreador: `city_gate`
não pertence a nenhuma sub-missão. `hub` continua pendurado em `start`, não em `city_gate` — a
muralha já é a tranca, e uma segunda, no grafo, só repetiria a primeira.

### A suíte encolheu de ~220 para 42 testes de jogo
A pedido do usuário. Ficou o que pega erro de verdade:

| arquivo | casos | o que protege |
|---|---|---|
| `MesopotamiaSceneWiringTests` | 14 | inteiro. É o único que pega a fase não abrir, e existe por causa de uma falha real |
| `QuestItemTests` | 4 | bolsa, descarte, devolução no fim da missão, contagem de objetivos |
| `ChoiceRequirementsTests` | 4 | a semântica de itens/flags/nós, inclusive o `!item` em que o Guarda do Eanna se apoia |
| `BattleModelTests` | 3 | fases, pergunta final, memórias que dependem da recompensa da quest |
| `MinigamePuzzleTests` | 3 | recibo e mosaico |
| `WaterBalancePuzzleTests` | 3 | o shaduf |
| `QuestProgressTests` | 3 | estado das sub-missões e o "escolha um caminho" |
| `DialogueSessionTests` | 3 | índice das escolhas visíveis, openers, opções esmaecidas |
| `DialogueChoiceOrderTests` | 2 | progresso em cima, informação no meio, sair embaixo |
| `DialogueAssetExitTests` | 1 | ninguém fica preso numa conversa |
| `PlayerAnimationAssetTests` | 2 | as velocidades de passo que o `CLAUDE.md` manda casar |
| `MinigameStationTests` | 4 | abrir pela conversa e resolver os três minijogos |
| `FragmentHudTests` | 3 | a faixa escondida até o primeiro fragmento |

Apagados: `BurnClockTests`, `GlobeMappingTests`, `NavigatorBubblesTests`, `NavigatorContextTests`,
`NavinMemoryTests`, `WorldReactionTests`, `BattleFlowTests`, `BurningItemTests`,
`DialogueInteractionTests`, `GlobeMenuTests`, `MesopotamiaUiCaptureTests`, `PauseMenuTests`,
`PlayerOutfitTests`. O Gemini (`GeminiProtocolTests`, `GeminiRetryTests`, `GeminiSettingsTests`,
`NavigatorGeminiIntegrationTests`, 46 casos) ficou intacto, por decisão do usuário.

**O que se perdeu, para ninguém descobrir do jeito difícil:** não há mais teste do relógio da brasa,
dos balões e do contexto do Navin, das reações do mundo, do fluxo do duelo em cena, da interação de
diálogo com o jogador, do menu de pausa, do globo, das roupas do jogador, nem as capturas de tela da
UI. O `git` guarda tudo; `git show <commit anterior>` traz qualquer um de volta.

De quebra, saiu a instabilidade conhecida: `PlayerOutfitTests.JapanOutfitInJapan`, que falhava de vez
em quando com o log de partículas do Japão, era um dos apagados. Antes de apagar ele rodou duas
vezes, uma vermelha e uma verde, confirmando que era intermitente e não desta mudança.

### Verificado
- EditMode **85/85** (42 de jogo + 43 do Gemini), PlayMode **10/10** (7 + 3).
- Check Content limpo: 20 diálogos, 0 erros. Cena salva, com os quatro portões trancados de novo,
  as duas missões no `Mesopotamia.asset` e os onze falantes alcançando `uruk.news`.
- **Não jogado.** Falta ver na tela as duas missões e o portão abrindo pela resposta do guarda.

## Japão: a narrativa da Mesopotâmia replicada (2026-11-26, branch `feature/japan_narrative`)

Contrato: [JAPAN_NARRATIVE_SPEC.md](JAPAN_NARRATIVE_SPEC.md) (adapta `design/JAPAN.md` à estrutura v2 de Uruk).
Fatos: [JAPAN_FACTCHECK.md](JAPAN_FACTCHECK.md), checagem na web dos 23 pontos do roteiro; o roteiro passou com
correções (espelho "um grande espelho", ferreiro não pole espelho, temizu em 3 passos, nijiriguchi 60 a 70 cm,
náufrago sem lei inventada, crédito da cena da caverna dividido, "segundo a tradição, o primeiro waka").

- Estrutura de Uruk: `discovery` (um passo, `vale.news`, qualquer NPC) e `treasures`; Jizō opcional sem tranca;
  três linhas rota + minijogo; o Torii do Mar abre a ponte com 1 objeto, a cena do sakaki e o duelo pedem os 3
  (decisão do usuário).
- Sistemas novos e genéricos: `MinigameKind.Sequence` (`SequencePuzzle`, `SequenceBoard`; forja, temizu, sakaki);
  Balance com título/dica configuráveis (a chama do cais); textos de Uruk saíram do `BattleController` para o
  `BattleDefinition`; golpes `Storm`, `Gale`, `Serpent`; `BattleSetup` por nível (`SetupJapanScene`);
  `LevelDefinition.objectiveItemNoun` / `objectiveItemsTitle`; `Editor/Content/DialogueAuthoring.cs` com o `Talk`
  compartilhado pelos dois níveis (Uruk regenera idêntico).
- Conteúdo: `Editor/Japan/JapanNarrative.*.cs` (71 nós, 5 quests, 9 itens, 19 diálogos em matriz de estado,
  diário, falas do Navin, recap), `JapanItemSetup` (**Atlas > Japan > Update All Content**), `JapanContentCheck`
  (**Atlas > Japan > Check Content**: 132 linhas, 0 erros), `JapanBattleContent` (Susanoo, Fúria x Serenidade).
- Cena: `JapanNarrativeSetup` (**Atlas > Japan > Setup Narrative In Scene**), chamado no fim do
  **Build Japan Scene**: 27 peças (props-cubo, 4 estações, Náufrago, Susanoo no palco, portão da ponte, portal,
  fim da tempestade, katana escondida até a linha A), moradores mudos com `Cloth Plain`.

### Verificado
- Compila. EditMode **106/106**, PlayMode **14/14** (inclui `JapanSceneWiringTests`, 7 casos, e os casos novos de
  Sequence). Check Content do Japão e da Mesopotâmia limpos.
- **Não jogado.** Falta andar a fase: posições dos props, o bloqueio da ponte, a pedra sagrada no palco, o tom de
  cinza do Susanoo provisório, os três golpes novos e o painel Sequence na tela.

### Em aberto
- [ ] Revisão humana do PT-BR (falas, perguntas do duelo).
- [ ] Ícones dos itens do Japão (hoje sem ícone: disco ciano no lugar).
- [ ] Falas que reaproveitam o diálogo antigo e não estão nos POIs: 108 desejos do sino, gesso que protege a
      madeira do fogo. Conferir ou cortar.
- [ ] Modelos reais: Susanoo, espelho, magatama, ramo de sakaki.
- [ ] `BattleController`: textos de status de Escudo/Reforço ainda dizem "Tijolo"/"Selo" (o Japão só usa Cura).

## Trilha da missão rastreada (2026-11-26, branch `feature/japan_narrative`)

- `Atlas.UI.QuestTrail` (no objeto `Level Session`): depois de 7 s parado (5 a 10, no Inspector) aparece uma
  trilha fina e tracejada, no ciano do Navin e quase transparente, do jogador até o destino do passo rastreado.
  Fica enquanto ele anda e some ao chegar (4 m), ao mudar o passo, em diálogo, minijogo, pausa, duelo ou após 25 s.
- Destino (`QuestTrailTargets.Find`, testado em `QuestTrailTests`): quem entrega o item de missão que falta → a
  estação do minijogo que resolve o nó → quem alcança o nó numa fala (ou pelo `QuestNpcTrigger`, para "fale com
  alguém") → o POI que dispara o nó. Sem destino (passo "escolha um caminho", duelo), sem trilha.
- Caminho por NavMesh, assada pelo setup (`QuestTrailSetup.AddTo`, menu **Atlas > Quest Trail > Add To Current
  Scene (bake NavMesh)**), chamado no fim de `JapanNarrativeSetup.Setup` e de `MesopotamiaSystemsSetup.Setup`. Os
  bloqueios dos `QuestGate` saem do bake: a trilha leva até o portão fechado. `CulturalScenes/<Cena>_NavMesh.asset`.
- Verificado: compila, EditMode 106/106, PlayMode 15/15. **Não visto na tela**: o tracejado, a largura e o alfa
  podem precisar de ajuste. O material usa `Sprites/Default` (o `Particles/Unlit` configurado em runtime não
  aparecia na tela).
- Pegadinha: rodar **Setup Systems** sozinho recria o Gilgamesh sem `uruk.news`; rode **Setup Content In Scene**
  depois (a ordem de sempre), ou `MesopotamiaSceneWiringTests` falha.

## Validação visual do Japão e ícones (2026-11-26)

- Ícones dos 9 itens do Japão desenhados por código (`Editor/Japan/JapanItemIcons.cs`, reaproveita o rasterizador
  de `MesopotamiaItemIcons`), gerados por **Update All Content** em `Environment/Japan/Textures/Items`.
- Visto no Editor em Play (via `unity command eval` + `capture_game_view --source screen`): a trilha (depois de
  trocar o material para `Sprites/Default` e engrossar para 0,14 m), o minijogo da forja, a lanterna do cais
  (título, dica e agora também as linhas de estado próprias: `MinigameStation.balanceReadouts`), a faixa dos três
  objetos com os ícones, a bolsa com o jarro de óleo, a katana que só aparece depois da linha A, o rastreador no
  topo da ilha e a abertura do duelo contra Susanoo (placeholder do Gilgamesh tingido).
- Capturas em batch dos pontos narrativos: `Atlas > Japan > Capture Views To Logs` agora inclui `n1`..`n7`.
- Pegadinha: com o Editor minimizado ou em segundo plano o Play não renderiza, e `capture_game_view` devolve o
  último quadro. Trazer a janela para frente antes de capturar.
- Testes: EditMode 106/106, PlayMode 15/15.
- Não visto: o painel Sequence resolvido (só aberto), o fim do duelo, Susanoo no palco depois da vitória, o portal.

## Trilha sob demanda, fluxo revisto e detalhes de HUD (2026-11-27)

Pedido do usuário depois de jogar: a trilha estática e sem graça, a lanterna do cais impossível de acender, a
trilha que nunca aparecia na missão da trouxa, e um rastreador desorganizado.

### Dois defeitos de jogo, com a causa
- **A lanterna do cais não acendia.** O interactor media a distância até o *pivô* do alvo (2,8 m) e exigia linha de
  visada até ele. A caixa de interação estava dentro da lanterna de pedra (≈ 4 m de largura): ninguém chegava perto
  o bastante, e a própria pedra bloqueava a visada. Agora `PlayerDialogueInteractor.DistanceTo` /
  `HasLineOfSight` medem até o ponto mais próximo dos colliders do alvo, e `JapanNarrativeSetup.Fixture(...,
  encloses:)` faz a caixa envolver a malha visível (a lanterna usa `Lanterna do Porto (Tōmyōdai)`).
- **A trilha não aparecia na trouxa do Viajante.** O rastreador e a trilha só mostram um passo com `objectiveText`,
  e o passo `access_quest.found` não tinha (em Uruk os passos das secundárias têm). Agora tem.
- De quebra: o Náufrago só dizia "Até logo" depois da decisão do Pescador, e a fala que alcança `line_b.castaway`
  sumia; todas as saudações dele reusam o menu. E três cópias da `Margem de Argila` (do commit `b3f0899`) estavam
  dentro do canal de Uruk, inalcançáveis, e a trilha apontaria para a mais próxima: removidas da cena.

### O teste que pega isso daqui em diante
`Tests/SceneEditMode/LevelPlaythroughTests.cs`, para Japão e Mesopotâmia:
1. **Joga a fase inteira como dados**, uma vez por combinação de decisões (2³): fala com todo mundo pelos assets de
   diálogo de verdade (openers, opções visíveis, efeitos), resolve os minijogos pedidos, entra nos POIs, vence o
   duelo. Exige `ending`, todas as missões concluídas, todo nó alcançado em alguma partida e um destino para a
   trilha em todo passo rastreado.
2. **Todo passo rastreado tem objetivo** (exceto o primeiro de uma secundária).
3. **Todo E é alcançável a pé**: há chão da NavMesh, ligado ao spawn, de onde o interactor ofereceria o alvo pelas
   regras dele mesmo (distância e visada). Foi este que achou a lanterna e o palco.

### A trilha (`Atlas.UI.QuestTrail`)
- **V** (ou D-pad para cima) mostra o caminho por ~5 s, para qualquer passo rastreado, secundárias inclusive. Não
  fica ligada: aparece, orienta e some.
- Um ponto claro corre do pé do jogador até o destino (ease-out), revelando uma linha de traços suaves que fluem para
  o destino, afinada no começo; no fim, um farol: anel de sonar no chão (como o ping do globo), um losango girando e
  respirando e um feixe fino de luz. Para sair, a cauda se recolhe em direção ao destino enquanto tudo esmaece. Fecha
  antes ao chegar, ao mudar o passo, ou com diálogo, minijogo, pausa e duelo.
- NavMesh: o bake ignora os bloqueios dos `QuestGate` e as paredes do duelo (`BossArena.fightBlockers`), que ficam
  na cena mas só ligam na luta; e o agente tem raio 0,25 m (`QuestTrailSetup.TrailAgentRadius`, gravado em
  `ProjectSettings/NavMeshAreas.asset`): com 0,5 m, o raio do jogador, a erosão fechava a fresta entre o poste e a
  tina de saquê no portão do palco, por onde a cápsula do jogador passa deslizando.
- O setup troca o componente inteiro (valores antigos serializados na cena sobreviveriam a um padrão novo).

### Rastreador e HUD
- Rastreador em níveis, alinhado à esquerda dentro do painel: rótulo "MISSÃO PRINCIPAL / SECUNDÁRIA", título e
  progresso, passo em negrito, objetivo em tom suave, e uma linha viva "› a 45 m   V guiar" (só quando há destino).
  Contorno escuro discreto no texto para ler sobre areia e céu; o fantasma cromático agora tem texto (estava vazio).
- Toasts entram em fade com um leve deslize e saem em fade, em vez de piscar.
- O rastreador recua (30%) durante diálogo e minijogo.
- Menu de pausa: legenda de controles (Esc, V, E, Shift). Navin ensina o V ao chegar no mercado / cruzamento.
- Japão: o erro "Particle Velocity curves must all be in the same mode" (a cada 5 s no console) vinha das nuvens da
  tempestade; corrigido no builder e na cena.

### Verificado
- EditMode **112/112**, PlayMode **15/15**.
- Em Play no Editor: V desenha a trilha pelo cais até o jarro de óleo, com o anel e o feixe no destino; some depois
  de ~5 s. Rastreador novo e legenda da pausa vistos na tela.
- **Não visto**: a trilha no gamepad (D-pad), a cena da lanterna acesa jogando de verdade (o teste de alcance e o
  playthrough cobrem a lógica), o duelo até o fim.

## Lanterna do cais: câmera e minijogo (2026-11-27)

- **Câmera dentro da lanterna.** A câmera de diálogo enquadrava o ponto médio entre o jogador e o *pivô* do alvo; o
  da lanterna (a caixa que envolve a pedra) fica na base, no nível do mar, dentro da pedra, e o spherecast que a
  afastaria não acerta superfície vista de dentro. Agora `ThirdPersonCameraController.BeginDialogueShot(npc, focus)`
  recebe o lado do alvo voltado para o jogador (`PlayerDialogueInteractor.FocusPoint`). Os pontos de fala e de
  balão de um fixture que envolve malha vão para a altura do chão do jogador (o "Aperte E" ficava sob o cais).
- **A barra não enchia dentro da faixa.** `BalanceBoard` desenhava a faixa com o dobro da largura real (a viga anda
  `Tilt × metade do trilho`, a faixa usava o trilho inteiro). Metade da faixa visível não contava. Vale para o
  shaduf de Uruk também. `MinigameStationTests` agora confere que a faixa desenhada é a que conta.
- **Mais fácil, só a lanterna:** faixa 0,28 (era 0,22), deriva 0,45 (era 0,55), 5 s de chama (eram 6). O shaduf
  mantém os valores dele.
- Verificado em Play: diálogo com a câmera de lado, fora da pedra; o painel abre, e com a viga na faixa desenhada a
  barra enche ("Na faixa. A chama está crescendo."). Não terminei o minijogo à mão (latência da automação).
  EditMode 112/112, PlayMode 15/15.

## Topo da ilha: a rocha de verdade, o "Aperte E" e o portal (2026-11-28)

- **A rocha sagrada é a iwakura do mapa** (a pedra com a corda de palha no fundo do palco), não mais um cubo cinza
  na borda oeste que ninguém sabia para que servia. `JapanNarrativeSetup` põe uma caixa invisível em volta dela
  (`SacredRock`), tira a malha do cubo antigo, e o objetivo de `final_puzzle` diz o que fazer: "Aperte E na rocha
  sagrada, a pedra com a corda de palha no fundo do palco, e monte o ramo de sakaki...".
- A iwakura fica na borda da arena: quem resolve o ramo já está dentro quando ela arma. `BossArena` ganhou
  `startIfAlreadyInside` (só no Japão; Uruk continua começando ao entrar): a luta começa assim que o painel e a
  conversa fecham.
- **O "Aperte E / X" sumia perto de coisas altas.** O balão escondia sempre que o ponto de ancoragem saía da tela, e
  com a câmera baixa e perto de uma pedra alta ele ficava acima da borda. Agora, se o ponto está à frente da câmera,
  o balão fica preso dentro da tela (abaixo do rastreador). Vale para tudo nos dois níveis.
- **Portal**: no chão do palco, logo à frente da rocha (estava em cima dela).
- Verificado em Play: "Aperte E / X para a rocha sagrada" aparece junto da rocha; depois do fim, a tempestade some,
  o Fuji aparece e o portal está de pé no palco. EditMode 112/112, PlayMode 15/15.
## Checkpoint: a porta do rei, o conhecimento e o duelo (2026-11-26)

O jogador não tinha motivo para procurar os fragmentos: a tábua era uma tarefa que o Navin anunciava
no primeiro minuto. Agora a cidade nega a entrada primeiro, e procurar é a resposta a essa recusa.

### As três missões

| missão | passos | quando aparece |
|---|---|---|
| `discovery` — Descubra o que está acontecendo em Uruk | `gilgamesh.porter` | do início |
| `knowledge` — Adquirir conhecimento | O Escriba, O canal, O Templo Branco | depois da recusa |
| `duel` — Enfrentar Gilgamesh | entrar, pátio e mosaico, duelo, convite | com os três conhecimentos, ou já estando dentro |

`uruk.news` e a missão `tablet` saíram. O mercado (`hub`) continua existindo como lugar, POI, verbete
de diário e fonte de pergunta do duelo, mas perdeu o `objectiveText`: deixou de ser passo.

### A cena da porta

O nó `gilgamesh.door` é disparado pelo POI `uruk_eanna`, que já existia como caixa de 26 × 8 × 10 no
adro, logo antes do portão. Ao entrar ali: o `QuestGate` do Eanna **fecha** (campo novo
`closesOnNode`; até então ele estava aberto e era atravessável) e o Porteiro fala sozinho.

### Fala livre de NPC — mecanismo novo

Nada no jogo iniciava fala sem o jogador apertar E. Agora:

- `WorldSpeech` (Atlas.Navigator) é dono de **uma** bolha, reapontada a cada falante
  (`SpeechBubble.SetSpeaker`): uma cidade cheia de gente custa um canvas, não um por pessoa.
- `NpcRemark` fica no NPC: `(onNode, lines[], reachesNode)`. Dispara no evento, nunca num nó já
  alcançado quando a cena abriu — repetir uma cena ao carregar seria um fantasma.
- Uma fala pode **alcançar um nó ao terminar**, e é isso que fecha a primeira missão: o Porteiro
  falando com você *é* a conversa.
- O Navin dá a vez (`NavigatorBrain.WorldTalking`). A espera é de mão única, de propósito: a bolha do
  mundo nunca espera o Navin, então nenhum dos dois pode travar o outro.
- A fala do Porteiro, como todo o resto, mora em `MesopotamiaContent.Remarks`, não na cena.

Para quem chega pela lateral e aperta E antes de o portão fechar, o diálogo tem a mesma saída: a
opção "Eu vim falar com o rei." alcança `gilgamesh.porter`.

### O campo de visibilidade

"Os três conhecimentos **ou** já estar dentro" é um OU, e `requiredNodes` é tudo E. Daí
`QuestDefinition.showWhenNodes`: uma missão apenas *disponível* só é listada quando aqueles nós
estiverem alcançados; uma missão **ativa** aparece sempre, porque esconder do jogador a missão em que
ele está é mentira. Vazio = sem restrição, que é como carrega toda missão salva antes do campo.

Uma regra, três leitores, todos por `QuestProgress.IsListed`: o rastreador, o log do menu de pausa e
o `ProgressSummary.ActiveObjectives` (sem este último o Navin anunciaria o duelo enquanto mandava o
jogador aprender).

**Uma consequência para saber de antemão:** quem entra com um conhecimento só vê o rastreador
continuar em "Adquirir conhecimento", porque ela é a missão de cima e ainda tem passo aberto. O duelo
está no log e assume o rastreador no primeiro passo dele — a conversa com a Sacerdotisa no pátio.

### O Porteiro do Eanna

Era "Guarda do Eanna", que se lia como uma segunda cópia do Guarda do Portão — e os dois guardam
coisas muito diferentes. O renome do objeto gerado entra na lista do `Place Quest Props`, que roda
agora **antes** da ligação dos NPCs por nome.

Ele responde ao que o jogador aprendeu: openers para os três fragmentos, para cada par e para cada
um sozinho, nessa ordem (primeiro que casa vence, sem negação), mais a recusa e o "onde se aprende".

### Verificado
- `unity recompile` limpo. `Check Content`: **20 diálogos, 106 linhas de matriz, 0 erros**.
- Cena salva e conferida por eval: `Porteiro do Eanna` existe, com `NpcRemark`
  `gilgamesh.door → gilgamesh.porter`; um `WorldSpeech`; `Portão do Eanna` com
  `opens=eanna_gate closes=gilgamesh.door`; os quatro portões da cidade em `city_gate`; e **ninguém**
  alcançando nó por ser cumprimentado.
- `Mesopotamia.asset`: `discovery` ×1, `knowledge` ×3, `duel` ×4 com `showWhenNodes` de 3;
  `uruk.news` sumiu; `eanna_gate` exige `gilgamesh.porter`; `hub` sem objetivo.
- **Testes não rodados**, por pedido do usuário (ele chama quando quiser). Mudaram:
  `TheFirstQuest_IsClosedByThePorterAndNobodyElse` (no lugar do `...ByTalkingToAnyone`),
  `TheEannaGate_StandsOpenUntilThePlayerWalksUpToIt` (novo), `TheEanna_OpensForOneFragment`
  (agora alcança o Porteiro antes) e `QuestVisibilityTests` (novo, 4 casos).
- **Não jogado.** Falta ver o portão descendo, a bolha do Porteiro aparecendo sem apertar nada, e as
  falas dele com um, dois e três fragmentos.

## Falar por perto, sem caixa vazia (2026-11-29, branch `feat-merge`)

Uma rodada de reescrita das três superfícies de texto (balão do diálogo, rastreador, pause) foi
feita e **desfeita**: na tela ela não convenceu. Do que foi feito, uma coisa ficou — e ela não era
cosmética.

**Um nó cujo único caminho é a despedida não abre mais caixa.** Era um beco: o jogador lia a linha,
nenhuma opção movia nada, e a única porta era Esc — e o próprio `DialogueAsset.cs` avisava o autor
sobre isso como perigo, não como caso tratado. Agora `DialogueSession.TryReadOneWayLine` lê, **sem
nenhum efeito colateral**, qual seria a linha e se há algo a decidir; enquanto não há, `NpcAside`
liga `InteractableTarget.Muted` (o E some) e diz a frase no balão quando o jogador entra no raio de
6 m. Sai do raio e a frase é cortada no meio. Nove pessoas do conteúdo têm o componente, posto pelo
*Setup Content In Scene*.

Isso exigiu duas mudanças reais no que já existia: `SpeechBubble.Say` era **incortável** (ganhou um
`holdWhile` e um contador de geração, para uma fala nova matar a anterior), e `WorldSpeech` só tinha
fila de remark, que espera o jogador — agora tem uma vaga de aparte ao lado dela, e remark tem
prioridade, porque remark é evento de quest e tem de ser dito.

Junto veio o classificador na própria estrutura: `DialogueChoice.IsWayOut` e `IsInformation`. A
definição já existia dentro do `DialogueChoiceOrderTests` (termina a conversa **e** não faz mais
nada); subiu para o dado, e o teste passou a ler de lá. Três casos novos em
`Tests/EditMode/DialogueOneWayLineTests.cs` guardam isso, incluindo o `"Eu levo."`, que termina a
conversa mas leva o jarro e portanto não é despedida.

**E falar com alguém agora cala o Navin na hora.** Ele já esperava antes de começar uma fala, mas
uma fala no ar seguia por cima da caixa de diálogo. Como consequência, a narração de POI passou a
esperar o jogador estar livre em vez de começar e ser perdida.

### O que foi desfeito

O balão do Navin como superfície do diálogo com input, as opções em três faixas, e a tipografia nova
do rastreador e do menu de pause. Duas coisas dessa rodada ficaram de propósito: o menu
**Atlas > Dialogue > Upgrade Speech Bubble UI** agora trabalha na cena aberta (ele apontava para
`Assets/Scenes/New Scene.unity`, de antes das fases existirem, e por isso nunca serviu a nenhuma das
três), e o rastreador deixou de repetir o título da etapa entre o nome da missão e o objetivo.

### Não visto na tela

O raio, o corte da frase na borda e o Navin calando não foram jogados. EditMode passou (93/93) antes
do recuo; depois dele, não foi rodada de novo.

## A branch do Japão trazida para a `feat-merge`, sem commit (2026-11-29)

`origin/feature/japan_narrative` nunca foi mergeada na main, e o nosso `3cc302b` era ancestral dela:
trazê-la foi **avanço puro de ponteiro** para `ab7c041`, sem criar commit nenhum. Vieram 168 arquivos
— a narrativa inteira do Japão (71 nós, 5 quests, 9 itens, 19 diálogos, duelo do Susanoo armado), o
`MinigameKind.Sequence`, a trilha da missão (`QuestTrail` + NavMesh assada pelo setup dos dois níveis),
o `LevelPlaythroughTests`, o alcance medido até os colliders e os docs `JAPAN_NARRATIVE_SPEC.md` e
`JAPAN_FACTCHECK.md`.

### O método, porque a árvore tem trabalho não commitado de mais de uma pessoa

Dos 50 arquivos sujos, **10** eram tocados pela branch; nenhum arquivo novo colidia. A cena e o
`Mesopotamia.asset` voltaram ao HEAD de propósito (a branch sobrescreve os dois, e os dois são
regeneráveis por menu); os outros 8 foram num stash, depois o `merge --ff-only`, depois `stash pop`.
Cópias dos 10 originais ficaram fora do repositório antes de qualquer coisa.

Antes de descartar a cena, a diferença entre ela e a da branch foi listada objeto por objeto e toda
explicada: os 9 `NpcAside`, o conjunto do `Fala do Mundo` (WorldSpeech, SpeechBubble, canvas, texto),
um `NpcRemark` — todos postos por menu — e as três `Margem de Argila` duplicadas e inalcançáveis, que
a branch tirou de propósito.

### Os cinco conflitos

- **`MinigameBoards.cs`**: os dois lados consertaram o mesmo defeito da faixa do shaduf e discordam em
  7 px. Ficou o nosso (`× 0,5 × tolerância + meia viga`), que deixa o retângulo da viga rente à borda
  no instante em que o centro dela — o que conta — chega ao limite; da branch ficaram o título, a dica
  e as linhas de estado configuráveis, de que a lanterna do cais depende. A nossa linha de "entornando"
  virou um quarto texto opcional, com queda para o terceiro: fixa, ela faria a lanterna japonesa falar
  do shaduf.
- **`MinigameStation.cs`**: adição dos dois lados. Entraram o `Sequence` com seus campos de texto **e**
  o `balanceSpill`, com os padrões novos (10 s, 0,3).
- **`QuestTrackerUI.cs`**: o redesenho da branch inteiro, e dentro dele a mudança pedida pelo usuário —
  o título da etapa não se repete entre o nome da missão e o objetivo.
- **`MesopotamiaContent.Nodes.cs`**: ficou a fala do Navin no mercado das três missões (a via para o
  norte, o rei trancado) **mais** a frase que ensina o V, porque agora a trilha existe.
- **`Docs/PROGRESS.md`**: os dois lados.

`MesopotamiaSystemsSetup.cs`, `ProgressSummary.cs` e o `CLAUDE.md` o git resolveu sozinho; as quatro
regras que importam convivem (a do `NpcAside`, a do alcance até os colliders, a seção do Japão e a
"Two surfaces").

### A cena, recuperada por menu e não por merge

`Update All Content` → `Setup Systems` → `Setup Content In Scene`, nessa ordem (a pegadinha anotada na
branch), e o log confirma peça por peça: 12 de 12 peças com o `Fala do Mundo`, e "10 NPCs ligados,
1 com fala livre, 9 que falam de perto, 8 objetos de rota". O `Guarda do Eanna` voltou a ser
`Porteiro do Eanna`, o asset regenerou com as três missões e 54 nós, e a NavMesh da trilha foi assada
de novo depois do setup (49 mil vértices).

**O componente órfão do Shaduf voltou junto com a cena da branch** — o stub do `ShadufWaterPuzzle` de
quando `Atlas.Puzzles` foi apagada (`b3f0899`). Removido outra vez; a cena está com zero scripts
faltando.

### Verificado

- `unity recompile` limpo. Check Content: 20 diálogos, 106 linhas de matriz, 0 erros.
- EditMode **120/120** (os 112 da branch mais os nossos dois arquivos não rastreados), PlayMode
  **15/15**. O `LevelPlaythroughTests` atravessa a Mesopotâmia das **três** missões em todas as
  combinações de decisão — ele tinha sido escrito contra o Uruk de duas.
- Uma falha real no PlayMode, no arquivo juntado à mão: o teste da faixa do shaduf exigia os 93 px da
  branch contra os 100 do comportamento novo. O teste passou a ler a largura da própria viga na cena em
  vez de um número fixo, e continua pegando o defeito original (o dobro daria 186).

### Não visto na tela

A trilha no V, o painel Sequence, a lanterna do cais acesa jogando, o duelo do Susanoo até o fim — e,
da rodada anterior, o raio do `NpcAside` e o Navin calando. Nada commitado: o stash com os 8 arquivos
de antes do merge continua de pé.

## Duas vozes: a caixa, e a mesma caixa sobre a cabeça (2026-11-29)

A fala sem input existia, mas falava com a voz do Navin: gradiente azul-marinho, borda ciano, brilho,
fonte arredondada. A mesma cidade falava em duas línguas visuais. Agora o balão de um NPC **é** a caixa
de diálogo — e a caixa, descobriu-se, já era um balão sobre a cabeça (`DialogueView` ancora no
`SpeechPoint`, desloca x±42 / y+48 e tem rabicho lateral que troca de lado). As duas eram primas; o que
diferia era o grafismo, a fonte e o ritmo.

### O balão do mundo e o do Navin são dois

O visual passou a ser lido **da hierarquia**, não de um sinalizador: `SpeechBubble` sabe o que é pelo
grafismo que o builder lhe deu (`boxBody` preenchido = a caixa). Um `enum` serializado sobreviveria a
uma reconstrução e mentiria. Os números da caixa (496 de texto, respiro 22/16, 34 c/s, entrada 0,94→1
com 12 px) vivem no código, porque o `ResetToCodeDefaults` achata qualquer ajuste de Inspector.

A revelação é **reaproveitada**: o `DialogueTextReveal` da caixa, com as pausas de 0,16 s em `.!?` e
0,07 s em `,;:`. E o rabicho exigiu geometria: o `SpeechBubbleGraphic` o põe a 38% da altura do painel,
e o balão do Navin cresce **para cima** a partir de um ponto acima da cabeça — o rabicho apontaria para
o vazio uns 70 px acima da boca. O balão de NPC agora pendura justamente esses 38% abaixo da âncora,
então o bico encosta no rosto.

Na cena, as duas convivem e foi conferido objeto por objeto: `Fala do Mundo/Bolha do Mundo` com
`look=Npc`, `SpeechBubbleGraphic` e LiberationSans 26; `Navig/Canvas` com `look=Navigator`,
`NavigatorBubbleGraphic` e VarelaRound 29. O prefab do Navin e a `POIScene` saíram **sem uma linha de
diferença** no git.

### A despedida

`DialogueAsset.farewell`: uma frase por pessoa, dita pela mesma boca do `NpcAside` quando a caixa
fecha, pela opção de despedida **ou** por Esc. É por asset e não por nó — uma tabela plana
`MesopotamiaContent.Farewells` com as nove pessoas da tabela `Npcs`, escrita pelo `Apply`. Pôr isso
num `Farewell()` do `Talk` compartilhado teria alargado a tupla `Dialogues`, que três arquivos
desestruturam, e mexeria no conteúdo do Japão; o `Bye(...)` não foi tocado.

Ela espera um instante antes de começar e **desiste** em vez de enfileirar: o `IsDialogueActive` só
cai depois do `ConversationEnded`, e uma escolha que abre minijogo toma a tela um quadro depois. Um
"até logo" chegando por cima do painel do minijogo é pior que silêncio.

### Três defeitos que a revisão do desenho pegou antes da tela

1. **O fatal:** o `Update` do `NpcAside` saía na primeira linha quando o NPC não era de fala única —
   que é exatamente quem tem despedida. O `inside` nunca seria calculado, e a despedida seria cortada
   antes da primeira letra, porque o predicado `() => inside` é avaliado já no laço de assentamento. A
   distância subiu para antes do guard.
2. **A despedida não terminaria:** com um predicado, o `Say` segura a frase enquanto ele for verdadeiro;
   `() => inside` sozinho a deixaria no ar para sempre. Ganhou prazo (`farewellHold`, 4 s).
3. **Um aparte flutuando sobre um minijogo:** o `Aside` só recusava *começar* enquanto o jogador estava
   ocupado; uma frase já no ar ficava por cima do painel. Agora o `RunAside` dobra o `!PlayerBusy` no
   predicado, o que conserta também as falas por proximidade que já existiam.

E um quarto, de ordem: depois da despedida, o `Reread` podia deixar a pessoa muda e a fala de
proximidade dela entrava no mesmo quadro, cortando a própria despedida no meio. A despedida conta como
"esta boca falou" e segura o resto pelo `repeatDelay`.

### Verificado

- `unity recompile` limpo. **Check Content**: 20 diálogos, 106 linhas de matriz, **0 erros**, incluindo
  a conferência nova (a despedida tem de ser de uma das nove pessoas, não vazia, no máximo 90
  caracteres — ela é lida num balão, não numa caixa de 540 px).
- As nove despedidas conferidas **nos assets**, não no log.
- Cena salva, zero scripts faltando, os 9 `NpcAside` no lugar.
- **Não jogado.** O rabicho encostando no rosto, o ritmo da digitação, a despedida saindo e sendo
  cortada ao andar para longe, e o Navin continuar com a voz dele: nada disso passou pela tela. Os
  testes não foram rodados nesta rodada.

## Dois props invisíveis e a pesca do Stardew na linha da água (2026-12-01)

Branch `Brazil-quest-v1`. Duas coisas, independentes, pedidas juntas: mapear o que está invisível no mapa do
Brasil, e trocar o minijogo do caminho da água por uma **pesca no estilo do Stardew Valley**.

### O que estava invisível: dois props, não a mata

A primeira coisa foi varrer `Brazil.unity` objeto por objeto, e a primeira hipótese estava **errada**. A mata
não é o problema: as 7.326 árvores do nível estão nas *tree instances* do Terrain (o Brasil é o único nível que
faz isso; Japão, Grécia e Mesopotâmia plantam cada árvore como objeto de cena), com 22 protótipos, todos com
malha, material e shader válidos, `drawTreesAndFoliage` ligado e nenhuma instância fora do `[0,1]`. Também não
são os materiais (os 38 `.mat` existem, todos os shaders resolvem) nem as malhas (0 renderers sem material, 0
`MeshFilter` sem malha, nenhum GUID quebrado).

São **16 interagíveis** no nível. Sete pessoas e o Tupã aparecem por prefab; quatro são cubos placeholder com
material; e quatro são `Fixture` — caixa de colisão **sem renderer de propósito**, por cima da geometria que o
builder emitiu à parte, porque os props deste mapa são malhas fundidas (`Emit` junta uma zona inteira num
GameObject) e não há renderer nomeado para embrulhar como o `Fixture(..., encloses:)` do Japão faz.

Dessas quatro, duas acertavam o alvo e duas não:

| Caixa | Posição | Situação |
|---|---|---|
| Tipiti | 80,5 · 118,4 | dentro da casa de farinha. **Certa.** |
| Poço da Cachoeira | −134 · 223 | a 11 m do centro do poço, de raio 13, sobre a água, que tem renderer. **Certa.** |
| **Canoa de Casca** | −70 · 106 | a canoa encalhada está em −75,5 · 101. **7,4 m de barranco vazio.** |
| **Varais da Praça** | −18,8 · 98,4 | não havia nada ali, e **não existia receita de varal** em `BrazilArchitecture`. |

### Por que passou, e o que fecha

A posição era calculada **duas vezes, em dois arquivos**: o builder emitia a canoa em `V(-75.5f, 101f)`
(`Places.cs`) e o setup narrativo calculava a caixa com `CanoeLanding + (3, -2)`. Duas aritméticas para o mesmo
ponto, livres para divergir. Agora o builder expõe os pontos que não são marcos como constantes `internal`
(`BeachedCanoe`, `BeachedCanoeYaw`, `DryingRacksSpot`) e o `BrazilNarrativeSetup` lê **as mesmas**.

O varal ganhou geometria de verdade: `BrazilArchitecture.Varais` — dois forcados, uma vara atravessada, sete
feixes de semente e espiga pendurados em cordas, a esteira de sementes no chão e um cesto —, emitida no grupo
`Praça e Objetos da Aldeia` no mesmo `DryingRacksSpot` da caixa.

E o `Glow.mat` que o portal procurava **não existe**: o asset no disco é `Spirit Glow.mat` (é como o
`CreatePalette` nomeia o slot). O `?? Amethyst.mat` engolia isso sem aviso e o brilho do portal era roxo em vez
de branco. Uma palavra.

### O teste que faltava

`BrazilSceneWiringTests.EveryInteractionBox_HasPropGeometryInside`: para cada `PropInteractable` com
`BoxCollider`, exige ao menos um **triângulo** de um renderer que **não seja vegetação** dentro da caixa (com 1 m
de folga). Triângulo, não vértice, porque uma única face grande — a superfície do poço da cachoeira — atravessa
a caixa sem pôr um vértice nela. E sem vegetação, porque grama no chão não é coisa de apertar E. Os renderers
são pré-filtrados por `bounds` e ordenados por distância, com saída no primeiro acerto, então os cubos passam
sem ninguém ler os 85 MB do `ManiocField`.

### A pesca, no lugar da canoa

O minijogo da linha B era `MinigameKind.Balance` na `Canoa de Casca`: segurar esquerda e direita para manter a
canoa no prumo subindo o rio. Virou `MinigameKind.Fishing` **no Pescador**, no acampamento da lagoa (decisão do
Theo entre três opções). O nó `line_b.canoa` virou `line_b.pesca` ("O peixe que restou"), e `line_b.nascente`
agora o exige. Nenhum grant mudou: `line_b.canoa` não concedia nada, e `fragment_b` + `item.arco` continuam
vindo de `line_b.complete`.

A ficção fecha o furo óbvio (o peixe sumiu — então o que se pesca?): **é por isso que é difícil.** O remanso
está morrendo, o que restou desceu para o fundo e não se deixa segurar; a cabaça da nascente é o remédio, não o
pré-requisito. E a linha e as varas já estão na beira do acampamento, que é o lugar que as tem — a ferramenta
nunca vem do nó de contato.

A canoa ficou sendo o que sempre foi: uma coisa de olhar e perguntar (`lore.canoa`), com a caixa agora em cima
dela.

### `Fishing`: as regras, e as duas coisas que ele ensinou

`Atlas.Core.FishingPuzzle` (C# puro, sem `UnityEngine`, no molde do `WaterBalancePuzzle`) e
`Atlas.UI.FishingBoard`. O valor `Fishing` foi **acrescentado ao fim** do enum — o kind é serializado como int
em todas as cenas, então inserir no meio mudaria o que cada estação já salva é. Barra vertical, o peixe passeia
por ela com alvo re-sorteado a cada 0,5–1,6 s e uma arrancada em cada cinco, o colchete sobe enquanto se segura
e cai quando se solta, em cima do peixe a fisgada enche e fora dele esvazia — até zero e para ali, porque errar
custa tempo, nunca a quest.

Duas coisas só apareceram ao medir:

1. **Faltava arrasto.** Sem ele o colchete acelera o tempo todo que o botão fica apertado, passa do ponto
   sempre, e o jogo fica *injogável*, não difícil. Com `Drag`, ele assenta numa velocidade — `RiseSpeed` 0,56 e
   `FallSpeed` 0,44 — e essas duas viram o limite de tudo o mais.
2. **O peixe estava mais rápido do que o colchete** (0,55 contra 0,56/0,44, e a arrancada a 1,32). Um jogador
   perfeito simulado **nunca ganhava**: 60 s, 63 escapadas, fisgada zero. `fishSpeed` tem de ficar abaixo do
   `RiseSpeed` e do `FallSpeed`.

Afinada contra as regras, não no olho: um laço sobre `Tick` responde em um segundo quanto tempo um bom jogador
leva e se um descuidado consegue ganhar.

### Verificado

- **Compilação limpa** com o Editor aberto (`unity status` conferido **antes** de acreditar no `recompile`
  verde: sem Editor ele não verifica nada).
- **Check Content: 16 diálogos, 76 linhas de matriz, 0 erros.** Primeira passada deu 1 erro real — o nó `need`
  do Pescador com 342 caracteres, limite 300 — e foi encurtado.
- **Números da pesca, medidos no objeto de regras compilado** (`fishingSeconds 5`, `barFraction 0,22`,
  `fishSpeed 0,32`, `drain 0,09`): quem acompanha o peixe fisga em **7,4 s**, com 76% do tempo em cima dele e 2
  escapadas; quem segura o botão em rajadas sem olhar **nunca** fisga (45 s, fisgada 0,12). É a forma que se
  queria.
- `Update All Content` reescreveu `Brazil.asset` (o nó agora é `line_b.pesca`) e os três diálogos tocados
  (`Fisherman`, `Bark Canoe`, `Falls Pool`).
- **Cena regerada** (o Theo rodou o menu à mão): 113 malhas, 22 prefabs de árvore, 20 de 20 peças da narrativa,
  com a `Canoa de Casca` em (−75,50 · −1,80 · 101,00) e os `Varais da Praça` em (−18,79 · −1,02 · 98,16) — as
  duas caixas em cima da geometria, conferido no log do build e não só no código.
- **EditMode 132/132** e **PlayMode 17/17**, pelo `Tools/unity-tests.sh` (o batch sai 1 sem rodar teste nenhum
  enquanto o lockfile do projeto está preso). O EditMode subiu de 131 para 132 com o
  `EveryInteractionBox_HasPropGeometryInside`, e os dois casos novos da pesca foram conferidos **pelo nome** no
  `Temp/pipeline_test_status.json` (`TheFishingLine_SolvesLineBOnceTheFishHasBeenHeld`,
  `TheFishingLine_DrainsToZeroAndNeverBelow`), porque um teste novo que não foi importado simplesmente não
  existe e a suíte passa verde sem ele.
- Commit `1873dc6` ("Put the two invisible props on their geometry, and fish line B"), 27 arquivos.

### Não verificado

- **Nada disso foi jogado.** O painel da pesca na tela, o colchete no meio do congelamento do jogo, o varal
  aparecendo onde a caixa está: nada passou pelos olhos. Os números acima saem da simulação das regras, não da
  mão — e os testes exercitam o objeto de regras direto, porque o tabuleiro lê entrada de verdade, que teste
  não aperta.
- **`Build Brazil Scene` abre um diálogo modal de confirmação** (`BrazilSceneBuilder.cs:151`). Rodar esse menu
  pela CLI trava a thread principal do Editor até alguém clicar: o RPC desistiu aos 15 min, o Editor ficou
  `starting` com 0% de CPU e respondendo, e a cena não saiu do lugar. Quem precisa dele sem ninguém na frente da
  tela chama `BuildBatch()`, que não tem diálogo.
- A armadilha dos crases: uma `\n` dentro de heredoc do shell virou newline de verdade e o `replace` falhou
  silenciosamente — o mesmo tombo da rodada anterior. Literal de string em C# se edita com ferramenta de edição,
  não com script de shell.

## O portão de cristal sai: a cratera abre e as quests passam a valer vantagem (2026-11-30)

Branch `feat-merge`, decisão do Theo logo depois do checkpoint abaixo. **Não existe mais portão de cristal.** A
cratera e o chefe passam a seguir a lógica de Uruk só até onde ela faz sentido aqui: a *missão* de descer e
enfrentar Tupã só é dada quando todas as missões fecham, mas a **entrada é permitida a qualquer momento** e quem
quiser pode tentar o chefe sem nada na mão. Completar as quests não dá permissão de entrar, dá itens e fragmentos
que facilitam muito a batalha.

### A diferença entre trancar e esconder

O que havia era uma porta: um `QuestGate` que se atravessava na rampa no POI da borda, falava com a voz do trovão,
e abria para um fragmento que fosse. Isso saiu inteiro — a laje, a voz, os nós `cratera.cristal` e `cratera.aberta`.
O que ficou no lugar não é outra porta, é o `showWhenNodes` da quest `trovao`, agora os três `line_*.complete`:
a quest existe desde o primeiro minuto, mas fica fora do rastreador, do log do pause e do "e agora?" do Navin até
as três linhas fecharem. **Trancar e esconder são coisas diferentes, e só a segunda estava sendo pedida.**

O nó `battle` passou a exigir **só `start`**, e isso é o ponto de apoio de tudo: é dele que a arena se arma
(`BattleController.battleNode`, `CheckUnlock` no `Start` e a cada nó alcançado), então qualquer outra exigência ali
fecharia a cratera pela porta de trás. Quem desce no primeiro minuto e vence alcança `battle`, a quest fica
**ativa**, e uma quest ativa é sempre listada (`QuestProgress.IsListed`): ela aparece e se completa igual, sem beco.

### A vantagem já estava escrita; faltava ser a única coisa que as quests dão

Nada de novo foi preciso no duelo, porque o `BattleDefinition` já fazia exatamente isso: cada fragmento é um
"Lembrar" (`BattleMemory.itemId`, logo um fragmento que você não tem é um comando que você não tem), cada decisão é
o bônus ou o contragolpe daquele Lembrar, os consumíveis das side quests são o comando "Itens", e cada nó de ensino
alcançado é uma pergunta a mais no "Perguntar". Quem desce de mãos vazias tem **só Atacar** contra uma barra de 240,
com 14–18 de dano por turno e os golpes do chefe batendo 6–10 nos 100 de Coragem. Perder não custa nada: a arena
devolve o jogador ao pé da rampa.

### O ritual do monte foi embora com o portão

Ele era um passo da quest `trovao` antes do duelo, e sem porta ele virava uma armadilha: quem vencesse sem fazê-lo
deixaria um passo para trás e a quest nunca fecharia. Mantê-lo como passo opcional seria o mesmo problema; mantê-lo
sem efeito seria pedir ao jogador um ritual que não faz nada. Saiu: a laje do `Monte de Musgo`, o diálogo e a
estação `Sequence` que era a única do nível **dona do próprio alvo**. Os quatro `MinigameKind` continuam cobertos,
um por estação — farinha (`Sequence`), canoa (`Balance`), pintura (`Mosaic`), escambo (`Receipt`).

### A primeira quest ficou inteira na aldeia

Com a cratera fora das missões, `descoberta` passou a ser dois passos no mesmo lugar: perguntar a qualquer uma das
seis pessoas o que está acontecendo (`aldeia.news`) e perguntar ao pajé o que aquilo quer (`paje.ritual`, que antes
exigia o portão). `conhecimento` ficou com as três linhas e nada mais. O morubixaba perdeu a fala "você viu o
cristal se fechar" e ganhou uma sobre ter ido ver o buraco com os próprios olhos, presa a `explore.cratera` — que o
jogador pode alcançar quando quiser, ou nunca.

### Verificado

- **Compilação limpa** em batch (o Editor estava fechado; `unity recompile` sem Editor não verifica nada, e foi
  essa a primeira coisa a desconfiar).
- **Check Content: 16 diálogos, 75 linhas de matriz, 0 erros.** Eram 18 diálogos: `Crystal Gate` e `Mossy Mound`
  saíram, e os dois `.asset` órfãos foram apagados (nenhum dos dois era versionado).
- **68 nós, 0 inalcançáveis**, e as 6 quests fecham no fecho do grafo de requisitos.
- `battle.requiredNodes = [start]`, e um jogador recém-acordado alcança `battle`.
- **O rastreador, batida por batida:** abre a fase → "Vá à aldeia, ao norte, e pergunte a alguém o que está
  acontecendo" · perguntei na aldeia → "Na aldeia, ao norte, pergunte ao pajé o que aquele trovão quer" · o pajé
  falou → ESCOLHA entre Caminho da terra / da água / do fogo · as três linhas prontas → "Enfrentar Tupã | Desça a
  rampa da cratera, ao sudeste, e enfrente Tupã no fundo".

- **EditMode: 131 passaram, 0 falharam** (o Editor estava aberto, então pelo `Tools/unity-tests.sh editmode`; com
  ele aberto o batch sai com código 1 sem rodar nada, porque o lockfile do projeto o barra). Entraram
  `TheDuel_IsOpenFromTheStart_AndTheQuestsOnlyMakeItEasier` e `TheTrovaoQuest_IsOfferedOnlyWhenEveryLineIsDone`,
  e o teste do portão virou `TheWholeLevelIsOpen_IncludingTheCrater`. O Brasil fecha em todas as 16 combinações
  de decisão, todo nó é alcançado e todo E é alcançável a pé — com a rampa agora livre da caixa de interação.
- **A falha do Japão em `vale.news` não apareceu nesta rodada**, o que confirma que ela é intermitente. Continua
  sem causa fechada, e continua não sendo do Brasil.
- **A cena foi regenerada em batch** (20/20 peças, NavMesh de 25.782 triângulos) e conferida no arquivo: zero
  `QuestGate`, só a laje da própria arena, 4 estações todas com `ownsTarget: 0`, `startIfAlreadyInside: 0`.

### Não verificado

- **Não jogado.** A fase nunca passou pela tela nesta rodada: as caixas de interação estão alcançáveis a pé
  (o teste cobra isso), mas não que estejam centradas no objeto certo.
- **Balanceamento do duelo sem fragmento nenhum não foi jogado.** No papel, quem desce vazio perde; se a intenção é
  que seja possível vencer com perícia, o `bossMax` de 240 é o número a mexer.
- O código desta rodada e da anterior entrou junto em `f6b3c9c` ("brazil quest v1").

## Checkpoint: o Brasil ganha quests, minijogos e o duelo de Tupã (2026-11-30)

Branch `feat-merge`. O Brasil era uma fase só de exploração: 11 POIs, 6 pessoas, 12 nós `explore.*` e a arena da
cratera desarmada. Agora tem três quests principais, três linhas (Terra, Água, Fogo), quatro side quests com
consumíveis, quatro decisões e o duelo contra Tupã. Desenho em `Docs/design/BRAZIL.md`, contrato em
`Docs/BRAZIL_NARRATIVE_SPEC.md`.

### O que entrou

`Editor/Brazil/BrazilNarrative.{Nodes,Journal,Recap,People,Props}.cs` (70 nós, 6 quests, 18 diálogos como matriz de
estado, 8 ecos, 7 despedidas), `BrazilItemSetup.cs` + `BrazilItemIcons.cs` (13 itens, ícones desenhados em código),
`BrazilContentCheck.cs` (76 linhas de matriz), `BrazilNarrativeSetup.cs` (talkers, marinheiros, Tupã, 10 props, 5
estações, portão, portal, arco), `Editor/Battle/BrazilBattleContent.cs` + a `LevelConfig` do Brasil, um segundo slab
de cristal no `BuildCraterFight`, e `Tests/SceneEditMode/BrazilSceneWiringTests.cs`. O Brasil está registrado no
`LevelPlaythroughTests`.

### Duas decisões de conteúdo que os fatos forçaram

Os minijogos trocaram de linha: `Sequence` virou a farinha (ralar → tipiti → forno, o processo melhor documentado do
nível) e `Balance` virou subir o rio de canoa. Isso aposentou o `TODO(facts)` das etapas da canoa de casca, que não
tinha fonte. E a decisão da Linha B deixou de ser o timbó, também sem fonte: agora é deixar o remanso parado em paz e
pescar rio acima, ou armar ali as cestarias — as duas técnicas estão nos `facts` do POI do rio. A flag é
`remanso_poupado`. Sobram dois `TODO(facts)`: o cauim e a capoeira.

Quem conta o Censo é **Tupã**, não o ancião: é a única boca da fase que pode dizer "2022" sem anacronismo, porque é a
máquina que recriou o lugar.

### Três defeitos que os testes pegaram

1. **A caixa de interação que era uma parede.** A caixa do cristal era um bloco sólido de 3,4 m na rampa de 4 m da
   cratera: o bake do NavMesh a enxergou, o fundo da cratera virou uma ilha e nem o monte nem Tupã eram alcançáveis a
   pé. Encostada na parede interna, sobram 3 m de rampa.
2. **O opener que apagava o menu.** O tipiti tinha um estado "ainda sem raiz" cujo nó só tinha despedida; alcançado
   `line_a.contact`, esse opener escondia o menu para sempre e a Linha A era um beco sem saída. Agora todo estado dele
   reusa um menu só, como numa pessoa.
3. **O setup que vazou para outra fase.** `StripStrangers` usava busca global: `FindObjectsByType` varre **todas** as
   cenas carregadas, e uma rodada de testes deixa outras fases abertas. Ele esvaziou o `reachesNodes` do Japão em
   memória. Tudo no `BrazilNarrativeSetup` passa agora por `Mine(scene)`. No caminho, o `QuestTrailSetup` também não
   conhecia o Brasil e salvou a malha como `Scene_NavMesh.asset`.

### Verificado

- `unity recompile` limpo (com import forçado: arquivo novo não compila sem isso, e o verde era falso).
- **Check Content: 0 erros.** Estrutura dos 18 diálogos, ordem das opções lida de volta do asset, saída incondicional
  em todo nó, ids de nó, 76 linhas de matriz e as 7 despedidas.
- **Build Brazil Scene** em 35 s. Conferido objeto por objeto na cena: 15/15 objetos novos, as 5 estações no tipo e
  nó certos, um portão (`closes=explore.cratera`, `opens=cratera.aberta`), o duelo no `BrazilBattle` com
  `ignoreQuestRequirements=false`, 18 objetos com diálogo, 7 `NpcAside`. `Brazil_NavMesh.asset` com 25.788
  triângulos e caminho completo do spawn até o fundo da cratera.
- **EditMode: 129 passaram, 1 falhou.** As duas provas do Brasil passam: a fase fecha em todas as 16 combinações de
  decisão, todo nó é alcançado e todo E é alcançável a pé.

### A falha que sobrou não é do Brasil

`LevelPlaythroughTests.EveryQuestCanBeFinished(Japan)` falha, travado em `vale.news`, só na primeira combinação de
decisões. **Conferido: falha igual com o Brasil fora da suíte**, e o dado do Japão no disco está íntegro (as 11
pessoas têm `vale.news`, os 8 props não, como deve ser). Passou na primeira rodada desta sessão e falha desde então,
o que tem cara de depender de qual cena o Editor tem aberta. É um defeito anterior e seu próprio checkpoint.

### Não verificado

Nada passou pela tela: nenhum play mode. As caixas de interação foram postas por cálculo a partir das constantes do
builder — o teste garante que dá para chegar nelas a pé, não que estejam bonitas em cima do objeto certo. A cratera é
escura e o `Tupa (Placeholder)` é o boneco cinza tingido de roxo. PlayMode não rodou. Nada commitado.
