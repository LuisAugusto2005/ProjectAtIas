# Feudal Japan level

Built on 2026-11-17 (branch `feat-japan`). Same "logic" as Greece: one editor builder generates the whole scene, the
level data (`LevelDefinition`, POIs, dialogues) is created once and then kept, and the boss arena is wired but
**disarmed** until its battle exists.

- Build: **Atlas > Japan > Build Japan Scene**, or batch
  `-executeMethod Atlas.EditorTools.Japan.JapanSceneBuilder.BuildBatch`.
- Check without the editor: **Atlas > Japan > Capture Views To Logs**, or batch
  `-executeMethod Atlas.EditorTools.Japan.JapanViewCapture.CaptureBatch -captureDir <folder> [-captureOnly <part>]`.
- Planet menu: **Atlas > Japan > Link Region Menu To Japan Scene** points the "Japão" hotspot of `SampleScene` at
  `Japan` (it used to open `POIScene`).
- Code: `Assets/_Atlas/Editor/Japan/` (`JapanSceneBuilder*.cs`, `JapanArchitecture.cs`, `JapanContent.cs`,
  `JapanViewCapture.cs`), `Scripts/Environment/LightningFlash.cs`. Generated assets: `Environment/Japan/`,
  `Levels/Japan.asset`, `CulturalScenes/Japan.unity`.

## Setting

Early Edo period (about 1600 to 1650, approximate): the Tokugawa peace after Sekigahara (1600) and the shogunate
(1603). Chosen because castles like Himeji (keep finished 1609), castle towns, Noh, the tea ceremony of Sen no Rikyu
(d. 1591), Inari shrines and Buddhist temples all fit in it. The map squeezes places that were far apart into one
valley, and the base context says so.

## Map (north = +Z, metres; spawn at the origin like the other levels)

Redesigned on 2026-11-22: the first layout (800 m, river down the middle and the sea along the east side) looked too
much like Greece and felt big and empty. Now it is a **compact valley closed by mountains to the west, north and
east, opening onto the sea to the south**, with a bay to the south-east and a cape between the bay and the open sea.
The playable area is 560 x 560 m (invisible barriers at +-280 m); the terrain is 840 m, and the outer 140 m on each
side is only scenery: tall wooded peaks to the west and east, lower hills to the north (so Mount Fuji shows over
them), the river coming down a gorge in the north.

| Zone | Where | What is there | Dialogue NPC | POI |
|---|---|---|---|---|
| Crossroads | 0, 0 | arrival platform, cherry ring, two Jizo statues under a roof, milestone, roadside tea stall | (Viajante, silent) | `japan_sakura` |
| Castle town | -5..35, 25..90 (north) | main street of machiya (lattice fronts, noren), market square with stalls, fire lookout tower, notice board, well, two samurai residences, street lanterns | Ferreiro (forge) | `japan_castle_town`, `japan_forge` |
| Castle | 0, 150 (north) | hill with a moat and a south causeway + outer gate; stone walls (ishigaki, concave "fan" slope) around a plateau 12 m up; white plaster walls; 5-roof keep (tenshu) with dormer gables and golden shachihoko; 3 corner turrets; stair and gatehouse on the **east** side | Samurai (gate) | `japan_castle` |
| Inari shrine | 130, 150 (north-east) | hill 16 m; path with a tunnel of vermilion torii from the shrine road; haiden, honden, chozuya, kitsune pair, lanterns, ema rack, sacred tree with shimenawa, Noh stage, lookout deck facing Fuji (north-west) | Miko, Ator de Nô | `japan_inari_shrine`, `japan_noh`, `japan_fuji` |
| Temple | -140, 105 (north-west, across the river) | clay-walled precinct, gate (sanmon) facing east, main hall (hondo), five-storey pagoda, bell tower with log striker, karesansui with 15 rocks in 5 groups and a viewing deck, incense burner | Monge | `japan_temple`, `japan_zen_garden` |
| Tea garden | 100, 45 (east) | bamboo fence with the gate on the west side, tea house with nijiriguchi, pond with a red arched bridge, tsukubai, stepping stones, lanterns, maples, azaleas | Mestre do Chá | `japan_tea_house` |
| Bamboo grove | 158, 51 (east of the tea garden) | dense grove with a path through it | | `japan_bamboo` |
| Rice village | -132, -52 (south-west) | flooded paddies from the coast up to the temple road, canal from the river with a water wheel, thatched minka, two kura, little Inari shrine with torii and foxes, drying racks, scarecrows | Agricultora | `japan_rice`, `japan_village` |
| Fishing village | 124, -40 (head of the bay) | three piers running south, harbour lantern (tomyodai), moored boats (bobbing) and sail boats in the bay, fishermen's houses with stone-weighted roofs, net racks, stall | Pescador | `japan_harbor` |
| Cape | 35..72, -130..-222 (south) | road along the cape lined with black pines, boats pulled up on the beach, a wayside shrine; the bridge to the island leaves from its east side near the tip | (Pescador, silent) | |
| Fields | tea field -32, -83; farmstead 60, -47 | tea field (chabatake) with rows of trimmed hedges and two pickers; farmhouse with well, scarecrow and vegetable plots by the harbour road | | |
| Roads | everywhere | stone lanterns every ~26 m, pairs of Jizo at the forks, four little hokora with a red torii, benches; cherry trees along the first 70 m of each road out of the crossroads; small woods north of the castle | | |
| River | north to south-west | down a gorge from the north, past the temple, under the plank bridge (north-west road) and the red arched bridge (west road, seen from the spawn), to the sea west of the village | | |
| Mount Fuji | -420, 1500 | backdrop cone (400 m, far outside the playable area); seen through a saddle in the northern hills from the shrine lookout (no trees grow in that line of sight) and through the river gorge from the west road | | |
| Susanoo's island | 175, -190 (in the sea, south-east) | see below | | `japan_sea_torii`, `japan_storm_island` |

## Boss arena: Susanoo's storm island (no battle yet)

Susanoo is the storm and sea god of the Kojiki and Nihon Shoki, so the arena is an island out at sea under a storm
that never ends, and every piece of it points at his myths:

- **Long bridge through a sea torii.** A 15 m vermilion torii with auxiliary legs stands in the water, like the one
  at Itsukushima, whose shrine is dedicated to three sea goddesses counted as Susanoo's daughters.
- **Zigzag stair** (4 flights x 30 steps) up the cliff to a plateau 25 m high.
- **Octagonal stone stage with the eightfold fence (yaegaki) and eight gates, a straw-wrapped sake vat at each**:
  the trap Susanoo set for the eight-headed serpent Yamata no Orochi.
- **Sacred rock (iwakura) wrapped in a giant shimenawa** at the back, a weathered torii at the entrance, broken stone
  lanterns, wind-bent pines.
- **Storm**: dark clouds swirling over the island, rain, sea spray around the cliffs, lightning flashes with a bolt
  (`LightningFlash`).

Wiring is the same as Greece and Mesopotamia: `BossArena` on `Gatilho da Luta` with `armed = false`, a stone slab
buried in the top landing (`Portão da Arena`, rises 4.2 m to close the stair), `Barreiras da Luta` (8 invisible walls
around the octagon), `Ponto do Chefe` / `Ponto do Jogador`. To do with the battle: arm it, hook `onFightStarted`
and `Clear()`, add Susanoo's model, decide whether the sake vats / Kusanagi sword play a part.

## Player outfit (`Japan.glb`)

The artist rigged it on the shared skeleton (same bone names and rest pose as the Greek rig, checked to 4e-6).
`Tools/Blender/build_player_outfits.py -- --only Japan` writes `Models/Player/Japanese/Body/PlayerJapan.fbx`
(+ textures) without rewriting the Greek and Meso FBX files:

- Body weights come from the cleaned Greek body (every outfit bends the same way); the clothes keep the artist's
  weights after the usual leak cleanup. Hat and mask are rigid on the head, tablet and strap on the left forearm.
- The arm device (tablet + strap) in `Japan.glb` sat 1.71 source units (32 cm) further down the arm than on the
  other outfits, past the wrist on the back of the hand. Same meshes, so the build moves them to the Greek centres.
- The hakama is one tube split into two halves that follow each leg like wide trousers. A 3 cm band blends the leg
  weights across the front and back (the artist's switch was a single column of faces). A wider band uncovered the
  shin when the heel kicks up (tested 8 cm), so it stays narrow.
- When the legs part, the gap shows the far leg's inner side: the body faces hidden by the hakama (0.12 m above the
  soles to the hips) are split into `LegsJ`, a mesh in the hakama's shaded colour, so it reads as the inside of the
  trousers instead of bare skin.
- The katana in `Japan.glb` is a bare blade (red guard, wrapped hilt). The build adds a simple black scabbard (saya)
  around the blade, following its curve and coloured with a dark texel of the katana's own texture, and the prop is
  mounted **through the obi on the left hip, hilt forward**, the way samurai wore it (on the back it would also cut
  through the wide straw hat).
- `PlayerCharacterVisual.hideInFirstPerson` now also hides `Hat` and `Mask` in the pause close-up.

## Facts and sources

Player-facing facts live in `JapanContent.cs` (POI `facts`, dialogues). Checked against these sources on 2026-11-17:

- Susanoo, the cave of Amaterasu, the banishment, Yamata no Orochi (fence with eight gates, a vat of sake at each),
  Kusanagi: [Susanoo-no-Mikoto](https://en.wikipedia.org/wiki/Susanoo-no-Mikoto),
  [Yamata no Orochi](https://en.wikipedia.org/wiki/Yamata_no_Orochi),
  [Kusanagi no Tsurugi](https://en.wikipedia.org/wiki/Kusanagi_no_Tsurugi),
  [World History Encyclopedia](https://www.worldhistory.org/Susanoo/).
- Suga, Kushinada and the first waka: [Tales from "Kojiki" (nippon.com)](https://www.nippon.com/en/japan-topics/b11204/),
  [Izumo: The Land of Myths (MLIT)](https://www.mlit.go.jp/tagengo-db/en/R3-00186.html).
- Itsukushima's three goddesses, daughters of Susanoo: [Itsukushima Shrine](https://en.wikipedia.org/wiki/Itsukushima_Shrine),
  [shrine history](https://itsukushimajinja.jp/en-sp/history.html), [Munakata Taisha](https://en.wikipedia.org/wiki/Munakata_Taisha).
- Himeji (rebuilt 1601 to 1609, "White Heron", never attacked, UNESCO 1993): [Himeji Castle history](https://himejicastle.jp/en/guide/history),
  [nippon.com guide](https://www.nippon.com/en/guide-to-japan/gu900254).
- Fushimi Inari (thousands of donated torii, Inari = rice, foxes as messengers with granary keys):
  [Go! Go! Nihon](https://gogonihon.com/en/blog/the-ten-thousand-gates-of-fushimi-inari-shrine/).
- Torii, chozuya, shimenawa, komainu: [World History Encyclopedia: Shinto Architecture](https://www.worldhistory.org/Shinto_Architecture/),
  [National Geographic](https://www.nationalgeographic.com/travel/article/japan-shrines-temples-shinto-buddhism-history).
- Koku (about 180 l, roughly one person's rice for a year; kokudaka for taxation): [Koku](https://en.wikipedia.org/wiki/Koku),
  [Kokudaka](https://en.wikipedia.org/wiki/Kokudaka), [nippon.com Japan Data](https://www.nippon.com/en/japan-data/h01683/).
- Sen no Rikyu (1522 to 1591), wabi-cha, the nijiriguchi (about 66 cm): [JAANUS: nijiriguchi](https://projects.mcah.columbia.edu/jaanus/record/nijiriguchi),
  [Yamamotoyama](https://yamamotoyama.co.jp/en/blogs/column/reading241).
- Noh (Kan'ami and Zeami, about 250 mask types, UNESCO list): [Government of Japan, Highlighting Japan](https://www.gov-online.go.jp/eng/publicity/book/hlj/html/201707/201707_03_en.html).
- Buddhism from Baekje in the 6th century (538 or 552), Horyu-ji: [World History Encyclopedia](https://www.worldhistory.org/article/1080),
  [Smarthistory: Asuka period](https://smarthistory.org/asuka-period).
- Ryoan-ji (15 rocks, at most 14 visible at once): [Smarthistory](https://smarthistory.org/ryoanji-peaceful-dragon-temple),
  [Japan Travel](https://www.japan.travel/en/spot/1145).
- Mount Fuji (3,776 m, last eruption 1707 with ash on Edo, UNESCO 2013): [Britannica](https://www.britannica.com/place/Mount-Fuji).
- Tamahagane from iron sand in the tatara, clay and the hamon: [Kiel University: Making a Japanese Sword](https://www.tf.uni-kiel.de/matwis/amat/iss/kap_b/backbone/rb_6_3.html).
- Sekigahara 1600, shogun 1603, castle towns: [World History Encyclopedia: Tokugawa Ieyasu](https://www.worldhistory.org/Tokugawa_Ieyasu/),
  [Edo Legacy Travel guide](https://edolegacytravel.metro.tokyo.lg.jp/guide/).

Widely documented but **not checked against a source in this session** (team: please review): hanami spreading to
commoners in the Edo period; cherry blossoms as a symbol of transience; shachihoko believed to protect against fire;
noren showing a shop is open; Edo fire lookout towers; Shirakawa-go on the UNESCO list in 1995; kura walls against
fire; hasa drying racks; Dejima; tomyodai harbour lanterns; joya no kane (108 strokes, 108 worldly desires); the
pagoda's origin in the stupa; the daisho; Hokusai's "Thirty-six Views of Mount Fuji"; the Tale of the Bamboo Cutter;
bamboo's growth speed; the pine painted on every Noh stage; the temizu steps; the three imperial treasures (sword,
mirror, jewel); Susanoo, Amaterasu and Tsukuyomi as siblings.

## Free models that match the style

The levels are flat-coloured low poly (Breath of the Wild-like); the project rule is free assets only (handoff
section 8). Licences below were read on each page on 2026-11-17; re-check before shipping.

| Model | Author | Licence | Link | Use for |
|---|---|---|---|---|
| Torii Gate | Quaternius | CC0 | [poly.pizza/m/7SyXZ62xR5](https://poly.pizza/m/7SyXZ62xR5) | torii tunnel, village shrine |
| Temple | Quaternius | CC0 | [poly.pizza/m/CE2Mn7lh6A](https://poly.pizza/m/CE2Mn7lh6A) | extra temple halls |
| Bamboo | Quaternius | CC0 | [poly.pizza/m/xBPj13w3JQ](https://poly.pizza/m/xBPj13w3JQ) | bamboo grove |
| Japanese Door | Quaternius | CC0 | [poly.pizza/m/t4otyljz8K](https://poly.pizza/m/t4otyljz8K) | shoji details, interiors |
| Shrine | Kay Lousberg (KayKit) | CC0 | [poly.pizza/m/tFxdxO5clk](https://poly.pizza/m/tFxdxO5clk) | small hokora |
| Stylized Nature MegaKit (116 models) | Quaternius | CC0 | [quaternius.com](https://quaternius.com/packs/stylizednaturemegakit.html) | rocks, flowers, trees (recolour canopies pink for sakura) |
| Pagoda | Poly by Google | CC-BY 3.0 | [poly.pizza/m/d1M5ncMBUDi](https://poly.pizza/m/d1M5ncMBUDi) | distant pagodas |
| Cherry tree | Poly by Google | CC-BY 3.0 | [poly.pizza/m/1FSDzk-LRdA](https://poly.pizza/m/1FSDzk-LRdA) | sakura variety |
| Big Sakura Bonsai | Michael Grönert | CC-BY 3.0 | [poly.pizza/m/3tAS6yAx3zN](https://poly.pizza/m/3tAS6yAx3zN) | tea garden, shrine |
| Toro (stone lantern) | Matt Newell | CC-BY 3.0 | [poly.pizza/m/0SguM8o_PMc](https://poly.pizza/m/0SguM8o_PMc) | lanterns |
| Japanese Stone Lamp | Flopsi | CC-BY 3.0 | [poly.pizza/m/5gZfOZIW92k](https://poly.pizza/m/5gZfOZIW92k) | garden lanterns |
| Japanese Torii (Itsukushima-like) | Jacques Fourie | CC-BY 3.0 | [poly.pizza/m/cXyQGUwmlA5](https://poly.pizza/m/cXyQGUwmlA5) | sea torii alternative |
| Japanese Toro (1.8k tris, textured) | André Bernardo | CC-BY 4.0 | [Sketchfab](https://sketchfab.com/3d-models/japanese-toro-afe883adeab045348b7dc9a038975feb) | hero lantern |
| Low Poly Japanese Houses (3 houses) | yarenkrmn | free, commercial use allowed, no resale | [itch.io](https://yarenkrmn.itch.io/low-poly-japanese-houses) | town houses (skip its modern poles) |

CC-BY models need a credit line (author, title, link, licence) in the game credits. Not recommended: "Asian Market
Assets" (annis15, itch.io) states no licence; "Mini Japan" (ely-dev) returned 404. Kenney has no Japanese pack.

To use one: import it under `Environment/Japan/Imported/`, make a prefab, and replace the matching recipe call in the
builder (manual edits to `Japan.unity` are lost on the next rebuild).

## Open items

- [ ] Walk the castle stair, the torii path (about 19 degrees) and the island zigzag in play mode.
- [ ] Walk the new layout in play mode: barriers along the coast and the bay, the cape road, the north woods.
- [ ] Susanoo battle, then arm `BossArena`.
- [ ] Quest flow beyond exploration nodes (like Greece, only `explore.*` nodes for now).
- [ ] Team review of the facts listed above as not checked.
