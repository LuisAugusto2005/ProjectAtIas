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
            // Aprendiz
            "Apprentice|hub|||mestre está olhando",
            "Apprentice|hub,line_a.contact|||pegando argila nova",
            "Apprentice|hub,line_a.complete|memoria_fiel||gravou a verdade",
            "Apprentice|hub,line_a.complete|memoria_fiel=false||Os sinais saíram tortos",
            // Escriba
            "Scribe|hub|||tábuas estão ficando lisas",
            "Scribe|hub,line_a.contact|||Ainda sem a argila",
            "Scribe|hub,line_a.contact||item.clay|Argila fresca! Perfeita",
            "Scribe|hub,line_a.contact||item.bucket|não é argila",
            "Scribe|hub,line_a.contact,line_a.clay|||já está na mesa",
            "Scribe|hub,line_a.contact,line_a.clay,line_a.puzzle|||ficou certo",
            "Scribe|hub,line_a.complete|memoria_fiel||guarda a verdade",
            "Scribe|hub,line_a.complete|memoria_fiel=false||o que o rei mandou",
            // Mesa, margem, balde, comportas
            "Scribe Desk|line_a.contact|||lugar vazio",
            "Scribe Desk|line_a.contact||item.clay|argila assenta",
            "Scribe Desk|line_a.contact,line_a.clay|||assentada",
            "Clay Bank|line_a.contact|||precisa de um bolo",
            "Clay Bank|line_a.contact||item.clay|já leva um bolo",
            "Reed Bucket|line_b.contact|||pode levar",
            "Reed Bucket|line_b.contact||item.bucket|já leva o balde",
            // O canal: cabeceira, shaduf, comporta dos campos, comporta da aldeia.
            "Head Sluice|start|||ninguém ainda disse",
            "Head Sluice|line_b.contact|||dá para cavar",
            "Head Sluice|line_b.contact||item.bucket|dá para cavar",
            "Head Sluice|line_b.contact,line_b.water|||corre por ela",
            "Shaduf Lever|start|||apontando para o sulco seco",
            "Shaduf Lever|line_b.contact|||de um nível para o outro",
            "Shaduf Lever|line_b.contact,line_b.water|||descansa erguido",
            "Sluices|start|||ninguém ainda disse",
            "Sluices|line_b.contact|||balde após balde",
            "Sluices|line_b.contact||item.bucket|balde após balde",
            "Sluices|line_b.contact,line_b.water|||corre pelos sulcos",
            "Sluices|line_b.contact,line_b.water,line_b.complete|partilha||os dois lados",
            "Sluices|line_b.contact,line_b.water,line_b.complete|partilha=false||continua seco",
            "Village Sluice|start|||seco",
            "Village Sluice|line_b.contact|||escolha de quem mexe",
            "Village Sluice|line_b.contact,line_b.complete|partilha||desce pelo canal de junco",
            "Village Sluice|line_b.contact,line_b.complete|partilha=false||continua baixada",
            // Agricultor
            "Farmer|hub|||secando no pé",
            "Farmer|hub,line_b.contact|||Já tem o balde",
            "Farmer|hub,line_b.contact||item.bucket|balde de junco é da aldeia",
            "Farmer|hub,line_b.contact,line_b.water|||água correndo",
            "Farmer|hub,line_b.complete|partilha||aldeia de junco já vem",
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
            "Temple Guard|hub|||portão do Eanna",
            "Temple Guard|hub,line_a.complete|||Já vejo um pedaço",
            "Temple Guard|hub||fragment_a,fragment_b,fragment_c|encaixam",
            "Temple Guard|hub,eanna_gate|||sinais da tábua continuam apagados",
            "Temple Guard|hub,eanna_gate,final_puzzle|||acenderam",
            // Revisão 1: ecos que tocam uma vez, itens de outro, brasa apagada, rei congelado
            "Resident|hub,line_a.complete,line_b.complete|memoria_fiel,partilha||prima mora lá. Fez bem",
            "Resident|hub,line_a.complete,line_b.complete,echo.resident.b|memoria_fiel,partilha||gravou a verdade",
            "Resident|hub,line_c.complete|ouviu_os_dois||conversaram",
            "Resident|hub,line_c.complete|ouviu_os_dois=false||só a dele",
            "Merchant|hub,side.merchant,line_b.complete,echo.merchant.b|partilha||guarda te deu o selo",
            "Apprentice|hub||item.clay|mesa do mestre",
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
            foreach (var row in Matrix) Row(errors, row);
            foreach (var e in errors) Debug.LogError("[ContentCheck] " + e);
            Debug.Log($"[ContentCheck] {MesopotamiaContent.Dialogues.Length} dialogues, {Matrix.Length} matrix rows, {errors.Count} errors.");
            return errors.Count;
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
