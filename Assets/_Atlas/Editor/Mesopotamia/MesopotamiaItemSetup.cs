using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Escreve no LevelDefinition da Mesopotâmia os itens, os nós e as quests do tracker.
    /// Idempotente: nós e quests são substituídos inteiros por <see cref="MesopotamiaContent"/>, e os
    /// itens por <see cref="Items"/>, então rodar de novo não duplica nada.
    /// <para>
    /// Um item de missão existe enquanto a missão dura: vem de um lugar do mapa (nunca do contato),
    /// e o nó que o usa o devolve. O jogador pode carregar vários ao mesmo tempo.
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
            new KeyItem { id = "item.eanna_ember", displayName = "Brasas do Eanna", missionItem = true,
                description = "Pote de boca larga com brasas do braseiro diante do Eanna. Ande: correndo, " +
                              "o vento apaga as brasas antes de você chegar. Largue o pote e elas se apagam." },
            new KeyItem { id = "item.water_jar", displayName = "Jarro d'água", missionItem = true,
                description = "O jarro do Mercador, cheio até a boca, para o Guarda do Portão. Pesado, e a " +
                              "água balança a cada passo." },

            // Guardados (ver Kept): a arma e os itens do duelo. Ficam com o jogador até o fim.
            new KeyItem { id = "item.scimitar", displayName = "Cimitarra",
                description = "Uma lâmina curva, longa demais para a colheita. Não pertence a este tempo." },
            new KeyItem { id = "item.dates", displayName = "Tâmaras",
                description = "Doces, nutritivas e fáceis de guardar. Uma moradora de Uruk as deu a você." },
            new KeyItem { id = "item.brick", displayName = "Tijolo de barro",
                description = "Um tijolo seco ao sol, moldado por você na olaria. Pesado e firme como a muralha." },
            new KeyItem { id = "item.cylinder_seal", displayName = "Selo cilíndrico",
                description = "Um pequeno cilindro de pedra gravado, que era do Mercador. Rolado na argila " +
                              "mole, deixa a sua marca." }
        };

        /// <summary>What Navin says when a carried item burns out: the first time, then every time after.</summary>
        private static readonly Dictionary<string, (string first, string again)> ExpiredLines =
            new Dictionary<string, (string, string)>
        {
            {
                "item.eanna_ember",
                ("As brasas apagaram! O vento levou o fogo. O braseiro do Eanna ainda tem brasas: encha o pote de novo e ande devagar, sem correr.",
                 "De novo? Brasas só vivem enquanto você anda. O braseiro tem mais; respire, e vá em passo de procissão.")
            }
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
                Debug.LogError($"[Itens] {LevelPath} não encontrado.");
                return;
            }

            MesopotamiaItemIcons.GenerateAll(out var sprites);

            // Itens: os de Items, na ordem de Items. Um ícone que ainda não existe mantém o antigo.
            var old = level.keyItems.ToDictionary(i => i.id, i => i);
            level.keyItems = Items.Select(item =>
            {
                var copy = new KeyItem
                {
                    id = item.id, displayName = item.displayName, description = item.description,
                    missionItem = item.missionItem, keptItem = Kept.Contains(item.id)
                };
                if (ExpiredLines.TryGetValue(item.id, out var lines))
                {
                    MesopotamiaContent.SetField(copy, "expiredLine", lines.first);
                    MesopotamiaContent.SetField(copy, "expiredLineAgain", lines.again);
                }
                if (sprites.TryGetValue(item.id, out var sprite)) copy.icon = sprite;
                else if (old.TryGetValue(item.id, out var previous)) copy.icon = previous.icon;
                return copy;
            }).ToArray();

            level.nodes = MesopotamiaContent.Nodes();
            level.quests = MesopotamiaContent.Quests();
            MesopotamiaContent.WriteRecap(level);

            EditorUtility.SetDirty(level);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Itens] {level.keyItems.Length} itens, {level.nodes.Length} nós, " +
                      $"{level.quests.Length} quests escritos em {LevelPath}.");
        }

        /// <summary>
        /// Every content data asset in one go: items, nodes and quests, NPC/prop dialogues, POI facts.
        /// Scene-independent. Batch: -executeMethod Atlas.EditorTools.Mesopotamia.MesopotamiaItemSetup.UpdateAllContent
        /// </summary>
        [MenuItem("Atlas/Mesopotamia/Update All Content")]
        public static void UpdateAllContent()
        {
            SetupItems();
            MesopotamiaMapBuilder.UpdateDialogues();
            MesopotamiaQuestPoiSetup.SyncPoiFacts();
        }
    }
}
