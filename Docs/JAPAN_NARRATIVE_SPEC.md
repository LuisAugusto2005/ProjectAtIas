# Japan narrative spec (the contract every agent codes against)

Approved 2026-11-26. Branch `feature/japan_narrative`. This file adapts `Docs/design/JAPAN.md` (written before
Mesopotamia's narrative v2) to the structure Uruk ships today, and applies the fact-check in
[JAPAN_FACTCHECK.md](JAPAN_FACTCHECK.md). Where they disagree, **this file wins**. Every rule in the root
`CLAUDE.md` about content (state matrix, openers, option order, mission items, echoes, "the game remembers",
no invented history) applies unchanged: Japan is the second user of the same systems.

Map coordinates: the code wins. The zone table in `design/JAPAN.md` §1 is stale; use `Docs/JAPAN.md` and the
constants at the top of `Editor/Japan/JapanSceneBuilder.cs` (castle 0,150; Inari shrine 130,150; temple -140,105;
tea garden ~100,45; bamboo 158,51; rice village -132,-52; fishing village 124,-40; island 175,-190; bridge
x 66..127 at the island's stair z, sea torii at x 97).

## 1. Decisions taken

| # | Decision | Why |
|---|---|---|
| D1 | Two main quests like Uruk: `discovery` (one step, `vale.news`, reached on hello by **every** speaking NPC) and `treasures` (the rest of the level). | Uruk's current shape. |
| D2 | The Jizō question is optional and locks nothing (the valley has no wall). Answering right reaches `jizo_gate` (Jizō's blessing), in no quest, like Uruk's `city_gate`. | "Nothing locked behind a conversation". |
| D3 | The Torii do Mar opens the bridge for **one** object (Uruk's Eanna rule, written three times with `!fragment` guards). The sakaki scene on the summit and therefore the duel need **all three** (user's choice, 2026-11-26: the myth needs the branch to hang the others on). | User decision. |
| D4 | Line puzzles: route + minigame, like Uruk. New generic `MinigameKind.Sequence` (forge, temizu, sakaki) and the existing `Balance` reused for the harbour lantern ("keep the flame alive in the wind") instead of "light the lanterns in order" (an arbitrary order teaches nothing). | Uruk pattern; design intent kept. |
| D5 | Fact fixes: the mirror is "um grande espelho" (tradition later calls it Yata no Kagami); a swordsmith does not polish mirrors (mirrors came from mirror makers, *kagami-shi*) and blades go to a separate polisher; temizu is three steps; nijiriguchi "uns 60 a 70 cm"; no swords-on-a-rack; Kusanagi; "segundo a tradição, o primeiro waka"; the three Itsukushima goddesses were born from Susanoo's sword, chewed by Amaterasu; credit in the cave scene is spread (Uzume dances, the gods laugh, two gods show the mirror, Tajikarao pulls her out, a rope is stretched behind her). Do **not** say Zeami traced Noh to the cave dance or that Uzume founded kagura (unverified): the Ator de Nô only links "a festa com dança do mito" and "o Nô também é dança". | Fact-check. |
| D6 | The castaway choice is framed honestly: no 1600-1650 reporting law is cited. Both options end with the authorities; the choice is how he is treated first. "Abrigar, dar comida e levá-lo você mesmo ao magistrado" (`acolheu_estrangeiro` = true) vs "Entregá-lo logo, como manda a prudência" (= false). The Pescador's fear: since Christianity was banned (1614), the authorities suspect any foreigner of being a missionary, and a village that hides one is in trouble; Navin can add that the Dutch came to trade, not to preach. | Fact-check item 14. |
| D7 | `forja_paciente` is about letting the blade go to the polisher (calm) vs handing the samurai a raw blade today (haste). In the duel it changes how strongly the **mirror** is remembered as a matter of serenity ("com calma você forjou, com calma você lembra"), with no claim that the smith polished the mirror. | D5 + design. |

## 2. Quest nodes (ids are the contract)

Optional nodes (explore.*, access_quest*, side.*, lore.*, echo.*, decision.*) have **no** objectiveText.

| Node | requires | reached by | effects |
|---|---|---|---|
| `start` | | session start | Navin intro (setting, Susanoo, storm + hidden sun, the three objects, controls) |
| `vale.news` | start | hello to any speaking NPC (`QuestNpcTrigger.reachesNodes`) | |
| `explore.*` (the 16 existing ids in `JapanContent.Nodes()`) | start (keep each one's current extra requirement) | their POI | none; objective emptied |
| `access_quest` | start | Jizō statue: wrong answer / "não sei" | Viajante's luggage hunt opens |
| `access_quest.found` | access_quest | give `item.luggage` to the Viajante | removes `item.luggage`; Viajante tells the hanami answer |
| `jizo_gate` | start | Jizō statue: right answer | Jizō's blessing; no item; in no quest |
| `hub` | start | POI `japan_sakura` (crossroads) | Navin: three paths, tracker |
| `line_a.contact` | hub | Ferreiro, "Como posso ajudar?" | forge is cold, needs charcoal |
| `line_a.charcoal` | line_a.contact | give `item.charcoal` to the Ferreiro | removes `item.charcoal` |
| `line_a.forged` | line_a.charcoal | Sequence minigame on the Ferreiro (`opensOnChoice "line_a"`) | |
| `line_a.complete` | line_a.forged | decision at the Ferreiro | grants `fragment_a`, `item.katana`; sets `forja_paciente` (true/false); reaches `decision.a.calm` / `decision.a.haste` |
| `line_b.contact` | hub | Pescador, "Como posso ajudar?" | harbour lantern is out, boats lost |
| `line_b.lit` | line_b.contact | Balance minigame on the harbour lantern prop (`opensOnChoice "line_b"`, choice requires `item.lamp_oil`) | removes `item.lamp_oil`; Náufrago appears |
| `line_b.complete` | line_b.lit | decision at the Pescador | grants `fragment_b` (the magatama came up in the net); sets `acolheu_estrangeiro`; reaches `decision.b.shelter` / `decision.b.hand` |
| `line_c.contact` | hub | Miko, "Como posso ajudar?" | the kami do not answer; purify first |
| `line_c.purified` | line_c.contact | Sequence minigame at the chōzuya prop (`opensOnChoice "line_c"`) | |
| `line_c.complete` | line_c.purified | decision at the Miko | grants `fragment_c`; sets `dois_caminhos`; reaches `decision.c.both` / `decision.c.miko`. "Ouvi também o Monge" needs node `line_c.monk` |
| `sea_torii_gate` | hub | Torii do Mar prop: "show an object" (3 options, one per fragment, `!` guards) | bridge `QuestGate` opens |
| `summit` | sea_torii_gate | POI `japan_storm_island` | |
| `final_puzzle` | summit | Sequence minigame at the sacred rock (`opensOnChoice "final"`, choice requires fragment_a, fragment_b, fragment_c) | |
| `battle` | final_puzzle | duel victory | Susanoo appears on the stage, storm off |
| `ending` | battle | talk to Susanoo on the stage | he gives Kusanagi (no item: a line); portal opens |
| `side.tea` | hub | Mestre do Chá offers matcha | grants `item.matcha` |
| `side.farmer` | hub | Agricultora offers a rice ball | grants `item.onigiri` |
| lore nodes | (see below) | the info choice that tells it | journal only |

Lore nodes (journal only, reached by the info option that tells them): `lore.hanami` (start), `lore.daimyo`,
`lore.daisho`, `lore.tamahagane`, `lore.hamon`, `lore.kusanagi`, `lore.inari`, `lore.cave` (the cave myth,
Miko), `lore.orochi`, `lore.noh`, `lore.buddhism`, `lore.bell`, `lore.zen`, `lore.matcha`, `lore.nijiriguchi`,
`lore.koku`, `lore.rice`, `lore.itsukushima`, `lore.dejima` (all `hub` unless noted), `line_b.castaway`
(requires line_b.lit; talking to the Náufrago), `line_c.monk` (requires line_c.contact; the Monge's answer
about the two faiths). Echo markers: `echo.<npc>.<a|b|c>` (requires start). Decision nodes as listed above
(each requires the node before its line's `.complete`).

## 3. Quests (tracker)

- `discovery` "Descubra o que está acontecendo no vale": `ask` [vale.news].
- `treasures` "Reúna os 3 objetos do mito e acalme Susanoo": `crossroads` "O cruzamento" [hub]; `line_a` "Caminho do aço" [line_a.contact, line_a.charcoal, line_a.forged, line_a.complete]; `line_b` "Caminho do mar" [line_b.contact, line_b.lit, line_b.complete]; `line_c` "Caminho da fé" [line_c.contact, line_c.purified, line_c.complete]; `torii` "O Torii do Mar" [sea_torii_gate]; `summit` "A rocha sagrada" [summit, final_puzzle]; `duel` "O duelo" [battle]; `ending` "O sol volta" [ending].
- Side (`sideQuest = true`): `traveler` "A bagagem do Viajante" [access_quest, access_quest.found]; `tea` "Uma tigela de matcha" [side.tea]; `farmer` "O bolinho da Agricultora" [side.farmer].

## 4. Items

| id | name (PT-BR) | kind | source | consumer |
|---|---|---|---|---|
| `fragment_a` | Espelho de bronze | objective | line_a.complete | sacred rock, duel |
| `fragment_b` | Joia magatama | objective | line_b.complete | sacred rock, duel |
| `fragment_c` | Ramo de sakaki | objective | line_c.complete | sacred rock, duel |
| `item.charcoal` | Carvão de pinho | mission | charcoal pile prop ~20 m from the forge (castle town) | Ferreiro (`line_a.charcoal`) |
| `item.lamp_oil` | Jarro de óleo | mission | oil jar prop by the fishermen's houses, ~20 m from the lantern | harbour lantern (`line_b.lit`) |
| `item.luggage` | Trouxa do Viajante | mission | luggage prop among the cherry trees ~25 m from the Viajante | Viajante (`access_quest.found`) |
| `item.katana` | Katana | kept (weapon) | line_a.complete | duel Attack; becomes visible on the player |
| `item.matcha` | Matcha | kept (consumable) | side.tea | duel |
| `item.onigiri` | Bolinho de arroz | kept (consumable) | side.farmer | duel |

Every mission item: a "Devolver" choice at its source, `"!item.x"` on the grant, a re-grant while its quest is
open. Oil description: rapeseed oil (*óleo de colza*) was the good lamp oil (fact-check 19).

## 5. Flags and their echoes

`forja_paciente`, `acolheu_estrangeiro`, `dois_caminhos` (decisions, plain names). Each is echoed at least once
outside its line: Samurai and a castle-town line for A; Agricultora and Náufrago for B; Monge and Ator de Nô for
C; Susanoo's ending lines and the recap card for all three.

## 6. Talkers and props (DialogueAsset file names in `Assets/_Atlas/Environment/Japan/Dialogue/`)

People (scene object name → file): Samurai → `Samurai`; Miko → `Miko`; Monge → `Monk`; Mestre do Chá →
`Tea Master`; Agricultora → `Farmer`; Pescador → `Fisherman`; Ferreiro → `Swordsmith`; Ator de Nô →
`Noh Actor`; **new** Viajante → `Traveler` (the existing mute Viajante at V(9, 8) becomes a talker); **new**
Náufrago → `Castaway` (beside the fishing-village piers, hidden until `line_b.lit`); **new** Susanoo →
`Susanoo` (on the island stage, hidden until `battle`).

Props (scene object name → file): Estátua de Jizō → `Jizo Statue`; Trouxa do Viajante → `Lost Luggage`;
Pilha de Carvão → `Charcoal Pile`; Jarro de Óleo → `Oil Jar`; Lanterna do Cais → `Harbor Lantern`;
Chōzuya → `Chozuya`; Torii do Mar → `Sea Torii`; Rocha Sagrada → `Sacred Rock`.

Each needs ContentCheck rows: before, after, holding the wanted item, holding another, each decision, after
`sea_torii_gate`, after `battle`.

## 7. Minigame content (set by the scene setup on the station)

- Ferreiro, Sequence, title "A forja da katana", steps in order: "Aquecer o aço tamahagane no fogo de carvão" ·
  "Martelar e dobrar o aço muitas vezes" · "Dar forma à lâmina" · "Cobrir de argila: grossa nas costas, fina no fio" ·
  "Temperar: mergulhar a lâmina quente na água". Hint: the hamon appears where the clay was thin.
- Lanterna do Cais, Balance, title "A chama do cais", hint "Segure ESQUERDA e DIREITA para proteger a chama do vento.
  Enquanto ela ficar na faixa, a luz cresce e os barcos a veem; fora dela, a chama baixa e você recomeça."
- Chōzuya, Sequence, title "A purificação", steps: "Concha na mão direita: lavar a mão esquerda" · "Concha na mão
  esquerda: lavar a mão direita" · "Água na palma da mão esquerda: enxaguar a boca, sem encostar na concha".
- Rocha Sagrada, Sequence, title "O ramo de sakaki", steps: "Fincar o ramo de sakaki diante da rocha" ·
  "Pendurar a joia magatama nos ramos de cima" · "Pendurar o grande espelho nos ramos do meio". Hint: "como os deuses
  fizeram diante da caverna".

## 8. Duel

`Levels/JapanBattle.asset`, filled by `Editor/Battle/JapanBattleContent.cs`: Fúria vs Serenidade, Atacar
(katana), Lembrar (the three objects, flags above), Itens (matcha, onigiri), moves Tempestade sem fim / Expulsão
do céu / Oito cabeças. Wired by `BattleSetup.SetupJapanScene(scene)`; the arena is armed.

## 9. Ownership (parallel agents, disjoint files)

| Agent | Files |
|---|---|
| Minigame | `Scripts/Core/SequencePuzzle.cs`, `Scripts/UI/MinigameStation.cs`, `MinigameBoards.cs`, minigame tests |
| Battle | `Scripts/Core/Battle/*`, `Scripts/Battle/*`, `Editor/Battle/*`, `PauseMenuController.cs`, `LevelDefinition.cs`, `ProgressSummary.cs` |
| Content data | `Editor/Japan/JapanContent.cs` (POIs, base context; old dialogues and `Nodes()` removed), NEW `Editor/Japan/JapanNarrative.Nodes.cs`, `.Journal.cs`, `.Recap.cs`, NEW `Editor/Japan/JapanItemSetup.cs` |
| Dialogue | NEW `Editor/Content/DialogueAuthoring.cs`, `Editor/Mesopotamia/MesopotamiaContent.Talk.cs`, NEW `Editor/Japan/JapanNarrative.People.cs`, `.Props.cs`, NEW `Editor/Japan/JapanContentCheck.cs` |
| Scene | NEW `Editor/Japan/JapanNarrativeSetup.cs`, `Editor/Japan/JapanSceneBuilder*.cs`, NEW `Tests/SceneEditMode/JapanSceneWiringTests.cs` |

Shared API between them: `internal static partial class JapanNarrative` in namespace `Atlas.EditorTools.Japan`;
`JapanNarrative.Nodes()`, `.Quests()`, `.Items` (KeyItem[]), `.WriteRecap(LevelDefinition)` (content data);
`JapanNarrative.Dialogues` table and `JapanNarrative.WriteDialogues()` writing every asset of §6 (dialogue);
`JapanItemSetup.UpdateAllContent()` menu `Atlas/Japan/Update All Content` (content data: level asset, then
`WriteDialogues()`, then POI facts); `JapanNarrativeSetup.Setup()` menu `Atlas/Japan/Setup Narrative In Scene`,
called at the end of `JapanSceneBuilder.Build()` (scene).
