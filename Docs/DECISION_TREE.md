# Decision tree

Visual version of the level flow in [HANDOFF_MESOPOTAMIA.md](HANDOFF_MESOPOTAMIA.md) section 3, colored by what the build does today ([PROGRESS.md](PROGRESS.md), checkpoint 4). GitHub and VS Code (Markdown Preview Mermaid Support) render the diagrams.

## Game flow (all levels)

Each region on the level-select planet is one culture with its own boss. The boss is the region's AI, which took the form of a figure from that culture's myths. Mesopotamia, Japan and Greece have scenes in `main`; Brasil does not yet. The full design trees of the three levels, all on the same template and with images for the GDD, live in [design/README.md](design/README.md). This file keeps the build-status view of Mesopotamia.

```mermaid
flowchart LR
  MENU([Level select: planet with regions]) --> BR[Brasil]
  MENU --> JP[Japão]
  MENU --> ME[Mesopotâmia]
  MENU --> GR[Grécia]
  BR --> BR_B[[boss: Tupã]]
  JP --> JP_B[[boss: Susanoo]]
  ME --> ME_B[[boss: Gilgamesh]]
  GR --> GR_B[[boss: Zeus]]
  BR_B & JP_B & ME_B & GR_B -->|level complete| MENU

  classDef done fill:#1f7a3a,stroke:#0d3d1c,color:#fff
  classDef partial fill:#b8860b,stroke:#5c4306,color:#fff
  classDef planned fill:#555,stroke:#222,color:#ddd,stroke-dasharray:4 3
  class MENU done
  class ME partial
  class BR,JP,GR,BR_B,JP_B,ME_B,GR_B planned
```

## Mesopotamia (Uruk)

Converging graph: three lines in any order, joined at the Eanna gate. Decisions set flags that change the battle, never the ending.

```mermaid
flowchart TD
  S([start: Navin wakes the player]) --> G1{city_gate: Gate Guard question}
  S -.->|optional| EXO
  subgraph EXO [explore: optional, outside the walls]
    O1[explore.harbor] --- O2[explore.walls] --- O3[explore.brickworks] --- O4[explore.date_palms]
  end
  EXO -.->|gives the answer| G1
  G1 -->|correct| H((hub: market))
  G1 -->|wrong / unknown| Q0[access_quest: Boatman tells the answer]
  Q0 -->|answers again| H

  H --> A1 & B1 & C1
  subgraph LA [line_a: writing, east]
    A1[contact: Scribe] --> A2[investigate] --> A3[puzzle: base-60 receipt] --> A4{{decision: truth or king's order}} --> A5[/fragment_a + memoria_fiel/]
  end
  subgraph LB [line_b: barley, northeast]
    B1[contact: Farmer] --> B2[investigate] --> B3[puzzle: shaduf and sluices] --> B4{{decision: share the water?}} --> B5[/fragment_b + scimitar + partilha/]
  end
  subgraph LC [line_c: sky, west]
    C1[contact: Priest of Anu] --> C2[investigate] --> C3[puzzle: relight the White Temple] --> C4{{decision: hear the Priestess too?}} --> C5[/fragment_c + ouviu_os_dois/]
  end
  H -.-> SQ[side quests: apprentice, brickworks, residents, merchant]

  A5 & B5 & C5 --> G2{eanna_gate: 3 fragments?}
  G2 -->|missing| R1([back to the market])
  G2 -->|yes| E1[courtyard: Priestess] --> P4[final_puzzle: cone mosaic] --> BT[[battle: memory duel vs Gilgamesh]]
  SQ -.->|items| BT
  BT -->|lose| R2([retry from the courtyard])
  BT -->|win| END([ending: tablet in the wall, portal on the ziggurat])

  classDef done fill:#1f7a3a,stroke:#0d3d1c,color:#fff
  classDef partial fill:#b8860b,stroke:#5c4306,color:#fff
  classDef planned fill:#555,stroke:#222,color:#ddd,stroke-dasharray:4 3
  class S,O1,O2,O4,H,A1,B1,C1,E1 done
  class G1,A5,B5,C5,G2,P4,BT,END partial
  class O3,Q0,A2,A3,A4,B2,B3,B4,C2,C3,C4,SQ planned
  class R1,R2 partial
```

| Color | Meaning |
|---|---|
| Green | Node exists in `Mesopotamia.asset` and the player reaches it today (by entering a POI) |
| Yellow | Node exists in the level data, but nothing reaches it yet (needs puzzles, gates or battle). `city_gate` is reached by entering the market, a stand-in until the guard question exists |
| Gray, dashed | Not created yet |

The pause menu with the Navigator chat is available from every node.
