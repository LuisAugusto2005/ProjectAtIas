# Greece narrative spec (the contract every agent codes against)

Branch `feat/greece_narrative`, cut from `feature/japan_narrative` (2026-11-30): the shared systems it reuses
(DialogueAuthoring, Sequence, the quest trail, BattleSetup per level) only exist there. This file adapts
`Docs/design/GREECE.md` to the structure Uruk and Japan ship today. Where they disagree, **this file wins**. Every
rule in the root `CLAUDE.md` about content (state matrix, openers, option order, mission items, echoes, "the game
remembers", no invented history) applies unchanged: Greece is the third user of the same systems.

Map coordinates: the code wins (`Editor/Greece/GreeceSceneBuilder.cs` constants; zones in `design/GREECE.md` §1).

## 1. Decisions taken

| # | Decision | Why |
|---|---|---|
| D1 | Two main quests: `discovery` (one step, `hellas.news`, reached on hello by **every** speaking NPC) and `crown` (the rest). | Uruk and Japan's shape. |
| D2 | The herm's question is optional and locks nothing. Right answer reaches `herm_gate` (Hermes' blessing), in no quest. Wrong / "não sei" starts the Viajante's side quest. | "Nothing locked behind a conversation". |
| D3 | The stair to the temple opens for **one** branch (the truce stone, three options with `!` guards). The crown and the column on the summit, and so the duel, need **all three**. | Same as Japan's torii / sacred rock (user decision 2026-11-26): the crown is made of three. |
| D4 | One new generic minigame, `MinigameKind.Match` (`MatchPuzzle`, `MatchBoard`): put each thing in its place, several things may share one. Used for counting the ostraka (line A) and for the gods' symbols (line C). The phalanx (line B) is the existing `Balance`; the column (final) is `Sequence`. | The design's puzzles are matching and counting; an arbitrary order teaches nothing. |
| D5 | The design's "Oleiro asks you to write a rival's name" is framed through the Aristides anecdote (Plutarch): the potter cannot write well and asks the player to scratch the name on **his** shard. Returning the shard (`voto_proprio` = true) vs writing the rival out of spite (= false). The player is a foreigner and does not vote: the Oleiro says so. | A foreigner voting would be false; asking someone to write is attested. |
| D6 | The spear and shield are not handed over on contact (CLAUDE.md: the tool comes from the place that has it): they come from the weapon rack at the far end of the training ground. | Route rule. |
| D7 | The "race through the villages" is the route of line B after the phalanx: Lícon appears fallen on the way to Pitane; the decision is made at him, the branch is given by the Jovem Espartana. | Design's decision kept, made physical. |
| D8 | The access quest is an escort: the Viajante asks to be taken to the olive groves; he follows at his own pace and is there (relocated) when the player crosses the escort trigger (`greece_olive_path`, which only counts during the escort). He then tells the olive myth. | Design's "levar até os oliveirais"; no follower AI (the placeholder NPC has no walk cycle). |
| D9 | Three side quests, not four: olives (Colhedora), black broth (Veterano, mess hall), chorus mask (Ator, theatre). The Pireu's voice is the Marinheiro, who is line C's second side of the myth. | The design's trireme side quest had no item that teaches anything; the Marinheiro covers the Pireu. |

## 2. Quest nodes (ids are the contract)

Optional nodes (explore.*, access_quest, herm_gate, side.*, lore.*, echo.*, decision.*) have **no** objectiveText.

| Node | requires | reached by | effects |
|---|---|---|---|
| `start` | | session start | Navin intro (setting, Zeus, the crown, the truce, controls) |
| `hellas.news` | start | hello to any speaking NPC | |
| `explore.*` (12) | start or their city | their POI | none |
| `access_quest` | start | herm: wrong answer / "não sei"; or Viajante "Como posso ajudar?" | |
| `access_quest.asked` | access_quest | Viajante "Como posso ajudar?" | escort starts |
| `access_quest.found` | access_quest.asked | POI `greece_olive_path` (requiresNode `access_quest.asked`) | Viajante relocated under the olives |
| `herm_gate` | start | herm: "Atena" | |
| `hub` | start | POI `greece_crossroads` (four boxes on the four roads) | Navin: three paths, tracker, V |
| `line_a.contact` | hub | Oleiro, "Como posso ajudar?" | |
| `line_a.counted` | line_a.contact | Match at the Urna dos Óstracos (`opensOnChoice "line_a"`) | tie 4-4-2 |
| `line_a.complete` | line_a.counted | decision at the Oleiro | grants `fragment_a`; sets `voto_proprio`; reaches `decision.a.own` / `decision.a.potter` |
| `line_b.contact` | hub | Jovem Espartana, "Como posso ajudar?" | |
| `line_b.armed` | line_b.contact | weapon rack "Pegar uma lança e um escudo" | grants `item.spear` (spear and shield appear on the player) |
| `line_b.phalanx` | line_b.armed | Balance on the Jovem Espartana (`opensOnChoice "line_b"`) | Lícon appears on the road to Pitane |
| `line_b.race` | line_b.phalanx | decision at Lícon | sets `falange`; reaches `decision.b.help` / `decision.b.alone` |
| `line_b.complete` | line_b.race | Jovem Espartana "Voltei da corrida." | grants `fragment_b` |
| `line_c.contact` | hub | Sacerdotisa de Atena, "Como posso ajudar?" | |
| `line_c.symbols` | line_c.contact | Match at the Altar de Atena (`opensOnChoice "line_c"`, choice requires `item.symbols`) | removes `item.symbols` |
| `line_c.complete` | line_c.symbols | decision at the Sacerdotisa | grants `fragment_c`; sets `ouviu_os_dois`; "Ouvi também o Marinheiro" needs `line_c.sailor` |
| `line_c.sailor` | line_c.contact | Marinheiro (Pireu), info option | lore |
| `stair_gate` | hub | truce stone: "Mostrar um ramo" (3 options, `!` guards) | stair `QuestGate` opens, stair lightning stops |
| `summit` | stair_gate | POI `greece_temple_ruins` | |
| `final_puzzle` | summit | Sequence at the Coluna Caída (`opensOnChoice "final"`, needs the three branches) | the column stands |
| `battle` | final_puzzle | duel victory | Zeus on the platform, the storm stops |
| `ending` | battle | Zeus: "Esta coroa é sua." | portal opens |
| `side.olives` / `side.mess` / `side.theater` | hub | Colhedora / Veterano / Ator | `item.olives` / `item.broth` / `item.mask` |

Lore nodes (journal only): `lore.herm`, `lore.olive_myth`, `lore.olympia` (start); `lore.ostracism`, `lore.pottery`,
`lore.citizens`, `lore.agoge`, `lore.girls`, `lore.walls`, `lore.aspis`, `lore.kings`, `lore.syssitia`,
`lore.parthenon`, `lore.chalkioikos`, `lore.artemis`, `lore.trireme`, `lore.salamis`, `lore.theater`, `lore.oil`
(hub). Echo markers: `echo.actor.a`, `echo.sailor.a`, `echo.veteran.b`, `echo.licon.b`, `echo.picker.c`,
`echo.traveler.c`.

## 3. Quests (tracker)

- `discovery` "Descubra o que está acontecendo nas estradas": `ask` [hellas.news].
- `crown` "Reúna os 3 ramos da coroa e enfrente Zeus": `crossroads` [hub]; `line_a` "O voto, em Atenas"
  [contact, counted, complete]; `line_b` "O treino, em Esparta" [contact, armed, phalanx, race, complete]; `line_c`
  "Os deuses de todos" [contact, symbols, complete]; `stair` [stair_gate]; `summit` [summit, final_puzzle]; `duel`
  [battle]; `ending` [ending].
- Side: `traveler` "O Viajante perdido" [access_quest, access_quest.asked, access_quest.found]; `olives`; `mess`;
  `theater`.

## 4. Items

| id | name (PT-BR) | kind | source | consumer |
|---|---|---|---|---|
| `fragment_a` | Ramo de Atenas | objective | line_a.complete | truce stone, column, duel |
| `fragment_b` | Ramo de Esparta | objective | line_b.complete | truce stone, column, duel |
| `fragment_c` | Ramo dos deuses | objective | line_c.complete | truce stone, column, duel |
| `item.symbols` | Cesta de símbolos | mission | basket by the Propylaea (Acropolis top, west) | Athena's altar (`line_c.symbols`) |
| `item.spear` | Lança e escudo | kept (weapon) | weapon rack, training ground | duel Attack; visible on the player |
| `item.olives` | Azeitonas | kept (consumable) | side.olives | duel (Heal 25) |
| `item.broth` | Caldo negro | kept (consumable) | side.mess | duel (Heal 30) |
| `item.mask` | Máscara do coro | kept (consumable) | side.theater | duel (Boost 15) |

Objective noun "ramo", strip title "Ramos da coroa".

## 5. Flags and their echoes

`voto_proprio` (Ator, Marinheiro), `falange` (Veterano, Lícon), `ouviu_os_dois` (Colhedora, Viajante). Zeus's
ending lines and the recap card echo all three. Duel: `voto_proprio` ExtraPower / weak + counter; `falange` the new
`MemoryBonus.Guard` (Lícon's shield absorbs the next blow); `ouviu_os_dois` Heal.

## 6. Talkers and props (DialogueAsset files in `Assets/_Atlas/Environment/Greece/Dialogue/`)

People: Oleiro → `Potter`; Jovem Espartana → `Spartan Girl`; Sacerdotisa de Atena → `Priestess` (the builder's
Sacerdotisa on the Acropolis, renamed); Marinheiro → `Sailor`; Viajante → `Traveler`; Colhedora de Azeitonas →
`Olive Picker`; Veterano → `Veteran` (the builder's Espartano at the mess hall, renamed); Ator → `Actor`; **new**
Lícon → `Licon` (hidden until `line_b.phalanx`); **new** Zeus → `Zeus` (hidden until `battle`).

Props: Herma → `Herm`; Urna dos Óstracos → `Ostraka Urn`; Suporte de Armas → `Weapon Rack`; Cesta de Símbolos →
`Symbols Basket`; Altar de Atena (Setup) → `Athena Altar` (wraps the map's altar); Marco da Trégua → `Truce Stone`;
Coluna Caída → `Fallen Column`.

## 7. Minigames

- Urna dos Óstracos, Match "A contagem dos óstracos": ten shards onto three names (Dêmon 4, Fílon 4, Êucles 2). The
  names are invented citizens, not historical candidates.
- Jovem Espartana, Balance "A falange": 5.5 s, band 0.25, drift 0.5 (between the shaduf and the harbour lantern).
- Altar de Atena, Match "Cada deus com o seu símbolo": oliveira, coruja → Atena; tridente → Poseidon; raio → Zeus;
  arco → Ártemis.
- Coluna Caída, Sequence "A coroa e a coluna": tambor direto no piso (sem base), tambores empilhados, capitel,
  arquitrave.

## 8. Duel

`Levels/GreeceBattle.asset`, filled by `Editor/Battle/GreeceBattleContent.cs`: Ira vs Coragem, Atacar (lança),
Lembrar (the three branches), Itens (azeitonas, caldo negro, máscara), moves Raio (`Bolt`), Trovão do Olimpo
(`Thunder`), Juízo dos deuses (`Judgement`). Wired by `BattleSetup.SetupGreeceScene(scene)`.

## 9. Scene

`GreeceSceneBuilder.NarrativeSetup.Setup()` (**Atlas > Greece > Setup Narrative In Scene**), called at the end of
**Build Greece Scene**. Content: **Atlas > Greece > Update All Content**, **Check Content**. The builder also makes
"Tempestade de Zeus" (clouds, lightning, a local grade) over the temple mountain: the level's landmark, switched off
by `battle`.
