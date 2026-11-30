using System.Collections.Generic;
using System.Linq;
using Atlas.Core;
using Atlas.Dialogue;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Mesopotamia
{
    /// <summary>
    /// Checks the authored content without a scene: structure of every dialogue, and the state matrix (a QuestState
    /// per row, the entry line the player must hear). Menu: <c>Atlas/Mesopotamia/Check Content</c>; batch:
    /// <c>-executeMethod Atlas.EditorTools.Mesopotamia.MesopotamiaContentCheck.RunBatch</c> (exit code 1 on failure).
    /// </summary>
    internal static class MesopotamiaContentCheck
    {
        /// <summary>file | nodes reached | flags (x or x=false) | items | text the entry line must contain.</summary>
        private static readonly string[] Matrix =
        {
            // Guarda do Portão
            "Gate Guard|start|||Alto lá",
            "Gate Guard|start,access_quest|||conhece esta muralha melhor",
            "Gate Guard|start,access_quest,access_quest.sealed|||Voltou do porto",
            "Gate Guard|start,city_gate|||Pode passar",
            "Gate Guard|start,hub,side.merchant.accept||item.water_jar|Água, enfim",
            "Gate Guard|start,city_gate,hub,side.merchant|||já é seu",
            "Gate Guard|start||item.clay|não me serve",
            "Gate Guard|start,city_gate,eanna_gate|||portão! Em todos",
            "Gate Guard|start,city_gate,battle|||calmo",
            // Barqueiro
            "Boatman|start|||Cuidado onde pisa",
            "Boatman|start,access_quest|||ficou lá na ponta",
            "Boatman|start,access_quest||item.bitumen|Betume bom",
            "Boatman|start,access_quest,access_quest.sealed|||barco está firme",
            "Boatman|start,city_gate|||Já entrou, é?",
            "Boatman|start,city_gate,access_quest||item.bitumen|Betume bom",
            "Boatman|start,city_gate,access_quest|||ficou lá na ponta",
            "Boatman|start||item.bucket|Cuidado onde pisa",
            "Boatman|start,access_quest||item.bucket|não é para o meu barco",
            "Boatman|start,battle|||me chamou aqui para cima",
            "Boatman|start,battle,ending|partilha||os campos têm água",
            "Boatman|start,battle,ending|partilha=false||até onde ainda falta água",
            // Mercador
            "Merchant|hub|||Bem-vindo",
            "Merchant|hub,side.merchant.accept||item.water_jar|E o jarro",
            "Merchant|hub,side.merchant.accept|||tenho outro cheio",
            "Merchant|hub,side.merchant.accept,side.merchant|||selo",
            "Merchant|hub||item.bucket|não é meu",
            "Merchant|hub,line_b.complete|partilha||aldeia de junco",
            "Merchant|hub,line_b.complete|partilha=false||está seca",
            // Moradora
            "Resident|hub|||Bom dia",
            "Resident|hub,side.residents|||Gostou das tâmaras",
            "Resident|hub||item.clay|o que você está carregando",
            "Resident|hub,line_a.complete|memoria_fiel||gravou a verdade",
            "Resident|hub,line_a.complete|memoria_fiel=false||o que o rei mandou",
            "Resident|hub,line_b.complete|partilha||prima mora lá. Fez bem",
            // Escriba
            "Scribe|hub|||tábuas estão ficando lisas",
            "Scribe|hub,line_a.contact|||Ainda sem a argila",
            "Scribe|hub,line_a.contact||item.clay|Argila fresca! Perfeita",
            "Scribe|hub,line_a.contact||item.bucket|não é argila",
            "Scribe|hub,line_a.contact,line_a.clay|||já está na mesa",
            "Scribe|hub,line_a.contact,line_a.clay,line_a.puzzle|||ficou certo",
            "Scribe|hub,line_a.complete|memoria_fiel||guarda a verdade",
            "Scribe|hub,line_a.complete|memoria_fiel=false||o que o rei mandou",
            // Mesa, margem, balde, shaduf
            "Scribe Desk|line_a.contact|||lugar vazio",
            "Scribe Desk|line_a.contact||item.clay|argila assenta",
            "Scribe Desk|line_a.contact,line_a.clay|||assentada",
            "Clay Bank|line_a.contact|||precisa de um bolo",
            "Clay Bank|line_a.contact||item.clay|já leva um bolo",
            "Reed Bucket|line_b.contact|||falta no shaduf",
            "Reed Bucket|line_b.contact||item.bucket|O shaduf espera",
            "Shaduf Lever|start|||apontando para o sulco seco",
            "Shaduf Lever|line_b.contact|||fica no fio",
            "Shaduf Lever|line_b.contact,line_b.water|||descansa erguido",
            // Agricultor
            "Farmer|hub|||secando no pé",
            "Farmer|hub,line_b.contact|||Já tem o balde",
            "Farmer|hub,line_b.contact||item.bucket|Achou o meu balde",
            "Farmer|hub,line_b.contact,line_b.water|||água correndo",
            "Farmer|hub,line_b.complete|partilha||já mandou agradecer",
            "Farmer|hub,line_b.complete|partilha=false||vergonha é minha",
            // Sacerdote, altar, braseiro
            "Priest of Anu|hub|||fogo do altar apagou",
            "Priest of Anu|hub,line_c.contact|||Ainda sem as brasas",
            "Priest of Anu|hub,line_c.contact||item.eanna_ember|Brasas! Ainda vermelhas",
            "Priest of Anu|hub,line_c.contact,line_c.lit|||você aceita a minha versão",
            "Priest of Anu|hub,line_c.complete|ouviu_os_dois||franqueza",
            "Priest of Anu|hub,line_c.complete|ouviu_os_dois=false||concorde comigo",
            "Anu Altar|line_c.contact|||frio",
            "Anu Altar|line_c.contact||item.eanna_ember|espera as brasas",
            "Anu Altar|line_c.contact,line_c.lit|||queima alto",
            "Eanna Brazier|line_c.contact|||ainda queimam",
            "Eanna Brazier|line_c.contact||item.eanna_ember|já leva brasas",
            // Eanna
            "Priestess|line_c.contact|||Fale baixo",
            "Priestess|line_c.contact,line_c.priestess|||Já ouviu a minha parte",
            "Priestess|eanna_gate|||pátio é seu",
            "Priestess|eanna_gate,courtyard|||mosaico espera",
            // O Porteiro responde ao que o jogador aprendeu, pedaço por pedaço: antes de ele falar,
            // depois da recusa, com um, com dois e com os três.
            "Temple Guard|hub|||eu guardo a porta dele",
            "Temple Guard|hub,gilgamesh.porter|||não pesa pedra",
            "Temple Guard|hub,gilgamesh.porter||fragment_a|voltou com a escrita",
            "Temple Guard|hub,gilgamesh.porter||fragment_b|A cevada, então",
            "Temple Guard|hub,gilgamesh.porter||fragment_c|gosto por alturas",
            "Temple Guard|hub,gilgamesh.porter||fragment_a,fragment_b|Falta o céu",
            "Temple Guard|hub,gilgamesh.porter||fragment_a,fragment_c|campos secos",
            "Temple Guard|hub,gilgamesh.porter||fragment_b,fragment_c|Falta a escrita",
            "Temple Guard|hub,gilgamesh.porter||fragment_a,fragment_b,fragment_c|A tábua inteira",
            "Temple Guard|hub,gilgamesh.porter,eanna_gate|||sinais da tábua continuam apagados",
            "Temple Guard|hub,gilgamesh.porter,eanna_gate,final_puzzle|||acenderam",
            // Revisão 1: ecos que tocam uma vez, itens de outro, brasa apagada, rei congelado
            "Resident|hub,line_a.complete,line_b.complete|memoria_fiel,partilha||prima mora lá. Fez bem",
            "Resident|hub,line_a.complete,line_b.complete,echo.resident.b|memoria_fiel,partilha||gravou a verdade",
            "Resident|hub,line_c.complete|ouviu_os_dois||conversaram",
            "Resident|hub,line_c.complete|ouviu_os_dois=false||só a dele",
            "Merchant|hub,side.merchant,line_b.complete,echo.merchant.b|partilha||guarda te deu o selo",
            "Gate Guard|start,access_quest||item.bitumen|Esse pote de betume",
            "Scribe|hub||item.bucket|tábuas estão ficando lisas",
            "Farmer|hub||item.clay|secando no pé",
            "Priest of Anu|hub,line_c.complete,eanna_gate|ouviu_os_dois||franqueza",
            "Priest of Anu|hub,line_c.complete,eanna_gate,echo.priest.c|ouviu_os_dois||portão do Eanna abriu",
            "Priestess|line_c.complete,eanna_gate|ouviu_os_dois||céu e a terra",
            "Priestess|line_c.complete,eanna_gate|ouviu_os_dois=false||sem passar por aqui",
            "Priestess|line_c.contact,line_c.priestess,line_c.complete,eanna_gate|ouviu_os_dois=false||ainda assim ficou",
            "Priestess|line_c.complete,eanna_gate,echo.priestess.c|ouviu_os_dois||pátio é seu",
            "Eanna Brazier|line_c.contact|world.brasa_apagou||pote está vazio",
            "Gilgamesh|start|||Nada muda",

            // O fim
            "Gilgamesh|battle|||Você me venceu",
            "Gilgamesh|battle,ending|||portal espera",
            "Bitumen Pot|access_quest|||precisa dele",
            "Bitumen Pot|access_quest,access_quest.sealed|||vazio",
            "Brick Mould|start|||Uma forma de tijolo",
            "Brick Mould|start,side.brickworks|||já está com você"
        };

        [MenuItem("Atlas/Mesopotamia/Check Content")]
        public static void RunMenu() => Debug.Log(Run() == 0 ? "[ContentCheck] OK" : "[ContentCheck] FAILED");

        /// <summary>First launch in a worktree with a copied Library: reimports the scripts so asset types resolve.</summary>
        public static void ImportScripts()
        {
            AssetDatabase.ImportAsset("Assets/_Atlas/Scripts",
                ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            EditorApplication.Exit(0);
        }

        public static void RunBatch() => EditorApplication.Exit(Run() == 0 ? 0 : 1);

        /// <summary>Batch: writes every content asset (items, nodes, dialogues, POIs, duel), then checks.</summary>
        public static void UpdateAndCheckBatch()
        {
            MesopotamiaItemSetup.UpdateAllContent();
            Atlas.EditorTools.MesopotamiaBattleContent.UpdateAsset();
            AssetDatabase.SaveAssets();
            EditorApplication.Exit(Run() == 0 ? 0 : 1);
        }

        private static int Run()
        {
            var errors = new List<string>();
            var nodeIds = new HashSet<string>(MesopotamiaContent.Nodes().Select(n => n.id));
            Structure(errors, nodeIds);
            Farewells(errors);
            foreach (var row in Matrix) Row(errors, row);
            foreach (var e in errors) Debug.LogError("[ContentCheck] " + e);
            Debug.Log($"[ContentCheck] {MesopotamiaContent.Dialogues.Length} dialogues, {Matrix.Length} matrix rows, {errors.Count} errors.");
            return errors.Count;
        }

        /// <summary>
        /// The farewell said over a person's head when the box closes. It has to name somebody the
        /// content owns, it has to fit in a bubble, and it has to belong to a person: the nine who get a
        /// mouth from <c>MesopotamiaPuzzleSetup.GiveAsides</c>, never a pot and never Gilgamesh, whose
        /// conversation ends in the duel.
        /// </summary>
        private static void Farewells(List<string> errors)
        {
            const int limit = 90;
            var people = new HashSet<string>(MesopotamiaPuzzleSetup.SpeakingFiles);
            foreach (var (file, line) in MesopotamiaContent.Farewells)
            {
                if (!MesopotamiaContent.Dialogues.Any(d => d.file == file))
                    errors.Add($"farewell '{file}': no such dialogue");
                else if (!people.Contains(file))
                    errors.Add($"farewell '{file}': not one of the people who speak from a bubble");
                if (string.IsNullOrWhiteSpace(line)) errors.Add($"farewell '{file}': empty");
                else if (line.Length > limit) errors.Add($"farewell '{file}': {line.Length} characters (max {limit})");
            }
        }

        private static void Structure(List<string> errors, HashSet<string> nodeIds)
        {
            foreach (var (file, _, build) in MesopotamiaContent.Dialogues)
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
                foreach (var o in MesopotamiaContent.TalkOpeners(file))
                {
                    if (o.nextNode < 0 || o.nextNode >= nodes.Length) errors.Add($"{file}: opener target {o.nextNode}");
                    foreach (var id in Ids(o)) if (!nodeIds.Contains(id)) errors.Add($"{file} opener: unknown node '{id}'");
                }
            }
        }

        /// <summary>
        /// The shape every option list has: progress on top, information in the middle, the way out
        /// at the bottom. <c>MesopotamiaContent.Talk.Node</c> sorts them, so this reads the built
        /// asset back and fails if anything slipped past the sort — a list hand-written somewhere
        /// else, or an option that stopped being what it looks like.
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

        /// <summary>
        /// A <c>Bye()</c>: it ends the talk and does nothing else. An option that ends the talk but
        /// takes an item or sets a flag ("Eu levo.") is progress, not a way out.
        /// </summary>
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

            var nodes = MesopotamiaContent.Dialogues.First(d => d.file == file).nodes();
            int entry = 0;
            foreach (var o in MesopotamiaContent.TalkOpeners(file))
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
