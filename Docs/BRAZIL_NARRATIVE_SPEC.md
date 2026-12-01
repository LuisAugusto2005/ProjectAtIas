# Brazil narrative spec (the contract every agent codes against)

Written 2026-11-29; **revised 2026-11-30, when the crystal gate was removed** (D3–D6: the crater is open from
the first minute, the duel can be attempted unprepared, and finishing the quests buys advantage inside the fight
instead of permission to enter it). This file adapts [design/BRAZIL.md](design/BRAZIL.md) to the structure Uruk and Japan ship
today. Where they disagree, **this file wins**. Every rule in the root `CLAUDE.md` about content (state matrix,
openers, option order, mission items, echoes, "the game remembers", no invented history, `HoloStyle`, reach measured
to colliders) applies unchanged: Brazil is the third user of the same systems, and it follows **Uruk**, the newer
shape — `farewell`, `NpcAside` and `NpcRemark` included, which Japan does not have.

Map coordinates: **the code wins**. Use the constants at the top of `Editor/Brazil/BrazilSceneBuilder.cs`
(`VillageCenter` 0,105 · `RocaCenter` 95,105 · `FlourHouseSpot` 78,120 · `CanoeLanding` −73,108 ·
`FallsPool` −134,234 · `FishingCamp` −78,−54 · `LagoonCenter` −112,−62 · `GroveCenter` 55,−45 ·
`PedraCenter` −178,18 · `CraterCenter` 128,−112 · `BridgeZ` 40, `BridgeEastX` −75, `BridgeWestX` −100).

## 1. Decisions taken

| # | Decision | Why |
|---|---|---|
| D1 | Three main quests like Uruk: `descoberta` (two steps in the village, `aldeia.news` then `paje.ritual`), `conhecimento` (the three lines) and `trovao` (duel, ending). | Uruk's current shape. |
| D1b | **The first quest happens entirely in the village.** The spawn clearing faces the village, so "go and find out what is happening" is answered there — first by asking any of the six people, then by asking the pajé what the thunder wants. The crater is **not** a step of it: it is a place, and the only mission that sends the player down there is `trovao`, at the end. | User decision, 2026-11-30. |
| D2 | **Nobody reaches a node by being greeted.** `aldeia.news` does the job Japan's `vale.news` does, but it is reached by an *option* ("O que está acontecendo aqui?", one answer per person, in their own voice) and never on hello: Brazil does not copy `SpreadTheNews`, and `StripStrangers` empties `reachesNodes` on every NPC the content tables do not own. | `CLAUDE.md`, the Uruk rule. |
| D3 | **The level has no locked door at all, the crater included.** There is no quest gate on the ramp, no crystal that speaks and refuses, and no ritual on the mound. The crater can be walked into from the first minute and Tupã can be fought unprepared, by anyone who wants to try. This replaces the earlier Eanna-style gate that opened for one object. | User decision, 2026-11-30. |
| D4 | **The quests buy advantage, not entry.** That is the whole of what finishing them changes in the duel, and all of it is already in `BattleDefinition`: each fragment is one "Lembrar" (`BattleMemory.itemId`, so an unowned fragment is a command the player does not have), each decision is that memory's bonus or its counter-blow (`mata_poupada`, `remanso_poupado`, `festa_da_aldeia`), the side quests' consumables are the "Itens" command, and every teaching node reached is one more question in "Perguntar". With none of it, the player has only Atacar against a 240-point bar. | User decision; `BattleModel` reading. |
| D5 | **`battle` requires nothing but `start`.** The arena is armed off that node's requirements (`BattleController.battleNode`, `CheckUnlock` at `Start` and on every node reached), so any other requirement there would shut the crater again by the back door. The arena keeps its OWN slab, the one `BossArena.gates[0]` raises when the fight starts to hold the player in; that is not a quest gate. `startIfAlreadyInside` is **off**: the respawn point after a defeat is inside the arena. | Code reading. |
| D6 | **"Enfrentar Tupã" is withheld, never locked.** The quest is available from the first minute and `showWhenNodes = line_a.complete, line_b.complete, line_c.complete` keeps it out of the tracker, the pause log and Navin's "what now" until the three lines are done — so the last mission of the level is handed out at the end without the door ever being shut. A player who goes down early and wins reaches `battle`, which makes the quest **active**, and an active quest is always listed (`QuestProgress.IsListed`): it appears and completes normally, no dead end. | User decision + `QuestProgress`. |
| D7 | Every line's **decision is a dialogue choice at the line's last beat** and both options grant the same fragment; only the flag and the echoes differ. No option changes what the player receives. | Japan's D7 pattern, Uruk's echoes. |
| D8b | **The minigames are reallocated so that none of them needs a fact the POIs do not have.** Line A takes the `Sequence`, because making farinha is the best documented process in the level (`brazil_roca`: ralar a raiz, espremer no tipiti, torrar no forno). Line B takes the `Fishing` — a Stardew-style line, on the Pescador himself (**revised**: it used to be the `Balance`, as poling the canoe upriver). The POI already says people fished with bow and arrow and with basket traps, so the fiction needs no new fact, and the dying backwater is what makes the fish hard to hold: the gourd of spring water is the cure, not the prerequisite. This retires the bark-canoe `TODO(facts)` of D10 entirely, and `item.casca` with it. | The canoe-steps fact was blocking, and `Sequence` needs at least two real steps. |
| D8 | Line B is the long one (lagoon → canoe landing → falls → back). If playtesting says it drags, the `line_b.nascente` beat moves from `FallsPool` to the `Riacho da Serra` object, which already exists much closer to the landing. **Do not** add walking anywhere else: `CLAUDE.md` records that Uruk's line B had to be cut from half a kilometre. | Risk noted up front. |
| D9 | The props of this map are **merged meshes** (`Emit` fuses the tipiti, the oven, the igaçabas and the logs into one GameObject per zone), so there is no named renderer for a box to wrap and Japan's `Fixture(..., encloses:)` cannot be used: every interaction point is an invisible box placed by coordinates. **Those coordinates come from the builder's own spot, never from a landmark plus an offset** — where the spot is not already a landmark, `BrazilSceneBuilder` exposes it as an `internal` constant (`BeachedCanoe`, `DryingRacksSpot`) and `BrazilNarrativeSetup` reads that. A second copy of the arithmetic put the `Canoa de Casca`'s prompt 7.4 m from the nearest canoe and the `Varais da Praça`'s over bare plaza ground, with nothing to press E on; the varais had no geometry at all until `BrazilArchitecture.Varais` was written. `BrazilSceneWiringTests.EveryInteractionBox_HasPropGeometryInside` is what catches a box over empty ground (vegetation does not count as something to press E on), and `LevelPlaythroughTests.EveryInteractable_CanBeReachedOnFoot` one that cannot be reached. | Code reading + `CLAUDE.md` + what a scene sweep found. |
| D10 | The `TODO(facts)` of design §7 that survive (the cauim and the fallow "capoeira"; the bark-canoe steps are retired by D8b, and the timbó went with the Line B decision, which is now "leave the dead pool alone and pole upriver" vs "set the basket traps there" — both techniques the POI names) **must be answered before the lines they feed are written**. Until then the affected lines carry `TODO(facts)` and no number, date or technique that is not in a POI's `facts`. | `CLAUDE.md`. |

## 2. Quest nodes (ids are the contract)

Optional nodes (`explore.*`, `side.*`, `lore.*`, `echo.*`, `decision.*`) have **no** `objectiveText`. The 12
existing `explore.*` nodes keep their ids, POIs and requirements, and have their `objectiveText` **emptied**.

| Node | requires | reached by | effects |
|---|---|---|---|
| `start` | | session start | Navin intro: setting, the thunder to the south-east, controls |
| `explore.*` (the 12 ids in `BrazilContent.Nodes()`) | keep each one's current requirement | their POI | none; objective emptied |
| `aldeia.news` | start | Morubixaba, Pajé, Artesã, Ancião, Agricultora or Pescador: "O que está acontecendo aqui?" | each answers from their own corner, all pointing south-east |
| `paje.ritual` | aldeia.news | Pajé, "O que esse trovão quer?" | **ends `descoberta`**; Navin: three lines, tracker on |
| `line_a.contact` | paje.ritual | Agricultora, "Como posso ajudar?" | the cauim soured, she needs fresh roots |
| `line_a.raizes` | line_a.contact | **Coivara** prop | grants `item.raizes` |
| `line_a.farinha` | line_a.raizes | **Sequence** on the `Tipiti` (`opensOnChoice "line_a"`, choice requires `item.raizes`) | removes `item.raizes` |
| `line_a.complete` | line_a.farinha | Agricultora: the decision | grants `fragment_a`; sets `mata_poupada` (true/false); reaches `decision.a.velha` / `decision.a.nova` |
| `line_b.contact` | paje.ritual | Pescador, "Como posso ajudar?" | the remanso died; the ritual water comes from the nascente; grants `item.cabaca` |
| `line_b.pesca` | line_b.contact | **Fishing** on the **Pescador** (`opensOnChoice "line_b"`) | what is left of the fish, in the dying backwater |
| `line_b.nascente` | line_b.pesca | **Poço da Cachoeira** prop, option requires `item.cabaca` | removes `item.cabaca`; the gourd is full |
| `line_b.complete` | line_b.nascente | Pescador: the decision | grants `fragment_b`, `item.arco`; sets `remanso_poupado`; reaches `decision.b.poupa` / `decision.b.pesca` |
| `line_c.contact` | paje.ritual | Artesã, "Como posso ajudar?" | the fire will not take, the piece will not fire |
| `line_c.barro` | line_c.contact | give `item.barro` to the Artesã | removes `item.barro` |
| `line_c.pintura` | line_c.barro | **Mosaic** on the **Artesã** (`ownsTarget = false`, `opensOnChoice "line_c"`) | she dictates, the player paints |
| `line_c.sementes` | line_c.pintura | give `item.sementes` to the Pajé | removes `item.sementes` |
| `line_c.complete` | line_c.sementes | Pajé: the decision | grants `fragment_c`; sets `festa_da_aldeia`; reaches `decision.c.festa` / `decision.c.sozinho` |
| `battle` | **start** (see D5) | duel victory | Tupã appears on the mound, the crater night lifts |
| `ending` | battle | talk to Tupã on the mound | portal opens |
| `side.escambo.contact` | paje.ritual | Marinheiros at the grove | they want ibirapitanga logs |
| `side.escambo.conta` | side.escambo.contact | **Receipt** on the **Marinheiros** (`ownsTarget = false`, `opensOnChoice "escambo"`, choice requires `item.toras`) | removes `item.toras` |
| `side.escambo.complete` | side.escambo.conta | Marinheiros: the decision | grants `item.peixe`; sets `escambo`; reaches `decision.escambo.troca` / `decision.escambo.recusa` |
| `side.nomes.ask` | explore.lingua | Ancião offers the game of names | |
| `side.nomes.done` | side.nomes.ask | the right answers | grants `item.farinha` |
| `side.ervas.ask` | paje.ritual | Pajé asks for the leaves of the high rock | |
| `side.ervas.found` | side.ervas.ask | `Folhas da Pedra` prop on top of the mirante | grants `item.folhas` |
| `side.ervas.done` | side.ervas.found | give `item.folhas` to the Pajé | removes `item.folhas`; grants `item.ervas` |

Lore nodes (journal only, reached by the `Info(...)` option that tells them, all requiring `start` unless noted):
`lore.maloca`, `lore.palicada`, `lore.morubixaba`, `lore.cauim`, `lore.urucum`, `lore.jenipapo`, `lore.ceramica`,
`lore.maraca`, `lore.coivara`, `lore.mandioca_brava`, `lore.tipiti`, `lore.canoa`, `lore.moquem`, `lore.rede`,
`lore.nascente`, `lore.tupi`, `lore.nheengatu`, `lore.pau_brasil`, `lore.escambo`, `lore.tupa_nome` (requires
`explore.cratera`), `lore.censo` (requires `explore.povos`).

Echo markers: `echo.<npc>.<a|b|c|escambo>` (require `start`). Decision markers as listed above, each requiring the
node before its line's `.complete`.

## 3. Quests (tracker)

- `descoberta` "Descubra o que acontece na mata": `news` "O que está acontecendo" [aldeia.news]; `paje` "O que o
  ritual pede" [paje.ritual]. Both beats happen in the village.
- `conhecimento` "Reúna o que o ritual pede": `line_a` "Caminho da
  terra" [line_a.contact, line_a.roca, line_a.tipiti, line_a.complete]; `line_b` "Caminho da água"
  [line_b.contact, line_b.pesca, line_b.nascente, line_b.complete]; `line_c` "Caminho do fogo"
  [line_c.contact, line_c.barro, line_c.pintura, line_c.sementes, line_c.complete].
- `trovao` "Enfrentar Tupã", `showWhenNodes` = the three `line_*.complete` (an AND, and that is the point —
  see D6): `duelo` "O duelo" [battle]; `fim` "A noite acaba" [ending].
- Side (`sideQuest = true`): `escambo` "A conta do escambo" [side.escambo.contact, side.escambo.conta,
  side.escambo.complete]; `nomes` "Os nomes da mata" [side.nomes.ask, side.nomes.done]; `ervas` "As folhas da
  pedra alta" [side.ervas.ask, side.ervas.found, side.ervas.done].

Every step past a side quest's first needs `objectiveText`, or the tracker and the trail have nowhere to point.

## 4. Items

| id | name (PT-BR) | kind | source | consumer |
|---|---|---|---|---|
| `fragment_a` | Igaçaba de cauim | objective | line_a.complete | crystal gate, ritual, duel |
| `fragment_b` | Cabaça de água da nascente | objective | line_b.complete | crystal gate, ritual, duel |
| `fragment_c` | Maracá | objective | line_c.complete | crystal gate, ritual, duel |
| `item.raizes` | Raízes de mandioca | mission | Coivara prop, ~20 m from the flour house | Tipiti (`line_a.tipiti`) |
| `item.cabaca` | Cabaça vazia | mission | the Pescador (`line_b.contact`) | Poço da Cachoeira (`line_b.nascente`) |
| `item.barro` | Barro do barranco | mission | `Barranco de Barro` prop on the riverbank ~25 m from the village's west gate | Artesã (`line_c.barro`) |
| `item.sementes` | Sementes secas | mission | `Varais da Praça` prop, ~15 m from the Artesã | Pajé (`line_c.sementes`) |
| `item.toras` | Tora de ibirapitanga | mission | `Toras de Pau-Brasil` prop at the grove | Marinheiros (`side.escambo.conta`) |
| `item.folhas` | Folhas da pedra alta | mission | top of the `Mirante da Pedra` | Pajé (`side.ervas.done`) |
| `item.arco` | Arco e flecha | kept (weapon) | line_b.complete | duel Attack; becomes visible on the player |
| `item.peixe` | Peixe moqueado | kept (consumable) | side.escambo.complete | duel |
| `item.farinha` | Farinha de mandioca | kept (consumable) | side.nomes.done | duel |
| `item.ervas` | Ervas do pajé | kept (consumable) | side.ervas.done | duel |

Every mission item: a "Devolver" choice at its source, `"!item.x"` on the grant so it cannot be taken twice, a
re-grant while its quest is open, and its pickup window closes **when its own quest completes**, never on an
unrelated node. The three consumables are named only with words the POIs already use (moquém, farinha, and the
pajé's plants in his own dialogue): no new food or medicine claim.

## 5. Flags and their echoes

`mata_poupada`, `remanso_poupado`, `festa_da_aldeia`, `escambo` — plain names (the `dlg.` and `world.` prefixes are
reserved). Each is echoed at least once **outside** its own line, through an `echo.*` marker node placed above the
progress openers: A at the Morubixaba, B at the Pajé, C at the Artesã, `escambo` at the Ancião. Tupã's duel lines
and the recap card (`RecapRows`) read all four.

## 6. Talkers and props (DialogueAsset file names in `Assets/_Atlas/Environment/Brazil/Dialogue/`)

People (scene object name → file): Morubixaba → `Chief`; Pajé → `Shaman`; Artesã → `Artisan`; Ancião → `Elder`;
Agricultora → `Farmer`; Pescador → `Fisherman` (all six exist, with dialogues to be rewritten as state matrices);
**new** Marinheiros → `Sailors` (at the grove, in the shape of Japan's `Castaway`); **new** Tupã → `Tupa` (on the
mound, hidden until `battle`, via `QuestNodeRelocator`).

Props (scene object name → file): `Coivara` → `Coivara`;
`Tipiti` → `Tipiti`; `Canoa de Casca` → `Bark Canoe`; `Poço da Cachoeira` →
`Falls Pool`; `Barranco de Barro` → `Clay Bank`; `Varais da Praça` → `Drying Racks`; `Toras de Pau-Brasil` →
`Brazilwood Logs`; `Folhas da Pedra` → `Rock Leaves`. The mossy mound at the bottom of the crater is scenery
only: it has no interaction box and no dialogue, because the ritual that used to live on it is gone (D3).

The seven people with a mouth get an `NpcAside` (`BrazilNarrativeSetup.GiveAsides`) and one `WorldSpeech` in the scene; Tupã gets neither, because its conversation ends the level. Each of the eight people needs `BrazilContentCheck` rows: before, after, holding the wanted item, holding another,
each of the four decisions, after `explore.cratera`, after `battle`. Each also needs a `farewell` (one line per
person, ≤ 90 characters, true in every state, naming no quest step) and an `NpcAside`.

## 7. Minigame content (set by the scene setup on the station)

- **Tipiti**, `Sequence`, `ownsTarget = false`, `opensOnChoice "line_a"`. Title "A farinha". Steps, straight out
  of `brazil_roca`'s `facts`: ralar a raiz da mandioca · encher o tipiti com a massa · pendurar o tipiti e puxar a
  ponta de baixo · torrar a massa no forno até virar farinha. Hint: raw bitter manioc is poisonous, so the order
  is not decoration.
- **Pescador**, `Fishing`, `ownsTarget = false` (it sits on a person, like the Artesã's), `opensOnChoice
  "line_b"`. Title "O fundo do remanso". Hint: hold SPACE (or UP / W) to raise the bracket, let go and it falls;
  on the fish the catch fills, off it the fish gets away and you lose what you had. `fishingSeconds 5`,
  `barFraction 0.22`, `fishSpeed 0.32`, `drain 0.09`, four `fishingReadouts`. Those numbers are measured, not
  guessed: a player who tracks the fish lands it in about 7 s with roughly four fifths of the time on it and one
  or two slips, and one who holds the button in bursts without watching never lands it. **`fishSpeed` has to stay
  under the bracket's own `RiseSpeed` (0.56) and `FallSpeed` (0.44)** or the fish outruns it and no amount of
  skill catches it — the first tuning did exactly that. Losing the catch costs the time, never the quest.
- **Artesã**, `Mosaic`, `ownsTarget = false` (it sits on a person: `true` would mute her before and after the
  line), `opensOnChoice "line_c"`. `mosaicSize` 8×5, red (urucum) and black (jenipapo) over the white ground, the
  tupiguarani pattern the POI's `facts` describe.
- **Marinheiros**, `Receipt`, `ownsTarget = false`, `opensOnChoice "escambo"` (the station sits on the people, not on the logs: the logs are only where a tora is picked up). `lineLabels` and
  `lineCounts` must be the same length: toras, machados, facas. The count is the lesson — the escambo is a trade,
  and the receipt shows what each side gave.

There are **four** stations and **none of them owns its target**: every one sits on a person or on a prop that
has states of its own. The fifth station, the ritual on the `Monte de Musgo`, is gone with the gate (D3) — it
was the one that owned its target. Of the five `MinigameKind`s, four are used here: `Balance` is now Uruk's
alone, and `Fishing` was added for this level (appended to the enum, never inserted — the kind is serialized as
an int in every scene).

## 8. Duel

`Levels/BrazilBattle.asset`, filled by a new `Editor/Battle/BrazilBattleContent.cs`, plus a `LevelConfig` row in
`Editor/Battle/BattleSetup.cs` (`questGated = true`, `battleNode = "battle"` — and since `battle` requires
only `start`, that arms the arena at load: `questGated` here means "read the player's real quest state", not
"wait for a node", boss prefab
`Prefabs/Bosses/Tupã (Placeholder).prefab`). **Trovão** (boss, 240) vs **Coragem** (player, 100). Atacar (arco e
flecha), Lembrar (the three objects, with the flags of §5), Perguntar (`BattleQuestion` locked to a `poiId` and
its `teachingNode`), Itens (`item.peixe`, `item.farinha`, `item.ervas`). Three phases; moves `Trovão sem nuvem`
(`Storm`), `Relâmpago` (`Strike`), `Noite sem fim` (`Wall`), `Vento da serra` (`Gale`). `BattleMemory` per
fragment: `mata_poupada` → `ExtraPower` on `fragment_a`, else `counterDamageIfFlagFalse`; `remanso_poupado` → strong
`fragment_b`; `festa_da_aldeia` → `MemoryBonus.Heal` on `fragment_c`, else `ExtraPower` and no heal.

**Framing, non-negotiable:** Tupã is the AI wearing the name people give the thunder. No line in the asset calls it
a Tupi creator god, and Navin's victory line carries the historians' note (Nóbrega 1549, Anchieta, Nhanderu) and
the closing fact (IBGE 2022, ~1.7 million; 2010, 305 peoples, 274 languages).

## 9. Files and ownership

| Area | Files |
|---|---|
| Content data | `Editor/Brazil/BrazilContent.cs` (POIs and `BaseContext` stay; the old dialogues and `Nodes()` move out), NEW `BrazilNarrative.Nodes.cs`, `.Journal.cs`, `.Recap.cs`, NEW `BrazilItemSetup.cs`, NEW `BrazilItemIcons.cs` |
| Dialogue | NEW `Editor/Brazil/BrazilNarrative.People.cs`, `.Props.cs`, NEW `BrazilContentCheck.cs` (reusing `Editor/Content/DialogueAuthoring.cs` unchanged) |
| Scene | NEW `Editor/Brazil/BrazilNarrativeSetup.cs`, `BrazilSceneBuilder.Crater.cs` (the arena's own slab only — the second, quest slab was removed with D3) and `BrazilSceneBuilder.Places.cs` (nothing else), NEW `Tests/SceneEditMode/BrazilSceneWiringTests.cs` |
| Battle | NEW `Editor/Battle/BrazilBattleContent.cs`, a `LevelConfig` row in `BattleSetup.cs`, NEW `Levels/BrazilBattle.asset` |
| Tests | one line in `Tests/SceneEditMode/LevelPlaythroughTests.Levels()` |

Shared API: `internal static partial class BrazilNarrative` in `Atlas.EditorTools.Brazil`, with `Nodes()`,
`Quests()`, `Items`, `WriteRecap(LevelDefinition)`, `Dialogues` and `WriteDialogues()`. Menus:
**Atlas > Brazil > Update All Content** (level asset → dialogues → POI facts), **Setup Narrative In Scene**,
**Check Content**, **Update Battle Content**. `BrazilSceneBuilder.Build()` must end by calling
`BrazilNarrativeSetup.Setup()`, which ends by calling `BattleSetup.SetupBrazilScene(scene)` and
`QuestTrailSetup.AddTo(scene)` — the scene is regenerated whole, so narrative wiring lives there and never in hand
edits.

## 10. Also missing before the level runs

`Brazil_NavMesh.asset` (`QuestTrailSetup.AddTo` bakes it), item icons, the empty `Audio/Musics/Brazil` folder and
the clip-less Brazil row in `Resources/MusicLibrary.asset`, and the arena's `armed` flag, which stays `false` until
`BattleSetup` arms it through `onUnlocked`.
