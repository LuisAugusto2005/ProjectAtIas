# Progress

Update this file at the end of every checkpoint (see [WORKFLOW.md](WORKFLOW.md)). Newest status on top of each section.

## Branches

| Branch | Base | Content |
|---|---|---|
| `feature/pause-menu` | `main` (includes the Gemini stack) | checkpoints 1 to 5 below |
| `feat--quest` | `main` | first quest system, **also upgraded the editor to 6000.6.3f1**; superseded, do not merge |
| `feat-quest2` | `main` | checkpoint 6 below: the same quest system on 6000.3.2f1, plus quest UI |
| `feat-items` | `main` | checkpoint 7 below: the nine narrative items and the three decision flags |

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

Checkpoint 10 was tested and the verdict was "ainda bem cru": nothing to do, no feedback, placeholder UI, empty world. The direction taken: **travel becomes the puzzle**, and the item is the reason to travel. This checkpoint builds the machinery; the three lines are the content poured into it later.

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
- **`CarriedItemClock`** (Atlas.Navigator) burns the carried item down — 75 s walking, **3× while running**, because air kills a coal. On expiry it removes the item and sets `brasa_apagou`; the player walks back to the brazier. This is what turns 190 m of empty ground into the content: the right way to cross Uruk is to walk and look at it.
- **Conditional choices.** `DialogueChoice.requiresItems` plus `DialogueSession.VisibleChoices()`, and `Choose(index)` now indexes the *visible* list — a hidden option can never be selected. `QuestChoiceGate` (Atlas.Navigator) installs the predicate, because `Atlas.Exploration` still cannot see `QuestState`. Rule for authors: **every node needs one unconditional exit**, or the player is stranded.
- `QuestState.CarriedRemaining01` carries the burn fraction from the clock (Atlas.Navigator) to the HUD (Atlas.UI). It lives on the shared state instead of making Atlas.UI depend on Atlas.Navigator for one float. The bottom-right icon cools to grey and pulses under 25%.
- New menu **Atlas > Mesopotamia > Setup Line C Puzzle**: wires the brazier, creates the altar beside the priest, and adds the clock and the gate to `Level Session`. Idempotent. The altar lives under a root `Puzzles (Setup)` so it survives **Build Map**; the brazier is generated geometry, so a rebuild drops its components and this menu has to run again.
- EditMode **95/95** and PlayMode **22/22**, both against the open Editor. New tests: a hidden choice is not visible, `Choose` indexes the visible list (not the raw one), an index past the visible ones is rejected, and the burn fraction resets on every handover.

### 13. The duel fed by the quests (2026-11-23, branch `feat-merge`)

`feat-items` merged into the boss branch (`b3e8aef`), then the two halves wired together. The merge itself changed no behaviour; this is what did.

- **Three kinds of item.** `KeyItem.missionItem` (bool) became `KeyItem.kind` (`ItemKind`), with `Objective = 0` so entries written before the change keep meaning what they meant. **Objective** = the three memories, kept for good, top-centre HUD, spent by the duel as `Lembrar`. **Mission** = jarro, estilete, balde, brasa — one at a time, returned at the end. **Consumable** = `item.dates`, `item.brick`, `item.cylinder_seal`, kept and spent in the duel. `Setup Items` rewrites all ten, which is also the migration.
- **The consumables now exist.** The battle asset has referenced `item.dates` / `item.brick` / `item.cylinder_seal` since it was written, but no quest ever granted them — they only appeared via `grantTestRewards`. Each `line_*.complete` now grants one, chosen by theme: the seal is writing, the dates are the fields, the brick is the wall the temple looks down on.
- **Fragments became memories.** The ids stay `fragment_a/b/c` (the battle asset points at them), but the player-facing text changed: item names, the three node titles and their `unlockedContext`, the pause-menu section ("Memórias de Uruk"), and `FragmentHud` → `MemoryHud` (file and .meta renamed together, so the scene keeps its guid).
- **The duel has no door.** `battle.requiredNodes` is empty and `eanna_gate` no longer wants the three memories. In the scene, `ignoreQuestRequirements` and **`grantTestRewards` are both off** — the second one mattered most: it was handing the player every memory and every consumable for free, which is to say the reward for doing the quests was switched off. Now walking in early means `Lembrar` is greyed out, and the game already explains why.
- **The decision flags reach the duel at no cost.** `BattleController.FlagOf` reads `QuestState.flags`, and the dialogue written on `feat-items` sets exactly `memoria_fiel`, `partilha` and `ouviu_os_dois`. The "weakened memory" branch (`powerIfFlagFalse`, `counterDamageIfFlagFalse`) was dead code on the boss branch; it now runs — lying to the Escriba costs damage in the arena.
- Six new icons (three memories, three consumables), same procedural generator.
- EditMode **116/116**. New tests: a consumable survives the end of its line while the tool goes back, a consumable never occupies the hand, `Consumables` lists only what is owned, and a consumable is not an objective (or the Navigator would answer "faltam 3 de 6").

### 14. The HUDs: no frame, no pulse, no permanent memory strip (2026-11-23, branch `feat-merge`)

Checkpoint 12 left three HUD surfaces on screen at all times. Seen in motion they had three problems, and all three are gone.

- **The memory strip became a toast.** `MemoryHud` → `MemoryToast` (file and .meta renamed together again, so the scene keeps the guid and resolves the renamed class on its own). It used to show three slots with `?` in the empty ones, top centre, from the first minute to the last — contradicting `CarriedItemHud`, which hides itself precisely because "uma vaga permanentemente vazia é ruído". It also read as a lock counter ("3 of 3 to enter") in a game whose duel has no door. Now nothing shows until a line closes; then one slot with the icon and the name fades in above centre (the duel's memories arrive from a dialogue choice, and dialogue owns the bottom of the screen), holds 3 s and fades out. Grants queue, because one node can give a memory and a consumable at once. The full state stays where it belongs: the pause menu's Itens tab, which shows the missing ones, and the duel HUD, which lists each memory as a `Lembrar`.
- **Nothing scales any more.** There were four pulses at four frequencies: the memory strip at 10 rad/s, the carried slot at 11, the tracker strobing its alpha at 18, and the ember clock at 6. The toast fades, the carried slot slides 8 px in from the right over 0.25 s, and the tracker ramps monotonically from alpha 0.45 to 1 over 0.35 s. The ember keeps its pulse and only that one — it is a timer running out, so it informs instead of decorating — slowed to 2.5 rad/s, narrowed to 0.94–1.0, and only under 15 %.
- **`HoloStyle.Holo`, beside `Panel`.** `Panel` keeps its frame and stays the pause menu's, which is a wrist device the player opens and closes. A HUD overlay is a projection, so `Holo` draws no border at all: a quadratic glass wash that dissolves towards the centre of the screen (`GradientTexture()`, cached like the scanlines; `HoloEdge.None` splits it into two halves for a centred surface, dense in the middle), one 2 px accent tick on the screen edge instead of four, scanlines at alpha 0.07 scrolling at 0.04/s, and a chromatic ghost 1.5 px behind the text. `HoloGlitch` adds the distortion: a 1–2 px shift for 0.08 s every 2.5–6 s, plus one on demand — which is what now announces a change of objective, in place of the strobe.
- The ghost takes the same string **without colour tags**: a `<color>` tag overrides the vertex colour, so a tagged ghost would render opaque on top of the original instead of behind it.
- **The scene needed editing after all**, and not for the rename. The new fields (`fadeInSeconds`, `enterSeconds`, `scanlineSpeed`…) do not exist in the `Level Session` that was already saved, so they load as **0**, not as the C# initializer — `[Min]` only constrains the inspector. With `fadeInSeconds = 0` the toast divides by zero and never appears. Each component now clamps its own timings in `Start`, which also protects the Japan and Greece scenes later, and the nine fields were written into the scene with `set_serialized_field` so the inspector is honest too.
- **`HudTests` (PlayMode, 9 tests)** cover them after all, and they load the real scene rather than building a synthetic session — half of what can break here is in the serialized fields of `Level Session`, not in the code. They check: every timing survives a component saved before the field existed (and the tracker's alpha is not NaN); the tracker has `Wash`/`Tick`/`Scanlines` and no `Edge`; the scanlines actually scroll; the ghost carries the text without colour tags; the slot slides in without ever scaling; a memory announces itself once and leaves; two grants queue; a consumable says nothing. EditMode **116/116**, PlayMode **35/35**.
- **Two things only play mode showed.** Both were found by driving the real scene and capturing the game view (`capture_game_view --source screen`, which unlike `Camera.Render` includes overlay canvases).
  - **Every item icon was a flat opaque square** — `fragment_a` was literally one colour. `Mathf.SmoothStep` in Unity is `(from, to, t)`, which interpolates *between* from and to; the icon generator used it as GLSL's `smoothstep(edge0, edge1, x)`, so every pixel outside a shape came back with alpha ~0.93 of outline ink. Fixed with a local `Smooth(edge0, edge1, x)`, plus a new **Atlas > Mesopotamia > Redraw Item Icons** that overwrites in place (same path keeps the .meta, and with it the guid the level asset points at). All 16 redrawn: they now run 11–42 % opaque with real silhouettes. This was checkpoint 13's bug, not the HUD's — but it is what made the new toast look like a black box.
  - **The frameless tracker lost its second line against the sky.** A ramp covers less than a slab, and the objective text is dim grey over bright Uruk daylight. `GradientTexture` went from quadratic to an S-curve and the wash got its own slightly denser `WashGlass`; the dissolve at the ends survives, the middle gained body.

### 15. The other five edge ramps, and the PNGs that never redrew (2026-11-23, branch `feat-merge`)

Checkpoint 14 fixed the `Mathf.SmoothStep` misuse in the item icons and left a list of five call sites "worth a look". They were all the same bug, and all five are now ramps.

- `Smooth(edge0, edge1, x)` — `Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, x))`, with the warning in its doc comment — added to `GreeceSceneBuilder.Visuals.cs`, `MesopotamiaMapBuilder.cs` and `MesopotamiaTextures.cs`. The sites that were already written `SmoothStep(0f, 1f, InverseLerp(...))` were correct and were left alone.
- What each one was actually doing, since a Unity `SmoothStep(a, b, t)` never leaves `[a, b]`:
  - **Greek limestone** (`Visuals.cs:226,228`): the dark→light lerp ran on `t` in 0.25–0.75, so the stone never reached either end and the contrast was halved; the warm stain mask returned 0.55–0.75 everywhere, so the whole texture carried a flat ~0.2 wash of stain instead of stains in places.
  - **Uruk terrain variety** (`MesopotamiaMapBuilder.cs:610`): `Blend(w, Earth, …)` got 0.19–0.30 at every sample, i.e. a uniform quarter-earth wash over the sand, and the patchiness the noise was there to make did not exist.
  - **Uruk grass** (`MesopotamiaTextures.cs:52`): green→dry on `t` in 0.35–0.75, so neither green nor dry ever appeared.
  - **Smoke puff** (`MesopotamiaTextures.cs:213`): `SmoothStep(1f, 0.3f, d)` bottoms out at 0.3, so the alpha never reached zero and the particle was a translucent **square** with a hard edge. Rewritten as `1f - Smooth(0.3f, 1f, …)`, which is what a descending ramp has to be.
- **The fix alone changes nothing on screen**, which is the other half of the lesson. `MesopotamiaTextures.GetOrCreate` writes a PNG and then returns the existing file forever after, so `Terrain Grass.png`, `Particle Smoke.png` and Greece's `Limestone.png` were still the versions drawn by the broken formula. `GetOrCreate` gained a `force` flag (overwriting at the same path keeps the `.meta`, and with it the guid the materials and terrain layers point at) and two menus redraw in place, the same shape as **Redraw Item Icons**: **Atlas > Mesopotamia > Redraw Ground Textures** and **Atlas > Greece > Redraw Limestone Texture**. The splatmap site needs no menu — it is painted during **Build Map**, not cached.
- **The two menus were run**, and the three PNGs in the repo are the redrawn ones. Measured before → after: the smoke's alpha went from 54–219 to **0–238** (the floor of 54 *was* the square: a particle that never becomes transparent has a visible edge), the grass's luminance spread from 40 to **58**, the limestone's from 63 to **98**. No `.meta` was touched, so every guid held.
- Nothing else changed: no scene edits, no other asset edits, no runtime code. EditMode **116/116**, PlayMode **35/35**, both against the open Editor and both re-run after the redraw.
- Not run, on purpose: the Mesopotamia **Build Map** that the splatmap fix needs. A rebuild drops the Line C brazier's components (checkpoint 12), so **Setup Line C Puzzle** has to run right after it, and that is a checkpoint of its own.
- Noticed, not changed: `LimestoneTexture` ends with `c * (0.92f + 0.14f * grain)`, and multiplying a `Color` scales its **alpha** too, so the PNG carries alpha 188–255 instead of 255. The material is opaque, so nothing shows it today; the same shape is in `MesopotamiaTextures.Ground`.

### 16. As missões passam a usar os itens: rota, puzzle e decisão (2026-11-23, branch `feat-merge`)

Veredito do teste: *"do jeito q esta eu apenas converso com eles"*. Estava pior que falta de
puzzle — **os três NPCs mandavam o jogador levar seis itens que não existem mais.** Foram
aposentados no checkpoint 13 e o texto nunca foi reescrito: o Escriba dizia "leve estas fichas de
argila", o Agricultor "leve esta lâmina", o Sacerdote "traga um feixe de juncos do pátio dela".
Nenhum ramo tinha `grantsItems`: os dois lados de cada decisão entregavam a mesma carga e
diferiam num booleano.

**Correção de rumo no próprio CLAUDE.md:** ele e o `PROGRESS.md:105` diziam que
`MesopotamiaContent.cs` é a fonte da verdade das quests. **Não é.** Lá só há texto de POI e
diálogo. O grafo são os nós serializados em `Levels/Mesopotamia.asset`, mutados por
`MesopotamiaItemSetup.cs` (*Setup Items*). Quem confiar na linha errada edita o arquivo que não
manda.

#### Decisões de design (tomadas com o usuário)

- **Rota + puzzle de verdade no destino**, estendendo "a linha é uma rota, não um minigame": a
  caminhada continua sendo o conteúdo e o puzzle é o que acontece na chegada.
- **Sem troféus**, regra mantida: a decisão é uma flag, e os ramos passam a diferir em palavra e
  mundo, nunca em loot. As seis promessas saíram do texto.
- **A cimitarra fica aposentada**, e com ela o anacronismo de ~3.500 anos. `Atacar` é uma ação do
  duelo, sem item por trás.
- **Linha A em painel, Linha B no mundo**, assimetria de propósito: a conta precisa de um total
  legível e a câmera é orbital em terceira pessoa; as comportas precisam de canal.
- **Erro no recibo não tem fail state**: tentativas infinitas, ajuda que escala (erro 1 a direção,
  erro 2 a regra, erro 3 o Escriba escreve com você). Resolver um puzzle é como um nó é
  alcançado, então um puzzle que travasse deixaria um nó inalcançável.

#### `Atlas.Puzzles`, uma assembly folha (a sexta)

`PuzzleBase` era promessa desde o handoff §7.4 e **não existia** — procurado no repo inteiro. Um
puzzle precisa de `LevelSession.ReachNode` (Core) **e** de `HoloStyle` (`Atlas.UI`), e nada via as
duas. A nova assembly referencia `Atlas.Core`, `Atlas.Exploration`, `Atlas.UI`, InputSystem, ugui
e TMP — a lista do `Atlas.Battle` menos `Atlas.Navigator`. É **folha**: nada a referencia, nenhum
ciclo possível, e **nenhum asmdef existente ganhou referência**. A fronteira `Atlas.Exploration` →
sem Core fica intacta: o puzzle senta ao lado do `PropInteractable` e escuta seus eventos, como o
`QuestNpcTrigger` faz um andar acima.

- **Regras em `Atlas.Core`**, o mesmo corte de `BattleModel` vs `Atlas.Battle`, e por isso
  EditMode-testáveis sem mexer em asmdef: `Core/Puzzles/Sexagesimal.cs`,
  `Core/Puzzles/SluiceNetwork.cs`, `Core/Puzzles/PuzzleDefinition.cs` (ScriptableObject, para Japão
  e Grécia autorarem outro recibo sem editar código) e `Core/Puzzles/PuzzleStatus.cs` (cópia
  literal de `BattleStatus`).
- **Cena:** `PuzzleBase` (armar, resolver, trava por ferramenta, o latch de resolvido,
  `Attempts`), `ModalPuzzle` (congela, desenha, dona do Esc), `PuzzleSurface`,
  `ScribeReceiptPuzzle`, `ShadufWaterPuzzle`, `SluiceGate`.
- **`Open`/`Close` não estão na base.** A linha B não abre nada: ela é três props no mundo. Foi a
  primeira versão e estava errada; o modal é que tem superfície.
- **Duas mudanças de schema no diálogo**, ambas retrocompatíveis (entrada já serializada carrega
  array vazio, e `DialogueSession.Available` continua liberando tudo por padrão):
  `DialogueChoice.opensPuzzle` (string opaca, interpretada em `Atlas.Puzzles`) e `requiresFlags`,
  que é o que o handoff §7.2 pedia desde o começo e o único jeito de barrar a decisão atrás do seu
  puzzle. `DialogueSessionTests` passou intocado.

#### As três sutilezas que fazem isso funcionar

1. **Abrir no `ConversationEnded`, nunca no `ChoiceMade`.** `PlayerDialogueInteractor.Choose`
   reporta a escolha **antes** de encerrar o diálogo (linhas 108 vs 110), e encerrar chama
   `SetDialogueActive(false)`. Abrir no `ChoiceMade` pisca o painel sobre um diálogo vivo e o
   congelamento é atropelado um quadro depois. `ChoiceMade` só marca `pendingOpen`.
2. **Congelar com `ScriptedControl` salvando e restaurando o valor ANTERIOR**, não forçando
   `false`: o `EndIntro` e o pause menu também escrevem essa flag.
3. **`PropInteractable` é `sealed`**, então um puzzle não pode sobrescrever `CanTalk` para dizer
   "ocupado". A única alavanca é `prop.enabled = false` enquanto aberto, que funciona porque
   `CanTalk` checa `isActiveAndEnabled`.

Canvas em **60**, que é o que o `BattleHud.cs:102` já usa para a mesma classe de coisa — acima do
diálogo (50), abaixo do pause (100). O CLAUDE.md não tinha essa camada na lista.

#### O grafo: contato → investigação → puzzle → decisão → conclusão

Sete nós novos (`line_{a,b}.{investigate,puzzle,decision}` e `line_c.decision`). A ferramenta saiu
do contato — "uma ferramenta que aparece quando você diz olá deixa a linha sem nada dentro":

| linha | investigação | puzzle | rota |
|---|---|---|---|
| A | `item.water_jar` no **poço do mercado** | recibo em base 60 na Mesa do Escriba | ~65 m, e o jarro **derrama** correndo (70 s, 3×, `jarro_derramou`) |
| B | `item.shaduf_bucket` na comporta da cabeceira | cabeceira → shaduf → campos, na ordem | ~110 m de canal: a ordem **é** a caminhada |
| C | inalterada (a brasa) | `line_c.lit` | ~99 m, a brasa apaga correndo |

- **`item.water_jar` era órfão** desde o checkpoint 13: declarado, com ícone, concedido por nada.
  A linha A o adotou, e a troca jarro→estilete acontece na escolha da mesa, não num nó — `Apply`
  remove antes de conceder, então a mão continua com um item só.
- **O conteúdo do recibo**: 23 + 14 + 24 = **61**, o menor total que obriga a passar para a coluna
  dos sessenta. `6 cunhas + 1 prego` é o total certo escrito errado, e as regras recusam como
  `OverflowColumn` — a falha mais instrutiva do puzzle, e o ponto histórico (60 minutos, 360 graus)
  virado mecânica.
- **A comporta da aldeia é `order = 0`**, fora da solução de propósito: ela existe para a decisão
  do Agricultor ter sobre o que ser. Mexer nela nunca conta erro e nunca trava o canal.
- **Trabalhar fora de ordem** recusa pela fala da própria comporta — o feedback é o
  `promptOverride` reescrito e a prancha visivelmente parada, sem popup e sem painel.
- **`quests[].subQuests[].nodeIds`** passou a listar os cinco nós de cada linha. Listava dois,
  então o rastreador escondia as etapas — inclusive a da brasa, a única que já existia.

#### Bugs consertados no caminho

1. **A decisão da Linha C não era barrada.** Dava para decidir antes de acender; `reachesNodes`
   falhava em silêncio e **a linha nunca fechava**, sem aviso nenhum. Agora é `requiresFlags`.
2. **`line_c.lit` não estava na sub-quest** — o rastreador não mostrava a etapa da brasa.
3. **Ordem invertida no texto do Sacerdote**: o nó dizia "Reacenda o fogo lá em cima" como
   instrução futura, mas só se chegava lá depois de acender. Os três NPCs agora enunciam a falta
   primeiro e só oferecem a decisão depois do puzzle.
4. **`objectiveText` mentindo** em `line_a/b.complete` ("Resolva o enigma do recibo", "Faça a água
   voltar") — tarefas que agora têm nó próprio, e que o rastreador pediria duas vezes.
5. **Remoção dupla**: a brasa saía em `line_c.lit` **e** no `Revokes` de `line_c.complete`. O
   estilete e o balde ganharam o mesmo problema ao mover a devolução para o nó do puzzle, e os três
   foram desfeitos com um `Unrevoke` novo.
6. **O raycast de chão acertava campo de cevada**, e as três comportas nasceram flutuando 3,6 m
   acima do canal. `MesopotamiaProps.GroundAt` agora procura o `TerrainCollider` entre os hits em
   vez de aceitar o primeiro collider qualquer.
7. **Os menus de setup só marcavam a cena como suja.** Rodando pela CLI não existe ninguém para
   apertar Ctrl+S, e o wiring se perdia no reload: agora gravam com `SaveOpenScenes`.
8. **`SetupSession` escrevia o array de `burns` inteiro**, o que apagaria o jarro ao acrescentar.
   Virou um upsert por `itemId` (`MesopotamiaProps.Burn`).

#### Menus e testes

`MesopotamiaPuzzleSetup.Attach` foi extraído para `MesopotamiaProps` (com `Child`, `Dress`,
`GroundAt`, `Burn`), e o novo `MesopotamiaLinePuzzleSetup.cs` traz **Setup Line A Puzzle**,
**Setup Line B Puzzle** e **Setup Line Puzzles**. O poço e as três comportas nascem sob
`Puzzles (Setup)` e sobrevivem a um **Build Map**; os componentes da `Mesa do Escriba` e do
`Shaduf`, não — esses objetos são gerados.

EditMode **147/147** (eram 116): `SexagesimalTests` (14), `SluiceNetworkTests` (10),
`PuzzleQuestGraphTests` (7). Os de Core cobrem a lição — o total certo escrito errado, a crítica
que nunca entrega a resposta, errar à vontade sem travar o canal — e os de grafo cobrem a ordem: a
conclusão é inalcançável antes do puzzle, decisão e conclusão numa escolha resolvem em ordem, e o
grant da investigação é recusado com a mão ocupada.

#### Ainda não feito deste plano

CP4 (portão da cidade com pergunta, quest de acesso com o Barqueiro, `explore.brickworks`, a
decisão sobre o `Guide NPC` antigo) e CP5 (side quests e o Mercador — **é lá que os três
consumíveis passam a nascer**, saindo dos `line_*.complete`). O `PuzzleFlowTests` de PlayMode
também não existe ainda: o que está verificado é EditMode mais a cena montada, não o painel em
movimento.

### 17. O portão, a quest de acesso e as side quests (2026-11-23, branch `feat-merge`)

Fecha o plano das missões: CP4 e CP5. Agora a fase tem porta de entrada, caminho para quem não
sabe a resposta, e quatro side quests que são de onde os consumíveis do duelo nascem.

#### O portão vira um portão

`city_gate` e `hub` compartilhavam o mesmo `triggerPoiId: mesopotamia_market`, então **andar até o
mercado já "entrava na cidade"** e a pergunta do Guarda não decidia nada. O `triggerPoiId` do
portão saiu: ele só é alcançado respondendo.

- O Guarda pergunta de que a muralha é feita e quem a ergueu. **As duas respostas ficam sempre
  visíveis**, porque o saber está na cabeça do jogador e não numa flag: quem andou pelo porto,
  pela muralha, pela olaria ou pelas tamareiras já leu o fato num POI. Nada de gate por flag — e
  nada de OR entre flags, que o `requiresFlags` não faz.
- Errar não tranca: manda falar com o barqueiro e a pergunta continua lá. **Sem fail state**, pela
  mesma razão dos puzzles.
- **`access_quest`** existe agora: o Barqueiro pede ajuda com a quffa e, de troco, ensina do que a
  cidade é feita. É a quest de acesso que o handoff lista desde o começo.
- **`explore.brickworks`** também, com um POI novo (`mesopotamia_brickworks`) para a
  `Olaria (tijolos secando)`. Os fatos não inventam nada: barro com palha seco ao sol, tijolo
  cozido onde a água chega, pedra e madeira vindas de longe — tudo já afirmado nos fatos do
  zigurate e do mercado.

#### Side quests: é daqui que os consumíveis vêm

Os três consumíveis **saíram das conclusões de linha**. Ficando lá, o jogador chegava ao duelo
equipado sem nunca sair do caminho principal; agora quem explora é que entra mais forte, que era a
intenção do design doc.

| nó | onde | dá |
|---|---|---|
| `side.apprentice` | Aprendiz de Escriba, na Casa das Tábuas | nada — a lição de por que se conta de sessenta em sessenta |
| `side.brickworks` | `Forma de Tijolo`, nova, na olaria | `item.brick` |
| `side.residents` | POI `mesopotamia_houses`, que não alcançava nó nenhum | `item.dates` |
| `side.merchant` | Mercador, trocando notícia por mercadoria | `item.cylinder_seal` |

- O `side.apprentice` não dá item de propósito: o que ele dá é entender que a base 60 do recibo
  não é esquisitice (sessenta reparte em 2, 3, 4, 5 e 6), e isso o jogador leva na cabeça para o
  puzzle da linha A.
- `mesopotamia_houses` era narração morta. Virou side quest sem custo nenhum.
- O Aprendiz **existia na cena sem `NpcDialogue`**: o `Build Map` o criava com `dialogue: null`.
  Agora o builder passa `Dialogue("Scribe Apprentice")`, e o menu novo liga na cena atual sem
  rebuild.

#### O Mercador, e por que o Build Map não serve para trazê-lo

Aqui o design doc estava desatualizado ao contrário: ele diz que "o Mercador tem diálogo pronto,
mas não existe NPC dele no mercado". **O `Npc(group, "Mercador", …)` está no `Build Map` desde
antes deste trabalho** (`MesopotamiaMapBuilder.Places.cs`) — o que acontece é que a cena foi
construída antes dessa linha entrar.

A conclusão óbvia seria "então rode um Build Map", e **isso está errado**. Foi rodado, e o
resultado foi descoberto na prática: o builder monta tudo dentro de uma raiz chamada
**`Mesopotamia (Gerado)`** e, de propósito, **não mexe no que já estava na cena**
(`MesopotamiaMapBuilder.cs:20`); a linha 167 só destrói o `Mesopotamia (Gerado)` anterior. A raiz
desta cena se chama **`Mesopotamia`**, de antes dessa convenção. Então um Build Map não
reconstrói nada: ele **monta um segundo mapa inteiro ao lado do primeiro** — terreno, NPCs, POIs
e props duplicados, dois `Mesa do Escriba`, dois `Shaduf`, dois `POI - Comportas do Canal`, e os
menus de setup em seguida penduram componentes nas duas cópias. Reverti pelo commit.

Não é bug do builder: é o builder fazendo o que está documentado, contra uma cena cuja raiz tem
outro nome. Mas significa que **`Build Map` não é um passo utilizável nesta cena**, e qualquer
plano que dependa dele para trazer um objeto novo está quebrado.

O Mercador passa a nascer do **Setup Side Quests**, ao lado dos NPCs que já existem: o `Npc` do
builder virou `internal static BuildStandaloneNpc`, e o menu o chama com posição fixa
(`MerchantSpot = (-13, 28)`, olhando o centro do mercado — o mapa gerado sorteava um vão entre as
barracas com o rng do build, que um menu de setup não tem). O menu também acrescenta o
`QuestNpcTrigger` que o `Npc` não põe, sem o qual as escolhas dos nós 4 e 5 do `Merchant.asset`
alcançariam `side.merchant` no vazio e o selo nunca sairia.

#### Menus novos

**Atlas > Mesopotamia > Setup Brickworks POI** (cria o asset de dados e o gatilho sob o container
que já existe, sem rebuild) e **Atlas > Mesopotamia > Setup Side Quests** (a fala do Aprendiz e a
forma de tijolo). Os dois gravam a cena sozinhos.

EditMode **147/147**, PlayMode **35/35**.

#### O Guia antigo desarmado

O `Guide NPC` do mercado alcançava **`city_gate` e `hub` só por conversar**, pelo seu próprio
`QuestNpcTrigger`. Enquanto o portão não perguntava nada isso era inofensivo; com a pergunta no
lugar, virou **uma segunda porta de entrada que não pergunta nada** — dava para pular o Guarda
inteiro. O *Rewire Quest NPCs* agora zera o `reachesNodes` dele.

Ele **continua na cena**: tirar ou não é decisão do time, e o design doc lista isso como pendente
desde novembro. O que mudou é que ele não abre mais a cidade.

#### Ainda aberto

- **Tirar ou não o `Guide NPC`** da cena, já que ele se sobrepõe ao Navin. Desarmado, ele é só um
  NPC a mais; a decisão continua sendo do time. **(Respondido no checkpoint 18: ele fica, rearmado,
  e passa a ser o início das quests.)**
- Nada disto foi visto em movimento: o painel do recibo, a prancha da comporta, o prompt
  recusando fora de ordem, correr com o jarro, a pergunta do portão. O `PuzzleFlowTests` de
  PlayMode continua não existindo.

### 18. O bloqueio que eu mesmo criei, e a cor como sinal (2026-11-24, branch `feat-merge`)

Veredito do teste: *"nao consegui iniciar nem concluir nenhuma questa. (nao sei como iniciar elas)
com qual npc preciso falar?"* — e as duas metades da frase tinham causas diferentes.

#### A fase era impossível de começar, por causa do checkpoint 17

**O `Guarda do Portão` e o `Barqueiro` não tinham `QuestNpcTrigger`.** O `Npc()` do builder só põe
`NpcDialogue`, então as escolhas deles alcançavam `city_gate` e `access_quest` **no vazio** — a
escolha é relatada e não há ninguém escutando. Sem erro, sem log, sem nada.

Isso era inofensivo até ontem, porque o POI do mercado alcançava `city_gate` e o `Guide NPC`
alcançava `city_gate` e `hub` só por conversar. **No checkpoint 17 eu tirei os dois**: removi o
`triggerPoiId` do portão e desarmei o Guia, justamente para a pergunta do Guarda passar a decidir
algo. Com isso o Guarda virou a única entrada — e ele era a entrada que não funcionava. Sem
`city_gate` não há `hub`, e sem `hub` os três `line_*.contact` ficam trancados: **nenhuma quest
podia começar.** Um bug latente que eu promovi a bloqueio total, e que nenhum dos 182 testes pega,
porque todos eles montam o estado em memória em vez de ler a cena.

O conserto é geral e não nominal: o *Rewire Quest NPCs* agora varre os `NpcDialogue` da cena e
**acrescenta um `QuestNpcTrigger` em todo NPC cujo diálogo alcança algum nó**. Pega estes dois e
qualquer próximo.

#### O Guia passa a ser o início, por decisão do usuário

*"o ideal é o npc guia iniciar ela"*, e ele fica logo depois do portão — é a primeira pessoa que o
jogador encontra. Mas a fala dele era **o tutorial de uma fase de testes**
(`Assets/_Atlas/Dialogue/GuideDialogue.asset`): explicava WASD e dizia "este lugar é o nosso campo
de testes", sem mencionar nenhuma das três linhas. Daí "não sei como iniciar elas": o jogo nunca
dizia.

Agora ele tem fala de Uruk (`Guide` em `MesopotamiaContent`), e o nó 0 enuncia a tarefa inteira
antes de qualquer pergunta: três memórias, três pessoas, em qualquer ordem. O nó 1 dá a geografia
— Escriba a leste, Agricultor a nordeste, Sacerdote a oeste — **copiada do `unlockedContext` do
`hub`**, para o Navin e o Guia não apontarem lugares diferentes. Os controles continuam, num ramo.
E ele alcança `city_gate` e `hub`, então conversar com ele destranca as três linhas mesmo que o
jogador tenha passado reto pelo Guarda.

Isto reverte a decisão do checkpoint 17 de desarmá-lo, e com conhecimento: o portão continua
perguntando e continua sendo a rota "correta", mas não é mais a única, e o Guia é o caminho
sinalizado. O item aberto "tirar ou não o `Guide NPC`" está respondido — ele fica, e com papel.

#### Cor significa uma coisa só: esta pessoa fala

Decisão de design do usuário. O `BuildNpcs` sorteia o manto dos habitantes **da mesma paleta** que
veste os NPCs de quest, então 47 moradores coloridos ficavam indistinguíveis de quem tem diálogo, e
achar com quem falar era apertar E em todo mundo.

**Atlas > Mesopotamia > Color Speaking NPCs**: manto tingido para quem tem `NpcDialogue` com asset,
`Robe Plain` (linho cru) para os mudos. A cor de cada falante é **escolhida, não sorteada** — a
primeira versão usava hash do nome do diálogo e saiu com três NPCs verdes e o Guia sem o azul por
que o usuário o reconhece. Duas pessoas só repetem cor se estiverem longe uma da outra, e os dois
guardas compartilham ocre de propósito, que lê como farda.

**O filtro de "o que é um NPC" errou feio primeiro:** usei `CapsuleCollider`, e **560 tamareiras e
24 potes deste mapa têm uma** — repintei as palmeiras de linho cru. Revertido pelo commit (era
exatamente para isso que ele estava lá) e refeito com o `Animator` do modelo animado como
marcador. Gente anda; palmeira não.

EditMode **147/147**, PlayMode **35/35**.

#### Ainda não verificado

O mesmo de sempre, e agora com um motivo concreto para incomodar: **o bloqueio acima passou por
EditMode, PlayMode e pela minha leitura da cena sem ser notado.** Só apareceu quando alguém tentou
jogar. O `PuzzleFlowTests` e o teste de cena em EditMode que estão nos TODOs são o que teria
pegado isso. **(Escritos no checkpoint 19, e o de cena foi provado reintroduzindo este bug.)**

### 19. Os testes que teriam pegado o bloqueio (2026-11-24, branch `feat-merge`)

O checkpoint 18 terminou com uma frase incômoda: o bloqueio que impedia a fase de começar passou
por 182 testes verdes e por uma leitura cuidadosa da cena **sem ser notado**, e só apareceu quando
alguém tentou jogar. A razão é estrutural — todos os testes montavam o estado em memória, e
nenhum olhava a cena. Agora olham. **EditMode 162/162, PlayMode 46/46.**

#### `MesopotamiaSceneWiringTests` (EditMode, 10) — o que faltava

Afirma o **invariante**, não os dois nomes que quebraram: todo NPC cujo diálogo alcança um nó tem
`QuestNpcTrigger`, e todo nó citado por um diálogo existe no grafo. Esses dois pegam a classe
inteira de bugs desta semana, incluindo os que ainda não aconteceram.

Mais: `city_gate` e `hub` alcançáveis por alguém com trigger, os três contatos alcançáveis, o Guia
armado e apontando para a fala de Uruk, cor = fala, nenhum prop de manto, os puzzles nos seus
objetos, o Mercador ligado, e **nenhuma raiz `(Gerado)`** — esse último transforma o acidente do
Build Map num teste.

Abre a cena **de forma aditiva**, nunca `Single`: um `Single` jogaria fora o trabalho não salvo de
quem está rodando os testes.

**E foi provado por falha deliberada**, não por passar: removi o `QuestNpcTrigger` do Guarda do
Portão, gravei a cena, e `EveryNpcWhoseDialogueReachesANode_HasAQuestNpcTrigger` falhou com a
mensagem certa; depois restaurei pelo commit. Notável: `TheWayIntoTheCity` **não** falhou nesse
teste, e está correto — o Guia continua alcançando `city_gate`, que é justamente o segundo caminho.

#### `PuzzleFlowTests` (PlayMode, 11) e `SideQuestGraphTests` (EditMode, 5)

O de puzzles cobre o que só existe num componente vivo: abrir no `ConversationEnded`, o
`ScriptedControl` devolvido ao valor ANTERIOR, o prop fora do ar, o `PuzzleStatus` barrando o Esc,
sair sem responder não contar tentativa, e a linha B andando inteira pelas comportas. As comportas
carregam os testes de resolução porque a interface delas é pública — dá para levar uma linha ao fim
sem tocar no teclado.

O de side quests lê o **asset de verdade**, não um grafo de mentira: o que ele pega são erros de
autoria naquele arquivo.

**Duas falhas na primeira rodada, e as duas eram o teste errado sobre o sistema:**

1. Eu havia trocado os significados: `OutOfOrder` é uma **comporta** fora da vez, `NoWaterYet` é o
   **shaduf** levantado antes da cabeceira. Agora o teste cobre as duas recusas separadamente, que
   é melhor do que a versão original.
2. `OpensOnConversationEnded` falhava porque `EndConversation` sai logo no `if (!IsTalking)`: eu
   nunca chamava `BeginConversation`, então **o teste media o nada**. É o pior tipo de teste —
   teria "passado" por acidente se a asserção estivesse invertida.

#### `Tools/unity-tests.sh`

Fecha o item mais chato: três esperas desta sessão giraram à toa porque cada `grep` adivinhava o
formato do JSON de status, que não é um só (`"Summary"` maiúsculo do `test_status` contra
`"status": "completed"` minúsculo e com espaço no arquivo). O script normaliza antes de olhar.

E **recusa começar se já houver rodada em andamento**, porque eu descobri do jeito ruim que rodar
duas em cima da outra mata a primeira: o framework registra *"Playmode tests were aborted because
the player was stopped"* e o `test_status` fica **preso em `"running"`**, reportando uma execução
que já morreu. `"running"` não é prova de que algo está rodando.

#### Uma armadilha nova do Unity, descoberta aqui

**Um arquivo de script novo não é compilado até ser importado, e `unity recompile` não o importa.**
Os dois arquivos de teste novos simplesmente não existiam para o test runner, e a suíte passava com
a contagem antiga — verde e mentindo. Depois de acrescentar um arquivo, conferir se a **contagem
subiu** antes de acreditar no verde.

E um erro meu que vale ficar escrito: normalizar line endings com
`io.open(p,'wb').write(io.open(p,'rb').read())` numa só expressão **zera o arquivo** — o `'wb'`
trunca antes do `read()` rodar. Perdi os dois arquivos de teste assim e só notei pela contagem.

#### O que estes testes ainda não cobrem

Wiring, não sensação. Que a `Mesa do Escriba` tem o `ScribeReceiptPuzzle` é afirmado; que o painel
desenha os pregos e as cunhas de forma legível, não. A prancha girando, o jarro derramando ao
correr, a conversa do portão, o painel no ar — isso continua precisando de alguém jogando, e
nenhum teste vai substituir.

## Scene changes
- `Mesopotamia.unity` (2026-11-24), por **Atlas > Mesopotamia > Rewire Quest NPCs** e **Color Speaking NPCs**: `QuestNpcTrigger` acrescentado no `Guarda do Portão` e no `Barqueiro` (não tinham, e sem eles `city_gate` e `access_quest` eram alcançados no vazio — era o que trancava a fase inteira); o `Guide NPC` rearmado com `reachesNodes: [city_gate, hub]` e seu `NpcDialogue` apontado para `Dialogue/Guide.asset` em vez do tutorial antigo `Assets/_Atlas/Dialogue/GuideDialogue.asset`; e o manto de todos os NPCs trocado pela regra "cor = tem fala" — 10 falantes tingidos (o Guia em `Robe Indigo`), 47 moradores em `Robe Plain`. Os dois menus gravam a cena sozinhos e são idempotentes.
- `Mesopotamia.unity` (2026-11-23), por **Atlas > Mesopotamia > Setup Brickworks POI** e **Setup Side Quests**: `POI - Olaria` sob o container de POIs, `Forma de Tijolo` sob `Puzzles (Setup)` em (−44, chão, 6), e `NpcDialogue` + `QuestNpcTrigger` no `Aprendiz de Escriba`, que nasceu sem diálogo. *Rewire Quest NPCs* zerou o `reachesNodes` do `Guide NPC`. Os três menus gravam a cena sozinhos.
- `Mesopotamia.unity` (2026-11-23), por **Atlas > Mesopotamia > Setup Line Puzzles**: `Poço do Mercado` (−6, chão, 34) e as três comportas sob `Puzzles (Setup)` — `Comporta da Cabeceira` (132.6, chão, 202.5), `Comporta dos Campos` (132.6, chão, 140.5), `Comporta da Aldeia` (98.6, chão, 128.5) — cada uma com uma `Prancha` de cubo que gira; `ScribeReceiptPuzzle` na `Mesa do Escriba`, `ShadufWaterPuzzle` no `Shaduf`, e o burn do `item.water_jar` no `Level Session`. Os deslocamentos das comportas saem do Shaduf (±40 m ao longo do canal), **derivados e não vistos no editor** — confira os gizmos. O menu grava a cena sozinho.
- `Greece.unity` (2026-11-22): regenerated by **Atlas > Greece > Build Greece Scene** (batch `BuildBatch`); no hand edits.
- `Japan.unity` (2026-11-22): regenerated by **Atlas > Japan > Build Japan Scene** (batch `BuildBatch`); no hand edits.
- `Mesopotamia.unity` (2026-11-20), added by **Atlas > Battle > Setup Mesopotamia Battle (open scene)** (batch: `-executeMethod Atlas.EditorTools.BattleSetup.SetupMesopotamia`): `Duelo de Memória` (BattleController) and the `Gilgamesh (Placeholder)` prefab at `Ponto do Chefe`, both under the Eanna group; `Arena do Chefe` events wired (onFightStarted -> Begin; onVictory -> Clear; onDefeat -> ResetArena; onUnlocked -> Arm). `duelDistance` set to 9 by hand. The save also wrote the `Meso Visual` fields that were missing from the scene (wrist and pause camera defaults).
- `Mesopotamia.unity`, done by hand in the `.unity` file (the editor could not be opened: package resolution fails offline): three quest POI triggers under the POI container, `QuestTrackerUI` on `Level Session`, and a `QuestNpcTrigger` on `Escriba`, `Agricultor` and `Sacerdote de Anu`. The script `QuestNpcTrigger.cs.meta` carries a hand-written guid (`c288b190...`), which is what the scene references.
- `Mesopotamia.unity`, alternative path: **Atlas > Quest > Setup Mesopotamia Quest POIs** adds three trigger objects under the POI container — `POI - Casa das Tábuas - Recibo` (59, 1.985, 95), `POI - Comportas do Canal` (132.62, 1.964, 180) and `POI - Templo Branco Topo - Quest Templo` (-76.558, 12.34, 150.142). Each one is deliberately clear of its line's contact POI: overlapping boxes would reach the contact node and the fragment node in a single walk-through. The writing and irrigation positions were derived from the Mesa do Escriba and the Shaduf, not seen in the editor — check the gizmos. **Atlas > Quest Tracker > Add To Current Scene** adds `QuestTrackerUI` to `Level Session`; it has not been run yet either.
- `Mesopotamia.unity`: one new root object `Level Session` (`LevelSession` + `PauseMenuController`), added with **Atlas > Pause Menu > Add To Current Scene**. Same menu works for other scenes; it assigns the `LevelDefinition` named like the scene.

## Open items / next
- [ ] Japan: walk the new layout in play mode (coast and bay barriers, cape road, castle stair, torii path, island zigzag).
- [ ] Greece: walk the new layout in play mode (Acropolis stair and rim, harbour barriers and piers, Long Walls gate, arena stair, the slopes of the Pnyx and the Spartan acropolis). The very steep mountain faces still show stretched texture streaks (terrain has no triplanar mapping). The artifact and `Docs/img/grecia-*.png` linked from design/GREECE.md show the old layout.
- [ ] Play the duel in the editor (camera shots, menu position beside the player, timing, balance). With 3 fragments a player who answers half the questions right wins narrowly; all wrong usually loses.
- [ ] Pause during a fight is blocked (Esc is "back" in the battle menus); add a battle-aware pause if the team wants "Sair do nível" mid-fight.
- [ ] Turn off `ignoreQuestRequirements` and `grantTestRewards` on `Duelo de Memória` once `final_puzzle`, the fragments, the decision flags and the side-quest items exist.
- [ ] Ending after the win (`ending` node: the king on the wall, ziggurat portal) is not built; the arena just opens.
- [ ] `feat-quest2` has not been compiled or tested yet: the EditMode run failed before compiling, with `ETIMEDOUT` against `packages.unity.com` while reverting the packages to the `main` versions (the `Library/` in the working copy was built by 6000.6.3f1). Needs network, or delete `Library/` and let 6000.3.2f1 rebuild.
- [ ] Run the two editor menus listed under "Scene changes" and check the three POI gizmos in the Scene view.
- [ ] The splatmap fix of checkpoint 15 is in the generator but not in this scene's terrain, because **Build Map cannot be run here** — it would duplicate the whole map (see checkpoint 17). Getting it in needs either a terrain-only menu, or renaming this scene's root to `Mesopotamia (Gerado)` so the builder owns it, which has to be done deliberately and verified object by object.
- [x] `line_*.complete` no longer fires by walking into a POI, nor by saying hello (checkpoint 7). It now comes from the decision in dialogue. The real completion is still handoff section 7 item 4 (`PuzzleBase` with a `Solved` event calling `LevelSession.ReachNode`): the decision is the stand-in until the puzzles exist, and the puzzle will slot in ahead of it.
- [ ] Checkpoint 7 was never seen in play mode. Check in the editor: the **Itens** tab (five tiles per row, captions, the detail text under the grid), that the three decisions appear in each NPC's dialogue, and that line A's lie branch gives the false tablet **instead of** the tokens. The rail now has five buttons — confirm the last one is not clipped.
- [ ] `Mesopotamia.asset` was rewritten by Unity on first save (quotes dropped, layout canonical), so its diff in `feat-items` is much larger than the item change itself. Review it with whitespace/quote noise in mind, or split the reformat into its own commit.
- [ ] Check the pause menu in play mode in the editor (camera framing and arm pose were checked only in batch-mode renders).
- [ ] Ask the team: remove the old `Guide NPC` in the market (overlaps with Navin)?
- [ ] Checkpoint group 2 (handoff section 7): dialogue flags/events, Gate Guard question, Eanna gate, tracker UI.
- [x] O `Mercador` existe na cena, criado pelo *Setup Side Quests* em `Mesopotamia/NPCs`. **Não rode `Build Map` nesta cena**: ele constrói em `Mesopotamia (Gerado)` e não toca no que já existe, então duplica o mapa inteiro em vez de reconstruir (ver checkpoint 17). Qualquer objeto novo que a fase precise tem de vir de um menu de setup, como este.
- [x] O `Guide NPC` fica, e com papel: é ele que inicia as quests (checkpoint 18). Alcança `city_gate` e `hub`, e a fala dele é a de Uruk (`Guide`), não o tutorial antigo.
- [ ] **`PuzzleFlowTests` (PlayMode)** não existe: abrir no `ConversationEnded` e não no `ChoiceMade`, `ScriptedControl` sobrevivendo ao `EndDialogue` e sendo restaurado ao valor anterior, o prop desabilitado para o E não reabrir, `PuzzleStatus` impedindo o Esc de abrir o pause, errar reabrindo com as mesmas marcas, e timings zerados re-defaultados no `Start`.


- [x] **A verificação da fase passou a ser teste, não inspeção à mão** (checkpoint 19). EditMode **162/162**, PlayMode **46/46**.
  1. `PuzzleFlowTests` (PlayMode, 11): abrir no `ConversationEnded` e não no `ChoiceMade`, o `ScriptedControl` restaurado ao valor ANTERIOR, o prop fora do ar enquanto aberto, o `PuzzleStatus` barrando o Esc, sair sem responder não contar tentativa, e a linha andando de ponta a ponta pelas comportas (nó alcançado, ferramenta devolvida, fora de ordem recusando sem travar, a comporta da aldeia opcional, resolvido nascendo resolvido do estado da quest).
  2. `SideQuestGraphTests` (EditMode, 5), contra o **asset de verdade**: cada side quest alcançável do `hub` e concedendo seu consumível, o Aprendiz sem item de propósito, os três como `Consumable` e não item de missão, as linhas dando só a lembrança, e o duelo sem porta.
  3. `MesopotamiaSceneWiringTests` (EditMode, 10), que é o que faltava: abre a cena **de forma aditiva** (um `Single` jogaria fora o trabalho não salvo de quem roda) e afirma o invariante — todo NPC cujo diálogo alcança um nó tem `QuestNpcTrigger`, todo nó citado por um diálogo existe no grafo, `city_gate` e `hub` alcançáveis, os três contatos alcançáveis, o Guia armado e falando por Uruk, cor = fala, nenhum prop de manto, os puzzles nos seus objetos, o Mercador ligado, e nenhuma raiz `(Gerado)`.
  4. `Tools/unity-tests.sh`: normaliza o JSON antes de olhar, e **recusa começar se houver rodada em andamento** — rodar duas em cima da outra mata a primeira e deixa o `test_status` preso em `"running"`, reportando uma execução que já morreu.

- [ ] Os testes de cena cobrem o wiring, não a sensação: o painel do recibo desenhado, a prancha girando, correr com o jarro, a conversa do portão. Isso continua precisando de alguém jogando.

## Gotchas found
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
- `Physics.Raycast` para achar o chão acerta o primeiro collider qualquer — campo de cevada, ponte, telhado. As três comportas da linha B nasceram flutuando 3,6 m acima do canal por isso. Para chão de terreno, varra `Physics.RaycastAll` e procure o `TerrainCollider` (`MesopotamiaProps.GroundAt`).
- Um menu de editor que só chama `EditorSceneManager.MarkSceneDirty` não grava nada. Pela CLI não existe ninguém para apertar Ctrl+S, e o wiring se perde no próximo reload de domínio: chame `SaveOpenScenes`.
- `PlayerDialogueInteractor.Choose` reporta a escolha **antes** de encerrar o diálogo, e encerrar chama `SetDialogueActive(false)`. Qualquer coisa que tome o controle do jogador a partir de uma escolha tem de esperar o `ConversationEnded`, ou o congelamento é atropelado um quadro depois.
- `PropInteractable` é `sealed` e `CanTalk` não é sobrescrevível nele. Para dizer "ocupado", só `prop.enabled = false` — funciona porque `CanTalk` checa `isActiveAndEnabled`.
- Unity's `Mathf.SmoothStep(from, to, t)` is **not** GLSL's `smoothstep(edge0, edge1, x)`: it interpolates between `from` and `to` by `t` (clamped), it does not ramp `x` around an edge. Using it for an edge produces a nearly constant value, which is how every procedurally drawn item icon came out as a flat square. For an edge, write `Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, x))` — every file that needs it now has a local `Smooth(edge0, edge1, x)` helper with that body. The five other call sites written the GLSL way were fixed in checkpoint 15. **Second half of the same trap:** these generators save their result as a PNG and `GetOrCreate` never regenerates a file that exists, so fixing the formula changes nothing on disk. A fix to a procedural texture needs a redraw menu that overwrites in place.
- The cube-guy hand is a rigid block rolled 90° in the idle pose; `WristPose` rolls it palm-down or it stands up vertically and looks like a bent wrist.
