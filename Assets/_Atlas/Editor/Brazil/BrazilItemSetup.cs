using System.Linq;
using Atlas.Core;
using Atlas.EditorTools.Content;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// Writes the Brazil LevelDefinition: items, nodes, quests, recap. Idempotent: nodes and quests are replaced
    /// whole by <see cref="BrazilNarrative"/>, items by <see cref="Items"/>. Mirrors JapanItemSetup.
    /// </summary>
    internal static class BrazilItemSetup
    {
        private const string LevelPath = "Assets/_Atlas/Levels/Brazil.asset";
        private const string PoiFolder = "Assets/_Atlas/Environment/Brazil/POI";

        /// <summary>Every item of the level, in this order (spec section 4). Icons come from BrazilItemIcons.</summary>
        private static readonly KeyItem[] Items =
        {
            // Objetivo: o que a terra dá, o que a água traz e o que o fogo acaba.
            new KeyItem { id = "fragment_a", displayName = "Igaçaba de cauim",
                description = "Um pote de barro bojudo, pintado de vermelho e preto, com cauim novo dentro. O que a terra dá." },
            new KeyItem { id = "fragment_b", displayName = "Cabaça de água da nascente",
                description = "Uma cabaça cheia da água que desce da serra, onde a floresta protege a nascente. O que a água traz." },
            new KeyItem { id = "fragment_c", displayName = "Maracá",
                description = "Uma cabaça com sementes dentro, num cabo enfeitado com penas. O pajé o balança nos cantos." },

            // Missão: cada um tem uma fonte no mundo e volta no nó que o usa.
            new KeyItem { id = "item.raizes", displayName = "Raízes de mandioca", missionItem = true,
                description = "Três raízes arrancadas na coivara. Cruas têm veneno: viram massa no tipiti." },
            new KeyItem { id = "item.cabaca", displayName = "Cabaça vazia", missionItem = true,
                description = "A cabaça que o pescador emprestou, com cordão de fibra. Vazia, por enquanto." },
            new KeyItem { id = "item.barro", displayName = "Barro do barranco", missionItem = true,
                description = "Barro liso da beira do rio, sem pedra dentro. É dele que a artesã faz as igaçabas." },
            new KeyItem { id = "item.sementes", displayName = "Sementes secas", missionItem = true,
                description = "Um punhado de sementes duras dos varais da praça. Na mão, já fazem barulho." },
            new KeyItem { id = "item.toras", displayName = "Tora de ibirapitanga", missionItem = true,
                description = "Uma tora curta de pau-brasil. O corte mostra o miolo vermelho, que mancha a mão." },
            new KeyItem { id = "item.folhas", displayName = "Folhas da pedra alta", missionItem = true,
                description = "Folhas duras colhidas na fenda da pedra, acima da copa das árvores. São do pajé." },

            // Guardados: a arma e os consumíveis. Ficam com o jogador até o fim.
            new KeyItem { id = "item.arco", displayName = "Arco e flecha",
                description = "O arco do pescador. É com ele que se pesca em pé na canoa." },
            new KeyItem { id = "item.peixe", displayName = "Peixe moqueado",
                description = "Peixe assado devagar no moquém, sobre o fogo baixo. Assim ele dura mais." },
            new KeyItem { id = "item.farinha", displayName = "Farinha de mandioca",
                description = "Farinha torrada no forno, do cesto do ancião. Seca, e enche a barriga." },
            new KeyItem { id = "item.ervas", displayName = "Ervas do pajé",
                description = "Um punhado das folhas que o pajé usa para cuidar das pessoas." }
        };

        private static readonly string[] Kept = { "item.arco", "item.peixe", "item.farinha", "item.ervas" };

        [MenuItem("Atlas/Brazil/Setup Items")]
        public static void SetupItems()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null)
            {
                Debug.LogError($"[Itens] {LevelPath} não encontrado.");
                return;
            }

            // Items: the ones in Items, in order. A generated icon wins; else the old one stays.
            BrazilItemIcons.GenerateAll(out var sprites);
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

            level.baseContext = BrazilContent.BaseContext;
            level.nodes = BrazilNarrative.Nodes();
            level.quests = BrazilNarrative.Quests();
            DialogueAuthoring.SetField(level, "objectiveItemNoun", "objeto");
            DialogueAuthoring.SetField(level, "objectiveItemsTitle", "O que o ritual pede");
            BrazilNarrative.WriteRecap(level);

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Itens] {level.keyItems.Length} itens, {level.nodes.Length} nós, " +
                      $"{level.quests.Length} quests escritos em {LevelPath}.");
        }

        /// <summary>Copies every BrazilContent.Pois entry into its PointOfInterestData asset, creating it when missing.</summary>
        public static void SyncPoiFacts()
        {
            if (!AssetDatabase.IsValidFolder(PoiFolder))
            {
                Debug.LogError($"[Brazil POI] {PoiFolder} não existe; rode Atlas > Brazil > Build Brazil Scene antes.");
                return;
            }
            foreach (var poi in BrazilContent.Pois)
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
            Debug.Log($"[Brazil POI] {BrazilContent.Pois.Length} POIs sincronizados com BrazilContent.");
        }

        /// <summary>Every content asset in one go: level data, dialogues, POI facts. Scene-independent.</summary>
        [MenuItem("Atlas/Brazil/Update All Content")]
        public static void UpdateAllContent()
        {
            SetupItems();
            BrazilNarrative.WriteDialogues();
            SyncPoiFacts();
        }

        /// <summary>Batch: -executeMethod Atlas.EditorTools.Brazil.BrazilItemSetup.UpdateAllContentBatch</summary>
        public static void UpdateAllContentBatch()
        {
            UpdateAllContent();
            AssetDatabase.SaveAssets();
        }
    }
}
