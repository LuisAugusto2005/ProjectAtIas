using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// Checks the authored Brazil dialogue without a scene: the structure of every dialogue, the state matrix (a
    /// QuestState per row, the entry line the player must hear) and the farewells. Mirrors JapanContentCheck and
    /// MesopotamiaContentCheck. Menu: <c>Atlas/Brazil/Check Content</c>; batch:
    /// <c>-executeMethod Atlas.EditorTools.Brazil.BrazilContentCheck.RunBatch</c> (exit code 1 on failure).
    /// </summary>
    internal static class BrazilContentCheck
    {
        /// <summary>file | nodes reached | flags (x or x=false) | items | text the entry line must contain.</summary>
        private static readonly string[] Matrix =
        {
            // ---------------------------------------------------------------- Morubixaba
            "Chief|start|||Seja bem-vindo",
            "Chief|start,explore.cratera|||buraco com os seus olhos",
            "Chief|start||item.raizes|carregando coisa da aldeia",
            "Chief|start,line_a.complete|mata_poupada||terra velha",
            "Chief|start,line_a.complete|mata_poupada=false||queimar um trecho novo",
            "Chief|start,line_a.complete,echo.chief.a|mata_poupada||Seja bem-vindo",
            "Chief|start,battle|||Dormi a noite inteira",

            // ---------------------------------------------------------------- Pajé
            "Shaman|start|||Eu sou o pajé",
            "Shaman|start,paje.ritual|||Falta trazer o que eu pedi",
            "Shaman|start,paje.ritual||item.barro|não é meu",
            "Shaman|start,paje.ritual||item.sementes|Falta trazer",
            "Shaman|start,paje.ritual,side.ervas.found||item.folhas|Falta trazer",
            "Shaman|start,line_b.complete|remanso_poupado||deixou a água descansar",
            "Shaman|start,line_b.complete|remanso_poupado=false||tirou o que ainda havia",
            "Shaman|start,line_c.complete|festa_da_aldeia||tanta gente atrás de mim",
            "Shaman|start,line_c.complete|festa_da_aldeia=false||Cantei sozinho",
            "Shaman|start,battle|||o céu está limpo",

            // ---------------------------------------------------------------- Artesã
            "Artisan|start|||preparando as tintas",
            "Artisan|start,line_c.pintura|||Leve as sementes ao pajé",
            "Artisan|start||item.raizes|não é para mim",
            "Artisan|start||item.barro|preparando as tintas",
            "Artisan|start,line_c.complete|festa_da_aldeia||aldeia inteira vai descer",
            "Artisan|start,line_c.complete|festa_da_aldeia=false||pajé vai sozinho",
            "Artisan|start,battle|||pega de primeira",

            // ---------------------------------------------------------------- Agricultora
            "Farmer|start|||dia de fazer farinha",
            "Farmer|start,line_a.contact|||Raiz na coivara",
            "Farmer|start,line_a.contact,line_a.farinha|||dia de fazer farinha",
            "Farmer|start,line_a.contact||item.barro|não é da roça",
            "Farmer|start,line_a.contact||item.raizes|Raiz na coivara",
            "Farmer|start,line_a.complete|mata_poupada||limpando a roça velha",
            "Farmer|start,line_a.complete|mata_poupada=false||roça nova já está de pé",
            "Farmer|start,battle|||Trovão nenhum",

            // ---------------------------------------------------------------- Pescador
            "Fisherman|start|||não espante os peixes",
            "Fisherman|start,line_b.contact|||peixe não sumiu todo",
            "Fisherman|start,line_b.contact||item.cabaca|peixe não sumiu todo",
            "Fisherman|start,line_b.pesca|||cabaça ainda está vazia",
            "Fisherman|start,line_b.pesca||item.cabaca|cabaça ainda está vazia",
            "Fisherman|start,line_b.contact||item.toras|não é da pesca",
            "Fisherman|start,line_b.complete|remanso_poupado||remanso já faz barulho",
            "Fisherman|start,line_b.complete|remanso_poupado=false||Secamos o remanso",
            "Fisherman|start,battle|||água voltou a correr",

            // ---------------------------------------------------------------- Ancião
            "Elder|start|||Senta, senta",
            "Elder|start,side.nomes.done|||aprendeu os nomes",
            "Elder|start||item.folhas|tem dono",
            "Elder|start,side.escambo.complete|escambo||Machado de ferro",
            "Elder|start,side.escambo.complete|escambo=false||sem as toras",
            "Elder|start,battle|||história nova",

            // ---------------------------------------------------------------- Marinheiros
            "Sailors|start|||Nós ancoramos",
            "Sailors|start||item.toras|Nós ancoramos",
            "Sailors|start||item.barro|madeira vermelha",
            "Sailors|start,side.escambo.complete|escambo||carregando as toras",
            "Sailors|start,side.escambo.complete|escambo=false||levantando âncora",
            "Sailors|start,battle|||estrondo parar",

            // ---------------------------------------------------------------- Tupã
            "Tupa|start,battle|||O estrondo era meu",
            "Tupa|start,battle,ending|||monte está aberto",

            // ---------------------------------------------------------------- props das linhas
            "Coivara|start|||rama da mandioca",
            "Coivara|start,line_a.complete|||não preciso de raiz",
            "Tipiti|start|||forno de barro aceso",
            "Tipiti|start,line_a.contact|||Sem raiz não há massa",
            "Tipiti|start,line_a.farinha|||peneirada e seca",
            "Bark Canoe|start|||vara comprida de empurrar",
            "Bark Canoe|start,line_b.pesca|||vara comprida de empurrar",
            "Falls Pool|start|||não tenho em que levar",
            "Falls Pool|start,line_b.contact|||borrifo molha a pedra",
            "Falls Pool|start,line_b.nascente|||já está cheia",
            "Clay Bank|start|||tirar com a mão",
            "Clay Bank|start,line_c.complete|||barro bastante",
            "Drying Racks|start|||Não preciso de nada",
            "Drying Racks|start,line_c.pintura|||sementes graúdas",
            "Drying Racks|start,line_c.complete|||continuam cheios",
            "Brazilwood Logs|start|||tocos em volta",
            "Brazilwood Logs|start,side.escambo.contact|||mancha a mão",
            "Brazilwood Logs|start,side.escambo.complete|||pilha continua ali",
            "Rock Leaves|start|||Não sei para que serve",
            "Rock Leaves|start,side.ervas.ask|||até o mar",
            "Rock Leaves|start,side.ervas.found|||floresta não acaba"
        };

        /// <summary>The people who speak from a bubble, and therefore the only ones who may have a farewell.</summary>
        private static readonly string[] PeopleWithAMouth =
            { "Chief", "Shaman", "Artisan", "Elder", "Farmer", "Fisherman", "Sailors" };

        [MenuItem("Atlas/Brazil/Check Content")]
        public static void RunMenu() => Debug.Log(Run() == 0 ? "[BrazilContentCheck] OK" : "[BrazilContentCheck] FAILED");

        public static void RunBatch() => EditorApplication.Exit(Run() == 0 ? 0 : 1);

        private static int Run()
        {
            var errors = new List<string>();
            var nodeIds = new HashSet<string>(BrazilNarrative.Nodes().Select(n => n.id));
            Structure(errors, nodeIds);
            Farewells(errors);
            foreach (var row in Matrix) Row(errors, row);
            foreach (var e in errors) Debug.LogError("[BrazilContentCheck] " + e);
            Debug.Log($"[BrazilContentCheck] {BrazilNarrative.Dialogues.Length} diálogos, {Matrix.Length} linhas " +
                      $"de matriz, {errors.Count} erros.");
            return errors.Count;
        }

        private static void Structure(List<string> errors, HashSet<string> nodeIds)
        {
            foreach (var (file, speaker, build) in BrazilNarrative.Dialogues)
            {
                if (string.IsNullOrWhiteSpace(speaker)) errors.Add($"{file}: no speaker name");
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
                foreach (var o in BrazilNarrative.TalkOpeners(file))
                {
                    if (o.nextNode < 0 || o.nextNode >= nodes.Length) errors.Add($"{file}: opener target {o.nextNode}");
                    foreach (var id in Ids(o)) if (!nodeIds.Contains(id)) errors.Add($"{file} opener: unknown node '{id}'");
                }
            }
        }

        /// <summary>
        /// The farewell is read in a bubble over a person's head, not in a 540 px box: it has to be short, it has
        /// to belong to somebody who has a mouth, and it must hold in every state, so there is only one.
        /// </summary>
        private static void Farewells(List<string> errors)
        {
            const int limit = 90;
            var files = new HashSet<string>(BrazilNarrative.Dialogues.Select(d => d.file));
            foreach (var (file, line) in BrazilNarrative.Farewells)
            {
                if (!files.Contains(file)) errors.Add($"farewell '{file}': no such dialogue");
                else if (!PeopleWithAMouth.Contains(file))
                    errors.Add($"farewell '{file}': not one of the people who speak from a bubble");
                if (string.IsNullOrWhiteSpace(line)) errors.Add($"farewell '{file}': empty");
                else if (line.Length > limit) errors.Add($"farewell '{file}': {line.Length} characters (max {limit})");
            }
            foreach (var file in PeopleWithAMouth)
                if (string.IsNullOrWhiteSpace(BrazilNarrative.FarewellFor(file)))
                    errors.Add($"farewell '{file}': missing — every person who speaks has one");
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
                bool exit = c.IsWayOut;
                if (sawExit) { yield return "an option after the way out"; yield break; }
                if (exit) { sawExit = true; continue; }
                if (c.dimWhenRead) { sawInfo = true; continue; }
                if (sawInfo) { yield return "progress below information"; yield break; }
            }
        }

        private static IEnumerable<string> Ids(DialogueChoice c) =>
            c.reachesNodes.Concat(c.requiresNodes.Select(n => n.TrimStart('!')));

        private static void Row(List<string> errors, string row)
        {
            var p = row.Split('|');
            string file = p[0];
            var state = new QuestState();
            foreach (var n in Split(p[1])) state.reachedNodes.Add(n);
            foreach (var f in Split(p[2]))
                if (FlagToken.TryParse(f, out var flag, out var value)) state.flags[flag] = value;
            foreach (var i in Split(p[3])) state.items.Add(i);

            var nodes = BrazilNarrative.Dialogues.First(d => d.file == file).nodes();
            int entry = 0;
            foreach (var o in BrazilNarrative.TalkOpeners(file))
            {
                if (!Met(state, o)) continue;
                entry = o.nextNode;
                break;
            }
            if (!nodes[entry].text.Contains(p[4]))
                errors.Add($"{file} [{p[1]}|{p[2]}|{p[3]}]: entry says \"{Short(nodes[entry].text)}\", " +
                           $"expected to contain \"{p[4]}\"");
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
