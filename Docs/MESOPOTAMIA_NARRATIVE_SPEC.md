# Mesopotamia narrative: implementation spec

Source of truth for the `feature/mesopotamia_narrative` team (2026-11-23). Where this file disagrees with
`HANDOFF_MESOPOTAMIA.md` or `design/MESOPOTAMIA.md`, **this file wins**; those docs get updated to match at the end.
Player-facing text in PT-BR, everything else in English. Rules in `CLAUDE.md` still apply.

## 1. Decisions taken (do not reopen without the user)

| # | Decision | Consequence |
|---|---|---|
| D1 | **Hybrid puzzles.** Every line is a *route* (Theo's rule: the NPC states a need, the thing you need is somewhere else, the walk is the content). A short *minigame* only where the fact itself is the puzzle: the barley receipt (line A) and the cone mosaic (`final_puzzle`). | Line B and line C stay pure routes. Two minigame UIs, nothing more. |
| D2 | **Anachronisms are removed from the content**, not explained. The scimitar stays the one deliberate glitch. | No "shaduf" in any text, fact or item (the shaduf mesh in the map stays for now: TODO, out of scope). The Boatman talks about a **reed boat sealed with bitumen**, not a quffa. The receipt uses **proto-cuneiform impressions** (see §4), not later wedge notation. |
| D3 | **The Boatman is in the ending.** The epic ends with Gilgamesh inviting Urshanabi the ferryman to climb the wall of Uruk, with the same words as the prologue. The Boatman (our Urshanabi echo from `access_quest`) stands with the king on the ziggurat's top terrace, overlooking the wall (the wall has no stairs), and receives that invitation. | Write the invitation as our own PT-BR paraphrase. Never paste a published translation (copyright). |
| D4 | Team: 1 reviewer + 2 implementers in worktrees, split by file ownership (§7). Scene integration happens once, at the end, on `feature/mesopotamia_narrative`. | Implementers do **not** commit `Mesopotamia.unity`. |
| D5 | Items: objective fragments, **mission** items and **kept items** (weapon + battle consumables). World pickups are **placeholder primitives** (a cube is fine), per the user. *Amended by `MESOPOTAMIA_NARRATIVE_V2.md` W1 (2026-11-23): mission items live in a bag (any number at once, `Discard` to drop, no `CarryRefused`); the original "one carried item, second refused" model is gone.* | Overrides the `CLAUDE.md` line "Items are visual only, no 3D prop". A pickup window closes when its own quest completes. |

## 2. Known inconsistencies after the merge (reviewer checklist, fix them)

1. `line_a.contact` / `line_b.contact` **grant the tool on contact** (`MesopotamiaItemSetup.Tools`). That breaks the route rule. The tool comes from the place that has it.
2. Every `line_*.contact`, `city_gate` and `hub` is reached **by walking into a POI**. Contact must come from talking to the NPC (`QuestNpcTrigger`); `city_gate` from the guard's question; `hub` from entering the market after `city_gate`.
3. **Deadlock:** line C's ember source (Eanna brazier) and line C's second voice (the Priestess) are inside the courtyard, which opens only at `eanna_gate` (all 3 fragments). Fix: a **brazier outside the Eanna gate**, kept by the Temple Guard, is the ember source; the **Priestess stands outside the gate** until `eanna_gate`, then is moved into the courtyard.
4. `item.scimitar` was retired by `feat-items`, but the design gives it as line B's reward (+ Navin's anachronism comment). Restore it as a kept item.
5. Battle consumables `item.dates`, `item.brick`, `item.cylinder_seal` (read by `MesopotamiaBattle.asset`) have no item kind. As objective items they would show in `FragmentHud`; as mission items they would be refused. Needs the kept-item kind (D5).
6. `FragmentHud` and `CarriedItemHud` do not hide during the duel (`QuestTrackerUI` does, via `BattleStatus`).
7. `DialogueChoice` has `requiresItems` but no `requiresFlags`. Line C's "I also heard the Priestess" choice needs it.
8. `item.water_jar` has no use in any line. Use it or retire it.
9. POI facts and dialogue mention the shaduf and the *edubba* (an Old Babylonian term); check every fact against D2 and §5.
10. The three quest POIs from `MesopotamiaQuestPoiSetup` are narration only now. Keep or delete, but no node may depend on them.
11. `Duelo de Memória` still has `ignoreQuestRequirements` and `grantTestRewards` on. Turn both off at integration.
12. Docs: `design/MESOPOTAMIA.md`, `HANDOFF_MESOPOTAMIA.md` §3–5, `CLAUDE.md` item rules and `PROGRESS.md` open items must match this spec at the end.

## 3. Node list (ids are final)

| Node | Reached by | Requires | Effects |
|---|---|---|---|
| `start` | scene start (Navin intro, fixed text, no Gemini) | – | objective |
| `explore.harbor/walls/brickworks/date_palms` | POI (optional); `explore.brickworks` is new (Olaria, ~-44, 6) | `start` | facts that answer the gate question |
| `city_gate` | right answer to the Gate Guard's question | `start` | opens the city gate blocker |
| `access_quest` | wrong answer / "não sei" to the guard | `start` | Boatman's help quest (§4); ends by telling the answer |
| `hub` | entering the market POI | `city_gate` | tracker shows the 3 lines; Merchant placed and talking |
| `line_a.contact` | talk to Escriba | `hub` | – |
| `line_a.clay` | use the clay source on the city canal bank, then the scribe's desk takes `item.clay` | `line_a.contact` | removes `item.clay` |
| `line_a.puzzle` | receipt minigame solved at the desk | `line_a.clay` | – |
| `line_a.complete` | Escriba's decision choice | `line_a.puzzle` | `fragment_a`; flag `memoria_fiel` true/false |
| `line_b.contact` | talk to Agricultor | `hub` | – |
| `line_b.water` | carry `item.bucket` to the silted sluices and clear them (prop) | `line_b.contact` | removes `item.bucket` |
| `line_b.complete` | Agricultor's decision choice | `line_b.water` | `fragment_b`, `item.scimitar`; flag `partilha` |
| `line_c.contact` | talk to Sacerdote de Anu | `hub` | – |
| `line_c.lit` | Anu altar takes `item.eanna_ember` (exists) | `line_c.contact` | removes ember; `fogo_aceso` |
| `line_c.complete` | Sacerdote's decision choice | `line_c.lit` | `fragment_c`; flag `ouviu_os_dois` |
| ~~`side.apprentice`~~ | removed on 2026-11-25 with the Aprendiz: his two lines became the Escriba's `years` node | – | – |
| `side.brickworks` | mould a brick at the Olaria (prop) | `start` | `item.brick` |
| `side.residents` | a resident gives dates | `hub` | `item.dates` |
| `side.merchant` | trade with the Merchant | `hub` | `item.cylinder_seal` |
| `eanna_gate` | talk to Temple Guard with the 3 fragments | 3 × `line_*.complete` | opens the Eanna gate; Priestess moves to the courtyard |
| `courtyard` | talk to the Priestess in the courtyard (Utnapishtim, the flood) | `eanna_gate` | – |
| `final_puzzle` | cone mosaic minigame solved | `courtyard` | unlocks the duel |
| `battle` | duel won (exists) | `final_puzzle` | arena opens; Gilgamesh and Boatman move to the ziggurat's top terrace beside the portal |
| `ending` | talk to Gilgamesh on the ziggurat's top terrace beside the portal, overlooking the wall (the city wall has no stairs); he points at the wall and invites the Boatman to climb it; tablet into its box | `battle` | portal on the ziggurat top enabled; entering it loads `levelSelectScene` |

Every node gets `title`, `objectiveText`, `hintVague`, `hintDirect` and `unlockedContext`, except that optional nodes (`explore.*`, `access_quest`, `side.*`) leave `objectiveText` empty, because `ProgressSummary.ActiveObjectives` lists every reachable node that has one (PT-BR, no spoilers past the node, per handoff §6.5–6.6).

## 4. Story beats per line (content owner writes the PT-BR text)

- **Navin intro (`start`).** Where and when (Uruk, around 2700 a.C., the city recreated), the king took Gilgamesh's form, lost Enkidu, fears death, froze the city. The city's story is on a lapis lazuli tablet he cannot read from outside; go in and find out, the king's house is north. He does NOT ask for the 3 pieces: the Porteiro's refusal is what sets that goal. One short paragraph, not a lecture.
- **Gate Guard (`city_gate`).** Asks what the wall is made of and who, by tradition, built it. Three answer choices, one right (sun-dried mud brick; Gilgamesh by tradition; baked-brick facing is `TODO(facts)`, not confirmed for the Uruk wall) and one "Não sei". Wrong or unknown sends to the Boatman.
- **Boatman (`access_quest`).** His reed boat leaks: fetch the bitumen pot from the harbor (placeholder prop, mission item `item.bitumen`), he seals the boat and tells the answer. Mentions he once ferried "um rei triste até o fim do mundo, e de volta" (Urshanabi echo, no name).
- **Merchant (`hub`, `side.merchant`).** Lapis lazuli from far mountains, copper from abroad; trades a cylinder seal (decide what for; nothing that breaks another quest).
- **Line A.** Escriba's tablets are going blank. He needs fresh clay (canal bank), then the player rebuilds a barley-ration receipt in the minigame. Decision: the king ordered "o rei nunca vai morrer" to be written. Copy the truth (`memoria_fiel=true`) or the order (`memoria_fiel=false`).
- **Line B.** The canals stopped and the barley dries. The sluices are silted; the reed village lends a bucket sealed with bitumen (source = reed village or the canal store, owner decides, must be a walk). After the water runs, the Agricultor tells that in the epic Enkidu, raised among animals, comes to human life when the shepherds give him bread and beer, both from barley (no Shamhat). He hands over the strange blade "longa demais para a colheita" (scimitar); Navin comments it came from many centuries later. Decision: share the water with the reed village (`partilha`) or not.
- **Line C.** Already built by Theo (ember route). Changes: ember from the brazier **outside** the Eanna gate; the Priest tells (no fight) that Anu sent the Bull of Heaven against Gilgamesh at Inanna's request and blames Inanna's shrine; the Priestess, standing outside the gate, gives her version. Decision choice "Ouvi também a Sacerdotisa" is visible only after talking to her (`requiresFlags`), and sets `ouviu_os_dois`.
- **Courtyard.** Priestess: after Enkidu's death Gilgamesh sought Utnapishtim, the flood survivor, to escape death, and failed. Then the mosaic.
- **Ending.** On the ziggurat top terrace, looking out at the wall: the king invites the Boatman to climb the wall and look at the bricks, the gardens, the city (paraphrase). The tablet goes into its box. Navin closes: the epic reached us on clay tablets; the most complete copy came from Ashurbanipal's library at Nineveh; the game used the king's era as setting and the epic as plot.

## 5. Facts (only these, plus existing POI `facts`; anything else is `TODO(facts)`)

Confirmed in this session: the prologue's lapis lazuli tablet in a tablet box (box material varies by translation: do not name it); Anu gives the Bull of Heaven at Ishtar/Inanna's request; Utnapishtim; Urshanabi; the epic ends with the wall invitation to Urshanabi; parents Lugalbanda and Ninsun; proto-cuneiform from the Eanna, c. 3300–2900 a.C., born for accounting; base 60 survives in minutes and degrees; cylinder seals, clay cone mosaics in red, black and white, the White Temple of Anu, lapis lazuli from distant mountains, reed houses, bitumen on boats. Wall attribution: always "a tradição / a epopeia diz".
Not fully confirmed: the exact bread-and-beer wording (Old Babylonian tablet II); use it without numbers ("sete jarras") until checked.

## 6. Minigames

- **Receipt (line A).** Proto-cuneiform sexagesimal counting signs, pressed with a round stylus: small notch = 1, circle = 10, large notch = 60. The receipt asks for 2–3 ration counts (at least one ≥ 60); the player presses signs into the clay until the count matches. Wrong totals are allowed and corrected, no fail state. Navin's line after solving: why 60 survives in minutes and degrees. `TODO(facts)`: reviewer confirms the sign values (CDLI "Uruk metrological systems", system S).
- **Cone mosaic (`final_puzzle`).** A wall section with a zigzag/diamond pattern in red, black and white cones and gaps; fill the gaps to complete the pattern. No fail state.
- Both: built at runtime on `HoloStyle`, unscaled time, keyboard + gamepad + mouse, closable with Esc (no progress lost), pure logic in `Atlas.Core` with EditMode tests, `Solved` reaches the node through `LevelSession`.

## 7. Team and file ownership

Base branch for both implementers: `feature/mesopotamia_narrative` (after the merge commit).

| Session | Branch | Owns (only it writes these) |
|---|---|---|
| **Reviewer** | none (reads this checkout and the other branches with `git show/diff`) | nothing; reports findings by message |
| **Systems** | `feature/meso-systems` | `Scripts/Core/**`, `Scripts/UI/**`, `Scripts/Navigator/**`, `Scripts/Battle/**`, `Scripts/Environment/**`, `Scripts/Player/Dialogue/**`, `Tests/**`, new `Editor/Mesopotamia/MesopotamiaSystemsSetup.cs` |
| **Content** | `feature/meso-content` | `Editor/Mesopotamia/MesopotamiaContent.cs`, `MesopotamiaItemSetup.cs`, `MesopotamiaPuzzleSetup.cs`, `MesopotamiaItemIcons.cs`, `Editor/MesopotamiaQuestPoiSetup.cs`, `Editor/Battle/MesopotamiaBattleContent.cs`, `Levels/Mesopotamia*.asset`, `Environment/Mesopotamia/Dialogue|POI|Textures/Items/**`, `Docs/**` |

Systems builds, Content only uses:
1. Kept-item kind (D5) and its HUD/Itens tab/Navigator prompt handling; restore what the battle needs.
2. `DialogueChoice.requiresFlags` (same rules as `requiresItems`: hidden, never pickable, one unconditional exit per node).
3. `QuestGate`: blocker colliders (+ simple open motion) disabled when a node is reached. City gate and Eanna gate.
4. `QuestNodeRelocator`: moves a transform to a target point when a node is reached (Priestess into the courtyard; Gilgamesh and Boatman onto the ziggurat top terrace).
5. Receipt and mosaic minigames (§6), opened from a `PropInteractable`-style station, reaching `line_a.puzzle` / `final_puzzle`.
6. Hide `FragmentHud` and `CarriedItemHud` in battle.
7. Ending portal: enabled on `ending`, loads `LevelDefinition.levelSelectScene`.
8. Navin intro at `start` with fixed text.
9. `Atlas > Mesopotamia > Setup Systems` menu: places gates, relocators, stations, portal in the open scene, idempotent, positions from §1 of `design/MESOPOTAMIA.md`.

Interfaces are agreed **by message before coding** (component names, public fields, node ids). Content may stub against them; neither side waits for the other to merge.

## 8. Rules for the sessions

- Read `CLAUDE.md`, `Docs/WORKFLOW.md`, this file. The code wins over the handoff; report disagreements to the reviewer.
- Commit only to your own branch. Never push, never merge, never touch another session's files. Do not commit `Assets/_Atlas/CulturalScenes/Mesopotamia.unity` or the TMP fallback font atlas (`git restore` them after a test run).
- Every finished task: compile + EditMode (+ PlayMode when behaviour changed) in **your own worktree** (batch mode, Unity closed for that path), then message the reviewer with the commit hash and the test numbers.
- The reviewer answers each with `APPROVED` or a numbered list of fixes, checked against §1–§6, the story, the facts and `CLAUDE.md`. A task is done only when approved.
- Unity: before the first test run in a new worktree, copy `Library/` from the main checkout (`C:\Users\PauloShizuo\Dev\ProjectAtIas\Library`) to skip most of the reimport.

## 9. Integration checklist (coordinator, after both branches are approved and merged)

1. Merge `claude/meso-systems-*` then `claude/meso-content-*` into `feature/mesopotamia_narrative` (user approval).
2. Rerun **Atlas > Mesopotamia > Setup Items** (batch: `Atlas.EditorTools.Mesopotamia.MesopotamiaItemSetup.SetupItemsBatch`). Content writes `KeyItem.keptItem` and `QuestNodeDefinition.navigatorLine` by reflection, and those fields only exist on the systems branch, so the asset committed on the content branch has neither. Without the rerun the four kept items count as objectives (7 slots in `FragmentHud`) and Navin has no fixed lines.
3. Run the content setup menus, then **Atlas > Mesopotamia > Setup Systems**, on `Mesopotamia.unity`.
4. On `Duelo de Memória`: turn off `ignoreQuestRequirements` and `grantTestRewards`.
5. EditMode + PlayMode in batch mode; describe every scene change in `PROGRESS.md`; the user checks visuals in the editor.
