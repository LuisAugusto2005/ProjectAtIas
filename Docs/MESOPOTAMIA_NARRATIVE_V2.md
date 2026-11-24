# Mesopotamia narrative v2: a world that reacts

Plan from the 2026-11-23 playtest and five read-only reviews (inventory, quest tracker, NPC dialogue, Navin memory,
on-paper playthrough), at HEAD `069f72f` of `feature/mesopotamia_narrative`. Amends `MESOPOTAMIA_NARRATIVE_SPEC.md`;
where they disagree, this file wins. **Approved by the user 2026-11-23: W1 as a mission bag with drop (spec D5 reversed), all of W1-W7, same 3-session team.** Every mechanism below is generic (any level); the
Mesopotamia content is the first user of it.

**Principle (goes into `CLAUDE.md`):** the game remembers. Every NPC, prop, tracker line and Navin answer is chosen
from the player's current state: quest step, items owned, decisions taken, what was already said. Nobody asks again
what was answered, nobody ignores the item the player brings for them, every delivery is acknowledged, and every
decision is echoed back at least once before the level ends.

## 1. What the playtest hit, and why (verified in code)

| Symptom | Root cause |
|---|---|
| Stuck with the water jar, cannot take the clay | `QuestState.CarriedItem` is one slot; `GrantItem` refuses a second (`QuestState.cs:145`); nothing lets the player drop or stash. The Merchant's jar has no "Devolver" and only the Gate Guard consumes it. |
| Bitumen can be stuck in hand forever | Answering the guard right after taking the pot hides the Boatman's delivery; `city_gate` does not take the pot back. |
| Tracker always says "find the Scribe" | Only whole quests can be tracked; lines A/B/C are children of one quest and `CurrentSubQuest` returns the first incomplete child in array order (`QuestProgress.cs:44`). Talking to the Farmer re-tracks the same quest, a no-op. |
| Water delivery never on the tracker | No side quest exists in `Quests()`; `side.merchant` is a single node with no start step; optional nodes have no `objectiveText`. |
| Scribe ignores the clay; Gate Guard "re-asks" | Every conversation starts at node 0 (`DialogueSession.cs:25`); conditions exist only on choices. The guard's node 0 is "Alto lá, viajante!" in every state. |
| Navin static | Gemini 503 + one-shot request with no retry (`GeminiService.cs:65`) → weak offline fallback; and even online, "O que já aprendi?" lists only POI names, dialogue lessons are never recorded, "onde acho X?" has no answer. |

Other defects found by the playthrough (selection): Navin's epilogue plays over the king's last line; contact nodes
fire on "hello" (the Priestess offers to rebut blame the player never heard); the three decisions are almost never
echoed (the `memoria_fiel=true` bonus line is never voiced, the ending is fixed); stale quest POIs contradict the world;
the ember dies silently and burns during dialogue; props keep saying "frio / entupidas / lugar vazio" after the fix;
the gate question can be brute-forced; item descriptions say "No duelo..." before the player knows there is a duel.

## 2. Workstreams

### W1. Items: a mission bag instead of one hand (reverses spec D5, needs the user)
- `QuestState`: `CarriedItem` → ordered `carried` list. `GrantItem` adds (no refusal); `CarryRefused` and its popup go.
  `requiresItems` keeps meaning "owned". New `Discard(id)` for mission items only. Rename `ItemDropped` → `ItemRemoved`.
- Drop: "Largar aqui" on a carried tile in the Itens tab spawns a placeholder cube at the player's feet
  (`DroppedItemSpawner`, PropInteractable "Pegar / Deixar"), destroyed when the item is owned again.
- Ember: burns while in the bag; dropping it puts it out. Fix the clock-reset bug (any pickup restarted the burn).
  Clock pauses while a dialogue or minigame is open.
- Content rule: the node that closes a pickup window takes that item back (`city_gate` removes `item.bitumen`).
  `"!item.x"` token = not owned.
- HUD: a row of carried tiles, newest named, burning one tinted; fiction lines replace the refusal popup.
- Tests: two items carried, discard/regrant, consumer removes only its own item, content scan (every mission item has
  a source, a consumer, and a repeatable grant while its mission is open).

### W2. Quests: main > children > steps, side quests first-class
- `QuestDefinition.sideQuest` (false = main). Status enum `Locked, Available, Active, Complete` (computed).
- Auto-track in `QuestState.Reach`: the reached node's child becomes tracked unless complete; delete the scattered
  `TrackQuest` calls and `tracksQuestId`. Nothing active in the main quest → tracker shows "Escolha um caminho:" with
  each available child.
- Tracker header "Os três fragmentos (1/3)", child title, step objective. Toasts (unscaled, 3 s): "Nova missão: X",
  "Objetivo atualizado", "Missão concluída: X".
- Pause log: Principal / Secundárias (only once started) / Concluídas, "Rastrear" per row, scrollable.
- Mesopotamia tree: `entrance` (gate, market) → `fragments` (A, B, C, any order) → `tablet` (Eanna gate, courtyard +
  mosaic, duel, invitation). Sides: `merchant` (new `side.merchant.accept` → deliver water), `boatman` (`access_quest`
  → new `access_quest.sealed`, replaces flag `barco_vedado`), `apprentice`, `brickworks`, `residents` (instant).
- Tests: any-order children, side quest hidden until started, fallback after completion, toast kinds, content check
  (ids unique, nodes exist, every node with an objective belongs to exactly one child).

### W3. Dialogue that reacts
- `DialogueAsset.openers`: ordered `DialogueChoice[]`; first one available picks the entry node (`nextNode`) and may
  carry effects (thank-on-hello reaches the delivery node). Default node 0. Same predicate as choices, so
  `Atlas.Exploration` still does not see `Atlas.Core`.
- Memory: `dlg.*` flags for "already said", excluded from Navin's decisions block; info choices already read are
  dimmed. Optional `DialogueNode.againText` for re-entry.
- Contact = the NPC has stated the need: `line_*.contact` is reached by the "how can I help" choice, not on hello.
- Authoring helpers in `MesopotamiaContent`: `When(...)`, `Bark(...)`, `CarryingOther(...)`, `Info(...)`.
- Per-NPC state matrix (from the review) authored for all 18 talkers/props: before/after the quest, holding the item
  they want, holding an unrelated item, after each decision variant, after `eanna_gate`, after `battle`.
- Tests: first match wins, hidden opener skipped, no match → node 0, opener targets valid; a content test that builds a
  `QuestState` per matrix row and asserts the entry line.

### W4. Navin remembers
- `QuestNodeDefinition.journalText` (PT-BR, authored). Lore told only in dialogue gets its own optional node reached by
  the telling choice; decision outcomes reach a journal node too (flags stay for the duel).
- `ProgressSummary`: `Journal`, `WhatLearned` from the journal, `WhereIs(item)` from reachable nodes that grant/remove it
  (vague hint, then direct on repeat, "ainda não sei" if not reachable). Offline intents in order: where-is, missing,
  learned, what-now (+hint), keyword search over learned journal text, honest offline reply.
- Hints of optional nodes enter the prompt once reachable. Offline turns are kept in chat history.
- "Diário" page in the pause menu.
- Gemini: up to 3 attempts on 429/5xx with real-time backoff (honours Retry-After, cap 4 s), optional
  `fallbackModel`, 60 s cooldown after failure, `LastStatus` shown as "Navin sem conexão: respondendo pelo diário".
- Tests: journal only reached nodes, WhereIs staging, accent-free matching, retry/backoff decisions.

### W5. The world changes and Navin speaks at the right moments
- `QuestNodeActivator` (generic): show/hide objects or swap a prop's dialogue on a node or flag (altar flame and light,
  water in the canals, cleared sluices, the clay on the desk, roof smoke after the duel).
- `NavigatorBrain` queues fixed lines while a dialogue/minigame is open and plays them after. Lines added at
  `city_gate`, first fragment, `line_b.water`, `line_c.lit` (calling back the symptoms of his intro), `eanna_gate`,
  `final_puzzle` (where the arena is), ember out (escalating on the second time), duel defeat (`navigatorDefeatLine`).
- Stale quest POIs deleted (or gated with `requiresNode` on `PointOfInterestData`).

### W6. Decisions pay off
- Duel: voice the `memoria_fiel=true` bonus line; Navin line on the first Attack ("memória vence força"); retry
  acknowledged and tutorial skipped after the first attempt; used consumables removed on victory; questions tagged
  with the node that teaches them and drawn only from taught ones.
- Ending: Gilgamesh's last lines vary by the three flags; the fragments leave the HUD into the box; the Boatman answers
  the invitation; a closing card recaps the three decisions before the portal; fade on exit.
- Echoes during play: Apprentice, Farmer, Priest/Priestess and residents each have a line for each decision outcome.

### W7. Content polish
- Gate: retry needs the Boatman (`access_quest.sealed`); a right answer has a variant "O Barqueiro me contou...".
- Tablet logic: the pieces fit but the writing stays dark until the mosaic.
- Line C: the Priest admits the irony of taking fire from Inanna's gate.
- Tone: remove "Que a paz esteja com você", Navin's fourth-wall line, "No duelo..." in pickup descriptions; one term per
  thing (stylus, fragment names, brasa/brasas); split nodes over ~250 characters; vary the three "pedra azul" handovers.
- Onboarding: intro bubble for E / Esc / Shift, a `hub` line explaining the tracker.
- Ziggurat date (c. 2100 a.C.): a Navin line in the scimitar voice, or drop the date.

## 3. Order and ownership

Systems first (W1-W4 mechanisms, W5 activator and queue, W6 duel hooks), content in parallel against agreed names
(W2 tree, W3 matrix, W4 journal texts, W5 lines, W6 ending variants, W7). Integration as in spec §9, then a play-test
script for the user (one path per quest, each decision both ways).

Not covered and out of scope: save/load across levels, the map defects (market stalls, Casa das Tábuas building, boats
clipping piers, shaduf mesh), replacing the Fate-style Gilgamesh placeholder.
