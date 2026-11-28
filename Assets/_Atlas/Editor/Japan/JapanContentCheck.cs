using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// Checks the authored Japan dialogue without a scene: structure of every dialogue, and the state matrix (a
    /// QuestState per row, the entry line the player must hear). Mirrors MesopotamiaContentCheck. Menu:
    /// <c>Atlas/Japan/Check Content</c>; batch:
    /// <c>-executeMethod Atlas.EditorTools.Japan.JapanContentCheck.RunBatch</c> (exit code 1 on failure).
    /// </summary>
    internal static class JapanContentCheck
    {
        /// <summary>file | nodes reached | flags (x or x=false) | items | text the entry line must contain.</summary>
        private static readonly string[] Matrix =
        {
            // Samurai
            "Samurai|start,hub|||Alto lá",
            "Samurai|start,hub||item.charcoal|não é assunto do castelo",
            "Samurai|start,hub,line_a.complete|forja_paciente||Fiquei com raiva",
            "Samurai|start,hub,line_a.complete|forja_paciente=false||Está crua",
            "Samurai|start,hub,line_a.complete,echo.samurai.a|forja_paciente||Alto lá",
            "Samurai|start,hub,sea_torii_gate|||ponte do mar se abriu",
            "Samurai|start,hub,sea_torii_gate,battle|||duelo bem vencido",
            // Miko
            "Miko|start,hub|||kami estão calados",
            "Miko|start,hub,line_c.contact|||Purifique as mãos",
            "Miko|start,hub,line_c.contact,line_c.purified|||Você se purificou",
            "Miko|start,hub,line_c.contact,line_c.purified,line_c.complete|dois_caminhos||ouviu o Monge e voltou",
            "Miko|start,hub,line_c.contact,line_c.purified,line_c.complete|dois_caminhos=false||Seguimos o caminho",
            "Miko|start,hub||item.luggage|mãos livres",
            "Miko|start,hub,line_c.contact||item.lamp_oil|mãos livres",
            "Miko|start,hub,sea_torii_gate|||se zanga fácil",
            "Miko|start,hub,sea_torii_gate,battle|||voltaram a responder",
            // Monge
            "Monk|start,hub|||O sino já soou",
            "Monk|start,hub||item.charcoal|pesa nas mãos",
            "Monk|start,hub,line_c.complete|dois_caminhos||ouviu os dois",
            "Monk|start,hub,line_c.complete|dois_caminhos=false||só com o caminho dos kami",
            "Monk|start,hub,line_c.complete,echo.monk.c|dois_caminhos||O sino já soou",
            "Monk|start,hub,sea_torii_gate|||ponte do mar se abriu",
            "Monk|start,hub,battle|||o céu agradece",
            // Mestre do Chá
            "Tea Master|start,hub|||Aceita matcha",
            "Tea Master|start,hub,side.tea|||Gostou do matcha",
            "Tea Master|start,hub||item.luggage|não cabe numa cerimônia",
            "Tea Master|start,hub,battle|||outro sabor com sol",
            // Agricultora
            "Farmer|start,hub|||Já viu um arrozal",
            "Farmer|start,hub,side.farmer|||bolinho caiu bem",
            "Farmer|start,hub||item.lamp_oil|só entendo de arroz",
            "Farmer|start,hub,line_b.complete|acolheu_estrangeiro||abrigou o estrangeiro",
            "Farmer|start,hub,line_b.complete|acolheu_estrangeiro=false||entregue ao magistrado logo",
            "Farmer|start,hub,line_b.complete,echo.farmer.b|acolheu_estrangeiro||Já viu um arrozal",
            "Farmer|start,hub,battle|||O arroz vai crescer",
            // Pescador
            "Fisherman|start,hub|||lanterna do cais está apagada",
            "Fisherman|start,hub,line_b.contact|||Ainda sem óleo",
            "Fisherman|start,hub,line_b.contact||item.lamp_oil|Com o jarro na mão",
            "Fisherman|start,hub,line_b.contact||item.charcoal|não ajuda com a lanterna",
            "Fisherman|start,hub||item.luggage|não ajuda com a lanterna",
            "Fisherman|start,hub,line_b.contact,line_b.lit|||A luz voltou",
            "Fisherman|start,hub,line_b.contact,line_b.lit,line_b.complete|acolheu_estrangeiro||Você fez bem",
            "Fisherman|start,hub,line_b.contact,line_b.lit,line_b.complete|acolheu_estrangeiro=false||prudência protege",
            "Fisherman|start,hub,sea_torii_gate|||A ponte do mar está aberta",
            "Fisherman|start,hub,battle|||O céu abriu",
            // Ferreiro
            "Swordsmith|start,hub|||Cuidado com as cinzas",
            "Swordsmith|start,hub,line_a.contact|||Sem carvão ainda",
            "Swordsmith|start,hub,line_a.contact||item.charcoal|seco e leve",
            "Swordsmith|start,hub,line_a.contact||item.lamp_oil|não é para a minha forja",
            "Swordsmith|start,hub,line_a.contact,line_a.charcoal|||fogo já pegou",
            "Swordsmith|start,hub,line_a.contact,line_a.charcoal,line_a.forged|||Saiu uma lâmina bonita",
            "Swordsmith|start,hub,line_a.contact,line_a.charcoal,line_a.forged,line_a.complete|forja_paciente||com o polidor",
            "Swordsmith|start,hub,line_a.contact,line_a.charcoal,line_a.forged,line_a.complete|forja_paciente=false||foi crua",
            "Swordsmith|start,hub,battle|||o martelo canta",
            // Ator de Nô
            "Noh Actor|start,hub|||o palco não fica vazio",
            "Noh Actor|start,hub||item.luggage|adereço de palco",
            "Noh Actor|start,hub,line_c.complete|dois_caminhos||Dois caminhos para o mesmo céu",
            "Noh Actor|start,hub,line_c.complete|dois_caminhos=false||Ficou só com o caminho da Miko",
            "Noh Actor|start,hub,line_c.complete,echo.noh.c|dois_caminhos||o palco não fica vazio",
            "Noh Actor|start,hub,battle|||plateia é o céu inteiro",
            // Viajante
            "Traveler|start,hub|||deixei o vento levar",
            "Traveler|start,hub,access_quest|||Ainda por aqui",
            "Traveler|start,hub,access_quest||item.luggage|Minha trouxa!",
            "Traveler|start,hub||item.charcoal|não é a minha trouxa",
            "Traveler|start,hub,access_quest,access_quest.found|||Com a trouxa de volta",
            "Traveler|start,hub,sea_torii_gate|||ponte do mar se abriu",
            "Traveler|start,hub,battle|||cerejeiras tão bonitas",
            // Náufrago
            "Castaway|start,hub,line_b.lit|||Vi a luz",
            "Castaway|start,hub,line_b.lit,line_b.complete|acolheu_estrangeiro||Obrigado, amigo",
            "Castaway|start,hub,line_b.lit,line_b.complete|acolheu_estrangeiro=false||Não... culpa",
            "Castaway|start,hub,line_b.lit,line_b.complete,echo.castaway.b|acolheu_estrangeiro||amigo vem comigo",
            "Castaway|start,hub,line_b.lit,line_b.complete,echo.castaway.b|acolheu_estrangeiro=false||Espera... magistrado",
            "Castaway|start,hub,line_b.lit||item.charcoal|Não... meu",
            "Castaway|start,hub,battle|||Sol!",
            // Susanoo
            "Susanoo|start|||Volte quando o céu clarear",
            "Susanoo|start,battle|||A tempestade passou",
            "Susanoo|start,battle,ending|||O portal espera",
            // Estátua de Jizō
            "Jizo Statue|start|||pergunta escrita",
            "Jizo Statue|start,access_quest|||espera a sua resposta",
            "Jizo Statue|start,access_quest,access_quest.found|||espera a sua resposta",
            "Jizo Statue|start||item.charcoal|olha as suas mãos",
            "Jizo Statue|start,jizo_gate|||sua estrada, agora",
            "Jizo Statue|start,jizo_gate||item.charcoal|sorri na pedra",
            "Jizo Statue|start,battle|||flor de cerejeira",
            // Trouxa do Viajante
            "Lost Luggage|start|||melhor deixá-la",
            "Lost Luggage|start,access_quest|||deve estar procurando",
            "Lost Luggage|start,access_quest||item.luggage|Você já leva a trouxa",
            "Lost Luggage|start,access_quest||item.charcoal|cabe junto",
            "Lost Luggage|start,access_quest,access_quest.found|||voltou ao dono",
            "Lost Luggage|start,battle|||já secou",
            // Pilha de carvão
            "Charcoal Pile|start|||deve estar precisando",
            "Charcoal Pile|start,line_a.contact|||sem fogo desde a tempestade",
            "Charcoal Pile|start,line_a.contact||item.charcoal|Você já leva o carvão",
            "Charcoal Pile|start,line_a.contact||item.luggage|cabe junto",
            "Charcoal Pile|start,line_a.contact,line_a.charcoal|||já acendeu a forja",
            "Charcoal Pile|start,battle|||trabalha de novo",
            // Jarro de óleo
            "Oil Jar|start|||o de peixe é mais barato",
            "Oil Jar|start,line_b.contact|||precisa dele",
            "Oil Jar|start,line_b.contact||item.lamp_oil|Você já leva o jarro",
            "Oil Jar|start,line_b.contact||item.charcoal|cabe junto",
            "Oil Jar|start,line_b.contact,line_b.lit|||está vazio",
            "Oil Jar|start,battle|||seca ao sol",
            // Lanterna do cais
            "Harbor Lantern|start|||fria e apagada",
            "Harbor Lantern|start,line_b.contact|||Sem óleo, não acende",
            "Harbor Lantern|start,line_b.contact||item.lamp_oil|espera o óleo",
            "Harbor Lantern|start,line_b.contact||item.luggage|continua fria",
            "Harbor Lantern|start,line_b.contact,line_b.lit|||A chama balança",
            "Harbor Lantern|start,battle|||farol que o dia dispensou",
            // Chōzuya
            "Chozuya|start|||Quem entra se purifica",
            "Chozuya|start,line_c.contact|||em três passos",
            "Chozuya|start,line_c.contact||item.luggage|concha é leve",
            "Chozuya|start,line_c.contact,line_c.purified|||Você está puro",
            "Chozuya|start,battle|||céu limpo",
            // Torii do Mar
            "Sea Torii|start,hub|||passagem está fechada",
            "Sea Torii|start,hub||fragment_a|reconhecer um objeto",
            "Sea Torii|start,hub||fragment_b|reconhecer um objeto",
            "Sea Torii|start,hub||fragment_c|reconhecer um objeto",
            "Sea Torii|start,hub||fragment_a,fragment_b,fragment_c|os três serão precisos",
            "Sea Torii|start,hub||item.charcoal|não o abre",
            "Sea Torii|start,hub,sea_torii_gate|||caminho para a ilha",
            "Sea Torii|start,hub,sea_torii_gate,battle|||A ponte está livre",
            // Rocha sagrada
            "Sacred Rock|start|||faltam o grande espelho, a joia magatama e o ramo",
            "Sacred Rock|start||fragment_a|faltam a joia magatama e o ramo",
            "Sacred Rock|start||fragment_b|faltam o grande espelho e o ramo",
            "Sacred Rock|start||fragment_c|faltam o grande espelho e a joia",
            "Sacred Rock|start||fragment_a,fragment_b|falta o ramo de sakaki",
            "Sacred Rock|start||fragment_a,fragment_c|falta a joia magatama",
            "Sacred Rock|start||fragment_b,fragment_c|falta o grande espelho",
            "Sacred Rock|start||item.charcoal|nada além",
            "Sacred Rock|start||fragment_a,fragment_b,fragment_c|só se recria no alto",
            "Sacred Rock|start,sea_torii_gate,summit||fragment_a,fragment_b,fragment_c|o ramo no chão",
            "Sacred Rock|start,summit,final_puzzle|||Susanoo espera",
            "Sacred Rock|start,summit,final_puzzle,battle|||O sol brilha"
        };

        [MenuItem("Atlas/Japan/Check Content")]
        public static void RunMenu() => Debug.Log(Run() == 0 ? "[JapanContentCheck] OK" : "[JapanContentCheck] FAILED");

        public static void RunBatch() => EditorApplication.Exit(Run() == 0 ? 0 : 1);

        private static int Run()
        {
            var errors = new List<string>();
            var nodeIds = new HashSet<string>(JapanNarrative.Nodes().Select(n => n.id));
            Structure(errors, nodeIds);
            foreach (var row in Matrix) Row(errors, row);
            foreach (var e in errors) Debug.LogError("[JapanContentCheck] " + e);
            Debug.Log($"[JapanContentCheck] {JapanNarrative.Dialogues.Length} dialogues, {Matrix.Length} matrix rows, {errors.Count} errors.");
            return errors.Count;
        }

        private static void Structure(List<string> errors, HashSet<string> nodeIds)
        {
            foreach (var (file, _, build) in JapanNarrative.Dialogues)
            {
                DialogueNode[] nodes;
                try { nodes = build(); }
                catch (System.Exception e) { errors.Add($"{file}: {e.Message}"); continue; }
                for (int i = 0; i < nodes.Length; i++)
                {
                    var node = nodes[i];
                    if (node.text.Length > 300) errors.Add($"{file} node {i}: {node.text.Length} characters");
                    if (!node.choices.Any(c => c.IsUnconditional)) errors.Add($"{file} node {i}: no unconditional exit");
                    foreach (var e in OutOfOrder(node)) errors.Add($"{file} node {i}: {e}");
                    foreach (var c in node.choices)
                    {
                        if (c.nextNode < -1 || c.nextNode >= nodes.Length) errors.Add($"{file} node {i}: bad target");
                        foreach (var id in Ids(c)) if (!nodeIds.Contains(id)) errors.Add($"{file} node {i}: unknown node '{id}'");
                    }
                }
                foreach (var o in JapanNarrative.TalkOpeners(file))
                {
                    if (o.nextNode < 0 || o.nextNode >= nodes.Length) errors.Add($"{file}: opener target {o.nextNode}");
                    foreach (var id in Ids(o)) if (!nodeIds.Contains(id)) errors.Add($"{file} opener: unknown node '{id}'");
                }
            }
        }

        /// <summary>
        /// The shape every option list has: progress on top, information in the middle, the way out at the bottom.
        /// <c>DialogueAuthoring.Talk.Node</c> sorts them, so this reads the built asset back and fails if anything slipped.
        /// </summary>
        private static IEnumerable<string> OutOfOrder(DialogueNode node)
        {
            bool sawInfo = false, sawExit = false;
            foreach (var c in node.choices)
            {
                bool exit = IsWayOut(c);
                if (sawExit) { yield return "an option after the way out"; yield break; }
                if (exit) { sawExit = true; continue; }
                if (c.dimWhenRead) { sawInfo = true; continue; }
                if (sawInfo) { yield return "progress below information"; yield break; }
            }
        }

        /// <summary>A Bye(): it ends the talk and does nothing else.</summary>
        private static bool IsWayOut(DialogueChoice c) =>
            c.nextNode == -1 && string.IsNullOrEmpty(c.opensPuzzle) &&
            c.setsFlags.Length == 0 && c.grantsItems.Length == 0 &&
            c.removesItems.Length == 0 && c.reachesNodes.Length == 0;

        private static IEnumerable<string> Ids(DialogueChoice c) =>
            c.reachesNodes.Concat(c.requiresNodes.Select(n => n.TrimStart('!')));

        private static void Row(List<string> errors, string row)
        {
            var p = row.Split('|');
            string file = p[0];
            var state = new QuestState();
            foreach (var n in Split(p[1])) state.reachedNodes.Add(n);
            foreach (var f in Split(p[2]))
            {
                if (FlagToken.TryParse(f, out var flag, out var value)) state.flags[flag] = value;
            }
            foreach (var i in Split(p[3])) state.items.Add(i);

            var nodes = JapanNarrative.Dialogues.First(d => d.file == file).nodes();
            int entry = 0;
            foreach (var o in JapanNarrative.TalkOpeners(file))
            {
                if (!Met(state, o)) continue;
                entry = o.nextNode;
                break;
            }
            if (!nodes[entry].text.Contains(p[4]))
                errors.Add($"{file} [{p[1]}|{p[2]}|{p[3]}]: entry says \"{Short(nodes[entry].text)}\", expected to contain \"{p[4]}\"");
        }

        private static bool Met(QuestState state, DialogueChoice c)
        {
            foreach (var token in c.requiresItems)
            {
                bool negated = token.StartsWith("!");
                if (state.items.Contains(token.TrimStart('!')) == negated) return false;
            }
            return ChoiceRequirements.Met(state, null, c.requiresFlags, c.requiresNodes);
        }

        private static IEnumerable<string> Split(string s) =>
            s.Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries);

        private static string Short(string s) => s.Length > 50 ? s.Substring(0, 50) + "..." : s;
    }
}
