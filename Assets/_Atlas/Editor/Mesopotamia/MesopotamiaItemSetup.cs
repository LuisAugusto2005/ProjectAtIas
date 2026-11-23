using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Escreve no LevelDefinition da Mesopotâmia os itens, os nós e as quests do tracker.
    /// Idempotente: nós e quests são substituídos inteiros por <see cref="MesopotamiaContent"/>, e os
    /// itens por <see cref="Items"/>, então rodar de novo não duplica nada.
    /// <para>
    /// Um item de missão existe enquanto a missão dura: vem de um lugar do mapa (nunca do contato),
    /// e o nó que o usa o devolve. O jogador carrega um por vez, e <see cref="QuestState.GrantItem"/>
    /// recusa o segundo.
    /// </para>
    /// </summary>
    internal static class MesopotamiaItemSetup
    {
        private const string LevelPath = "Assets/_Atlas/Levels/Mesopotamia.asset";

        /// <summary>Todos os itens da fase, nesta ordem. Texto do jogador em pt-BR.</summary>
        private static readonly KeyItem[] Items =
        {
            // Objetivo: os três pedaços da tábua do prólogo.
            new KeyItem { id = "fragment_a", displayName = "Fragmento da Escrita",
                description = "O pedaço esquerdo da tábua de lápis-lazúli: azul profundo, com pontinhos " +
                              "dourados e linhas de escrita." },
            new KeyItem { id = "fragment_b", displayName = "Fragmento da Cevada",
                description = "O pedaço do meio da tábua de lápis-lazúli." },
            new KeyItem { id = "fragment_c", displayName = "Fragmento do Céu",
                description = "O pedaço direito da tábua de lápis-lazúli." },

            // Missão: um por vez, devolvido quando a missão acaba.
            new KeyItem { id = "item.bitumen", displayName = "Pote de betume", missionItem = true,
                description = "Betume grosso e escuro, do cais do porto. É com ele que se vedam os barcos " +
                              "de junco." },
            new KeyItem { id = "item.clay", displayName = "Argila fresca", missionItem = true,
                description = "Um bolo de argila mole da margem do canal. Molhada, ainda aceita qualquer marca." },
            new KeyItem { id = "item.bucket", displayName = "Balde de junco", missionItem = true,
                description = "Junco trançado e vedado com betume para não vazar. Emprestado pela aldeia de junco." },
            new KeyItem { id = "item.eanna_ember", displayName = "Brasa do Eanna", missionItem = true,
                description = "Pote de boca larga com brasas do braseiro diante do Eanna. Ande: correndo, " +
                              "o vento apaga as brasas antes de você chegar." },
            new KeyItem { id = "item.water_jar", displayName = "Jarro d'água", missionItem = true,
                description = "O jarro do Mercador, cheio até a boca, para o Guarda do Portão. Pesado, e a " +
                              "água balança a cada passo." },

            // Guardados (ver Kept): a arma e os itens do duelo. Ficam com o jogador até o fim.
            new KeyItem { id = "item.scimitar", displayName = "Cimitarra",
                description = "Uma lâmina curva, longa demais para a colheita. Não pertence a este tempo." },
            new KeyItem { id = "item.dates", displayName = "Tâmaras",
                description = "Doces, nutritivas e fáceis de guardar. No duelo, recuperam Determinação." },
            new KeyItem { id = "item.brick", displayName = "Tijolo de barro",
                description = "Um tijolo seco ao sol, moldado na olaria. No duelo, bloqueia um golpe do rei." },
            new KeyItem { id = "item.cylinder_seal", displayName = "Selo cilíndrico",
                description = "Um pequeno cilindro de pedra gravado, que era do Mercador. No duelo, fortalece o " +
                              "próximo Lembrar." }
        };

        /// <summary>Kept items: neither an objective nor a one-at-a-time mission item.</summary>
        private static readonly HashSet<string> Kept = new HashSet<string>
        {
            "item.scimitar", "item.dates", "item.brick", "item.cylinder_seal"
        };

        [MenuItem("Atlas/Mesopotamia/Setup Items")]
        public static void SetupItems()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null)
            {
                // Batch mode on a copied Library can hold an import made before the scripts compiled.
                AssetDatabase.ImportAsset(LevelPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            }
            if (level == null)
            {
                var main = AssetDatabase.LoadMainAssetAtPath(LevelPath);
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>("Assets/_Atlas/Scripts/Core/LevelDefinition.cs");
                Debug.LogError($"[Itens] {LevelPath} não encontrado (asset principal: {(main == null ? "nenhum" : main.GetType().FullName)}, " +
                               $"tipo no banco: {AssetDatabase.GetMainAssetTypeAtPath(LevelPath)}, " +
                               $"objetos: {AssetDatabase.LoadAllAssetsAtPath(LevelPath).Length}, " +
                               $"classe do script: {(script == null ? "sem MonoScript" : script.GetClass()?.FullName ?? "null")}, " +
                               $"Japan: {AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/_Atlas/Levels/Japan.asset") != null}).");
                return;
            }

            MesopotamiaItemIcons.GenerateAll(out var sprites);

            // Itens: os de Items, na ordem de Items. Um ícone que ainda não existe mantém o antigo.
            var old = level.keyItems.ToDictionary(i => i.id, i => i);
            // shortcut: reflection until meso-systems' KeyItem.keptItem merges; then set it in Items directly.
            var keptField = typeof(KeyItem).GetField("keptItem");
            if (keptField == null)
                Debug.LogWarning("[Itens] KeyItem.keptItem ainda não existe: os itens guardados contam como objetivo.");
            level.keyItems = Items.Select(item =>
            {
                var copy = new KeyItem
                {
                    id = item.id, displayName = item.displayName, description = item.description,
                    missionItem = item.missionItem
                };
                keptField?.SetValue(copy, Kept.Contains(item.id));
                if (sprites.TryGetValue(item.id, out var sprite)) copy.icon = sprite;
                else if (old.TryGetValue(item.id, out var previous)) copy.icon = previous.icon;
                return copy;
            }).ToArray();

            level.nodes = MesopotamiaContent.Nodes();
            level.quests = MesopotamiaContent.Quests();

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Itens] {level.keyItems.Length} itens, {level.nodes.Length} nós, " +
                      $"{level.quests.Length} quests escritos em {LevelPath}.");
        }

        /// <summary>Batch mode: -executeMethod Atlas.EditorTools.Mesopotamia.MesopotamiaItemSetup.SetupItemsBatch</summary>
        public static void SetupItemsBatch() => SetupItems();


        /// <summary>
        /// Hoje os três NPCs de linha alcançam <c>line_X.contact</c> E <c>line_X.complete</c> ao
        /// iniciar a conversa, então dizer "olá" fecha a linha inteira e não sobra momento nenhum
        /// para a decisão. Este menu deixa só o contato; a conclusão passa a vir da escolha.
        /// </summary>
        [MenuItem("Atlas/Mesopotamia/Rewire Quest NPCs")]
        public static void RewireQuestNpcs()
        {
            var wanted = new Dictionary<string, string>
            {
                { "Escriba", "line_a.contact" },
                { "Agricultor", "line_b.contact" },
                { "Sacerdote de Anu", "line_c.contact" }
            };

            int changed = 0, found = 0;
            foreach (var trigger in Object.FindObjectsByType<QuestNpcTrigger>(FindObjectsSortMode.None))
            {
                if (!wanted.TryGetValue(trigger.gameObject.name, out var contact)) continue;
                found++;
                if (trigger.reachesNodes != null && trigger.reachesNodes.Length == 1 &&
                    trigger.reachesNodes[0] == contact) continue;

                Undo.RecordObject(trigger, "Rewire Quest NPC");
                trigger.reachesNodes = new[] { contact };
                EditorUtility.SetDirty(trigger);
                changed++;
            }

            if (found == 0)
            {
                Debug.LogWarning("[Itens] nenhum NPC de linha na cena aberta. Abra Mesopotamia.unity.");
                return;
            }
            if (changed > 0) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Itens] {found} NPCs de linha, {changed} religados para alcançar só o contato.");
        }
    }
}
