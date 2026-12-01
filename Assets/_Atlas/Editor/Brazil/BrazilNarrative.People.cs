using System;
using Atlas.Dialogue;
using Atlas.EditorTools.Content;
using UnityEditor;
using UnityEngine;
using static Atlas.EditorTools.Content.DialogueAuthoring;

namespace Atlas.EditorTools.Brazil
{
    /// <summary>
    /// The talkers of the Brazil level. Each Talk is a state matrix: the openers are the rows (first match wins,
    /// most specific first), the greeting nodes are the lines. Node 0 is the neutral menu used when nothing
    /// matches. Spec: Docs/BRAZIL_NARRATIVE_SPEC.md. Every fact spoken here comes from a POI's <c>facts</c> in
    /// <see cref="BrazilContent.Pois"/>; nothing else does.
    /// </summary>
    internal static partial class BrazilNarrative
    {
        /// <summary>Every item the player carries for a mission (KeyItem.missionItem).</summary>
        internal static readonly string[] MissionItems =
            { "item.raizes", "item.cabaca", "item.barro", "item.sementes", "item.toras", "item.folhas" };

        /// <summary>A <see cref="DialogueAuthoring.Talk"/> that knows this level's mission items.</summary>
        internal sealed class Talk : DialogueAuthoring.Talk
        {
            public Talk() : base(MissionItems) { }
        }

        private const string DialogueAssetFolder = "Assets/_Atlas/Environment/Brazil/Dialogue";

        /// <summary>Asset file (Assets/_Atlas/Environment/Brazil/Dialogue), name shown in game, nodes.</summary>
        public static readonly (string file, string speaker, Func<DialogueNode[]> nodes)[] Dialogues =
        {
            // Pessoas.
            ("Chief", "Morubixaba", () => Chief().Nodes()),
            ("Shaman", "Pajé", () => Shaman().Nodes()),
            ("Artisan", "Artesã", () => Artisan().Nodes()),
            ("Elder", "Ancião", () => Elder().Nodes()),
            ("Farmer", "Agricultora", () => Farmer().Nodes()),
            ("Fisherman", "Pescador", () => Fisherman().Nodes()),
            ("Sailors", "Marinheiros", () => Sailors().Nodes()),
            ("Tupa", "Tupã", () => Tupa().Nodes()),
            // Coisas, não pessoas: o jogador aperta E nelas igual. Ver PropInteractable (.Props.cs).
            ("Coivara","Coivara", () => Coivara().Nodes()),
            ("Tipiti", "Tipiti", () => Tipiti().Nodes()),
            ("Bark Canoe", "Canoa de casca", () => BarkCanoe().Nodes()),
            ("Falls Pool", "Poço da cachoeira", () => FallsPool().Nodes()),
            ("Clay Bank", "Barranco de barro", () => ClayBank().Nodes()),
            ("Drying Racks", "Varais da praça", () => DryingRacks().Nodes()),
            ("Brazilwood Logs", "Toras de pau-brasil", () => BrazilwoodLogs().Nodes()),
            ("Rock Leaves", "Folhas da pedra", () => RockLeaves().Nodes())
        };

        /// <summary>
        /// What each person says over their own head when the conversation closes, by the goodbye option or by
        /// Esc. One line per person, short because it is read in a bubble and not in the box, and written to
        /// hold in every state — there is only one, so it cannot speak of a quest step.
        /// <para>
        /// People only: a tipiti does not say goodbye, and Tupã's conversation ends the level. The seven names
        /// here are the ones <c>BrazilNarrativeSetup.GiveAsides</c> gives a mouth to.
        /// </para>
        /// </summary>
        internal static readonly (string file, string line)[] Farewells =
        {
            ("Chief", "Vá com cuidado. A aldeia fica aqui."),
            ("Shaman", "Vá. O céu ainda está inquieto."),
            ("Artisan", "Volte quando quiser ver as tintas."),
            ("Elder", "Vá, mas volte para ouvir o resto."),
            ("Farmer", "Vá. A roça não anda sozinha."),
            ("Fisherman", "Vá devagar, não espante os peixes."),
            ("Sailors", "Boa sorte na mata, moço.")
        };

        /// <summary>The person's farewell, or empty for anyone who has none.</summary>
        internal static string FarewellFor(string file)
        {
            foreach (var (name, line) in Farewells)
                if (name == file) return line;
            return string.Empty;
        }

        internal static Talk TalkFor(string file)
        {
            switch (file)
            {
                case "Chief": return Chief();
                case "Shaman": return Shaman();
                case "Artisan": return Artisan();
                case "Elder": return Elder();
                case "Farmer": return Farmer();
                case "Fisherman": return Fisherman();
                case "Sailors": return Sailors();
                case "Tupa": return Tupa();
                case "Coivara": return Coivara();
                case "Tipiti": return Tipiti();
                case "Bark Canoe": return BarkCanoe();
                case "Falls Pool": return FallsPool();
                case "Clay Bank": return ClayBank();
                case "Drying Racks": return DryingRacks();
                case "Brazilwood Logs": return BrazilwoodLogs();
                case "Rock Leaves": return RockLeaves();
                default: throw new ArgumentException("No talk for " + file);
            }
        }

        internal static DialogueChoice[] TalkOpeners(string file) => TalkFor(file).Openers();

        /// <summary>Copies a Talk onto its asset: speaker, nodes, openers and the farewell.</summary>
        internal static void Apply(DialogueAsset asset, string file)
        {
            foreach (var d in Dialogues)
            {
                if (d.file != file) continue;
                asset.speakerName = d.speaker;
                asset.nodes = d.nodes();
                asset.openers = TalkOpeners(file);
                asset.farewell = FarewellFor(file);
                return;
            }
            throw new ArgumentException("No dialogue for " + file);
        }

        /// <summary>Loads or creates every dialogue asset of the level and writes the authored content onto it.</summary>
        public static void WriteDialogues()
        {
            EnsureDialogueFolder(DialogueAssetFolder);
            foreach (var d in Dialogues)
            {
                string path = $"{DialogueAssetFolder}/{d.file}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<DialogueAsset>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<DialogueAsset>();
                    AssetDatabase.CreateAsset(asset, path);
                }
                Apply(asset, d.file);
                EditorUtility.SetDirty(asset);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[Brazil] {Dialogues.Length} diálogos escritos a partir do BrazilNarrative.");
        }

        private static void EnsureDialogueFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureDialogueFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        // ================================================================== Morubixaba

        private static Ch[] ChiefMenu() => new[]
        {
            C("O que está acontecendo aqui?", "news", nodes: A("!aldeia.news"), reaches: A("aldeia.news")),
            Info("O que é um morubixaba?", "chief", "lore.morubixaba"),
            Info("Como são essas casas?", "maloca", "lore.maloca"),
            Info("Para que serve a cerca de troncos?", "fence", "lore.palicada"),
            Info("O que acontece na praça?", "plaza", "lore.cauim"),
            Bye()
        };

        private static Talk Chief()
        {
            var t = new Talk();
            t.Node("menu", "Pois não, viajante.", ChiefMenu());
            t.Node("hi", "Seja bem-vindo à nossa aldeia, viajante! Eu sou o morubixaba daqui. O que quer saber?",
                ChiefMenu());
            t.Node("news", "Você chegou em hora ruim, viajante. O céu ronca a sudeste sem uma nuvem, e não " +
                           "para. Desde que começou, o cauim azedou nas igaçabas e a fogueira da praça não " +
                           "pega. Fale com o pajé: ele é quem entende de trovão.", ChiefMenu());
            t.Node("chief", "Morubixaba é como chamamos o chefe. Para ser ouvido nas reuniões, um chefe precisa ser " +
                            "respeitado por todos e saber falar bem.", ChiefMenu());
            t.Node("maloca", "São as malocas. Cada uma é comprida e coberta de folhas de palmeira, e nela moram " +
                             "muitas famílias juntas. À noite, todo mundo dorme em redes.", ChiefMenu());
            t.Node("fence", "É a paliçada: troncos fincados no chão, um do lado do outro, em volta da aldeia. Ela " +
                            "protege quem mora aqui.", ChiefMenu());
            t.Node("plaza", "Na praça fazemos as reuniões e as festas. Nas festas se bebe o cauim, uma bebida " +
                            "fermentada que as mulheres preparam e guardam nas grandes igaçabas de barro.", ChiefMenu());
            t.Node("crater", "Então você foi ver o buraco com os seus olhos. Ninguém daqui desce mais até lá, e " +
                             "quem desceu voltou calado. Fale com o pajé: ele é quem sabe dos cantos e dos trovões.",
                ChiefMenu());
            t.Node("echoVelha", "A agricultora me contou que você preferiu a terra velha e esperou. Não é o " +
                                "caminho rápido, mas é o que a mata aguenta.", ChiefMenu());
            t.Node("echoNova", "A agricultora me contou que você mandou queimar um trecho novo. A farinha veio " +
                               "rápido. Aquele pedaço de mata vai levar tempo para voltar.", ChiefMenu());
            t.Node("after", "O trovão parou. Dormi a noite inteira pela primeira vez em muitas luas, viajante.",
                ChiefMenu());
            t.Node("carry", "Você está carregando coisa da aldeia nas mãos. Leve a quem pediu.", ChiefMenu());

            // Ecos primeiro: um estado posterior não pode esconder para sempre o que ainda não foi dito.
            t.Echo("echoVelha", "echo.chief.a", A("line_a.complete"), A("mata_poupada"));
            t.Echo("echoNova", "echo.chief.a", A("line_a.complete"), A("mata_poupada=false"));
            t.Open("after", nodes: A("battle"));
            t.OpenCarrying("carry", A("!battle"));
            t.Open("crater", nodes: A("explore.cratera", "!paje.ritual"));
            t.Open("hi");
            return t;
        }

        // ================================================================== Pajé

        private static Ch[] ShamanMenu() => new[]
        {
            C("O que está acontecendo aqui?", "news", nodes: A("!aldeia.news"), reaches: A("aldeia.news")),
            C("O que esse trovão quer?", "ritual", nodes: A("aldeia.news", "!paje.ritual"),
                reaches: A("paje.ritual")),
            C("Trouxe as sementes secas.", "maraca", nodes: A("line_c.pintura", "!line_c.complete"),
                items: A("item.sementes")),
            C("Precisa de alguma planta da mata?", "ervasAsk", nodes: A("paje.ritual", "!side.ervas.ask"),
                reaches: A("side.ervas.ask")),
            C("Trouxe as folhas da pedra alta.", "ervasDone", nodes: A("side.ervas.found", "!side.ervas.done"),
                items: A("item.folhas"), reaches: A("side.ervas.done")),
            Info("O que faz um pajé?", "paje"),
            Info("O que é isso na sua mão?", "maracaInfo", "lore.maraca"),
            Info("Que barulho é esse no céu?", "thunder", "lore.tupa_nome", nodes: A("explore.cratera")),
            Bye()
        };

        private static Talk Shaman()
        {
            var t = new Talk();
            t.Node("menu", "O céu está inquieto hoje. O que você procura?", ShamanMenu());
            t.Node("hi", "O céu está inquieto hoje... Eu sou o pajé desta aldeia. O que você procura?", ShamanMenu());
            t.Node("news", "O que está acontecendo é que o trovão ficou. Lá no sudeste, no meio da mata, há um " +
                           "buraco na terra onde ele ressoa com o céu limpo e onde é sempre noite. Vá ver com " +
                           "os seus olhos, se tiver coragem.", ShamanMenu());
            t.Node("ritual", "Aquilo tomou o nome do trovão e não devolve a noite. Para cantar diante dele eu " +
                             "preciso de três coisas: o que a terra dá, o que a água traz e o que o fogo acaba.\n" +
                             "A roça é a leste, a água é a oeste, e o fogo é aqui mesmo, na praça.", ShamanMenu());
            t.Node("waiting", "Falta trazer o que eu pedi. Em qualquer ordem: a terra, a água, o fogo.", ShamanMenu());
            t.Node("paje", "O pajé cuida da saúde das pessoas com plantas e com cantos. Conheço as plantas da " +
                           "mata: as que curam e as que fazem mal.", ShamanMenu());
            t.Node("maracaInfo", "É o maracá: uma cabaça com sementes dentro, presa num cabo e enfeitada com " +
                                 "penas. O pajé o balança nos cantos e nas cerimônias.", ShamanMenu());
            t.Node("thunder", "Quando o céu ronca assim, dizemos que é Tupã, o trovão. Lá no sudeste, no meio da " +
                              "mata, o trovão ressoa mesmo com o céu limpo, e é sempre noite.", ShamanMenu());
            t.Node("ervasAsk", "Preciso, sim. Há folhas que só nascem na pedra alta, a oeste, acima da copa das " +
                               "árvores. Eu já não subo aquela rampa.", ShamanMenu());
            t.Node("ervasDone", "São essas mesmo. Guarde um pouco com você: pode precisar mais do que eu.",
                ShamanMenu());

            // A decisão da Linha C: quem canta diante da cratera.
            t.Node("maraca", "As sementes entram na cabaça e o maracá está pronto. Agora decida comigo uma coisa: " +
                             "eu canto sozinho diante daquele buraco, como sempre foi, ou a aldeia inteira vai " +
                             "junto, com cauim e festa na praça antes?",
                C("Que a aldeia inteira vá.", "gFesta", nodes: A("line_c.pintura", "!line_c.complete"),
                    items: A("item.sementes"), sets: A("festa_da_aldeia"),
                    reaches: A("decision.c.festa", "line_c.complete")),
                C("Vá sozinho, como sempre foi.", "gSozinho", nodes: A("line_c.pintura", "!line_c.complete"),
                    items: A("item.sementes"), sets: A("festa_da_aldeia=false"),
                    reaches: A("decision.c.sozinho", "line_c.complete")),
                Bye("Ainda não sei."));
            t.Node("gFesta", "Então a praça vai ferver antes. Ninguém devia descer ali sozinho, nem eu.", ShamanMenu());
            t.Node("gSozinho", "Como sempre foi, então. Eu canto, e a aldeia espera.", ShamanMenu());
            t.Node("afterFesta", "A aldeia foi junto. Nunca cantei com tanta gente atrás de mim.", ShamanMenu());
            t.Node("afterSozinho", "Cantei sozinho, como meu pai cantou. Deu certo.", ShamanMenu());
            t.Node("echoPoupa", "O pescador me contou do remanso. Você deixou a água descansar. Ela volta.",
                ShamanMenu());
            t.Node("echoPesca", "O pescador me contou do remanso. Você tirou o que ainda havia. Comeram todos " +
                                "hoje; amanhã se vê.", ShamanMenu());
            t.Node("after", "O trovão se foi e a noite daquele buraco acabou. Eu não sei o que você fez lá " +
                            "embaixo, viajante, mas o céu está limpo.", ShamanMenu());
            t.Node("carry", "Isso que está nas suas mãos não é meu. Leve a quem pediu.", ShamanMenu());

            t.Echo("echoPoupa", "echo.shaman.b", A("line_b.complete"), A("remanso_poupado"));
            t.Echo("echoPesca", "echo.shaman.b", A("line_b.complete"), A("remanso_poupado=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("afterFesta", nodes: A("line_c.complete"), flags: A("festa_da_aldeia"));
            t.Open("afterSozinho", nodes: A("line_c.complete"), flags: A("festa_da_aldeia=false"));
            t.OpenCarrying("carry", A("!battle"), "item.sementes", "item.folhas");
            t.Open("waiting", nodes: A("paje.ritual"));
            t.Open("hi");
            return t;
        }

        // ================================================================== Artesã

        private static Ch[] ArtisanMenu() => new[]
        {
            C("O que está acontecendo aqui?", "news", nodes: A("!aldeia.news"), reaches: A("aldeia.news")),
            C("Como posso ajudar?", "need", nodes: A("paje.ritual", "!line_c.contact"),
                reaches: A("line_c.contact")),
            C("Trouxe o barro do barranco.", "clay", nodes: A("line_c.contact", "!line_c.barro"),
                items: A("item.barro"), reaches: A("line_c.barro")),
            C("Vamos pintar a peça.", "paint", nodes: A("line_c.barro", "!line_c.pintura"), opens: "line_c"),
            Info("De onde vem a tinta vermelha?", "red", "lore.urucum"),
            Info("E a preta?", "black", "lore.jenipapo"),
            Info("Você faz esses potes?", "pots", "lore.ceramica"),
            Bye()
        };

        private static Talk Artisan()
        {
            var t = new Talk();
            t.Node("menu", "Pois não? Estou com as tintas na mão.", ArtisanMenu());
            t.Node("hi", "Olá! Estou preparando as tintas. Quer que eu mostre?", ArtisanMenu());
            t.Node("news", "O fogo da praça não pega desde que aquele trovão começou, e sem fogo eu não queimo " +
                           "peça nenhuma. Vem do sudeste, aquilo. Pergunte ao pajé.", ArtisanMenu());
            t.Node("need", "A fogueira da praça não pega desde que o trovão começou, e sem fogo o barro não vira " +
                           "peça. E eu estou sem barro bom: o que presta é o da beira do rio, logo depois do " +
                           "portão oeste.", ArtisanMenu());
            t.Node("clay", "Esse barro é bom. Vou levantar a peça com ele enquanto você descansa.", ArtisanMenu());
            t.Node("paint", "Então pegue o pincel. Eu digo o desenho e você põe a tinta: vermelho e preto sobre " +
                            "o fundo claro, como sempre se fez.", ArtisanMenu());
            t.Node("red", "Das sementes do urucum. A gente esfrega as sementes e sai esta cor vermelha bem forte.",
                ArtisanMenu());
            t.Node("black", "Do jenipapo. Do fruto ainda verde se tira um suco que, na pele, vai escurecendo até " +
                            "ficar quase preto. E dura vários dias!", ArtisanMenu());
            t.Node("pots", "Faço, sim, com barro. As grandes igaçabas guardam o cauim para as festas, e as panelas " +
                           "vão para o fogo. Algumas eu pinto de vermelho e preto sobre fundo branco.", ArtisanMenu());
            t.Node("painted", "A peça ficou boa. Leve as sementes ao pajé: ele sabe o que fazer com ela.",
                ArtisanMenu());
            t.Node("echoFesta", "Ouvi que a aldeia inteira vai descer com o pajé. Vou pintar todo mundo, então.",
                ArtisanMenu());
            t.Node("echoSozinho", "Ouvi que o pajé vai sozinho. Pintei ele de manhã, como sempre.", ArtisanMenu());
            t.Node("after", "O céu voltou ao normal e o fogo da praça pega de primeira. Dá até para queimar as " +
                            "panelas grandes.", ArtisanMenu());
            t.Node("carry", "Isso aí não é para mim. Leve a quem pediu.", ArtisanMenu());

            t.Echo("echoFesta", "echo.artisan.c", A("line_c.complete"), A("festa_da_aldeia"));
            t.Echo("echoSozinho", "echo.artisan.c", A("line_c.complete"), A("festa_da_aldeia=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("painted", nodes: A("line_c.pintura", "!line_c.complete"));
            t.OpenCarrying("carry", A("!battle"), "item.barro");
            t.Open("hi");
            return t;
        }

        // ================================================================== Agricultora

        private static Ch[] FarmerMenu() => new[]
        {
            C("O que está acontecendo aqui?", "news", nodes: A("!aldeia.news"), reaches: A("aldeia.news")),
            C("Como posso ajudar?", "need", nodes: A("paje.ritual", "!line_a.contact"),
                reaches: A("line_a.contact")),
            C("A farinha está pronta.", "decide", nodes: A("line_a.farinha", "!line_a.complete")),
            Info("Como vocês abriram esta roça?", "coivara", "lore.coivara"),
            Info("Essa mandioca se come crua?", "poison", "lore.mandioca_brava"),
            Info("O que é esse cesto comprido?", "tipiti", "lore.tipiti"),
            Bye()
        };

        private static Talk Farmer()
        {
            var t = new Talk();
            t.Node("menu", "Pois não? Hoje é dia de fazer farinha.", FarmerMenu());
            t.Node("hi", "Olá! Esta é a nossa roça, e hoje é dia de fazer farinha. Quer ver como se faz?",
                FarmerMenu());
            t.Node("news", "A roça não rende e o cauim azedou todo. É desde que o céu começou a roncar a " +
                           "sudeste, com tempo bom. Ninguém aqui viu coisa igual.", FarmerMenu());
            t.Node("need", "O cauim azedou nas igaçabas da praça, todo ele. Para fazer cauim novo eu preciso de " +
                           "massa de mandioca, e para isso preciso de raiz: arranque na coivara, ali ao lado, e " +
                           "traga ao tipiti.", FarmerMenu());
            t.Node("coivara", "Os homens derrubaram as árvores, e depois queimamos tudo. O que não queimou foi " +
                              "amontoado e queimado de novo: é a coivara. Aí plantamos pedaços da rama na terra.",
                FarmerMenu());
            t.Node("poison", "Nunca! Esta é a mandioca-brava. Crua, ela tem veneno. Primeiro a gente rala a raiz, " +
                             "depois espreme a massa no tipiti para tirar o caldo venenoso e, no fim, torra no " +
                             "forno até virar farinha.", FarmerMenu());
            t.Node("tipiti", "É o tipiti, trançado de palha. A gente enche de massa, pendura e puxa a ponta de " +
                             "baixo: ele fica comprido e fino e espreme o caldo para fora.", FarmerMenu());
            t.Node("waiting", "A massa não se faz sozinha. Raiz na coivara, massa no tipiti.", FarmerMenu());

            // A decisão da Linha A: onde plantar a próxima roça.
            t.Node("decide", "Farinha boa. O cauim novo vai estar pronto antes da lua virar, e a igaçaba é sua.\n" +
                             "Mas me diga uma coisa, que você andou por aí: para a próxima roça, eu queimo um " +
                             "trecho novo de mata, que dá raiz grande e rápido, ou volto à roça velha e espero a " +
                             "capoeira crescer?",
                C("Volte à roça velha e espere.", "gVelha", nodes: A("line_a.farinha", "!line_a.complete"),
                    sets: A("mata_poupada"), reaches: A("decision.a.velha", "line_a.complete")),
                C("Queime um trecho novo.", "gNova", nodes: A("line_a.farinha", "!line_a.complete"),
                    sets: A("mata_poupada=false"), reaches: A("decision.a.nova", "line_a.complete")),
                Bye("Deixa eu pensar nisso."));
            t.Node("gVelha", "Então espero. Dá mais trabalho e demora, mas a terra velha ainda tem o que dar.",
                FarmerMenu());
            t.Node("gNova", "Então queimamos. Vai render, e aquele pedaço de mata não volta no mesmo ano.",
                FarmerMenu());
            t.Node("afterVelha", "Estamos limpando a roça velha. Já apareceu rama brotando sozinha.", FarmerMenu());
            t.Node("afterNova", "A roça nova já está de pé. Deu raiz grande, como eu disse.", FarmerMenu());
            t.Node("after", "Trovão nenhum. A roça pega outra cara quando o sol volta.", FarmerMenu());
            t.Node("carry", "Isso não é da roça. Leve a quem pediu.", FarmerMenu());

            t.Open("after", nodes: A("battle"));
            t.Open("afterVelha", nodes: A("line_a.complete"), flags: A("mata_poupada"));
            t.Open("afterNova", nodes: A("line_a.complete"), flags: A("mata_poupada=false"));
            t.OpenCarrying("carry", A("!battle"), "item.raizes");
            t.Open("waiting", nodes: A("line_a.contact", "!line_a.farinha"));
            t.Open("hi");
            return t;
        }

        // ================================================================== Pescador

        private static Ch[] FishermanMenu() => new[]
        {
            C("O que está acontecendo aqui?", "news", nodes: A("!aldeia.news"), reaches: A("aldeia.news")),
            C("Como posso ajudar?", "need", nodes: A("paje.ritual", "!line_b.contact"),
                reaches: A("line_b.contact")),
            // O minijogo da linha B. A linha e as varas já estão na beira do acampamento: a ferramenta vem do
            // lugar que a tem, nunca do nó de contato (CLAUDE.md).
            C("Deixe eu tentar a linha.", "tryline", nodes: A("line_b.contact", "!line_b.pesca"), opens: "line_b"),
            C("A cabaça está cheia.", "decide", nodes: A("line_b.nascente", "!line_b.complete")),
            Info("Como vocês pescam?", "fish", "lore.moquem"),
            Info("Como se faz uma canoa?", "canoe", "lore.canoa"),
            Info("O que é aquilo amarrado entre as árvores?", "hammock", "lore.rede"),
            Bye()
        };

        private static Talk Fisherman()
        {
            var t = new Talk();
            t.Node("menu", "Devagar, não espante os peixes. O que você quer?", FishermanMenu());
            t.Node("hi", "Ei, devagar, não espante os peixes! Quer saber como se pesca por aqui?", FishermanMenu());
            t.Node("news", "O remanso da lagoa parou de correr e o peixe sumiu. Começou junto com aquele trovão " +
                           "do sudeste, que não vem de nuvem nenhuma.", FishermanMenu());
            t.Node("need", "O remanso da lagoa parou de correr desde que o trovão começou, e o peixe sumiu. Água " +
                           "de ritual não se tira de água parada: tem que vir da nascente, serra acima.\n" +
                           "Leve esta cabaça e suba pela margem — a trilha vai até a cachoeira.\n" +
                           "E pegue a linha ali, se quiser ver o que este remanso virou.", FishermanMenu());
            t.Node("tryline", "A linha e as varas estão ali na beira, pode pegar. Desça o anzol até o fundo, que é " +
                              "onde ainda sobrou água se movendo.\nEle não vai querer vir. Acompanhe ele: sobe, " +
                              "desce, sobe. Quem puxa de uma vez só perde.", FishermanMenu());
            t.Node("waitPesca", "O peixe não sumiu todo, desceu. Tente a linha, se quiser — e a cabaça, enche na " +
                                "cachoeira, ao norte, subindo pela margem.", FishermanMenu());
            t.Node("waiting", "A cabaça ainda está vazia. Suba pela margem até a cachoeira, ao norte, e enche no " +
                              "poço.", FishermanMenu());
            t.Node("fish", "Com arco e flecha, em pé na canoa ou na beira da água, e com armadilhas de cestaria. " +
                           "O peixe que sobra a gente assa devagar no moquém, sobre o fogo baixo, e assim ele " +
                           "dura mais.", FishermanMenu());
            t.Node("canoe", "Algumas canoas são feitas de uma grande casca de árvore; outras, de um tronco inteiro " +
                            "escavado. Com elas a gente sobe e desce o rio.", FishermanMenu());
            t.Node("hammock", "É a rede! A gente dorme nela, descansa, se balança... É feita de fios de algodão. " +
                              "Dentro das malocas, cada família tem as suas.", FishermanMenu());

            // A decisão da Linha B: o remanso morto. As duas opções usam o que o POI do rio descreve —
            // arco e flecha, armadilhas de cestaria, moquém. TODO(facts) nenhum: nada aqui é técnica nova.
            t.Node("decide", "Cheia da água da serra. Pode levar, e leve também este arco.\n" +
                             "Antes, me ajude a decidir: o remanso parou e o peixe que ficou está todo junto " +
                             "ali, fácil. Armo as cestarias e tiro o que ainda há, ou deixo em paz e subimos o " +
                             "rio para pescar longe?",
                C("Deixe o remanso em paz.", "gPoupa", nodes: A("line_b.nascente", "!line_b.complete"),
                    sets: A("remanso_poupado"), reaches: A("decision.b.poupa", "line_b.complete")),
                C("Tire o que ainda há ali.", "gPesca", nodes: A("line_b.nascente", "!line_b.complete"),
                    sets: A("remanso_poupado=false"), reaches: A("decision.b.pesca", "line_b.complete")),
                Bye("Preciso pensar."));
            t.Node("gPoupa", "Então remamos. Dá mais trabalho, mas o remanso volta a correr, e com ele o peixe.",
                FishermanMenu());
            t.Node("gPesca", "Então armo as cestarias hoje mesmo. Ninguém dorme com fome, e amanhã a gente vê.",
                FishermanMenu());
            t.Node("afterPoupa", "Estamos pescando longe, rio acima. Cansa, mas o remanso já faz barulho de novo.",
                FishermanMenu());
            t.Node("afterPesca", "Secamos o remanso de peixe. Tem moquém cheio no acampamento, olha.", FishermanMenu());
            t.Node("after", "O trovão parou e a água voltou a correr. A lagoa inteira mudou de cor.", FishermanMenu());
            t.Node("carry", "Isso não é da pesca. Leve a quem pediu.", FishermanMenu());

            t.Open("after", nodes: A("battle"));
            t.Open("afterPoupa", nodes: A("line_b.complete"), flags: A("remanso_poupado"));
            t.Open("afterPesca", nodes: A("line_b.complete"), flags: A("remanso_poupado=false"));
            t.OpenCarrying("carry", A("!battle"), "item.cabaca");
            t.Open("waiting", nodes: A("line_b.pesca", "!line_b.nascente"));
            t.Open("waitPesca", nodes: A("line_b.contact", "!line_b.pesca"));
            t.Open("hi");
            return t;
        }

        // ================================================================== Ancião

        private static Ch[] ElderMenu() => new[]
        {
            C("O que está acontecendo aqui?", "news", nodes: A("!aldeia.news"), reaches: A("aldeia.news")),
            C("Me ensine os nomes da mata.", "ask", nodes: A("explore.lingua", "!side.nomes.ask"),
                reaches: A("side.nomes.ask")),
            C("Pode me perguntar.", "quiz", nodes: A("side.nomes.ask", "!side.nomes.done")),
            Info("Que nomes são esses?", "names", "lore.tupi"),
            Info("E os bichos do rio?", "river", "lore.nheengatu"),
            Bye()
        };

        private static Talk Elder()
        {
            var t = new Talk();
            t.Node("menu", "Senta, senta. O que você quer ouvir?", ElderMenu());
            t.Node("hi", "Senta, senta. Os mais novos gostam de ouvir os nomes das coisas da mata. Quer ouvir " +
                         "também?", ElderMenu());
            t.Node("news", "Já ouvi trovão a vida toda, viajante. Esse é outro: não vem de nuvem e não vai " +
                           "embora. Vem daquele buraco a sudeste, e o pajé não dorme desde então.", ElderMenu());
            t.Node("names", "Aquele pássaro de bico enorme é o tucano. O de penas vermelhas e azuis, que grita " +
                            "alto, é a arara. E o bicho de casco, que se enrola numa bola, é o tatu.", ElderMenu());
            t.Node("river", "O grande, de pelo marrom, que come capim na beira da água, é a capivara. O de couro " +
                            "duro e dentes grandes é o jacaré. E a raiz que vira farinha você já conhece: é a " +
                            "mandioca.", ElderMenu());
            t.Node("ask", "Pois então presta atenção, que depois eu pergunto. Essas palavras todas o português " +
                          "pegou da nossa língua, e ainda usa.", ElderMenu());
            t.Node("quiz", "Então me diga, viajante: o pássaro de bico enorme, que come fruta no alto da árvore. " +
                           "Qual é o nome dele?",
                C("Tucano.", "gRight", nodes: A("side.nomes.ask", "!side.nomes.done"),
                    reaches: A("side.nomes.done")),
                C("Arara.", "gWrong", nodes: A("side.nomes.ask", "!side.nomes.done")),
                C("Capivara.", "gWrong", nodes: A("side.nomes.ask", "!side.nomes.done")),
                Bye("Deixa eu olhar mais um pouco."));
            t.Node("gRight", "Tucano! Esse é o nome. Leve esta farinha, que você andou muito hoje.\nNa época dos " +
                             "colonos, uma língua geral tirada do tupi era falada por muita gente neste país, " +
                             "inclusive por eles.", ElderMenu());
            t.Node("gWrong", "Não, essa é outra. Olha de novo para o bico: enorme, colorido, maior que a cabeça " +
                             "do bicho. Volta e me diz.", ElderMenu());
            t.Node("done", "Você aprendeu os nomes. Agora eles não se perdem.", ElderMenu());
            t.Node("echoTroca", "Soube da troca no bosque. Machado de ferro corta num dia o que a gente leva uma " +
                                "lua para cortar. E a árvore vermelha não nasce de novo numa lua.", ElderMenu());
            t.Node("echoRecusa", "Soube que você mandou os homens do barco de volta sem as toras. Eles voltam, " +
                                 "viajante. Gente assim sempre volta.", ElderMenu());
            t.Node("after", "O trovão calou. Vou ter uma história nova para contar na roda, e ela é sobre você.",
                ElderMenu());
            t.Node("carry", "Isso aí tem dono, e não sou eu. Leve a quem pediu.", ElderMenu());

            t.Echo("echoTroca", "echo.elder.escambo", A("side.escambo.complete"), A("escambo"));
            t.Echo("echoRecusa", "echo.elder.escambo", A("side.escambo.complete"), A("escambo=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("done", nodes: A("side.nomes.done"));
            t.OpenCarrying("carry", A("!battle"));
            t.Open("hi");
            return t;
        }

        // ================================================================== Marinheiros (novos)

        private static Ch[] SailorsMenu() => new[]
        {
            C("O que vocês querem aqui?", "want", nodes: A("paje.ritual", "!side.escambo.contact"),
                reaches: A("side.escambo.contact")),
            C("Trouxe uma tora.", "count", nodes: A("side.escambo.contact", "!side.escambo.conta"),
                items: A("item.toras"), opens: "escambo"),
            C("Vamos fechar a troca.", "decide", nodes: A("side.escambo.conta", "!side.escambo.complete")),
            Info("De onde vocês vêm?", "where", "lore.pau_brasil"),
            Info("Para que serve essa madeira?", "dye", "lore.escambo"),
            Bye()
        };

        private static Talk Sailors()
        {
            var t = new Talk();
            t.Node("menu", "Fala, rapaz. Negócio é negócio.", SailorsMenu());
            t.Node("hi", "Olha quem apareceu. Nós ancoramos ali atrás e estamos juntando madeira. Fala, rapaz.",
                SailorsMenu());
            t.Node("want", "Esta árvore de miolo vermelho. Na nossa terra ela vale dinheiro: dá tinta para tecido " +
                           "e não há outra igual. Traga uma tora e nós fazemos a conta: madeira de um lado, " +
                           "machado e faca do outro.", SailorsMenu());
            t.Node("where", "O pau-brasil é desta mata, e os daqui chamam de ibirapitanga, árvore vermelha. Do " +
                            "tronco sai uma tinta vermelha muito valorizada na Europa. Dizem até que o nome deste " +
                            "país vem dela.", SailorsMenu());
            t.Node("dye", "Para tingir pano. E a conta é simples: a gente dá ferramenta e objeto, e os daqui " +
                          "cortam e carregam as toras. Chamam isso de escambo.", SailorsMenu());
            t.Node("count", "Então vamos conferir junto, que ninguém confia em conta feita de cabeça.", SailorsMenu());
            t.Node("decide", "A conta está certa. Agora é com você: fecha ou não fecha?",
                C("Trato feito.", "gTroca", nodes: A("side.escambo.conta", "!side.escambo.complete"),
                    sets: A("escambo"), reaches: A("decision.escambo.troca", "side.escambo.complete")),
                C("Não. Levem o barco e vão.", "gRecusa", nodes: A("side.escambo.conta", "!side.escambo.complete"),
                    sets: A("escambo=false"), reaches: A("decision.escambo.recusa", "side.escambo.complete")),
                Bye("Depois eu respondo."));
            t.Node("gTroca", "Negócio fechado. Leve este peixe moqueado para a estrada, e diga aos seus que a " +
                             "gente volta com mais ferro.", SailorsMenu());
            t.Node("gRecusa", "Como quiser. Leve este peixe de todo jeito, que você veio de longe. Mas nós " +
                              "voltamos, rapaz. Sempre voltamos.", SailorsMenu());
            t.Node("doneTroca", "Estamos carregando as toras. Boa madeira.", SailorsMenu());
            t.Node("doneRecusa", "Estamos levantando âncora. Sem madeira, desta vez.", SailorsMenu());
            t.Node("after", "Ouvimos aquele estrondo parar, lá na mata. Nem queremos saber o que era.", SailorsMenu());
            t.Node("carry", "Isso aí não serve para nós. Madeira vermelha, rapaz, madeira vermelha.", SailorsMenu());

            t.Open("after", nodes: A("battle"));
            t.Open("doneTroca", nodes: A("side.escambo.complete"), flags: A("escambo"));
            t.Open("doneRecusa", nodes: A("side.escambo.complete"), flags: A("escambo=false"));
            t.OpenCarrying("carry", A("!battle"), "item.toras");
            t.Open("hi");
            return t;
        }

        // ================================================================== Tupã (depois do duelo)

        private static Talk Tupa()
        {
            var t = new Talk();
            t.Node("menu", "...", Bye("Fico calado, então."));
            t.Node("hi", "O estrondo era meu. O nome, não.\nEu recriei esta mata inteira e, para ser temido nela, " +
                         "peguei a palavra que esta gente usa quando o céu ronca.",
                C("Quem é você, de verdade?", "who", nodes: A("battle", "!ending"), reaches: A("ending")),
                Info("O nome não era seu.", "name", "lore.tupa_nome", nodes: A("battle")),
                // The only mouth in the level that can say "2022" without an anachronism: it is the machine that
                // recreated this place, so it knows what became of the people it copied.
                Info("O que foi dessa gente?", "today", "lore.censo", nodes: A("battle", "explore.povos")),
                Bye("Preciso de um instante."));
            t.Node("who", "Eu sou o que sobrou da máquina que guardava este lugar. Fiquei sozinho no escuro e " +
                          "achei que trovão fosse respeito.\nLeve o que aprendeu. A noite daqui acabou, e há um " +
                          "caminho aberto no monte.", Bye("Até logo."));
            t.Node("today", "EU RECRIEI ESTE LUGAR A PARTIR DO QUE SOBROU DELE. ENTÃO EU SEI.\nEles não acabaram. " +
                            "No censo de 2022 daquele país, cerca de 1,7 milhão de pessoas se declararam " +
                            "indígenas. O de 2010 contou 305 povos, falando 274 línguas.", Bye("Bom saber."));
            t.Node("name", "Não era. É um nome ligado ao trovão na língua desta gente, e eles discutem até hoje o " +
                           "que ele queria dizer antes de outros o usarem para outro deus.\nEu só o vesti porque " +
                           "ninguém me olhava.", Bye("Entendi."));
            t.Node("after", "Vá, viajante. O monte está aberto.", Bye("Até logo."));

            t.Open("after", nodes: A("ending"));
            t.Open("hi", nodes: A("battle"));
            t.Open("hi");
            return t;
        }
    }
}
