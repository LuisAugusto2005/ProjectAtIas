using System.Linq;
using Atlas.Core;
using Atlas.EditorTools.Content;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// Writes the Japan LevelDefinition: items, nodes, quests, recap. Idempotent: nodes and quests are
    /// replaced whole by <see cref="JapanNarrative"/>, items by <see cref="Items"/>. Mirrors MesopotamiaItemSetup.
    /// </summary>
    internal static class JapanItemSetup
    {
        private const string LevelPath = "Assets/_Atlas/Levels/Japan.asset";
        private const string PoiFolder = "Assets/_Atlas/Environment/Japan/POI";

        /// <summary>Every item of the level, in this order (spec section 4). Icons come from JapanItemIcons.</summary>
        private static readonly KeyItem[] Items =
        {
            // Objective: the three objects of the myth.
            new KeyItem { id = "fragment_a", displayName = "Espelho de bronze",
                description = "Um grande espelho de bronze, como o que os deuses mostraram a Amaterasu diante da caverna." },
            new KeyItem { id = "fragment_b", displayName = "Joia magatama",
                description = "Uma joia curva de pedra, que subiu presa na rede do Pescador. No mito, as joias ficaram nos ramos de cima." },
            new KeyItem { id = "fragment_c", displayName = "Ramo de sakaki",
                description = "Um ramo da árvore sagrada, que se oferece aos kami. No mito, nele se penduraram a joia e o espelho." },

            // Mission: one source in the world, taken back by the node that uses it.
            new KeyItem { id = "item.charcoal", displayName = "Carvão de pinho", missionItem = true,
                description = "Carvão da pilha perto da forja. É o fogo dele que aquece o aço." },
            new KeyItem { id = "item.lamp_oil", displayName = "Jarro de óleo", missionItem = true,
                description = "Óleo de colza, o bom óleo de lamparina, do jarro junto às casas dos pescadores." },
            new KeyItem { id = "item.luggage", displayName = "Trouxa do Viajante", missionItem = true,
                description = "Uma trouxa de pano amarrada, esquecida entre as cerejeiras. É do Viajante." },

            // Kept: the weapon and the consumables. They stay with the player to the end.
            new KeyItem { id = "item.katana", displayName = "Katana",
                description = "Uma katana nova, de lâmina longa e levemente curva, com o hamon à vista." },
            new KeyItem { id = "item.matcha", displayName = "Matcha",
                description = "Chá verde em pó, batido com o chasen até fazer espuma. Uma tigela do Mestre do Chá." },
            new KeyItem { id = "item.onigiri", displayName = "Bolinho de arroz",
                description = "Um bolinho de arroz que a Agricultora fez para você." }
        };

        private static readonly string[] Kept = { "item.katana", "item.matcha", "item.onigiri" };

        [MenuItem("Atlas/Japan/Setup Items")]
        public static void SetupItems()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null)
            {
                Debug.LogError($"[Itens] {LevelPath} não encontrado.");
                return;
            }

            // Items: the ones in Items, in order. A generated icon wins; else the old one stays.
            JapanItemIcons.GenerateAll(out var sprites);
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

            level.baseContext = JapanContent.BaseContext;
            level.nodes = JapanNarrative.Nodes();
            level.quests = JapanNarrative.Quests();
            DialogueAuthoring.SetField(level, "objectiveItemNoun", "objeto");
            DialogueAuthoring.SetField(level, "objectiveItemsTitle", "Objetos do mito");
            JapanNarrative.WriteRecap(level);

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Itens] {level.keyItems.Length} itens, {level.nodes.Length} nós, " +
                      $"{level.quests.Length} quests escritos em {LevelPath}.");
        }

        /// <summary>Copies every JapanContent.Pois entry into its PointOfInterestData asset, creating it when missing.</summary>
        public static void SyncPoiFacts()
        {
            if (!AssetDatabase.IsValidFolder(PoiFolder))
            {
                Debug.LogError($"[Japan POI] {PoiFolder} não existe; rode Atlas > Japan > Build Japan Scene antes.");
                return;
            }
            foreach (var poi in JapanContent.Pois)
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
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Japan POI] {JapanContent.Pois.Length} POIs sincronizados com JapanContent.");
        }

        /// <summary>Every content asset in one go: level data, dialogues, POI facts. Scene-independent.</summary>
        [MenuItem("Atlas/Japan/Update All Content")]
        public static void UpdateAllContent()
        {
            SetupItems();
            JapanNarrative.WriteDialogues();
            SyncPoiFacts();
        }

        /// <summary>Batch: -executeMethod Atlas.EditorTools.Japan.JapanItemSetup.UpdateAllContentBatch</summary>
        public static void UpdateAllContentBatch()
        {
            UpdateAllContent();
            AssetDatabase.SaveAssets();
        }
    }
}
