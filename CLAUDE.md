# ProjectAtIas

Unity 6000.3.2f1, URP, new Input System only (code reads `Keyboard.current` / `Gamepad.current`), uGUI + TextMeshPro, Gemini for NPC/Navigator text.

## Current plan: Mesopotamia level flow

The full spec lives in [Docs/HANDOFF_MESOPOTAMIA.md](Docs/HANDOFF_MESOPOTAMIA.md) (story, decision tree, node ids, pause menu, battle, historical notes).
Design of every level (Mesopotamia, Japan, Greece), same template, PT-BR: [Docs/design/README.md](Docs/design/README.md).
Every agent working on this follows [Docs/WORKFLOW.md](Docs/WORKFLOW.md) and updates [Docs/PROGRESS.md](Docs/PROGRESS.md) at the end of each checkpoint.

Short version of the plan, in order:
1. Pause menu (Esc / Start) with holographic wrist popup and Navigator chat grounded in level progress. **(built)**
2. Quest state driving a tracker, dialogue flags, conditional gates (city gate, Eanna gate). **(built on `feature/mesopotamia_narrative`, spec `Docs/MESOPOTAMIA_NARRATIVE_SPEC.md`)**
3. Line puzzles (writing, barley, sky) and the final cone mosaic. **(built: routes + receipt and mosaic minigames)**
4. Turn-based "memory duel" battle against Gilgamesh **(built: `Atlas.Battle` + `Levels/MesopotamiaBattle.asset`, see PROGRESS checkpoint 7)**, then the ziggurat ending **(built: Gilgamesh and the Boatman on the ziggurat top, exit portal)**.

## Rules for this repo

- Code, comments, identifiers and commits in English. Player-facing text in Brazilian Portuguese.
- The game remembers. Every NPC line, prop, tracker step and Navin answer is chosen from the player's current state (quest step, items owned, decisions, what was already said). Never re-ask what was answered, never ignore the item the player brings, acknowledge every delivery, echo every decision at least once. When you add a quest, item or dialogue, list the states it must react to and write a line for each (`Docs/MESOPOTAMIA_NARRATIVE_V2.md`).
- Do not invent historical facts: use `PointOfInterestData.facts` or section 10 of the handoff; otherwise leave `TODO(facts)`.
- The Navigator is Navin in every level. His persona lives only in `Atlas.Core.NavigatorPersona`; do not add persona text to scenes, prefabs or level assets.
- Never commit a Gemini key. It comes from `GEMINI_API_KEY` or `UserSettings/GeminiSettings.json` (git-ignored).
- Prefer prefabs and editor setup menus over hand edits to `.unity` files; describe any scene change in the PR.
- **Do not run `Atlas > Mesopotamia > Build Map` on `Mesopotamia.unity`.** The builder owns a root
  named `Mesopotamia (Gerado)` and deliberately leaves pre-existing objects alone
  (`MesopotamiaMapBuilder.cs:20`; line 167 only destroys a previous `(Gerado)` root). This scene's
  root is named `Mesopotamia`, so a run adds a second complete map beside the first instead of
  rebuilding — duplicated terrain, NPCs, POIs and props, and the setup menus then wire both copies.
  Anything the level needs in the scene comes from a setup menu (see
  `MesopotamiaMapBuilder.BuildStandaloneNpc` for the pattern), and
  `MesopotamiaSceneWiringTests.TheSceneHasNoGeneratedDuplicateOfItself` fails if it happens anyway.
- Anything that must run while paused uses `Time.unscaledDeltaTime` / `WaitForSecondsRealtime`.
- Changing a serialized field's default in code does not update scenes that already have the component; edit the scene object too.
- To freeze the player from a script use `PlayerController.ScriptedControl`, not `enabled = false` (the intro's `EndIntro` event re-enables the component).
- Systems that must stand aside during a boss fight read `Atlas.Core.BattleStatus.InBattle` (pause menu, quest tracker, POI triggers).
- Editor code: use `TryGetComponent`, not `GetComponent<T>() ?? ...` (Unity's fake null breaks `??`).
- Adding a `bool` to a `[Serializable]` class already saved in an asset: existing entries load it as `false`, not as the C# initializer. Name the field so that `false` is what the old data should mean.
- Item ids are `item.<nome>`; the three fragments stay `fragment_a/b/c`. An item is an id plus an icon; where the player picks one up in the world, the source is a placeholder primitive (a cube) with a `PropInteractable` until art exists.
- Three kinds of item. An **objective** item (the fragments) is kept for good in `QuestState.items` and shows in the top-centre HUD. A **mission** item (`KeyItem.missionItem`) is carried in the mission bag, in order, any number at once (`QuestState.carried`): picked up at its source while its quest is open (with a "Devolver" choice there, and `"!item.x"` on the grant so it cannot be taken twice), taken back by `removesItems` when used, shown bottom-right, and the player can drop it from the Itens tab (`Discard`, mission items only). There is no refusal and no `CarryRefused`. **A pickup window closes when its own quest completes, never on an unrelated node.** A **kept** item (`KeyItem.keptItem`: the weapon and the duel consumables) stays in `QuestState.items` but is neither an objective nor carried. There are no trophies: a decision is recorded in a flag, not in an item you keep.
- Dialogue is authored as a state matrix (`MesopotamiaContent.Talk`): `DialogueAsset.openers` pick the entry node from quest state, items and flags (first match wins, most specific first, node 0 is the neutral menu). Contact nodes are reached by the "how can I help" choice, not on hello. A decision echo plays once, through a marker node (`echo.*`) placed above the progress openers. Every NPC or prop needs rows in `MesopotamiaContentCheck` (`Atlas > Mesopotamia > Check Content`): before, after, holding the wanted item, holding another, each decision, after `eanna_gate`, after `battle`. Flag prefixes `dlg.` (game memory) and `world.` (world state) are reserved and never shown as decisions; decisions use plain names.
- Mesopotamia content (nodes, items, dialogues, POI facts, Navin's fixed lines) has one source, `Editor/Mesopotamia/MesopotamiaContent.cs`; **Atlas > Mesopotamia > Update All Content** writes the assets and **Setup Content In Scene** wires NPCs and route props. Edit the code, not the assets.
- Anything the player presses E on is an `InteractableTarget`: `NpcDialogue` for a person, `PropInteractable` for a brazier, a sluice, a pile of bricks. The target carries a `DialogueAsset` and relays the chosen `DialogueChoice`; it never reads quest state, because `Atlas.Exploration` does not reference `Atlas.Core`. `QuestNpcTrigger` (Atlas.Navigator) is where the opaque strings become flags, items and nodes.
- **A speaking NPC is a coloured NPC, and nothing else is.** Colour carries exactly one meaning: this person has dialogue. The map's forty-six mute residents were dressed from the same palette as the eleven speakers, which made finding someone to talk to a matter of pressing E on everyone. **Atlas > Mesopotamia > Color Speaking NPCs** enforces the rule — a deliberate robe per speaker (the two guards share ochre, which reads as a uniform; Anu's clergy share white; the Guide keeps his own blue), `Robe Plain` for everyone mute. An NPC is identified by the `Animator` of its animated model, never by its `CapsuleCollider`: this map's 560 date palms and 24 pots have one.
- Two surfaces, and they are not interchangeable. `HoloStyle.Panel` has a frame and belongs to the pause menu, a wrist device the player opens and closes. `HoloStyle.Holo` has **no border** and belongs to anything that stays on screen while playing (tracker, mission bag): a glass wash that dissolves towards the centre, one 2 px accent tick on the screen edge, faint scrolling scanlines, a chromatic `Ghost` behind the text (same string, **no `<color>` tags**, or the ghost renders opaque on top), and `HoloGlitch` for the distortion.
- **No HUD scales.** A panel that pulses or grows reads as a broken interface. Appearing, disappearing, fading and sliding are the feedback; `HoloGlitch.Fire()` is how a change announces itself. The one exception is the carried item's burn clock, because a timer running out informs rather than decorates.
- A minigame can live on a **person**: `MinigameStation.ownsTarget = false` (or it would switch the NPC's dialogue off whenever the node is not reachable, muting them before and after the line) plus `opensOnChoice`, matched against the `opensPuzzle` the choice carries. The Escriba opens line A's receipt that way — he dictates and the player presses — instead of the player having to find a second object beside his desk. A station on a prop keeps `ownsTarget = true` and needs no choice id.
- Every HUD surface goes through `Atlas.UI.HoloStyle` — colour, alphas, `Box`/`Border`/`Label`/`Panel`, the cached scanline texture. Do not hand-roll a second look. Canvas sorting: bubble 10, HUDs 20, dialogue 50, minigame 60, pause 100.
- A line's puzzle is a route, not a minigame (the only minigames are the receipt in line A and the final cone mosaic, spec D1): the NPC states a need, the thing you need is somewhere else, and the walk between them is the content. The tool comes from the place that has it, never from the contact node — a tool that appears when you say hello leaves the line with nothing in it.
- Line B's canal is the third shape: a puzzle made **of** the route. Three `SluiceGate`s and the `ShadufWaterPuzzle` stand sixty metres apart along the irrigation canal and only accept being worked in the order the water allows (`Atlas.Core.Puzzles.SluiceNetwork`), so doing it in order *is* the walk. It draws nothing — the turning plank and the running water are the whole interface, and a gate worked out of turn refuses through `PropInteractable.promptOverride`, counts a mistake and changes nothing. Never reset the canal and never lock it: solving it is how `line_b.water` is reached, so a canal that could strand someone would make a quest node unreachable. The gate outside the solution (`order: 0`) exists so the `partilha` decision has something to be about.
- A dialogue choice can be hidden by three conditions, all ANDed: `requiresItems` (the player holds them), `requiresFlags` (`"x"` = true, `"x=false"` = recorded false, `"!x"` = not true, i.e. absent or false) and `requiresNodes` (`"id"` = reached, `"!id"` = not reached). A hidden option is never pickable: `DialogueSession.Choose(index)` indexes `VisibleChoices()`. Use `requiresNodes` for progress and flags only for decisions. **Every node needs at least one unconditional exit**, or the player is stranded with no option at all.
- Player outfits (Greek, Meso, next levels) share one humanoid skeleton and `AtlasPlayer.controller`. `PlayerGreek.fbx`, `PlayerMeso.fbx` and `PlayerLocomotion.fbx` are generated by `Tools/Blender/` (see its README): re-run the scripts instead of editing them, then **Atlas > Player > Rebuild Player Animation Assets**. Gait speeds must match in `build_player_animations.py`, `PlayerCharacterAssets` and `PlayerAnimationAssetTests`.

## Assemblies

| asmdef | Folder | Notes |
|---|---|---|
| `Atlas.Exploration` | `Assets/_Atlas/Scripts/Player` | player, camera, NPC dialogue |
| `Atlas.Gemini` | `Assets/_Atlas/Scripts/Gemini` | `GeminiService.Chat(system, user, history, onDone)` |
| `Atlas.Core` | `Assets/_Atlas/Scripts/Core` | level data, quest state, Navigator context builder (EditMode-testable) |
| `Atlas.Navigator` | `Assets/_Atlas/Scripts/Navigator` | POI narration; refs Core |
| `Atlas.UI` | `Assets/_Atlas/Scripts/UI` | pause menu, wrist pose, chat |
| `Atlas.Battle` | `Assets/_Atlas/Scripts/Battle` | boss fight scene side (rules are `Atlas.Core.BattleModel`) |
| `Atlas.Puzzles` | `Assets/_Atlas/Scripts/Puzzles` | the canal of line B, scene side (rules are `Atlas.Core.Puzzles`). A leaf: nothing references it |

## Running tests from the command line

With the Editor **open**, the Unity CLI drives it directly and is much faster (it needs `.mcp.json`'s
server only for agents; the CLI itself works on its own):

```bash
unity recompile                                   # compile errors, in seconds
unity command run_tests --mode EditMode           # EditMode in place
unity command run_tests --mode PlayMode --async_tests true   # then poll: unity command test_status
unity command menu --path "Atlas/..." --timeout 180          # 30 s default is too short for reimports
```

Easier, and the only form that reads the result correctly:

```bash
Tools/unity-tests.sh editmode | playmode | both
```

Two traps it exists to close. The status payload is not one shape — `test_status` capitalises
`"Summary"` while `Temp/pipeline_test_status.json` is pretty-printed with lowercase keys and a space
after the colon — so a grep that guesses one shape waits forever on the other. And starting a run
on top of a live one **kills the first**: the framework logs "Playmode tests were aborted because
the player was stopped" and leaves `test_status` stuck on `"running"`, reporting a run that is
already dead. The script normalises before looking, and refuses to start while a run is in flight.

A **new script file is not compiled until it is imported**, and `unity recompile` does not import
it: a brand-new test file silently does not exist, and the suite passes with the old count. After
adding a file, refresh the AssetDatabase (or let the Editor regain focus) and check the count went
up before trusting a green run.

With the Editor closed, batch mode still works (the project gets locked otherwise):

```bash
"/c/Program Files/Unity/Hub/Editor/6000.3.2f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/editmode.log
```

Use `-testPlatform PlayMode` for PlayMode tests.

Batch mode in a worktree: run Unity outside the shell sandbox (`packages.unity.com` times out for ~5 min, then Unity goes on offline). With a `Library/` copied from another checkout, `-executeMethod` loads every `Atlas.Core` asset as null until one launch runs `AssetDatabase.ImportAsset("Assets/_Atlas/Scripts", ImportRecursive | ForceUpdate)`.
