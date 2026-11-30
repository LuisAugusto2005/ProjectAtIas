# Handoff: Mesopotamia level flow, quest system and pause menu with Navigator chat

> Design docs for all levels (same template, PT-BR, with GDD images): `Docs/design/README.md`. Japan and Greece follow the same flow, node pattern and systems.

This document gives a coding agent the full context needed to implement the Mesopotamia (Uruk) level flow and a reusable pause menu with a Navigator chatbot in **ProjectAtIas** (Unity). It was produced from a read of the repository on 2026-11-03 and from design decisions agreed with the team.

**Ground rules for the agent**

- Treat every statement about existing code below as a hint, not a guarantee. Re-read the referenced files before changing them. If something here disagrees with the code, the code wins; tell the user.
- Work in small checkpoints (see section 9). After each checkpoint: compile, run EditMode/PlayMode tests, and summarize what changed.
- Do not commit, push, merge branches or edit scenes in ways that are hard to undo without asking the user first. Scene (`.unity`) edits are hard to review; prefer prefabs plus a small, clearly described scene change.
- All code, comments, identifiers and commit messages in English. **In-game player-facing text stays in Brazilian Portuguese.**
- Do not invent historical facts. Player-facing facts must come from the `facts` fields of the POI assets or from section 10. If a fact is needed and missing, leave a `TODO(facts)` and report it.

---

## 1. Project snapshot

| Item | Value |
|---|---|
| Unity | 6000.3.2f1 |
| Render pipeline | URP 17.3.0 |
| Input | Input System 1.17.0, `activeInputHandler: 1` (new Input System only; code reads `Keyboard.current` / `Gamepad.current` directly, no `.inputactions` asset in use) |
| UI | uGUI 2.0.0 + TextMeshPro |
| Tests | Unity Test Framework 1.6.0 |
| Level select scene | `Assets/Scenes/SampleScene.unity` (planet with `RegionHotspot`s whose `sceneToLoad` values are `Mesopotamia`, `New Scene`, `POIScene`) |
| Mesopotamia scene | `Assets/_Atlas/CulturalScenes/Mesopotamia.unity` |
| Build settings | SampleScene, New Scene, POIScene, Mesopotamia (all enabled) |

### Branches (important)

- `main` at `fd0da43 Feat: MESOPOTAMIA Alpha`. The Navigator uses **Ollama** (`OllamaService`, `llama3.2:1b`, localhost).
- `npc_dialogue` (currently checked out locally) merged `main` and adds **Gemini** (`Assets/_Atlas/Scripts/Gemini/`, commit `365bb3b`) plus camera changes. The Navigator there calls `GeminiService.EnsureInstance().Chat(...)`.
- **Ask the user which branch to build on before starting.** This spec assumes the Gemini stack from `npc_dialogue`, because `GeminiService.Chat` already supports conversation history.

### Assemblies

| asmdef | References |
|---|---|
| `Atlas.Exploration` (`Scripts/Player`) | Unity.InputSystem, Unity.ugui, Unity.TextMeshPro |
| `Atlas.Gemini` (`Scripts/Gemini`) | none |
| `Atlas.Navigator` (`Scripts/Navigator`) | Atlas.Gemini, Atlas.Exploration, TMP, ugui |
| Tests | `Atlas.Dialogue.EditModeTests`, `Atlas.Dialogue.PlayModeTests`, `Atlas.Gemini.EditModeTests`, `Atlas.Gemini.PlayModeTests` |

Scripts under `Scripts/Environment` and `Scripts/Menu` appear to have no asmdef (Assembly-CSharp). Verify before adding references.

### Existing code you will touch or reuse

| File | What it does | Notes for this work |
|---|---|---|
| `Scripts/Player/Exploration/PlayerController.cs` | Movement via WASD/gamepad read in `Update`; `SetDialogueActive(bool)` zeroes input | Must be blocked while paused (typing in chat would move the player) |
| `Scripts/Player/Exploration/Thirdpersoncameracontroller.cs` | Orbit camera; `toggleCursorKey = Key.Escape` toggles cursor lock; `SetDialogueActive(bool)`; zoom uses `Time.unscaledDeltaTime` | **Esc conflict**: Esc must open the pause menu instead. Disable orbit while paused |
| `Scripts/Player/Dialogue/PlayerDialogueInteractor.cs` | E / gamepad West starts NPC talk; **Esc / gamepad East closes dialogue** | Input priority rule needed (section 6.4) |
| `Scripts/Player/Dialogue/DialogueAsset.cs` | `DialogueAsset { speakerName, DialogueNode[] nodes }`, `DialogueNode { text, DialogueChoice[] choices }`, `DialogueChoice { text, nextNode }` (-1 ends) with `IsValid` | No flags/conditions/events yet (section 7.3) |
| `Scripts/Player/Dialogue/DialogueSession.cs` | `Begin(asset)`, `Choose(index)`, `Close()`, `CurrentNode` | Covered by `DialogueSessionTests` |
| `Scripts/Player/Dialogue/NpcDialogue.cs` | Component with `dialogue` asset, `BeginConversation/EndConversation`, `CanTalk` | |
| `Scripts/Navigator/NavigatorBrain.cs` | Singleton; POI enter → LLM line in speech bubble, fallback text, cache, `maxChars` | Prompt = `Atlas.Core.NavigatorPersona.Prompt` (Navin, same in every level) + `NarrationRules` |
| `Scripts/Navigator/PointOfInterestData.cs` | SO: `id`, `displayName`, `facts` (verified facts), `fallbackText`, `onlyOnce` | Source of truth for facts |
| `Scripts/Navigator/PointOfInterestTrigger.cs`, `NavigatorFollower.cs`, `SpeechBubble.cs` | Trigger, follow, bubble (`ShowThinking`, `Say`, `Hide`) | `SpeechBubble` uses `WaitForSeconds`, so it freezes at `timeScale = 0` (acceptable) |
| `Scripts/Gemini/GeminiService.cs` | DontDestroyOnLoad singleton; `Chat(system, user, GeminiMessage[] history, Action<string> onDone)`; returns null on missing key/error; `IsConfigured` | Default model `gemini-3.5-flash-lite`; `maxOutputTokens 512`, `temperature 0.6`, timeout 20 s |
| `Scripts/Gemini/GeminiSettings.cs` | Key from `GEMINI_API_KEY` env var or `UserSettings/GeminiSettings.json` (editor) / `persistentDataPath/gemini-settings.json` (player) | Never hardcode or commit a key |
| `Scripts/Gemini/GeminiProtocol.cs` | `GeminiMessage(role, text)` with roles `user` / `model` | |
| `Scripts/Environment/BossArena.cs` | Trigger that raises gates, enables blockers, fires `onFightStarted`; `Clear()`, `ResetArena()`; `armed = false` in scene | Battle will be turn-based UI; `onFightStarted` should open it |
| `Scripts/Menu/RegionSelector.cs`, `RegionHotspot.cs` | Level select state machine; `EnterRegion()` → `SceneManager.LoadScene(sceneToLoad)` | Exit-to-level-select must load `SampleScene` (make it configurable) |

---

## 2. Mesopotamia scene map

Approximate world X/Z (sum of local positions, rotation and scale ignored; north = +Z). Root object `Mesopotamia` groups the city.

| Zone | Key objects | Dialogue NPC (asset) | POI assets (`Environment/Mesopotamia/POI`) | Approx X/Z |
|---|---|---|---|---|
| Arrival | `InitPlataform`, `Desert_Gate`, `_CharacterCubeGuy`, `Navig` prefab | Navigator | none | 0, 0 |
| Harbor | `Porto`: 4 `Cais`, 10 `Barco de Junco`, 8 `Quffa`, pots, crates, barrels | `Barqueiro` (`Boatman`) | `uruk_harbor` | 20, -24 |
| City gate | `Muralha de Uruk`: 61 walls, 19 towers, 3 `Portão` (E 110,144 / N -12,254 / W -144,136) | `Guarda do Portão` (`Gate Guard`) | `uruk_walls` | -6, 16 |
| Market | `Mercado/Well`, `Guide NPC` (old guide, speaker "Guia") | none placed; **`Merchant.asset` exists but has no NPC in the scene** | `mesopotamia_market` | -10, 32 |
| Brickworks | `Olaria (tijolos secando)/Tijolos` | none | none | -44, 6 |
| Date palms | `Tamareiras` (560) | none | `mesopotamia_date_palms` | POI 66, 10 |
| Neighborhoods | `Bairros/Casas de Tijolo` (15 blocks), 47 `Morador` (animated, no dialogue) | none | `mesopotamia_houses` | -8, 62 |
| East (Line A) | `Casa das Tábuas`: scribe desk, pot, crate; `Canal da Cidade`, `Pontes` (6) | `Escriba` (`Scribe`) — the `Aprendiz de Escriba` was removed on 2026-11-25 | `mesopotamia_writing`, `uruk_canals` | 47, 95 |
| Northeast (Line B) | `Campos de Cevada` (24 fields), `Shaduf`, `Canal de Irrigação` | `Agricultor` (`Farmer`) | `mesopotamia_irrigation` | 131, 164 |
| West (Line C) | `Aldeia de Junco` (`Mudhif`, hut, boat); `Distrito de Anu`: terrace, stairs, `Templo Branco`, invisible ramp | `Sacerdote de Anu` (`Priest of Anu`, on the terrace) | `mesopotamia_reed_house`, `uruk_white_temple`, `mesopotamia_euphrates` (river at -160,139) | -95, 26 to 150 |
| Eanna | courtyard floor, colonnades, 20 pillar colliders, 6 braziers, `Mosaico de Cones`, walls and gate | `Sacerdotisa` (`Priestess`), `Porteiro do Eanna` (`Temple Guard`) | `uruk_eanna`, `uruk_ziggurat` | -8, 110 |
| Arena | `Arena do Chefe` (`BossArena`, `armed: 0`), `Portão da Arena`, `Barreiras da Luta`, `Ponto do Chefe` (-8,148), `Ponto do Jogador` (-8,116) | none | none | -8, 136 |
| Ziggurat | body, glazed band, stairs, ramps, **`Santuário e Portal`** on top | none | none | -8, 184 |

Also present: `Dialogue UI` (Speech Bubble, Responses, Close, Talk Prompt), `Dialogue Event System`, `Mesopotamia - Visual` (brazier fire, dust, roof smoke, sand wind, birds, post-processing). Unused POI assets in folder: `mesopotamia_ziggurat`.

---

## 3. Decision tree (level flow)

Converging graph: three parallel lines in any order, joined at the Eanna gate. Decisions set flags that change battle difficulty and some lines, never the ending. Exploration outside the walls is optional.

```mermaid
flowchart TD
  S([start]) --> N1[Navigator intro + main objective] --> G1{city_gate: Gate Guard question}
  N1 -.->|optional| EXO
  subgraph EXO [explore.*: optional, outside walls]
    O1[harbor] --- O2[walls] --- O3[brickworks] --- O4[date_palms]
  end
  EXO -.->|gives the answer| G1
  G1 -->|correct| H((hub: market, quest tracker on))
  G1 -->|wrong / unknown| Q0[access_quest: Boatman] --> G1
  H --> A1 & B1 & C1
  subgraph LA [line_a: writing, east]
    A1[contact Scribe] --> A2[investigate POIs] --> A3[puzzle] --> A4{decision} --> A5[/fragment_a/]
  end
  subgraph LB [line_b: barley, northeast]
    B1[contact Farmer] --> B2[investigate POIs] --> B3[puzzle] --> B4{decision} --> B5[/fragment_b/]
  end
  subgraph LC [line_c: sky, west]
    C1[contact Priest of Anu] --> C2[investigate POIs] --> C3[puzzle] --> C4{decision} --> C5[/fragment_c/]
  end
  H -.-> SQ[side quests: residents, brickworks, merchant, apprentice]
  A5 & B5 & C5 --> G2{eanna_gate: 3 fragments?}
  G2 -->|missing| H
  G2 -->|yes| E1[courtyard: Priestess] --> P4[final_puzzle: cone mosaic] --> AR{BossArena locks} --> BT[[battle: turn-based]]
  SQ -.->|items| BT
  BT -->|lose: ResetArena| E1
  BT -->|win: Clear| Z[ziggurat ramp opens] --> END([ending: portal on top, back to level select])
  PAUSE[[pause menu: available from every node]]
```

### Node ids (use these as `QuestNode.id`)

> Updated 2026-11-23: the final list is `Docs/MESOPOTAMIA_NARRATIVE_SPEC.md` section 3, which wins over this file. The node data is written by `Editor/Mesopotamia/MesopotamiaContent.cs` (**Atlas > Mesopotamia > Update All Content**).

`start`, `explore.harbor`, `explore.walls`, `explore.brickworks`, `explore.date_palms`, `city_gate`, `access_quest`, `hub`, `line_a.contact`, `line_a.clay`, `line_a.puzzle`, `line_a.complete`, `line_b.contact`, `line_b.water`, `line_b.complete`, `line_c.contact`, `line_c.lit`, `line_c.complete`, `side.apprentice`, `side.brickworks`, `side.residents`, `side.merchant`, `eanna_gate`, `courtyard`, `final_puzzle`, `battle`, `ending`.

Each line is a route: contact (talk to the NPC), the route node (bring the thing from where it is), the line's minigame only in line A, then the decision choice reaches `.complete`. The decision is hidden until the route node is reached (`requiresNodes`), and every dialogue node keeps one unconditional exit.

---

## 4. Story script ("A Tábua de Lápis-Lazúli")

Setting: Uruk, southern Mesopotamia, around 2700 BC (approximate; see section 10). The city AI took the form of **Gilgamesh**. As in the epic, he lost his friend Enkidu and fears death, so he froze the city so nothing changes or dies: canals stopped, clay tablets are fading, the White Temple went dark. The player recovers the 3 pieces of the **lapis lazuli tablet** on which the city's story is written (the epic's prologue mentions such a tablet). Gilgamesh is defeated by the idea that his immortality is the city, its writing and its people, not by force. Low combat, high learning and cultural diversity.

Navigator persona: **Navin**, the player's guide in every level (decided 2026-11-09). The persona is written once, in `Atlas.Core.NavigatorPersona`.

| Node | What happens | Player learns | Gives |
|---|---|---|---|
| start | Navin's fixed intro (`navigatorLine`): Uruk around 2700 BC, the city AI took Gilgamesh's form, lost Enkidu, fears death, froze the city; says the city's story is on a lapis lazuli tablet he cannot read, and points north to the king's house | where and when | objective |
| gilgamesh.door / gilgamesh.porter | Walking into the Eanna forecourt brings the gate down and the Porteiro refuses the player for knowing nothing of Uruk, naming the three places to learn. His free speech (`NpcRemark` + `WorldSpeech`) closes the first quest | the king's house, and that knowing the city is the price of entry | the three lines open |
| explore.* (optional) | Harbor: reed boats sealed with bitumen. Walls: sun-dried mud brick; tradition says Gilgamesh built them. Brickworks (Olaria): sun-dried bricks. Date palms: everyday food | materials of a city with little stone or timber | gate answer |
| city_gate | Gate Guard asks what the wall is made of and who, by tradition, built it. Right answer: "tijolos de barro secos ao sol; a tradição diz que foi Gilgamesh" | reinforces fact | access (city gate opens) |
| access_quest | Wrong answer or "Não sei": the Boatman's reed boat leaks; fetch the bitumen pot from the east pier, he seals the boat and tells the answer; he once ferried "um rei triste até o fim do mundo, e de volta" (Urshanabi echo, no name) | the river as a road | gate answer |
| hub | Entering the market after the gate; Merchant: lapis lazuli from distant mountains, copper from abroad | trade | tracker |
| line_a (writing) | Scribe's tablets go blank. Route: fresh clay from the city canal bank (north-east) to his desk (`line_a.clay`). Minigame: rebuild a ration receipt with proto-cuneiform counting signs (small notch 1, circle 10, large notch 60; discrete counts, system S). Decision: the king ordered "he will never die" written; copy the truth or the order | the oldest proto-cuneiform tablets were found in the Eanna, writing was born for accounting; base 60 survives in minutes and degrees | `fragment_a`, flag `memoria_fiel` |
| line_b (barley) | Canals stopped, barley dries. Route: a reed bucket sealed with bitumen from the reed village (west) to the silted sluices (`line_b.water`). Farmer tells that Enkidu, raised among animals, joins human life when shepherds give him bread and beer, both from barley (no numbers, no Shamhat). Decision: share the water with the reed village? | irrigation, canals silt up, barley as staple | `fragment_b`, `item.scimitar` (Navin: from many centuries later), flag `partilha` |
| line_c (sky) | White Temple dark. Priest of Anu tells (no fight) that Anu sent the Bull of Heaven at Inanna's request and blames Inanna's shrine. Route: embers from the brazier outside the Eanna gate to the Anu altar, walking (`line_c.lit`). Decision: accept his version or say you also heard the Priestess (visible only after talking to her outside the gate) | Anu, Inanna, myths have more than one version | `fragment_c`, flag `ouviu_os_dois` |
| side.* | Apprentice: scribes studied for years. Brickworks: mould a brick. Resident near the market: dates. Merchant: carry his water jar to the Gate Guard, who holds his cylinder seal | daily life | `item.brick`, `item.dates`, `item.cylinder_seal` |
| eanna_gate | Temple Guard joins the 3 pieces; gate opens; the Priestess moves into the courtyard | | access |
| courtyard | Priestess: after losing Enkidu, Gilgamesh sought Utnapishtim, the flood survivor, to escape death, and came back without it | flood myth | |
| final_puzzle | Cone mosaic minigame (red, black, white) | clay cone mosaics | assembled tablet |
| battle | Memory duel (section 5); Gilgamesh and the Boatman then wait on the ziggurat top beside the portal | review | |
| ending | Talk to Gilgamesh on the ziggurat top: he points at the city wall and invites the Boatman to go up and walk on it, look at the bricks, gardens and fields (our paraphrase of the epic's last lines); the tablet goes back into its box; Navin closes (clay tablets, Ashurbanipal's library at Nineveh, the king's era as setting and the epic as plot); the portal loads the level select | his immortality is the written story | level complete |

Avoid the Shamhat episode (sexual context). Bull of Heaven and Humbaba are told, not fought.

---

### Main-quest rewards (lean version, decided 2026-11-19)

Each level gives **3 fragments + 1 weapon**, nothing else from the main lines. Route tools are **mission items** (one in hand at a time, taken back when used): `item.bitumen`, `item.clay`, `item.bucket`, `item.eanna_ember`, `item.water_jar`. Weapon and duel consumables are **kept items** (`KeyItem.keptItem`): `item.scimitar`, `item.dates`, `item.brick`, `item.cylinder_seal`. The line's decision changes what its fragment does in the duel (the `Lembrar` move). Side quests may still give optional consumables (dates, brick, cylinder seal). Full Blender descriptions: `Docs/design/MESOPOTAMIA.md`, section 4.

| Line | Reward | Decision effect in the duel |
|---|---|---|
| A (writing) | `fragment_a` | `memoria_fiel = true`: strong Lembrar. `false`: weak Lembrar, and Gilgamesh uses the lie against the player once |
| B (barley) | `fragment_b` + `item.scimitar` (player weapon) | `partilha`: the reed village helps for one turn when this fragment is used |
| C (sky) | `fragment_c` | `ouviu_os_dois`: this fragment's Lembrar also restores Determinação |

Scene objects of the routes (placeholder cubes, per the user, placed by **Atlas > Mesopotamia > Setup Content In Scene**): bitumen pot on the east pier, clay bank on the city canal, the Scribe's desk, reed bucket in the reed village, silted sluices, brick mould at the Olaria, the brazier outside the Eanna gate, the Anu altar.

The scimitar is an anachronism the team chose to keep (scimitars appear in the 9th century AD). Navin comments on it in-world: the recreated city is glitching and the blade "came from many centuries later". The player outfit (`PlayerMeso.fbx`) has no weapon, so the scimitar is a new model and shows on the player only after line B. Same rule in every level: one weapon per level, earned in a line, always weak against the boss (Japan: katana from line A; Greece: spear and shield from line B).

## 5. Battle (turn-based, Pokémon-like; implement after the pause menu)

> Built on 2026-11-20 (PROGRESS checkpoint 7). One change from this section: there is no "Perguntar" action. Gilgamesh asks questions between his phases (66% and 33% of the bar) and a final question when the bar empties; a right answer is a heavy hit. Content lives in `Levels/MesopotamiaBattle.asset`.

- Gilgamesh has a **Medo** (fear) bar instead of HP; player has **Determinação**.
- Player actions: **Atacar** (scimitar; always available, lowers fear only a little), **Lembrar** (use a fragment: writing, barley or sky; lowers fear), **Perguntar** (answer a question generated from POI `facts`; correct = critical), **Item** (optional side-quest consumables: dates heal, brick blocks one turn, seal boosts next Lembrar), optional **Ouvir**.
- King moves: "Muralha eterna", "Lamento por Enkidu", "Busca pelo dilúvio".
- Flags: `memoria_fiel` strengthens writing Lembrar (if false, the king uses it once against the player); `partilha` brings reed villagers for one assist turn; `ouviu_os_dois` makes priest and priestess heal together.
- `BossArena.onFightStarted` opens the battle UI; win calls `Clear()`, loss calls `ResetArena()` and returns to the courtyard.

---

## 6. Pause menu with Navigator chat (implement first)

### 6.1 Requirements

1. Esc (keyboard) or Start (gamepad) opens a pause menu in any gameplay scene; game time stops.
2. Options: **Continuar**, **Navegador** (chat), **Sair do nível** (in-page confirmation, then load the level select scene).
3. Chat answers any question about the current level and the player's progress (what to do next, missing items, what was learned), grounded in a context that **grows as the player reaches tree nodes**.
4. Reusable across all levels: menu, chat UI and context builder are generic; each level only provides data assets.
5. Works without network or API key, with deterministic answers for progress questions.

### 6.2 Proposed architecture

```
Atlas.Core (new asmdef, no Unity UI deps)
  QuestNodeDefinition        (serializable data)
  LevelDefinition            : ScriptableObject
  QuestGraph                 : ScriptableObject
  QuestState                 (runtime: reached nodes, flags, items, visited POIs) + events
  ProgressSummary            (pure functions: next objectives, missing items)
  NavigatorContextBuilder    (pure: LevelDefinition + QuestState -> system prompt string)

Atlas.UI (new asmdef; refs Atlas.Core, Atlas.Gemini, Atlas.Exploration, ugui, TMP, InputSystem)
  LevelSession               : MonoBehaviour, one per gameplay scene, holds LevelDefinition + QuestState
  PauseMenuController        : opens/closes, timeScale, input gating, exit flow
  NavigatorChatView          : history list, input field, quick buttons, "thinking" state
  NavigatorChatController    : builds context, calls GeminiService, falls back to ProgressSummary
  PauseMenu.prefab           : Canvas (Screen Space Overlay, high sort order) + EventSystem check
```

Keep `Atlas.Core` free of MonoBehaviours where possible so it is EditMode-testable.

### 6.3 Data assets

`LevelDefinition` fields (suggested):
- `levelId` (e.g. `mesopotamia`), `displayName`
- No persona fields: the Navigator is Navin in every level (`Atlas.Core.NavigatorPersona`)
- `baseContext` (TextArea: setting, premise, objective, map zones; only non-spoiler info)
- `QuestGraph questGraph`
- `PointOfInterestData[] pois`
- `string levelSelectScene = "SampleScene"`
- `string[] quickQuestions` (PT-BR labels: "O que faço agora?", "O que está faltando?", "O que já aprendi?")

`QuestNodeDefinition` fields:
- `id`, `title` (PT-BR, shown in tracker), `lineId` (`main`, `line_a`, ...)
- `string[] requiredFlags`, `string[] setsFlags`, `string[] grantsItems`
- `unlockedContext` (TextArea: text the Navigator receives once this node is reached)
- `hintVague`, `hintDirect` (TextArea)
- `objectiveText` (deterministic next-step sentence)

`QuestState` (runtime, per level session): `HashSet<string> reachedNodes`, `Dictionary<string,bool/int> flags`, `HashSet<string> items`, `HashSet<string> visitedPois`; events `NodeReached`, `FlagChanged`, `ItemAdded`. Persistence across scene reloads is out of scope for now (state resets on exit). Leave a clear seam for save/load.

### 6.4 Behaviour details

- **Pause:** `Time.timeScale = 0`, `AudioListener.pause = true` (optional), unlock and show cursor, disable `PlayerController`, `ThirdPersonCameraController` orbit, `PlayerDialogueInteractor` input. Restore exact previous states on resume (including whether the cursor was locked).
- **Coroutines while paused:** `GeminiService.Chat` uses `UnityWebRequest`, which keeps working at `timeScale = 0`. Any waits added in pause/chat code must use `WaitForSecondsRealtime` and `Time.unscaledDeltaTime`. Set UI animators to unscaled time.
- **Esc priority:** (1) if the chat input is focused, Esc leaves the input; (2) if an NPC dialogue is open, Esc closes the dialogue (existing behaviour) and does **not** open pause; (3) if the battle UI is open, decide with the user (suggest: pause allowed); (4) otherwise toggle pause. Remove or remap `ThirdPersonCameraController.toggleCursorKey = Escape` so Esc is not consumed twice.
- **Typing:** while the chat input field is focused, gameplay input stays disabled (already true while paused). Digit keys 1-4 are used by `DialogueView` choices; make sure they do not fire while paused.
- **Exit:** confirmation panel inside the menu (no OS dialogs). On confirm: `Time.timeScale = 1`, `AudioListener.pause = false`, clear chat history, `SceneManager.LoadScene(levelDefinition.levelSelectScene)`. `GeminiService` survives scene loads (DontDestroyOnLoad); that is fine.
- **Chat history:** keep the last N turns (default 8) as `GeminiMessage[]`; reset when leaving the level.
- **Quick buttons:** "O que faço agora?" and "O que está faltando?" are answered from `ProgressSummary` (deterministic). If the API is available, the model only rephrases that text in the persona's voice; if not, show the deterministic text directly.
- **Free-form questions:** send to Gemini with the context below. If `IsConfigured` is false, the request fails, or it times out, show a short PT-BR fallback such as "Não consigo pensar agora. Posso te contar seu progresso." plus the quick buttons.
- **Rate/cost:** the team relies on a free API tier. Disable the send button while a request is in flight; one request at a time; cap input length (e.g. 300 chars).

### 6.5 Context assembly (system prompt)

`NavigatorContextBuilder.Build(level, state)` returns, in this order:

1. `NavigatorPersona.Prompt` (Navin: name, tone, PT-BR)
2. Grounding rules: answer only from the context below; if the answer is not there, say you do not know yet and suggest exploring; never reveal puzzle solutions or battle question answers; give `hintVague` first and `hintDirect` only if the player asks again for the same node.
3. `baseContext`
4. `unlockedContext` of every reached node, in tree order
5. Facts of visited POIs only (`PointOfInterestData.facts`)
6. Progress block generated by `ProgressSummary`: reached nodes, active objectives (`objectiveText`), fragments owned/missing, items, decisions taken (flag values as plain sentences)

Never include context from unreached nodes. This limits spoilers and hallucination.

### 6.6 Mesopotamia context progression (fill `unlockedContext` from this)

| Reached node | Unlocked for chat | Still hidden |
|---|---|---|
| start | persona, premise, 3-fragment objective, map zones | line contents |
| explore.* / city_gate | facts of visited POIs; the guard's question and where to learn the answer | the answer if not seen |
| hub | the 3 lines, their NPC and zone; the merchant | puzzles |
| line_x active | the line's problem, helpful POIs, hint in two levels | ready-made solution |
| line_x complete | what was learned, decision taken, fragment received | |
| eanna_gate | fragments owned and missing | |
| courtyard / battle | Utnapishtim and the flood; how moves and items work | battle question answers |
| ending | full summary; how the epic reached us | |

### 6.7 Fixes needed in existing code

- Done: `NavigatorBrain` uses the shared Navin persona (`Atlas.Core.NavigatorPersona`); the serialized prompt field was removed.
- `NavigatorBrain.OnPointOfInterestEntered` should also mark the POI in `QuestState.visitedPois`.
- Old `Guide NPC` in Mesopotamia overlaps with the Navigator. Ask the user whether to remove it.

### 6.8 Acceptance criteria

- [ ] Esc opens/closes the menu in Mesopotamia; time stops; player and camera do not move while paused; cursor restored on resume.
- [ ] Esc during an NPC dialogue closes the dialogue and does not open the menu.
- [ ] "Sair do nível" asks for confirmation and loads `SampleScene` with `timeScale` back to 1.
- [ ] With no API key, quick buttons still answer correctly from quest state.
- [ ] With a key, a question about a reached node gets an answer; a question about an unreached node gets "not yet" behaviour (verify by inspecting the built prompt, not by trusting the model).
- [ ] Dropping `PauseMenu.prefab` + `LevelSession` + a `LevelDefinition` into another scene (e.g. `POIScene`) works without code changes.
- [ ] EditMode tests: `NavigatorContextBuilder` includes only reached nodes and visited POIs; `ProgressSummary` lists missing fragments; `QuestState` events fire. PlayMode test: pause sets `timeScale` 0 and resume restores it.

---

## 7. Quest system pieces the tree needs (after the pause menu)

1. `QuestState` + `QuestGraph` (section 6.3) driving a small on-screen tracker.
2. Dialogue extensions, backward compatible with existing assets and `DialogueSessionTests`:
   - `DialogueChoice.requiresFlag` (hide/disable choice if missing), `DialogueChoice.setsFlag`, optional `reachesNode`.
   - Event when a dialogue ends (`DialogueSession` or `PlayerDialogueInteractor`), so nodes can complete on conversation end.
   - Optional per-NPC dialogue override by quest state (e.g. Gate Guard question vs. pass-through line).
3. Conditional gates: city gate (guard question) and Eanna gate (3 fragments) using `requiredFlags`.
4. Reusable puzzle base (`PuzzleBase` with `Solved` event that reaches a node).
5. Battle UI (section 5); set `BossArena.armed = true` only when battle is wired.
6. Place a `Mercador` NPC in the market using `Merchant.asset`. (Done. The `Aprendiz de Escriba` never got dialogue and was removed instead — see `Docs/PROGRESS.md`, 2026-11-25.)

---

## 8. Constraints

- Free tooling only: no paid services or assets.
- API key never in code, assets or commits. Confirm `UserSettings/` is git-ignored before touching settings.
- Note for the user: a key shipped inside a client build is extractable. Acceptable for a class project; do not distribute builds with the key.

## 9. Suggested checkpoints

1. Confirm base branch with user. Create `Atlas.Core` with `QuestState`, `QuestNodeDefinition`, `QuestGraph`, `LevelDefinition`, `ProgressSummary`, `NavigatorContextBuilder` + EditMode tests.
2. `LevelSession` + `PauseMenuController` + prefab (Continuar / Sair). Input priority and Esc remap. PlayMode test.
3. `NavigatorChatView` + controller (quick buttons deterministic, then Gemini). Fallback path.
4. Create `Mesopotamia` `LevelDefinition` and `QuestGraph` assets with the node ids from section 3 and context from sections 4 and 6.6 (PT-BR). Hook POI visits.
5. Make `NavigatorBrain` read persona from the level.
6. Report: what works, what is stubbed, what needs a scene change by the user.

## 10. Historical notes (for content, keep accurate)

- Gilgamesh was probably a real king of Uruk in the Early Dynastic period (estimates around 2800 to 2500 BC). A later inscription (Tummal) credits him with building Uruk's walls. Parents in Sumerian tradition: Lugalbanda and Ninsun.
- The epic was written centuries later (Old Babylonian versions c. 1800 BC; standard version attributed to Sîn-lēqi-unninni). The most complete copy is on 12 tablets from Ashurbanipal's library at Nineveh (7th century BC).
- Epic points used: Enkidu, Bull of Heaven sent by Anu at Ishtar/Inanna's request, Enkidu's death, the search for Utnapishtim (flood survivor), Urshanabi the ferryman, return to Uruk and its walls.
- To double-check before writing into `facts`: the bread-and-beer episode of Enkidu and the lapis lazuli tablet in the prologue (well known, not confirmed in the sources consulted).
- The game uses the king's era as setting and the epic as plot; the ending line should say so.

Sources: https://en.wikipedia.org/wiki/Gilgamesh, https://en.wikipedia.org/wiki/Gilgamesh_and_Aga, https://www.worldhistory.org/Gilgamesh/

Design page for humans (same content, PT-BR, with diagrams): https://claude.ai/artifact/3EPfvhKzo1ir8wnw2F94H8
