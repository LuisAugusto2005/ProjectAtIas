# ProjectAtIas

Unity 6000.3.2f1, URP, new Input System only (code reads `Keyboard.current` / `Gamepad.current`), uGUI + TextMeshPro, Gemini for NPC/Navigator text.

## Current plan: Mesopotamia level flow

The full spec lives in [Docs/HANDOFF_MESOPOTAMIA.md](Docs/HANDOFF_MESOPOTAMIA.md) (story, decision tree, node ids, pause menu, battle, historical notes).
Design of every level (Mesopotamia, Japan, Greece), same template, PT-BR: [Docs/design/README.md](Docs/design/README.md).
Every agent working on this follows [Docs/WORKFLOW.md](Docs/WORKFLOW.md) and updates [Docs/PROGRESS.md](Docs/PROGRESS.md) at the end of each checkpoint.

Short version of the plan, in order:
1. Pause menu (Esc / Start) with holographic wrist popup and Navigator chat grounded in level progress. **(built)**
2. Quest state driving a tracker, dialogue flags, conditional gates (city gate, Eanna gate). **(built on `feature/mesopotamia_narrative`, spec `Docs/MESOPOTAMIA_NARRATIVE_SPEC.md`)**
3. Line puzzles (writing, barley, sky) and the final cone mosaic. **(built: routes + the receipt, shaduf and mosaic minigames)**
4. Turn-based "memory duel" battle against Gilgamesh **(built: `Atlas.Battle` + `Levels/MesopotamiaBattle.asset`, see PROGRESS checkpoint 7)**, then the ziggurat ending **(built: Gilgamesh and the Boatman on the ziggurat top, exit portal)**.

## Brazil level

Built on `feat-merge` with the same systems; the map and build menus are in [Docs/BRAZIL.md](Docs/BRAZIL.md), the
quest tree in [Docs/design/BRAZIL.md](Docs/design/BRAZIL.md) and the implementation contract in
[Docs/BRAZIL_NARRATIVE_SPEC.md](Docs/BRAZIL_NARRATIVE_SPEC.md). Three lines (Terra, Água, Fogo), four minigames,
four decisions, the Tupã duel.
**Brazil has no locked door — not even the crater.** Uruk's Eanna rule does not apply here: the ramp runs to the
floor from the first minute, `battle` requires nothing but `start` (which is what arms the arena), and anyone may
go down and try Tupã with empty hands. What finishing the quests buys is the advantage *inside* the fight — each
fragment is one "Lembrar", each decision is that memory's bonus or counter-blow, the side quests are "Itens", and
each teaching node reached is one more question. The last mission of the level, "Enfrentar Tupã", is **withheld,
never locked**: `showWhenNodes` holds it out of the tracker until the three `line_*.complete`. A `QuestGate`
appearing in Brazil.unity means the gate came back, and `BrazilSceneWiringTests` fails for it. Content has one source, `Editor/Brazil/BrazilNarrative.*.cs` (**Atlas > Brazil >
Update All Content**, **Check Content**); `Brazil.unity` is regenerated whole by **Build Brazil Scene**, which ends
by calling `BrazilNarrativeSetup.Setup()`. The Uruk rules apply unchanged, including `farewell` and `NpcAside`.
**Tupã is the AI that took the name people give the thunder, never a Tupi creator god** — the framing in
`Docs/BRAZIL.md` is binding on every line.

## Japan level

Built on `feature/japan_narrative` with the same systems; contract in [Docs/JAPAN_NARRATIVE_SPEC.md](Docs/JAPAN_NARRATIVE_SPEC.md), facts in [Docs/JAPAN_FACTCHECK.md](Docs/JAPAN_FACTCHECK.md). Content has one source, `Editor/Japan/JapanNarrative.*.cs` (**Atlas > Japan > Update All Content**, **Check Content**). `Japan.unity` is regenerated whole by **Build Japan Scene**, which ends by calling `JapanNarrativeSetup.Setup()`: narrative wiring lives there, never in hand edits. Dialogue authoring helpers (`Talk`, `C`, `Info`, `Bye`) are shared in `Editor/Content/DialogueAuthoring.cs`; the Uruk rules above (state matrix, option order, mission items, echoes) apply to Japan unchanged, except that the sakaki scene and the duel need all three objects (user decision).

## Greece level

Built on `feat/greece_narrative` (cut from `feature/japan_narrative`) with the same systems; contract in
[Docs/GREECE_NARRATIVE_SPEC.md](Docs/GREECE_NARRATIVE_SPEC.md), facts in [Docs/GREECE_FACTCHECK.md](Docs/GREECE_FACTCHECK.md).
Content has one source, `Editor/Greece/GreeceNarrative.*.cs` (**Atlas > Greece > Update All Content**, **Check Content**).
`Greece.unity` is regenerated whole by **Build Greece Scene**, which ends by calling `GreeceSceneBuilder.NarrativeSetup.Setup()`
(nested in the builder so it reads the map's layout constants): narrative wiring lives there, never in hand edits. Same
rule as Japan: the stair opens for one branch, the crown (final puzzle and duel) needs all three. New shared pieces:
`MinigameKind.Match` (`MatchPuzzle`, `MatchBoard`) and `MemoryBonus.Guard` (an ally absorbs the next boss hit).

## Story flow: title, intro, ending

The game opens on a title state over the globe (`TitleMenu` in SampleScene), the first run goes to `AtlasIntro.unity`
(the Núcleo de Imersão: a cutscene, no player, ending on the globe's regions), and once all four regions are done the
globe hands over to `AtlasEnding.unity` (a camera tour of the museum, then credits, then back to the title). Both are
played by `Atlas.UI.CutsceneDirector` (role `Intro` / `Ending`; what appears in a shot is a cue grown in by
`Materialize`) and regenerated whole by **Atlas > Story > Build Intro Scene / Build Ending Scene**; their lines live
only in `Editor/Story/StoryContent.cs`, the credits in `Atlas.Core.AtlasCredits`. The intro is recorded as done when
its director finishes or is skipped. Saved progress is `Atlas.Core.AtlasProgress`
(PlayerPrefs): a scene counts as completed when it reaches the node `ending` (`LevelSession`), and **a completed region
cannot be entered again** (`RegionHotspot.CanEnter`). PlayerPrefs outlive Play mode in the Editor: use
**Atlas > Progress** to reset, skip the intro or complete regions for testing.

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
- **Reach is measured to a target's colliders, not its pivot** (`PlayerDialogueInteractor.DistanceTo` / `HasLineOfSight`). A fixture's interaction box must wrap the visible mesh (`JapanNarrativeSetup.Fixture(..., encloses:)`): the harbour lantern's box sat inside a 4 m stone lantern and the line could not be finished. `LevelPlaythroughTests.EveryInteractable_CanBeReachedOnFoot` fails if any E is out of reach.
- **Every quest step past a side quest's first needs `objectiveText`**: the tracker and the trail show nothing without it. `LevelPlaythroughTests` plays both levels in every combination of decisions and fails on a dead end, an unreached node or a step the trail cannot point at. When you change content, run it.
- The quest trail (`Atlas.UI.QuestTrail`, V / D-pad up) walks a NavMesh baked by `QuestTrailSetup.AddTo` (called by both levels' setup menus). The bake ignores `QuestGate` blockers and the duel's `fightBlockers`, and uses a 0.25 m agent, thinner than the player, so every gap the player slides through stays connected. Re-run the setup after moving anything walkable.
- With the Editor minimized or in the background, Play mode does not tick and `unity command capture_game_view` returns a stale frame. Bring the window to the front before capturing.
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
- **The fragment strip is hidden until the player owns a fragment** (`FragmentHud`): three empty slots from the first minute are a scoreboard reading zero. From the first piece on it stays, and the empty slots then say what is left — which Navin announced anyway.
- **No HUD scales.** A panel that pulses or grows reads as a broken interface. Appearing, disappearing, fading and sliding are the feedback; `HoloGlitch.Fire()` is how a change announces itself. The one exception is the carried item's burn clock, because a timer running out informs rather than decorates.
- A minigame can live on a **person** — or on any prop with a state matrix: `MinigameStation.ownsTarget = false` (or it would switch the NPC's dialogue off whenever the node is not reachable, muting them before and after the line) plus `opensOnChoice`, matched against the `opensPuzzle` the choice carries. The Escriba opens line A's receipt that way — he dictates and the player presses — instead of the player having to find a second object beside his desk. The shaduf does the same for line B, for the same reason: it has lines before and after. Only a prop that exists purely for its puzzle (the cone mosaic) keeps `ownsTarget = true` and needs no choice id.
- Every HUD surface goes through `Atlas.UI.HoloStyle` — colour, alphas, `Box`/`Border`/`Label`/`Panel`, the cached scanline texture. Do not hand-roll a second look. Canvas sorting: bubble 10, HUDs 20, dialogue 50, minigame 60, pause 100.
- A line's puzzle is a route, not a minigame (the minigames are the receipt in line A, the shaduf in line B and the final cone mosaic): the NPC states a need, the thing you need is somewhere else, and the walk between them is the content. The tool comes from the place that has it, never from the contact node — a tool that appears when you say hello leaves the line with nothing in it.
- Line B is the shaduf, and the route is short on purpose. It used to be three `SluiceGate`s worked in the order the water allowed, eighty metres apart, with the bucket 265 m away in the reed village: half a kilometre of walking before the puzzle started, and nobody ever played it. Now the bucket sits at the east-gate post, the Agricultor and the shaduf are ~18 m on, and the puzzle is `MinigameKind.Balance` on the shaduf itself — hold left / right to keep the beam level while the water climbs. `Atlas.Core.WaterBalancePuzzle` has the rules; leaving the band spills what was banked and costs time, never the quest. `partilha` is still about the reed village, which is downstream and still dry.
- **A talk with nothing to decide is not a talk.** When every option the player would see is a goodbye
  — or there is none — a box is a dead end: they read the line and no choice moves anything, so the only
  way out is Esc. `NpcAside` (on every person the content owns, added by *Setup Content In Scene*) asks
  `DialogueSession.TryReadOneWayLine` on every node and flag; while the answer is yes it sets
  `InteractableTarget.Muted`, which takes the E prompt away, and says the line in the bubble when the
  player walks inside its `radius`. **The line lives by distance, not by a clock**: leave the radius and
  `WorldSpeech.StopAside` cuts it off mid-sentence (`SpeechBubble.Say` takes a `holdWhile` predicate for
  this, and a `generation` counter so a new line cuts the old one). A remark is a quest event and has to
  be said, so a remark preempts an aside and an aside never delays one. The same person goes back to
  being a conversation the moment the state gives them something to decide. The reading must stay side
  effect free — calling `Remember` while probing would mark a node heard before the player heard it, and
  the first telling would come out as `againText`. The distance is tracked for **everyone** who has the
  component, not only the one-way people: gating it on "has nothing to decide" left `inside` false for
  anyone with a menu, and his farewell was cut before its first letter.
- **The box does not simply vanish: the person answers.** `DialogueAsset.farewell` is one line per
  person, said over their own head by the same `NpcAside` mouth when a conversation closes — by the
  goodbye option or by Esc, because someone who turns their back was still spoken to. It is per asset
  and not per node (a flat `MesopotamiaContent.Farewells` table, nine people, written by `Apply`), so
  it has to hold in every state and must never name a quest step. It waits a moment before starting
  (`IsDialogueActive` only clears after `ConversationEnded`, and a choice that opens a minigame claims
  the screen a frame later) and is **dropped**, never queued, if the window closes or the player is
  busy: a goodbye arriving after the minigame panel is worse than silence. A remark still wins, because
  a remark is a quest event. The farewell counts as this mouth having spoken, which is what keeps the
  person's own idle line from talking over their own goodbye.
- **Two bubbles, and the look is read off the hierarchy, not off a flag.** `HoloStyle.Panel` and
  `HoloStyle.Holo` are the HUD's two surfaces; speech has its own two. Navin keeps
  `NavigatorBubbleGraphic` (navy gradient, cyan rim, glow, VarelaRound, growing out of his mouth); an
  NPC speaking without a box wears the **dialogue box itself** — `SpeechBubbleGraphic` with
  `DialogueSceneSetup.Ink`, LiberationSans at 26, the box's 22/16 padding, its 34 c/s typing with the
  punctuation pauses (`DialogueTextReveal`, reused) and its side tail. `SpeechBubble` tells them apart
  by which graphic the builder gave it (`BubbleLook`, derived from the `boxBody` reference): a
  serialized flag would outlive a rebuild and lie. The box's numbers live in code because
  `NavigatorBubbleSetup.ResetToCodeDefaults` flattens anything tuned in the Inspector. The NPC bubble
  of a level is built only by that level's **Setup Systems**, never by *Rebuild Speech Bubble*, which
  is Navin's. The box's side tail sits at 38% of the panel's height, so the NPC bubble hangs that far
  below the head to make the tail land on the face instead of in the air above it.
- **Every option list has the same shape: progress on top, information in the middle, the way out at the bottom.** The player learns where to look once. `MesopotamiaContent.Talk.Node` sorts them, from the kind the authoring helper records — `C(...)` is progress, `Info(...)` is information, `Bye(...)` is the way out — so write them in whatever order reads best and let the sort place them. The sort is stable, which is what keeps a decision node in its written order ("a verdade" before "o que o rei mandou"). The exit cannot be read off `nextNode == -1` alone, because an option that ends the talk is not always a goodbye (`C("Eu levo.", null, grants: item.water_jar)` ends it too) — but `nextNode == -1` **plus no effect at all** is exactly a goodbye, which is `DialogueChoice.IsWayOut`: one definition, read by the sort, by the order test and by `NpcAside`. `MesopotamiaContentCheck` and `DialogueChoiceOrderTests` fail if anything slips past.
- **Three main quests, and the first one ends with a door in your face.** `discovery` ("Descubra o que está acontecendo em Uruk") is one step, the node `gilgamesh.porter`: the player walks the processional way to the king's house and, in the forecourt, the Eanna gate comes down (`gilgamesh.door`, triggered by the `uruk_eanna` POI) while the **Porteiro do Eanna** explains that nobody enters who knows nothing of Uruk. `knowledge` ("Adquirir conhecimento") is the three lines, and none of them exists before that refusal — every `line_*.contact` requires `gilgamesh.porter`. `duel` ("Enfrentar Gilgamesh") is the Eanna, the mosaic, the fight and the ending. The city gate and the market are in none of them: both are places, not steps, and `hub` has no `objectiveText`.
- **The city is open; the king's house is not.** The city gates stand open from the first minute (the Guarda do Portão's question buys his respect, not the doorway) and the three ways of learning are open in any order. The Eanna is the one locked door, and it opens for **one** fragment, not three, so the duel is reachable after any single line. The conditions are ANDed and there is no "any of", so "holds any fragment" is written as three options, each also requiring NOT the fragments above it: exactly one is ever visible. The Porteiro answers to what the player knows — openers for three, for each pair and for each single fragment, in that order, first match wins. `MesopotamiaSceneWiringTests.TheCityIsOpen_AndTheMarketDoesNotWaitForTheGuard`, `TheEanna_OpensForOneFragment` and `TheEannaGate_StandsOpenUntilThePlayerWalksUpToIt` fail if any of it goes back.
- **A quest can exist and still be nobody's business yet.** `QuestDefinition.showWhenNodes` holds a merely *available* quest out of the tracker, the pause log and Navin's "what now" until those nodes are reached; a quest already **active** is always listed, because hiding the quest the player is in is a lie. It exists for `duel`, which waits for the three `line_*.complete` — or for the player to be inside the house, which the AND-only node list cannot say on its own. Empty = no restriction, which is how every quest saved before the field loads. One rule, three readers: `QuestProgress.Tracker`, `PauseMenuController.BuildQuests` and `ProgressSummary.ActiveObjectives`, all through `QuestProgress.IsListed`.
- **People can talk without being asked.** `NpcRemark` on the NPC plus one `WorldSpeech` in the scene (one re-aimed `SpeechBubble` for everybody, `SpeechBubble.SetSpeaker`) let an NPC speak in Navin's kind of bubble when a node is reached — no E, no pause, no menu. A remark may reach a node when it ends, which is how the Porteiro's speech closes the first quest. Navin gives way while the world is talking (`NavigatorBrain.WorldTalking`), one-way so neither can block the other; content lives in `MesopotamiaContent.Remarks`, never in the scene. A remark fires on the event only, never on a node already reached when the scene loaded.
- **Nobody reaches a node by being greeted.** Progress comes from a choice (`QuestNpcTrigger.ApplyChoice`) or from a remark; `MesopotamiaPuzzleSetup.StripStrangers` empties `reachesNodes` on anyone the content tables do not own, because a leftover demo NPC in the market was once opening the city gate by saying hello.
- A dialogue choice can be hidden by three conditions, all ANDed: `requiresItems` (the player holds them), `requiresFlags` (`"x"` = true, `"x=false"` = recorded false, `"!x"` = not true, i.e. absent or false) and `requiresNodes` (`"id"` = reached, `"!id"` = not reached). A hidden option is never pickable: `DialogueSession.Choose(index)` indexes `VisibleChoices()`. Use `requiresNodes` for progress and flags only for decisions. **Every node needs at least one unconditional exit**, or the player is stranded with no option at all.
- **An interaction box is not a wall.** A `Fixture`-style box is a non-trigger collider, so the NavMesh bake sees
  it. Brazil once put a solid 3.4 m box in the crater's 4 m ramp (the voice of a crystal gate that has since been
  removed): it sealed the ramp, the crater floor became an island, and the mound and the boss were unreachable on
  foot. Tuck such a box against a wall and leave the corridor clear;
  `LevelPlaythroughTests.EveryInteractable_CanBeReachedOnFoot` is what catches it.
- **A setup menu's `FindObjectsByType` and `GameObject.Find` span EVERY loaded scene**, and a test run leaves other
  levels open. An unscoped "strip the strangers" pass in Brazil's setup emptied **Japan's** `reachesNodes` in memory
  while Japan.unity on disk stayed fine. Filter every such search by `gameObject.scene` (see
  `BrazilNarrativeSetup.Mine`). The same trap applies to `QuestTrailSetup`, which names the mesh after the builder's
  root when the scene has no name yet: a level missing from that list silently gets `Scene_NavMesh.asset`.
- **An opener whose node has nothing but a goodbye shadows the menu for good.** A prop's "you are not ready yet"
  state must still carry the menu (`TipitiMenu()`), or the state that matches it hides the progress option
  permanently: the tipiti's farinha could never be started and Line A was a dead end. Every state of a thing reuses
  one menu, exactly as a person's does.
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
| `Atlas.Audio` | `Assets/_Atlas/Scripts/Audio` | `MusicDirector`: plays `Resources/MusicLibrary.asset` (data and choice logic in `Atlas.Core`, see Docs/MUSIC.md) |

## The test suite

Deliberately small: ~50 game tests plus the Gemini client's own. The rule is that a test earns its
place by catching a failure that actually happens, not by covering a line.
`MesopotamiaSceneWiringTests` is the one to keep whole — it exists because a dialogue once reached a
node that did not exist, in silence, and the level simply never opened. Everything else is a handful
of cases per system. If you are tempted to add a case, ask what breaks without it.

## Running tests from the command line

With the Editor **open**, the Unity CLI drives it directly and is much faster (it needs `.mcp.json`'s
server only for agents; the CLI itself works on its own):

```bash
unity command recompile                           # compile errors, in seconds (poll recompile_status)
unity command run_tests --mode EditMode           # EditMode in place
unity command run_tests --mode PlayMode --async_tests true   # then poll: unity command test_status
unity command menu --path "Atlas/..." --timeout 180          # 30 s default is too short for reimports
```

`unity command eval` gives up after 5 s on the main thread (the work goes on, the reply is an error): queue anything
long with `EditorApplication.delayCall += ...` and read `unity command console` for its end. `capture_game_view
--save_path` is relative to `Assets/`, so a capture lands inside the project: write to `Logs/` from an `eval` instead.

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

A **new script file is not compiled until it is imported**, and `unity command recompile` does not import
it: a brand-new test file silently does not exist, and the suite passes with the old count. After
adding a file, refresh the AssetDatabase (or let the Editor regain focus) and check the count went
up before trusting a green run.

With the Editor closed, batch mode still works (the project gets locked otherwise):

```bash
"/c/Program Files/Unity/Hub/Editor/6000.3.2f1/Editor/Unity.exe" -batchmode -projectPath . -runTests -testPlatform EditMode -testResults Logs/editmode.xml -logFile Logs/editmode.log
```

Use `-testPlatform PlayMode` for PlayMode tests.

Batch mode in a worktree: run Unity outside the shell sandbox (`packages.unity.com` times out for ~5 min, then Unity goes on offline). With a `Library/` copied from another checkout, `-executeMethod` loads every `Atlas.Core` asset as null until one launch runs `AssetDatabase.ImportAsset("Assets/_Atlas/Scripts", ImportRecursive | ForceUpdate)`.
