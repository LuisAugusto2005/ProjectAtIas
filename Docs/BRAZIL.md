# Brazil level

Built on 2026-11-23 (branch `feat-combat`, uncommitted). Same "logic" as Greece and Japan: one editor builder
generates the whole scene, the level data (`LevelDefinition`, POIs, dialogues) is created once and then kept, and the
boss arena (Tupã's crater) is wired but **disarmed** until its battle exists.

- Build: **Atlas > Brazil > Build Brazil Scene**, or batch
  `-executeMethod Atlas.EditorTools.Brazil.BrazilSceneBuilder.BuildBatch`.
- Check without the editor: **Atlas > Brazil > Capture Views To Logs**, or batch
  `-executeMethod Atlas.EditorTools.Brazil.BrazilViewCapture.CaptureBatch -captureDir <folder> [-captureOnly <part>]`.
- Planet menu: the "Brasil" region is unlocked and loads `Brazil` (`GlobeMenuSetup`, run **Atlas > Globe Menu > Setup
  Regions** or batch `-executeMethod Atlas.EditorTools.GlobeMenuSetup.SetupMenuScene`).
- Code: `Assets/_Atlas/Editor/Brazil/` (`BrazilSceneBuilder*.cs`, `BrazilArchitecture.cs`, `BrazilContent.cs`,
  `BrazilViewCapture.cs`). Generated assets: `Environment/Brazil/` (meshes, materials, terrain, tree prefabs, textures,
  POIs, dialogues), `Levels/Brazil.asset`, `CulturalScenes/Brazil.unity`.
- Player outfit: `Models/Player/Brazil/Brazil.glb` (no rig) -> `Tools/Blender/build_player_outfits.py --only Brazil`
  -> `Brazil/Body/PlayerBrazil.fbx`; `PlayerCharacterAssets.Brazil` (bow and arrow carried on the back),
  **Atlas > Player > Use Brazil Model In Open Scene**.

## Setting

The Atlantic Forest on the coast of Brazil around 1500, when the first Europeans arrived. The village is inspired, in a
simplified way, by the coastal Tupi-speaking peoples (such as the Tupinambá) as described in the 16th-century
accounts (Hans Staden 1557, Jean de Léry 1578, the Jesuit letters) and later studies. It does not portray one
specific people, and the base context says so. The texts also say that Indigenous peoples are not in the past (IBGE
2022 census: about 1.7 million people declared themselves Indigenous; 2010 census: 305 peoples, 274 languages).

**Tupã.** The texts do not present Tupã as a Tupi "supreme god". What the sources agree on: the name is linked to
thunder in Tupi and Guarani; Nóbrega wrote in 1549 that the Tupinambá called thunder Tupã; the Jesuits (Anchieta)
used the name for the Christian God when teaching in Tupi; historians debate what Tupã meant before that, and in many
Guarani traditions the creator is Nhanderu. In the game the crater is "the place of Tupã" (thunder that rolls under a
clear sky, an endless night). Any boss characterisation built on it should keep that framing.

## Map (north = +Z, metres; spawn at the origin like the other levels)

Shape (unlike Japan's valley open to the sea and Greece's hourglass between gulf and mountains): a dense forest
ringed by forested ranges, crossed by a river that falls from a cliff in the north-west and widens into a lagoon in
the south-west. Playable area x +-230, z -230..250 (barriers); the terrain is 820 m and its outer band is forested
ranges.

| Zone | Where | What is there | Dialogue NPC | POI |
|---|---|---|---|---|
| Arrival clearing | 0, 0 | stone platform painted red (urucum) and black (jenipapo), standing stones, giant landmark trees, trails out in five directions | — | `brazil_mata_atlantica` (on the west and south-east trails) |
| Village | 0, 105 (north) | palisade of pointed stakes (gates W, S, E), five malocas (barrel-vaulted thatch longhouses, doors to the plaza), plaza with a fire and benches, moquém, cauim jars, pounding place, hammock shelter, drying platforms, bow rack | Morubixaba (plaza), Pajé (north maloca), Artesã (west), Ancião (east, bench circle) | `brazil_povos_tupi` (gates), `brazil_aldeia`, `brazil_pintura`, `brazil_lingua_tupi` |
| Manioc field (roça) | 95, 105 (east) | manioc plants among charred logs and stumps (coivara), dead trunks, flour house (tipiti, grating board, trough, clay oven, baskets of roots) | Agricultora | `brazil_roca` |
| River and canoe landing | -73, 108 (west) | canoes (bark / dug-out), a canoe being made, fish traps, shelter | — | `brazil_rio` |
| Waterfall | -134, 234 (north-west) | river falling from a 30 m cliff into a pool, spray | — | `brazil_cachoeira` |
| Lagoon and fishing camp | -112, -62 / -78, -54 (south-west) | hammocks on posts, moquém, canoes, traps, water hyacinths, reeds | Pescador | `brazil_rede` |
| Log bridge and rock lookout | -88, 40 / -178, 18 (west) | a giant fallen trunk across the river; a granite dome 32 m high above the canopy, climbed by a long ramp | — | `brazil_mata_atlantica` (on top) |
| Pau-brasil grove | 55, -45 (south-east) | pau-brasil trees, felled logs with red heartwood, stumps | — | `brazil_pau_brasil` |
| Crater of Tupã | 128, -112 (south-east) | sinkhole 26 m deep: purple crystal walls with a hanging fringe, spiral ramp (300°, ~9°) from the north rim, three glowing pools, mossy mound with a spiral; its own night (local volume, moon, stars, fireflies, clouds, lightning) | — | `brazil_tupa` |

The forest uses the terrain's tree system (`Environment/Brazil/Trees/*.prefab`, ~22 prototypes: emergent giants
with buttress roots and lianas, canopy trees, juçara palms, tree ferns, embaúbas, ipês in flower, shrubs). Ferns,
bromeliads, heliconias and grass are merged meshes ("Sub-bosque"). The terrain trees log "must use the Nature/Soft
Occlusion shader" warnings: harmless (billboards are off, `treeBillboardDistance` 2000), but noisy.

Fight wiring (`BossArena`, armed by the `BattleController` at load since `battle` requires only `start`):
`Gatilho da Luta` on the floor, `Portão de Cristal` (the arena's **own** slab, which rises 4.2 m across the ramp
near its foot when the fight starts, to hold the player in — it is not a quest gate and never refuses entry), `Barreiras da Luta` (ring on the floor edge),
`Ponto do Chefe` on the mound, `Ponto do Jogador` facing it.

## Open items

- Walk it in play mode: the ramp of the rock lookout (about 24°), the log bridge, the crater ramp and its rim
  barriers, the waterfall pool, NPCs standing in canoes.
- The crater floor is dark; tune `Brazil Crater Night Post Processing` and the `Luar` / pool lights by eye.
- The NPCs are the shared placeholder ("cube guy") tinted with the palette, like the other levels.
- The narrative is **implemented** (2026-11-30): quests, items, the four minigames, the four decisions and the
  Tupã duel. Line B's minigame is the `Fishing` kind, added for this level (2026-12-01): a Stardew-style line on
  the Pescador, in place of the canoe's `Balance`. The quest tree is [design/BRAZIL.md](design/BRAZIL.md); the implementation contract — node ids, item
  ids, minigame settings, file ownership — is [BRAZIL_NARRATIVE_SPEC.md](BRAZIL_NARRATIVE_SPEC.md), and it wins
  wherever it and the design doc disagree. **There is no quest gate on the crater**: the ramp runs to the floor
  from the first minute and the duel can be attempted unprepared; the quests buy advantage in the fight, not entry
  (see the Brazil section of the root `CLAUDE.md`).
- Review the facts (POIs and dialogues) with the team, as for the other levels.
