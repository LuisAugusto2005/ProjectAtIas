using System.Linq;
using Atlas.Core;
using Atlas.EditorTools.Content;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// Writes the Greece LevelDefinition: items, nodes, quests, recap. Idempotent: nodes and quests are replaced whole by
    /// <see cref="GreeceNarrative"/>, items by <see cref="Items"/>. Mirrors JapanItemSetup.
    /// </summary>
    internal static class GreeceItemSetup
    {
        private const string LevelPath = "Assets/_Atlas/Levels/Greece.asset";
        private const string PoiFolder = "Assets/_Atlas/Environment/Greece/POI";

        /// <summary>Every item of the level, in this order (spec section 4). Icons come from GreeceItemIcons.</summary>
        private static readonly KeyItem[] Items =
        {
            // Objective: the three branches of the olive crown.
            new KeyItem { id = "fragment_a", displayName = "Ramo de Atenas",
                description = "Um terço da coroa de oliveira selvagem, o kotinos. Caiu do céu com o raio que derrubou a urna da ágora." },
            new KeyItem { id = "fragment_b", displayName = "Ramo de Esparta",
                description = "O segundo terço da coroa: o prêmio da corrida no campo de treino de Esparta." },
            new KeyItem { id = "fragment_c", displayName = "Ramo dos deuses",
                description = "O último terço da coroa, caído no altar de Atena. Os deuses eram de todos os gregos." },

            // Mission: one source in the world, taken back by the node that uses it.
            new KeyItem { id = "item.symbols", displayName = "Cesta de símbolos", missionItem = true,
                description = "Os símbolos dos deuses que o raio derrubou do altar: um ramo de oliveira, uma coruja, um tridente, um raio e um arco." },

            // Kept: the weapon and the consumables. They stay with the player to the end.
            new KeyItem { id = "item.spear", displayName = "Lança e escudo",
                description = "A lança e o escudo redondo do hoplita, o aspis, do suporte do campo de treino de Esparta." },
            new KeyItem { id = "item.olives", displayName = "Azeitonas",
                description = "Um punhado de azeitonas dos oliveirais do cruzamento. Comida de viagem." },
            new KeyItem { id = "item.broth", displayName = "Caldo negro",
                description = "Uma tigela do caldo negro do refeitório comum de Esparta. Dizem que só espartano aguenta o gosto." },
            new KeyItem { id = "item.mask", displayName = "Máscara do coro",
                description = "Uma máscara de teatro, presente do Ator do Teatro de Dioniso." }
        };

        private static readonly string[] Kept = { "item.spear", "item.olives", "item.broth", "item.mask" };

        [MenuItem("Atlas/Greece/Setup Items")]
        public static void SetupItems()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null)
            {
                Debug.LogError($"[Itens] {LevelPath} não encontrado. Rode Atlas > Greece > Build Greece Scene antes.");
                return;
            }

            // Items: the ones in Items, in order. A generated icon wins; else the old one stays.
            GreeceItemIcons.GenerateAll(out var sprites);
            var old = (level.keyItems ?? new KeyItem[0]).ToDictionary(i => i.id, i => i);
            level.keyItems = Items.Select(item =>
            {
                var copy = new KeyItem
                {
                    id = item.id, displayName = item.displayName, description = item.description,
                    missionItem = item.missionItem, keptItem = Kept.Contains(item.id)
                };
                if (sprites.TryGetValue(item.id, out var sprite)) copy.icon = sprite;
                else if (old.TryGetValue(item.id, out var previous)) copy.icon = previous.icon;
                return copy;
            }).ToArray();

            level.baseContext = GreeceContent.BaseContext;
            level.nodes = GreeceNarrative.Nodes();
            level.quests = GreeceNarrative.Quests();
            DialogueAuthoring.SetField(level, "objectiveItemNoun", "ramo");
            DialogueAuthoring.SetField(level, "objectiveItemsTitle", "Ramos da coroa");
            GreeceNarrative.WriteRecap(level);

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Itens] {level.keyItems.Length} itens, {level.nodes.Length} nós, " +
                      $"{level.quests.Length} quests escritos em {LevelPath}.");
        }

        /// <summary>Copies every GreeceContent.Pois entry into its PointOfInterestData asset, creating it when missing.</summary>
        public static void SyncPoiFacts()
        {
            if (!AssetDatabase.IsValidFolder(PoiFolder))
            {
                Debug.LogError($"[Greece POI] {PoiFolder} não existe; rode Atlas > Greece > Build Greece Scene antes.");
                return;
            }
            foreach (var poi in GreeceContent.Pois)
            {
                string path = $"{PoiFolder}/{poi.id}.asset";
                var data = AssetDatabase.LoadAssetAtPath<PointOfInterestData>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<PointOfInterestData>();
                    data.onlyOnce = true;
                    AssetDatabase.CreateAsset(data, path);
                }
                data.id = poi.id;
                data.displayName = poi.displayName;
                data.facts = poi.facts;
                data.fallbackText = poi.fallback;
                // The escort path only counts while the Viajante is following the player.
                data.requiresNode = poi.id == "greece_olive_path" ? "access_quest.asked" : "";
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Greece POI] {GreeceContent.Pois.Length} POIs sincronizados com GreeceContent.");
        }

        /// <summary>Every content asset in one go: level data, dialogues, POI facts, duel. Scene-independent.</summary>
        [MenuItem("Atlas/Greece/Update All Content")]
        public static void UpdateAllContent()
        {
            SetupItems();
            GreeceNarrative.WriteDialogues();
            SyncPoiFacts();
            GreeceBattleContent.UpdateAsset();
        }

        /// <summary>Batch: -executeMethod Atlas.EditorTools.Greece.GreeceItemSetup.UpdateAllContentBatch</summary>
        public static void UpdateAllContentBatch()
        {
            UpdateAllContent();
            AssetDatabase.SaveAssets();
        }
    }
}
