using System;
using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Escreve os itens de missão no LevelDefinition da Mesopotâmia e liga seus ícones.
    /// Idempotente: roda quantas vezes quiser, preserva os três fragmentos e não duplica nada.
    /// <para>
    /// Um item existe enquanto a missão dele dura: o nó de contato concede, o nó de conclusão
    /// devolve. O jogador carrega um por vez, e <see cref="QuestState.GrantItem"/> recusa o segundo.
    /// </para>
    /// </summary>
    internal static class MesopotamiaItemSetup
    {
        private const string LevelPath = "Assets/_Atlas/Levels/Mesopotamia.asset";

        /// <summary>Um item por missão. Texto do jogador em pt-BR.</summary>
        private static readonly KeyItem[] Items =
        {
            new KeyItem { id = "item.water_jar", displayName = "Jarro d'água", missionItem = true,
                description = "Um jarro de barro cheio até a boca. Pesado, e a água balança a cada passo." },
            new KeyItem { id = "item.stylus", displayName = "Estilete de junco", missionItem = true,
                description = "Uma vara de junco cortada em bico triangular. Pressionada na argila mole, " +
                              "deixa marcas em forma de cunha." },
            new KeyItem { id = "item.shaduf_bucket", displayName = "Balde do shaduf", missionItem = true,
                description = "Cesto fundo de junco trançado, vedado por dentro com betume. Pendurado " +
                              "na ponta do braço do shaduf, tira água do canal." },
            new KeyItem { id = "item.eanna_ember", displayName = "Brasa do Eanna", missionItem = true,
                description = "Pote de boca larga com brasas acesas. O carvão vive enquanto o ar não " +
                              "o apaga: corra, e ele morre antes de você chegar." }
        };

        /// <summary>
        /// Itens do checkpoint anterior que não cabem mais no modelo. Troféu permanente contradiz
        /// "o item some quando a missão acaba"; a decisão continua guardada nas flags.
        /// </summary>
        private static readonly string[] Retired =
        {
            "item.clay_tokens", "item.false_tablet", "item.scimitar",
            "item.reed_mat", "item.star_sign", "item.inanna_bundle"
        };

        /// <summary>Ferramenta recebida ao iniciar cada missão, e devolvida ao fechá-la.</summary>
        private static readonly (string contact, string complete, string item)[] Missions =
        {
            ("line_a.contact", "line_a.complete", "item.stylus"),
            ("line_b.contact", "line_b.complete", "item.shaduf_bucket"),
            ("line_c.contact", "line_c.complete", "item.eanna_ember")
        };

        [MenuItem("Atlas/Mesopotamia/Setup Items")]
        public static void SetupItems()
        {
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null)
            {
                Debug.LogError($"[Itens] {LevelPath} não encontrado.");
                return;
            }

            MesopotamiaItemIcons.GenerateAll(out var sprites);

            // 1. Itens: fragmentos primeiro, depois os de missão. Os aposentados saem.
            var byId = level.keyItems.ToDictionary(i => i.id, i => i);
            foreach (var item in Items)
            {
                if (!byId.TryGetValue(item.id, out var existing))
                {
                    existing = new KeyItem { id = item.id };
                    byId[item.id] = existing;
                }
                existing.displayName = item.displayName;
                existing.description = item.description;
                existing.missionItem = item.missionItem;
                if (sprites.TryGetValue(item.id, out var sprite)) existing.icon = sprite;
            }
            var ordered = level.keyItems.Where(i => !i.missionItem).ToList();
            ordered.AddRange(Items.Select(i => byId[i.id]));
            level.keyItems = ordered.ToArray();

            // 2. Cada missão concede no contato e devolve na conclusão.
            int wired = 0;
            foreach (var (contact, complete, item) in Missions)
            {
                if (Grant(level, contact, item)) wired++;
                if (Revoke(level, complete, item)) wired++;
            }

            // 3. Limpa dos nós qualquer concessão de item aposentado.
            int purged = level.nodes.Sum(n => Purge(n));

            // 4. Os POIs de quest fechavam a linha sem passar pela decisão. Viram narração pura.
            int unhooked = 0;
            foreach (var (_, complete, _) in Missions)
            {
                var node = level.FindNode(complete);
                if (node == null || string.IsNullOrEmpty(node.triggerPoiId)) continue;
                node.triggerPoiId = string.Empty;
                unhooked++;
            }

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Itens] {level.keyItems.Length} itens ({Items.Length} de missão), " +
                      $"{wired} ligações, {purged} concessões aposentadas removidas, " +
                      $"{unhooked} POIs de conclusão desligados.");
        }

        private static bool Grant(LevelDefinition level, string nodeId, string itemId)
        {
            var node = Node(level, nodeId, itemId);
            if (node == null) return false;
            var grants = new List<string>(node.grantsItems ?? Array.Empty<string>());
            if (grants.Contains(itemId)) return false;
            grants.Add(itemId);
            node.grantsItems = grants.ToArray();
            return true;
        }

        private static bool Revoke(LevelDefinition level, string nodeId, string itemId)
        {
            var node = Node(level, nodeId, itemId);
            if (node == null) return false;
            var removes = new List<string>(node.removesItems ?? Array.Empty<string>());
            if (removes.Contains(itemId)) return false;
            removes.Add(itemId);
            node.removesItems = removes.ToArray();
            return true;
        }

        private static int Purge(QuestNodeDefinition node)
        {
            if (node.grantsItems == null) return 0;
            var kept = node.grantsItems.Where(id => Array.IndexOf(Retired, id) < 0).ToArray();
            if (kept.Length == node.grantsItems.Length) return 0;
            int removed = node.grantsItems.Length - kept.Length;
            node.grantsItems = kept;
            return removed;
        }

        private static QuestNodeDefinition Node(LevelDefinition level, string nodeId, string itemId)
        {
            var node = level.FindNode(nodeId);
            if (node == null) Debug.LogWarning($"[Itens] nó '{nodeId}' não existe; '{itemId}' não foi ligado.");
            return node;
        }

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
            foreach (var trigger in UnityEngine.Object.FindObjectsByType<QuestNpcTrigger>(FindObjectsSortMode.None))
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
