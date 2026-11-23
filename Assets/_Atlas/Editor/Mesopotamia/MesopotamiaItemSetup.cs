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

        /// <summary>
        /// Tudo que o nível declara, na ordem em que a aba Itens mostra: as três memórias, o
        /// material de missão e o que fica guardado para o duelo. Texto do jogador em pt-BR.
        /// </summary>
        private static readonly KeyItem[] Items =
        {
            // --- Memórias: o que cada linha deixa, e o que o duelo gasta como "Lembrar".
            // Os ids continuam fragment_*: o MesopotamiaBattle.asset aponta para eles.
            new KeyItem { id = "fragment_a", displayName = "Memória da escrita", kind = ItemKind.Objective,
                description = "O que o Escriba te mostrou sobre a argila, os números e para que " +
                              "serviu escrever antes de servir para qualquer outra coisa." },
            new KeyItem { id = "fragment_b", displayName = "Memória da cevada", kind = ItemKind.Objective,
                description = "A água correndo nos canais, e a cevada que vira pão e cerveja " +
                              "para a cidade inteira." },
            new KeyItem { id = "fragment_c", displayName = "Memória do céu", kind = ItemKind.Objective,
                description = "O fogo reaceso no alto do Templo Branco, e o que se conta sobre " +
                              "os deuses que a cidade olha de baixo." },

            new KeyItem { id = "item.water_jar", displayName = "Jarro d'água", kind = ItemKind.Mission,
                description = "Um jarro de barro cheio até a boca. Pesado, e a água balança a cada passo." },
            new KeyItem { id = "item.stylus", displayName = "Estilete de junco", kind = ItemKind.Mission,
                description = "Uma vara de junco cortada em bico triangular. Pressionada na argila mole, " +
                              "deixa marcas em forma de cunha." },
            new KeyItem { id = "item.shaduf_bucket", displayName = "Balde do shaduf", kind = ItemKind.Mission,
                description = "Cesto fundo de junco trançado, vedado por dentro com betume. Pendurado " +
                              "na ponta do braço do shaduf, tira água do canal." },
            new KeyItem { id = "item.eanna_ember", displayName = "Brasa do Eanna", kind = ItemKind.Mission,
                description = "Pote de boca larga com brasas acesas. O carvão vive enquanto o ar não " +
                              "o apaga: corra, e ele morre antes de você chegar." },

            // --- Consumíveis: ficam guardados e são gastos no duelo. Os ids são os que o
            // MesopotamiaBattle.asset já espera em items[] — cura, escudo e reforço.
            new KeyItem { id = "item.dates", displayName = "Tâmaras", kind = ItemKind.Consumable,
                description = "Um punhado de tâmaras secas. Comida de todo dia em Uruk, e o que " +
                              "se leva no bolso quando o caminho é longo." },
            new KeyItem { id = "item.brick", displayName = "Tijolo de barro", kind = ItemKind.Consumable,
                description = "Um tijolo seco ao sol, igual aos milhares que levantaram a muralha. " +
                              "Pesado, e bom de ter entre você e um golpe." },
            new KeyItem { id = "item.cylinder_seal", displayName = "Selo cilíndrico", kind = ItemKind.Consumable,
                description = "Um cilindro de pedra gravado. Rolado na argila mole, deixa a marca " +
                              "de quem assinou." }
        };

        /// <summary>
        /// O que cada linha deixa guardado para o duelo, além da memória. A escolha é temática:
        /// o selo é escrita, as tâmaras são lavoura, o tijolo é a muralha que o templo olha.
        /// </summary>
        private static readonly (string node, string item)[] Spoils =
        {
            ("line_a.complete", "item.cylinder_seal"),
            ("line_b.complete", "item.dates"),
            ("line_c.complete", "item.brick")
        };

        /// <summary>
        /// O nível falava em "fragmentos" de uma tábua a montar. O que o duelo gasta são memórias,
        /// então o texto que o jogador e o Navin leem passa a dizer isso.
        /// </summary>
        private static readonly (string node, string title, string context)[] Retitled =
        {
            ("line_a.complete", "Memória da escrita",
                "O jogador guardou a memória da escrita. Aprendeu que escrever começou para " +
                "registrar contas, e que os números antigos usavam base 60, que ainda aparece " +
                "nos 60 minutos de uma hora."),
            ("line_b.complete", "Memória da cevada",
                "O jogador guardou a memória da cevada. Aprendeu como os canais levam a água do " +
                "rio aos campos, e que a cevada vira pão e cerveja."),
            ("line_c.complete", "Memória do céu",
                "O jogador guardou a memória do céu. Reacendeu o fogo do Templo Branco e aprendeu " +
                "que os mitos podem ter mais de uma versão.")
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

        /// <summary>
        /// Ferramenta entregue pelo NPC ao iniciar a missão.
        /// <para>
        /// A linha C não está aqui de propósito: o Sacerdote de Anu não tem fogo nenhum para dar —
        /// é esse o problema dele. A brasa vem do braseiro do Eanna, 95 m morro abaixo, e é essa
        /// ida que transforma a linha num puzzle em vez de duas conversas.
        /// </para>
        /// </summary>
        private static readonly (string node, string item)[] Tools =
        {
            ("line_a.contact", "item.stylus"),
            ("line_b.contact", "item.shaduf_bucket")
        };

        /// <summary>Fim da missão: o material volta.</summary>
        private static readonly (string node, string item)[] Revokes =
        {
            ("line_a.complete", "item.stylus"),
            ("line_b.complete", "item.shaduf_bucket"),
            ("line_c.complete", "item.eanna_ember")
        };

        /// <summary>
        /// Nós que este checkpoint acrescenta. <c>line_c.lit</c> é o que o altar alcança ao receber
        /// a brasa, e é o que a decisão do Sacerdote passa a exigir — sem ele, dava para decidir
        /// sobre um templo que continua apagado.
        /// </summary>
        private static readonly QuestNodeDefinition[] NewNodes =
        {
            new QuestNodeDefinition
            {
                id = "line_c.lit",
                title = "O fogo de Anu",
                lineId = "line_c",
                requiredNodes = new[] { "line_c.contact" },
                removesItems = new[] { "item.eanna_ember" },
                unlockedContext = "O jogador trouxe brasas do Eanna e reacendeu o fogo do Templo Branco.",
                objectiveText = "Leve brasas vivas do Eanna até o Templo Branco — e não corra, ou elas apagam.",
                hintVague = "O único fogo que restou na cidade queima no pátio do Eanna.",
                hintDirect = "Desça o terraço, encha o pote no braseiro do Eanna e volte andando."
            }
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

            // 1. Itens, na ordem declarada: memórias, material de missão, consumíveis.
            //    Preserva os objetos existentes para não quebrar referências; os aposentados saem.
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
                existing.kind = item.kind;
                if (sprites.TryGetValue(item.id, out var sprite)) existing.icon = sprite;
            }
            // Items declara os dez; qualquer outro que ainda exista no asset é aposentado.
            level.keyItems = Items.Select(i => byId[i.id]).ToArray();

            // 2. Nós novos, antes de ligar qualquer coisa neles.
            int added = 0;
            foreach (var node in NewNodes)
            {
                if (level.FindNode(node.id) != null) continue;
                var nodes = new List<QuestNodeDefinition>(level.nodes);
                // Logo depois do contato da sua linha, para a árvore continuar legível.
                int at = nodes.FindIndex(n => n.id == node.requiredNodes[0]);
                nodes.Insert(at >= 0 ? at + 1 : nodes.Count, node);
                level.nodes = nodes.ToArray();
                added++;
            }
            // A decisão do Sacerdote passa a exigir o templo aceso.
            Require(level, "line_c.complete", "line_c.lit");

            // 3. Ferramentas no contato, devolução na conclusão.
            int wired = 0;
            foreach (var (node, item) in Tools) if (Grant(level, node, item)) wired++;
            foreach (var (node, item) in Revokes) if (Revoke(level, node, item)) wired++;
            // A brasa não vem mais do contato: ela é tirada do braseiro do Eanna.
            if (Ungrant(level, "line_c.contact", "item.eanna_ember")) wired++;
            // Fechar uma linha deixa também o que se gasta no duelo.
            foreach (var (node, item) in Spoils) if (Grant(level, node, item)) wired++;

            // "Fragmento" era a tábua a montar; o que o duelo gasta é memória.
            int retitled = 0;
            foreach (var (id, title, context) in Retitled)
            {
                var node = level.FindNode(id);
                if (node == null || node.title == title) continue;
                node.title = title;
                node.unlockedContext = context;
                retitled++;
            }

            // O duelo deixa de ter porta: entrar cedo é permitido, e difícil.
            var battle = level.FindNode("battle");
            if (battle != null && battle.requiredNodes.Length > 0)
            {
                battle.requiredNodes = Array.Empty<string>();
                wired++;
            }
            // O portão do Eanna exigia os três fragmentos; com a arena aberta, não trava mais nada.
            var eanna = level.FindNode("eanna_gate");
            if (eanna != null && eanna.requiredNodes.Length > 1)
            {
                eanna.requiredNodes = new[] { "hub" };
                wired++;
            }

            // 4. Limpa dos nós qualquer concessão de item aposentado.
            int purged = level.nodes.Sum(n => Purge(n));

            // 5. Os POIs de quest fechavam a linha sem passar pela decisão. Viram narração pura.
            int unhooked = 0;
            foreach (var (complete, _) in Revokes)
            {
                var node = level.FindNode(complete);
                if (node == null || string.IsNullOrEmpty(node.triggerPoiId)) continue;
                node.triggerPoiId = string.Empty;
                unhooked++;
            }

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Itens] {level.keyItems.Length} itens — " +
                      $"{Items.Count(i => i.kind == ItemKind.Objective)} memórias, " +
                      $"{Items.Count(i => i.kind == ItemKind.Mission)} de missão, " +
                      $"{Items.Count(i => i.kind == ItemKind.Consumable)} consumíveis. " +
                      $"{added} nós novos, {retitled} renomeados, {wired} ligações, " +
                      $"{purged} concessões aposentadas removidas, {unhooked} POIs desligados.");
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

        private static bool Ungrant(LevelDefinition level, string nodeId, string itemId)
        {
            var node = level.FindNode(nodeId);
            if (node?.grantsItems == null) return false;
            var kept = node.grantsItems.Where(id => id != itemId).ToArray();
            if (kept.Length == node.grantsItems.Length) return false;
            node.grantsItems = kept;
            return true;
        }

        private static void Require(LevelDefinition level, string nodeId, string requiredId)
        {
            var node = level.FindNode(nodeId);
            if (node == null) return;
            var required = new List<string>(node.requiredNodes ?? Array.Empty<string>());
            if (required.Contains(requiredId)) return;
            required.Add(requiredId);
            node.requiredNodes = required.ToArray();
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
