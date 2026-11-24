# ProjectAtIas

Unity 6000.3.2f1, URP, new Input System only (code reads `Keyboard.current` / `Gamepad.current`), uGUI + TextMeshPro, Gemini for NPC/Navigator text.

## Current plan: Mesopotamia level flow

The full spec lives in [Docs/HANDOFF_MESOPOTAMIA.md](Docs/HANDOFF_MESOPOTAMIA.md) (story, decision tree, node ids, pause menu, battle, historical notes).
**The quest graph is NOT in `MesopotamiaContent.cs`** — that file holds only POI facts and dialogue. The graph is the serialized nodes in `Assets/_Atlas/Levels/Mesopotamia.asset`, mutated idempotently by `MesopotamiaItemSetup.cs` (**Atlas > Mesopotamia > Setup Items**). Never hand-edit the asset.
Design of every level (Mesopotamia, Japan, Greece), same template, PT-BR: [Docs/design/README.md](Docs/design/README.md).
Every agent working on this follows [Docs/WORKFLOW.md](Docs/WORKFLOW.md) and updates [Docs/PROGRESS.md](Docs/PROGRESS.md) at the end of each checkpoint.

Short version of the plan, in order:
1. Pause menu (Esc / Start) with holographic wrist popup and Navigator chat grounded in level progress. **(in progress, branch `feature/pause-menu`)**
2. Quest state driving a tracker, dialogue flags, conditional gates (city gate, Eanna gate).
3. Line puzzles (writing, barley, sky) and the final cone mosaic.
4. Turn-based "memory duel" battle against Gilgamesh **(built: `Atlas.Battle` + `Levels/MesopotamiaBattle.asset`, see PROGRESS checkpoint 7)**, then the ziggurat ending.

## Rules for this repo

- Code, comments, identifiers and commits in English. Player-facing text in Brazilian Portuguese.
- Do not invent historical facts: use `PointOfInterestData.facts` or section 10 of the handoff; otherwise leave `TODO(facts)`.
- The Navigator is Navin in every level. His persona lives only in `Atlas.Core.NavigatorPersona`; do not add persona text to scenes, prefabs or level assets.
- Never commit a Gemini key. It comes from `GEMINI_API_KEY` or `UserSettings/GeminiSettings.json` (git-ignored).
- Prefer prefabs and editor setup menus over hand edits to `.unity` files; describe any scene change in the PR.
- **Do not run `Atlas > Mesopotamia > Build Map` on `Mesopotamia.unity`.** The builder owns a root
  named `Mesopotamia (Gerado)` and deliberately leaves pre-existing objects alone; this scene's
  root is named `Mesopotamia`, so a run adds a second complete map beside the first instead of
  rebuilding — duplicated terrain, NPCs, POIs and props, and the setup menus then wire both
  copies. Anything the level needs in the scene comes from a setup menu (see
  `MesopotamiaMapBuilder.BuildStandaloneNpc` and *Setup Side Quests* for the pattern).
- Anything that must run while paused uses `Time.unscaledDeltaTime` / `WaitForSecondsRealtime`.
- Changing a serialized field's default in code does not update scenes that already have the component; edit the scene object too.
- To freeze the player from a script use `PlayerController.ScriptedControl`, not `enabled = false` (the intro's `EndIntro` event re-enables the component).
- Systems that must stand aside during a boss fight read `Atlas.Core.BattleStatus.InBattle` (pause menu, quest tracker, POI triggers).
- Editor code: use `TryGetComponent`, not `GetComponent<T>() ?? ...` (Unity's fake null breaks `??`).
- Adding a `bool` to a `[Serializable]` class already saved in an asset: existing entries load it as `false`, not as the C# initializer. Name the field so that `false` is what the old data should mean.
- Item ids are `item.<nome>`; the three fragments stay `fragment_a/b/c`. Items are visual only — an id plus an icon, no 3D prop.
- Three kinds of item, told apart by `KeyItem.kind` (`ItemKind`). **Objective** = the three memories (`fragment_a/b/c`), kept for good in `QuestState.items`, top-centre HUD, spent by the duel as `Lembrar`. **Mission** = material in `QuestState.CarriedItem`: one at a time, granted when its mission starts, taken back by `removesItems` when it ends, bottom-right HUD. **Consumable** = kept, spent in the duel. `GrantItem` refuses a second mission item and raises `CarryRefused`; the NPC answers in fiction, never a popup. There are no trophies — a decision is recorded in a flag, not in an item you keep.
- The duel has no door: `battle.requiredNodes` is empty. Doing the lines is rewarded, not required — each line is one more `Lembrar`, one consumable and one decision flag. Keep `grantTestRewards` **off** in the scene: it hands the player everything for free, which switches that reward off entirely.
- **A speaking NPC is a coloured NPC, and nothing else is.** Colour carries exactly one meaning: this person has dialogue. The map's crowd is dressed from the same palette as the quest NPCs, which made finding someone to talk to a matter of pressing E on everyone. **Atlas > Mesopotamia > Color Speaking NPCs** enforces the rule — a deliberate robe per speaker (the Guide stays blue; the two guards share ochre, which reads as a uniform), `Robe Plain` for everyone mute. An NPC is identified by the `Animator` of its animated model, never by its `CapsuleCollider`: this map's 560 date palms and 24 pots have one.
- **An NPC whose dialogue reaches a quest node needs a `QuestNpcTrigger`**, and the builder's `Npc()` only adds `NpcDialogue`. Without the trigger the choice is reported and nobody is listening, so the node is reached into nothing and it fails silently — no error, no log. *Rewire Quest NPCs* now adds the missing ones; this is how the Gate Guard (`city_gate`) and the Boatman (`access_quest`) were both dead, which locked `hub` and made every line impossible to start.
- Anything the player presses E on is an `InteractableTarget`: `NpcDialogue` for a person, `PropInteractable` for a brazier, a sluice, a pile of bricks. The target carries a `DialogueAsset` and relays the chosen `DialogueChoice`; it never reads quest state, because `Atlas.Exploration` does not reference `Atlas.Core`. `QuestNpcTrigger` (Atlas.Navigator) is where the opaque strings become flags, items and nodes.
- Every HUD surface goes through `Atlas.UI.HoloStyle` — colour, alphas, `Box`/`Border`/`Label`/`Ghost`, the cached textures. Do not hand-roll a second look. Canvas sorting: bubble 10, HUDs 20, dialogue 50, **modal gameplay surface (battle, puzzle) 60**, pause 100.
- Two surfaces, and they are not interchangeable. `HoloStyle.Panel` has a frame and belongs to the pause menu, a wrist device the player opens and closes. `HoloStyle.Holo` has **no border** and belongs to anything that stays on screen while playing: a glass wash that dissolves towards the centre, one 2 px accent tick on the screen edge, faint scrolling scanlines, a chromatic `Ghost` behind the text (same string, **no `<color>` tags**, or the ghost renders opaque on top), and `HoloGlitch` for the distortion.
- **No HUD scales.** A panel that pulses reads as a broken interface. Appearing, disappearing, fading and sliding are the feedback; `HoloGlitch.Fire()` is how a change announces itself. The one exception is the carried item's burn clock, because a timer running out informs rather than decorates.
- There is no permanent memory display: `MemoryToast` shows one memory as it is earned and then goes away. The full set lives in the pause menu's Itens tab and in the duel HUD.
- A line is a route WITH a puzzle at the end of it: the NPC states a need, the thing you need is somewhere else, the walk between them is the content, and what happens on arrival is a real puzzle. The tool comes from the place that has it, never from the contact node — a tool that appears when you say hello leaves the line with nothing in it. Each line is `contact → investigate → puzzle → decision → complete`.
- Puzzle rules live in `Atlas.Core.Puzzles` (EditMode-testable, like `BattleModel`); the scene side lives in `Atlas.Puzzles`. A puzzle **never** has a fail state — solving it is how a node is reached, so one that could lock would make a quest node unreachable. Wrong answers escalate help instead.
- A puzzle opened from a dialogue choice MUST open on `ConversationEnded`, never on `ChoiceMade`: `PlayerDialogueInteractor.Choose` reports the choice first and *then* ends the dialogue, which calls `SetDialogueActive(false)` and would stomp the freeze.
- `DialogueChoice.requiresItems` hides an option the player cannot act on; `DialogueSession.Choose(index)` indexes `VisibleChoices()`, so a hidden option can never be picked. **Every node needs at least one unconditional exit**, or the player is stranded with no option at all.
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
| `Atlas.Puzzles` | `Assets/_Atlas/Scripts/Puzzles` | line puzzles, scene side (rules are `Atlas.Core.Puzzles`). A leaf: nothing references it |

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
