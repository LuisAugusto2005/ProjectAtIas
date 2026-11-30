using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// Checks the authored Greece dialogue without a scene: structure of every dialogue, and the state matrix (a
    /// QuestState per row, the entry line the player must hear). Mirrors JapanContentCheck. Menu:
    /// <c>Atlas/Greece/Check Content</c>; batch:
    /// <c>-executeMethod Atlas.EditorTools.Greece.GreeceContentCheck.RunBatch</c> (exit code 1 on failure).
    /// </summary>
    internal static class GreeceContentCheck
    {
        /// <summary>file | nodes reached | flags (x or x=false) | items | text the entry line must contain.</summary>
        private static readonly string[] Matrix =
        {
            // Oleiro
            "Potter|start,hub|||dia de ostracismo",
            "Potter|start,hub||item.symbols|não é cerâmica",
            "Potter|start,hub,line_a.contact|||A urna está perto do altar",
            "Potter|start,hub,line_a.contact,line_a.counted|||o meu caco decide",
            "Potter|start,hub,line_a.contact,line_a.counted,line_a.complete|voto_proprio||escrevi o nome em que acredito",
            "Potter|start,hub,line_a.contact,line_a.counted,line_a.complete|voto_proprio=false||O Fílon está riscado",
            "Potter|start,hub,stair_gate|||largaram a escadaria",
            "Potter|start,hub,stair_gate,battle|||O céu limpou",
            // Jovem Espartana
            "Spartan Girl|start,hub|||as meninas também treinam",
            "Spartan Girl|start,hub||item.symbols|não é lança nem escudo",
            "Spartan Girl|start,hub,line_b.contact|||ficam no suporte",
            "Spartan Girl|start,hub,line_b.contact,line_b.armed|||de aspis e lança",
            "Spartan Girl|start,hub,line_b.contact,line_b.armed,line_b.phalanx|||Agora a corrida",
            "Spartan Girl|start,hub,line_b.contact,line_b.armed,line_b.phalanx,line_b.race|falange||Voltou da corrida",
            "Spartan Girl|start,hub,line_b.race,line_b.complete|falange||não para de falar de você",
            "Spartan Girl|start,hub,line_b.race,line_b.complete|falange=false||Você foi rápido",
            "Spartan Girl|start,hub,stair_gate|||escudo no braço",
            "Spartan Girl|start,hub,stair_gate,battle|||O céu abriu",
            // Lícon
            "Licon|start,hub,line_b.phalanx|||me dá uma mão",
            "Licon|start,hub,line_b.phalanx||item.symbols|atadura",
            "Licon|start,hub,line_b.phalanx,line_b.race|falange||Valeu por voltar",
            "Licon|start,hub,line_b.phalanx,line_b.race|falange=false||ganhei uma pedra",
            "Licon|start,hub,line_b.race,line_b.complete|falange||Contei para o campo inteiro",
            "Licon|start,hub,line_b.race,line_b.complete|falange=false||corro do seu lado",
            "Licon|start,hub,line_b.race,line_b.complete,echo.licon.b|falange||Valeu por voltar",
            "Licon|start,hub,battle|||O tornozelo sarou",
            // Sacerdotisa
            "Priestess|start,hub|||o altar está vazio",
            "Priestess|start,hub,line_c.contact|||A cesta de símbolos rolou",
            "Priestess|start,hub,line_c.contact||item.symbols|Você achou a cesta",
            "Priestess|start,hub,line_c.contact,line_c.symbols|||O altar está completo",
            "Priestess|start,hub,line_c.symbols,line_c.complete|ouviu_os_dois||ouviu o Marinheiro",
            "Priestess|start,hub,line_c.symbols,line_c.complete|ouviu_os_dois=false||pense como eu",
            "Priestess|start,hub,stair_gate|||Que Atena guie",
            "Priestess|start,hub,stair_gate,battle|||filha e pai",
            // Marinheiro
            "Sailor|start,hub|||nenhuma trirreme sai",
            "Sailor|start,hub||item.symbols|não é remo",
            "Sailor|start,hub,line_a.complete|voto_proprio||sem rancor",
            "Sailor|start,hub,line_a.complete|voto_proprio=false||rancor de vizinho",
            "Sailor|start,hub,line_a.complete,echo.sailor.a|voto_proprio||nenhuma trirreme sai",
            "Sailor|start,hub,stair_gate|||a frota sai",
            "Sailor|start,hub,battle|||são irmãos",
            // Viajante
            "Traveler|start|||Cada raio que cai",
            "Traveler|start,access_quest|||Cada raio que cai",
            "Traveler|start,access_quest,access_quest.asked|||Me leve até os oliveirais",
            "Traveler|start||item.symbols|não é meu",
            "Traveler|start,access_quest,access_quest.asked,access_quest.found|||Obrigado por me trazer",
            "Traveler|start,hub,line_c.complete|ouviu_os_dois||quem ouve os dois",
            "Traveler|start,hub,line_c.complete|ouviu_os_dois=false||lado de Atena",
            "Traveler|start,hub,stair_gate|||Eu fico aqui",
            "Traveler|start,hub,battle|||O céu limpou",
            // Colhedora
            "Olive Picker|start,hub|||as azeitonas não esperam",
            "Olive Picker|start,hub,side.olives|||caíram bem",
            "Olive Picker|start,hub||item.symbols|não cabe na minha cesta",
            "Olive Picker|start,hub,line_c.complete|ouviu_os_dois||os dois lados",
            "Olive Picker|start,hub,line_c.complete|ouviu_os_dois=false||ficou com Atena",
            "Olive Picker|start,hub,battle|||os outros colhedores voltaram",
            // Veterano
            "Veteran|start,hub|||Estrangeiro no refeitório",
            "Veteran|start,hub,side.mess|||desceu",
            "Veteran|start,hub||item.symbols|não se come",
            "Veteran|start,hub,line_b.complete|falange||com você ao lado",
            "Veteran|start,hub,line_b.complete|falange=false||mancando atrás",
            "Veteran|start,hub,battle|||servido no sol",
            // Ator
            "Actor|start,hub|||Ah, plateia",
            "Actor|start,hub,side.theater|||Cuide bem da máscara",
            "Actor|start,hub||item.symbols|não é adereço",
            "Actor|start,hub,line_a.complete|voto_proprio||mudou de ideia",
            "Actor|start,hub,line_a.complete|voto_proprio=false||escrito por rancor",
            "Actor|start,hub,battle|||encher a encosta",
            // Zeus
            "Zeus|start|||Volte quando o céu clarear",
            "Zeus|start,battle|||três ramos",
            "Zeus|start,battle,ending|||O portal espera",
            // Herma
            "Herm|start|||Gravada na pedra",
            "Herm|start,access_quest|||continua gravada",
            "Herm|start||item.symbols|não uma oferenda",
            "Herm|start,herm_gate|||Quem viaja com a bênção",
            "Herm|start,herm_gate||item.symbols|Quem viaja com a bênção",
            "Herm|start,battle|||ramo de oliveira aos pés",
            // Urna
            "Ostraka Urn|start,hub|||Melhor não mexer",
            "Ostraka Urn|start,hub,line_a.contact|||quem teve mais votos",
            "Ostraka Urn|start,hub,line_a.contact||item.symbols|não pesam nada",
            "Ostraka Urn|start,hub,line_a.contact,line_a.counted|||quatro, quatro e dois",
            "Ostraka Urn|start,hub,line_a.counted,line_a.complete|||um caco a mais",
            "Ostraka Urn|start,hub,battle|||a cidade votou",
            // Suporte de armas
            "Weapon Rack|start,hub|||melhor não pegar",
            "Weapon Rack|start,hub,line_b.contact|||falta um escudo",
            "Weapon Rack|start,hub,line_b.contact||item.symbols|vai no braço",
            "Weapon Rack|start,hub,line_b.contact,line_b.armed|||o que está com você",
            "Weapon Rack|start,hub,battle|||cheio de novo",
            // Cesta de símbolos
            "Symbols Basket|start,hub|||Não parece estar aqui por acaso",
            "Symbols Basket|start,hub,line_c.contact|||A Sacerdotisa espera",
            "Symbols Basket|start,hub,line_c.contact||item.symbols|Você já leva a cesta",
            "Symbols Basket|start,hub,line_c.contact,line_c.symbols|||voltaram ao altar",
            "Symbols Basket|start,hub,battle|||está limpa",
            // Altar de Atena
            "Athena Altar|start,hub|||Hoje está vazio",
            "Athena Altar|start,hub,line_c.contact|||rolaram com a cesta",
            "Athena Altar|start,hub,line_c.contact||item.symbols|Ponha cada um",
            "Athena Altar|start,hub,line_c.contact,line_c.symbols|||Cada deus com o seu símbolo",
            "Athena Altar|start,hub,battle|||brilham",
            // Marco da trégua
            "Truce Stone|start,hub|||ninguém sobe",
            "Truce Stone|start,hub||fragment_a|reconhecer o ramo",
            "Truce Stone|start,hub||fragment_b|reconhecer o ramo",
            "Truce Stone|start,hub||fragment_c|reconhecer o ramo",
            "Truce Stone|start,hub||fragment_a,fragment_b,fragment_c|vai precisar dos três",
            "Truce Stone|start,hub||item.symbols|não afasta raio",
            "Truce Stone|start,hub,stair_gate|||A escadaria está livre",
            "Truce Stone|start,hub,stair_gate,battle|||O céu está limpo",
            // Coluna caída
            "Fallen Column|start|||faltam os ramos de Atenas, de Esparta e dos deuses",
            "Fallen Column|start||fragment_a|faltam os ramos de Esparta e dos deuses",
            "Fallen Column|start||fragment_b|faltam os ramos de Atenas e dos deuses",
            "Fallen Column|start||fragment_c|faltam os ramos de Atenas e de Esparta",
            "Fallen Column|start||fragment_a,fragment_b|falta o ramo dos deuses",
            "Fallen Column|start||fragment_a,fragment_c|falta o ramo de Esparta",
            "Fallen Column|start||fragment_b,fragment_c|falta o ramo de Atenas",
            "Fallen Column|start||item.symbols|nada além",
            "Fallen Column|start||fragment_a,fragment_b,fragment_c|só se refaz na plataforma",
            "Fallen Column|start,stair_gate,summit||fragment_a,fragment_b,fragment_c|Trance a coroa",
            "Fallen Column|start,summit,final_puzzle|||Zeus espera",
            "Fallen Column|start,summit,final_puzzle,battle|||brilha ao sol"
        };

        [MenuItem("Atlas/Greece/Check Content")]
        public static void RunMenu() => Debug.Log(Run() == 0 ? "[GreeceContentCheck] OK" : "[GreeceContentCheck] FAILED");

        public static void RunBatch() => EditorApplication.Exit(Run() == 0 ? 0 : 1);

        internal static int Run()
        {
            var errors = new List<string>();
            var nodeIds = new HashSet<string>(GreeceNarrative.Nodes().Select(n => n.id));
            Structure(errors, nodeIds);
            foreach (var row in Matrix) Row(errors, row);
            foreach (var e in errors) Debug.LogError("[GreeceContentCheck] " + e);
            Debug.Log($"[GreeceContentCheck] {GreeceNarrative.Dialogues.Length} dialogues, {Matrix.Length} matrix rows, {errors.Count} errors.");
            return errors.Count;
        }

        private static void Structure(List<string> errors, HashSet<string> nodeIds)
        {
            foreach (var (file, _, build) in GreeceNarrative.Dialogues)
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
                foreach (var o in GreeceNarrative.TalkOpeners(file))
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

            var nodes = GreeceNarrative.Dialogues.First(d => d.file == file).nodes();
            int entry = 0;
            foreach (var o in GreeceNarrative.TalkOpeners(file))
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
