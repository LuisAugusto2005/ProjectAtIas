using System;
using Atlas.Dialogue;
using Atlas.EditorTools.Content;
using UnityEditor;
using UnityEngine;
using static Atlas.EditorTools.Content.DialogueAuthoring;

namespace Atlas.EditorTools.Japan
{
    /// <summary>
    /// The talkers of the Feudal Japan level. Each Talk is a state matrix: the openers are the rows (first match
    /// wins, most specific first), the greeting nodes are the lines. Node 0 is the neutral menu used when nothing
    /// matches. Spec: Docs/JAPAN_NARRATIVE_SPEC.md; facts: Docs/JAPAN_FACTCHECK.md.
    /// </summary>
    internal static partial class JapanNarrative
    {
        /// <summary>Every item the player carries for a mission (KeyItem.missionItem).</summary>
        private static readonly string[] MissionItems = { "item.charcoal", "item.lamp_oil", "item.luggage" };

        /// <summary>A <see cref="DialogueAuthoring.Talk"/> that knows this level's mission items.</summary>
        internal sealed class Talk : DialogueAuthoring.Talk
        {
            public Talk() : base(MissionItems) { }
        }

        private const string DialogueAssetFolder = "Assets/_Atlas/Environment/Japan/Dialogue";

        /// <summary>Asset file (Assets/_Atlas/Environment/Japan/Dialogue), name shown in game, nodes.</summary>
        public static readonly (string file, string speaker, Func<DialogueNode[]> nodes)[] Dialogues =
        {
            ("Samurai", "Samurai", () => Samurai().Nodes()),
            ("Miko", "Miko", () => Miko().Nodes()),
            ("Monk", "Monge", () => Monk().Nodes()),
            ("Tea Master", "Mestre do Chá", () => TeaMaster().Nodes()),
            ("Farmer", "Agricultora", () => Farmer().Nodes()),
            ("Fisherman", "Pescador", () => Fisherman().Nodes()),
            ("Swordsmith", "Ferreiro", () => Swordsmith().Nodes()),
            ("Noh Actor", "Ator de Nô", () => NohActor().Nodes()),
            ("Traveler", "Viajante", () => Traveler().Nodes()),
            ("Castaway", "Náufrago", () => Castaway().Nodes()),
            ("Susanoo", "Susanoo", () => Susanoo().Nodes()),
            // Coisas, não pessoas: o jogador aperta E nelas igual. Ver PropInteractable.
            ("Jizo Statue", "Estátua de Jizō", () => JizoStatue().Nodes()),
            ("Lost Luggage", "Trouxa do Viajante", () => LostLuggage().Nodes()),
            ("Charcoal Pile", "Pilha de carvão", () => CharcoalPile().Nodes()),
            ("Oil Jar", "Jarro de óleo", () => OilJar().Nodes()),
            ("Harbor Lantern", "Lanterna do cais", () => HarborLantern().Nodes()),
            ("Chozuya", "Chōzuya", () => Chozuya().Nodes()),
            ("Sea Torii", "Torii do Mar", () => SeaTorii().Nodes()),
            ("Sacred Rock", "Rocha sagrada", () => SacredRock().Nodes())
        };

        internal static Talk TalkFor(string file)
        {
            switch (file)
            {
                case "Samurai": return Samurai();
                case "Miko": return Miko();
                case "Monk": return Monk();
                case "Tea Master": return TeaMaster();
                case "Farmer": return Farmer();
                case "Fisherman": return Fisherman();
                case "Swordsmith": return Swordsmith();
                case "Noh Actor": return NohActor();
                case "Traveler": return Traveler();
                case "Castaway": return Castaway();
                case "Susanoo": return Susanoo();
                case "Jizo Statue": return JizoStatue();
                case "Lost Luggage": return LostLuggage();
                case "Charcoal Pile": return CharcoalPile();
                case "Oil Jar": return OilJar();
                case "Harbor Lantern": return HarborLantern();
                case "Chozuya": return Chozuya();
                case "Sea Torii": return SeaTorii();
                case "Sacred Rock": return SacredRock();
                default: throw new ArgumentException("No talk for " + file);
            }
        }

        internal static DialogueChoice[] TalkOpeners(string file) => TalkFor(file).Openers();

        /// <summary>Copies a Talk onto its asset: speaker, nodes and openers.</summary>
        internal static void Apply(DialogueAsset asset, string file)
        {
            foreach (var d in Dialogues)
            {
                if (d.file != file) continue;
                asset.speakerName = d.speaker;
                asset.nodes = d.nodes();
                DialogueAuthoring.SetField(asset, "openers", TalkOpeners(file));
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
            Debug.Log($"[Japan] {Dialogues.Length} dialogues written from JapanNarrative.");
        }

        private static void EnsureDialogueFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureDialogueFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        // ------------------------------------------------ Samurai

        private static Ch[] SamuraiMenu() => new[]
        {
            Info("O que é um daimyō?", "daimyo", "lore.daimyo"),
            Info("Por que duas espadas?", "daisho", "lore.daisho"),
            Info("Me fale do castelo.", "castle"),
            Bye()
        };

        private static Talk Samurai()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", SamuraiMenu());
            t.Node("hi", "Alto lá, viajante! Este é o castelo do nosso senhor, o daimyō. Veio admirar a Garça Branca?", SamuraiMenu());
            t.Node("gate", "Ouvi dizer que a ponte do mar se abriu. Aquela ilha pertence às tempestades, viajante: pense bem antes de atravessar.", SamuraiMenu());
            t.Node("after", "O céu clareou! Não sei o que você fez, mas até os guardas do castelo pararam para olhar o sol. Reconheço um duelo bem vencido quando o vejo.", SamuraiMenu());
            t.Node("carry", "O que você carrega não é assunto do castelo. Diga o que quer, e seja breve.", SamuraiMenu());
            t.Node("echoCalm", "Pedi a lâmina para hoje, e o ferreiro a mandou ao polidor. Fiquei com raiva, confesso. Mas ela chegou com o fio limpo, a linha brilhando. Quem tem pressa às vezes não sabe o que está pedindo.", SamuraiMenu());
            t.Node("echoHaste", "Recebi a lâmina hoje, como pedi. Está crua, sem polimento: corta, mas falta o brilho. Fui eu que apressei, e ninguém me impediu. Ao menos o ferreiro foi honesto comigo.", SamuraiMenu());

            t.Node("daimyo", "O daimyō governa um domínio e deve lealdade ao xogum, que governa o país a partir de Edo. A riqueza de cada domínio é medida em koku de arroz.", Bye());
            t.Node("daisho", "Samurais usavam um par de espadas, o daishō: a katana, longa, e a wakizashi, curta. Repare nas minhas duas.", Bye());
            t.Node("castle", "As paredes são de gesso branco, que ajuda a proteger a madeira do fogo. A base de pedra inclinada, o ishigaki, é difícil de escalar. E os peixes dourados no alto, os shachihoko, dizem que protegem o castelo contra incêndios.", Bye());

            t.Echo("echoCalm", "echo.samurai.a", A("line_a.complete"), A("forja_paciente"));
            t.Echo("echoHaste", "echo.samurai.a", A("line_a.complete"), A("forja_paciente=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("sea_torii_gate"));
            t.OpenCarrying("carry", null);
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Miko (linha C)

        private static Ch[] MikoMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!line_c.contact"), reaches: A("line_c.contact")),
            C("Como me purifico mesmo?", "needAgain", nodes: A("line_c.contact", "!line_c.purified")),
            C("Já me purifiquei. E os kami?", "decide", nodes: A("line_c.purified", "!line_c.complete")),
            Info("Quem é Inari?", "inari", "lore.inari"),
            Info("Por que há tantos torii?", "torii"),
            Info("Conhece a história da caverna?", "cave", "lore.cave"),
            Bye()
        };

        private static Talk Miko()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", MikoMenu());
            t.Node("hi", "Bem-vindo ao santuário de Inari. Eu sou miko e ajudo nos rituais. Mas hoje os kami estão calados, e isso pesa em mim.", MikoMenu());
            t.Node("waiting", "O chōzuya fica na entrada do santuário, sob o telhadinho. Purifique as mãos e a boca antes de me procurar de novo: com as mãos sujas, os kami não escutam.", MikoMenu());
            t.Node("purified", "Você se purificou: dá para sentir. Agora posso dizer o que me aflige. Quem, afinal, acalma uma tempestade?", MikoMenu());
            t.Node("afterBoth", "Você ouviu o Monge e voltou para me contar. Visto de perto, os dois caminhos ficam mais claros. Os kami agradecem a quem escuta.", MikoMenu());
            t.Node("afterMiko", "Seguimos o caminho dos kami, só ele. Espero que seja o bastante para a tempestade. O sakaki está em boas mãos.", MikoMenu());
            t.Node("gate", "Dizem que a ponte do mar se abriu. Se for atravessar, leve respeito: aquela ilha é de Susanoo, e ele se zanga fácil.", MikoMenu());
            t.Node("after", "O sol voltou, e os kami voltaram a responder às minhas preces. Obrigada, viajante.", MikoMenu());
            t.Node("carry", "O que você carrega não é oferenda aos kami. Se tiver algo a dizer a eles, diga com as mãos livres.", MikoMenu());

            t.Node("need", "Desde a tempestade, os kami não respondem às minhas preces. Antes de qualquer pedido é preciso chegar puro: lave-se no chōzuya, na entrada do santuário. Depois conversamos de novo.", Bye("Vou me purificar."));
            t.Node("needAgain", "Na entrada do santuário fica o chōzuya: a bacia de pedra com as conchas. Faça a purificação com calma, passo a passo.", Bye("Vou lá."));
            t.Node("inari", "Inari é o kami do arroz e da prosperidade. As raposas de pedra, as kitsune, são suas mensageiras: muitas seguram uma chave na boca, a do celeiro de arroz.", Bye());
            t.Node("torii", "Cada torii vermelho foi doado por alguém, em agradecimento ou pedido. No grande santuário Fushimi Inari, em Quioto, são milhares, formando túneis pela montanha.", Bye());
            t.Node("cave", "A história é do Kojiki. Susanoo aprontou tanto no céu que a irmã, Amaterasu, se escondeu numa caverna, e o mundo escureceu. Os deuses fizeram uma festa: Uzume dançou, e todos riram.",
                C("E depois?", "cave2"), Bye());
            t.Node("cave2", "Curiosa, Amaterasu espiou. Dois deuses lhe mostraram um grande espelho, e Tajikarao a puxou para fora. Atrás dela esticaram uma corda de palha, para que não voltasse. Cada um fez um pedaço.",
                Info("E o que houve com Susanoo?", "orochi", "lore.orochi"), Bye());
            t.Node("orochi", "Expulso do céu, Susanoo enfrentou em Izumo Yamata no Orochi, a serpente de oito cabeças. Oito portões, uma tina de saquê forte em cada um: a serpente bebeu, dormiu e foi vencida. Dentro da cauda dela, a espada Kusanagi.", Bye());

            // A decisão: o segundo caminho só existe para quem ouviu o Monge (line_c.monk).
            t.Node("decide", "Só os kami acalmam a tempestade: rezar a eles, do jeito deste santuário, é o único caminho. Você concorda comigo?",
                C("Só os kami acalmam a tempestade.", "gMiko", nodes: A("line_c.purified", "!line_c.complete"),
                    sets: A("dois_caminhos=false"), reaches: A("decision.c.miko", "line_c.complete")),
                C("Ouvi também o Monge.", "gBoth", nodes: A("line_c.purified", "!line_c.complete", "line_c.monk"),
                    sets: A("dois_caminhos"), reaches: A("decision.c.both", "line_c.complete")),
                Bye("Ainda não sei."));
            t.Node("gMiko", "Então o caminho é um só, e os kami o conhecem. Leve este ramo de sakaki, a árvore sagrada que oferecemos a eles. Que ele lembre a você por que viemos.", Bye("Obrigado, Miko."));
            t.Node("gBoth", "O Monge disse que santuário e templo convivem? É verdade, e muitos santuários têm templo ao lado. Há mais de um caminho. Leve este ramo de sakaki, a árvore sagrada, e use-o bem.", Bye("Obrigado, Miko."));

            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("sea_torii_gate"));
            t.Open("afterBoth", nodes: A("line_c.complete"), flags: A("dois_caminhos"));
            t.Open("afterMiko", nodes: A("line_c.complete"));
            t.Open("purified", nodes: A("line_c.purified", "!line_c.complete"));
            t.OpenCarrying("carry", A("!line_c.complete"));
            t.Open("waiting", nodes: A("line_c.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Monge

        private static Ch[] MonkMenu() => new[]
        {
            Info("A Miko está preocupada com a tempestade.", "storm", "line_c.monk", nodes: A("line_c.contact")),
            Info("Como o budismo chegou ao Japão?", "buddhism", "lore.buddhism"),
            Info("E esse sino enorme?", "bell", "lore.bell"),
            Info("O que é o jardim de pedras?", "zen", "lore.zen"),
            Bye()
        };

        private static Talk Monk()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", MonkMenu());
            t.Node("hi", "Bom dia, viajante. O sino já soou, mas o céu continua escuro. Sente-se um pouco, se quiser.", MonkMenu());
            t.Node("echoBoth", "A Miko me contou que você ouviu os dois, ela e eu. Ouvir é o começo: a tempestade não discute doutrina, mas quem ouve se acalma.", MonkMenu());
            t.Node("echoMiko", "Soube que você ficou só com o caminho dos kami. É um bom caminho, e eu o respeito. A porta do templo continua aberta, só isso.", MonkMenu());
            t.Node("gate", "O pescador disse que a ponte do mar se abriu. Atravesse com a mente calma: aquela ilha ouve quem respira devagar.", MonkMenu());
            t.Node("after", "O sino soou sob o sol, e foi bom ouvi-lo sem pressa. Obrigado, viajante: o céu agradece.", MonkMenu());
            t.Node("carry", "O que você carrega pesa nas mãos, não na alma. Mas diga: em que posso ajudar?", MonkMenu());

            t.Node("storm", "A tempestade preocupa a Miko, que reza aos kami. Eu medito e toco o sino. Aqui, xintoísmo e budismo vivem lado a lado, e muitos santuários têm templo ao lado. Ouvir um não impede de ouvir o outro.", Bye("Obrigado, Monge."));
            t.Node("buddhism", "Ele veio do continente. No século VI, o reino de Baekje, na Coreia, enviou à corte japonesa imagens de Buda e textos sagrados. Desde então o budismo convive com os kami.", Bye());
            t.Node("bell", "É o bonshō, o grande sino do templo. Não tem badalo por dentro: tocamos com aquele tronco pendurado. Na última noite do ano ele soa 108 vezes.",
                C("Por que 108?", "b108"), Bye());
            t.Node("b108", "Diz a tradição budista que são 108 os desejos e as paixões que perturbam as pessoas. Cada badalada ajuda a deixar um deles para trás.", Bye());
            t.Node("zen", "É um karesansui, um jardim seco: as pedras são montanhas, o cascalho rastelado é a água, sem uma gota de verdade. Serve para contemplar e meditar, como no zen.", Bye());

            t.Echo("echoBoth", "echo.monk.c", A("line_c.complete"), A("dois_caminhos"));
            t.Echo("echoMiko", "echo.monk.c", A("line_c.complete"), A("dois_caminhos=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("sea_torii_gate"));
            t.OpenCarrying("carry", null);
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Mestre do Chá

        private static Ch[] TeaMenu() => new[]
        {
            C("Aceito uma tigela de matcha.", "bowl", nodes: A("!side.tea"), reaches: A("side.tea")),
            Info("O que é matcha?", "matcha", "lore.matcha"),
            Info("Por que a porta é tão pequena?", "door", "lore.nijiriguchi"),
            Info("Quem aperfeiçoou a cerimônia?", "rikyu"),
            Bye()
        };

        private static Talk TeaMaster()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", TeaMenu());
            t.Node("hi", "Seja bem-vindo à minha casa de chá. Sente-se, a tigela não tem pressa. Aceita matcha?", TeaMenu());
            t.Node("took", "Gostou do matcha? O pó que deixei com você é para quando a cabeça estiver agitada: um pouco, e a calma volta.", TeaMenu());
            t.Node("after", "O chá tem outro sabor com sol: mais claro, mais leve. Volte sempre, viajante.", TeaMenu());
            t.Node("carry", "O que você carrega não cabe numa cerimônia de chá, mas a casa é sua. Em que posso ajudar?", TeaMenu());

            t.Node("bowl", "Sente-se. A água quente, o pó verde, o batedor de bambu... assim. Beba devagar. E leve um pouco do pó numa caixinha, para quando lhe faltar calma.", Bye("Obrigado, mestre."));
            t.Node("matcha", "Matcha é chá verde em pó. Ponho o pó na tigela, despejo água quente e bato com o chasen, o batedor de bambu, até fazer espuma.", Bye());
            t.Node("door", "Esta porta se chama nijiriguchi, e tem uns 60 a 70 cm de lado. Todos precisam se abaixar para entrar, o mercador e também o samurai. Aqui dentro, somos iguais diante de uma tigela.", Bye());
            t.Node("rikyu", "O mestre Sen no Rikyū, no século XVI, aperfeiçoou o estilo wabi-cha, que valoriza a simplicidade e acha beleza nas coisas modestas.", Bye());

            t.Open("after", nodes: A("battle"));
            t.OpenCarrying("carry", null);
            t.Open("took", nodes: A("side.tea"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Agricultora

        private static Ch[] FarmerMenu() => new[]
        {
            C("Aceito o bolinho de arroz.", "ball", nodes: A("!side.farmer"), reaches: A("side.farmer")),
            Info("Por que o campo fica alagado?", "rice", "lore.rice"),
            Info("Para que tanto arroz?", "koku", "lore.koku"),
            Info("Por que há um torii pequeno na vila?", "inari", "lore.inari"),
            Bye()
        };

        private static Talk Farmer()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", FarmerMenu());
            t.Node("hi", "Bom dia! O arroz aguenta a tempestade, mas eu não aguento mais tanta chuva. Já viu um arrozal de perto?", FarmerMenu());
            t.Node("took", "O bolinho caiu bem? Guarde o que sobrou: arroz dá força, e o vale ainda tem chão pela frente.", FarmerMenu());
            t.Node("echoShelter", "Soube que você abrigou o estrangeiro dos barcos antes de levá-lo ao magistrado. Aqui na vila há quem ache perigoso e quem tenha levado arroz para ele, escondido. Gente é gente.", FarmerMenu());
            t.Node("echoHand", "Soube que o estrangeiro foi entregue ao magistrado logo. Triste. Mas a gente aqui conhece o medo: ninguém quer problema com as autoridades. Eu não o julgo.", FarmerMenu());
            t.Node("after", "O sol! O arroz vai crescer bonito. Olhe como a água do campo brilha.", FarmerMenu());
            t.Node("carry", "Nossa, o que você leva aí? Eu só entendo de arroz. Mas fique à vontade.", FarmerMenu());

            t.Node("ball", "Tome este bolinho de arroz, ainda morno, que amassei agora há pouco. Quem anda pelo vale precisa de comida de verdade.", Bye("Obrigado!"));
            t.Node("rice", "O arroz gosta de água. Alagamos o campo e plantamos as mudas uma a uma, em fileiras. Os canais trazem a água do rio.", Bye());
            t.Node("koku", "Arroz é comida, mas também é imposto e riqueza! Uma parte da colheita vai para o senhor do domínio. A riqueza é medida em koku: um koku é mais ou menos o arroz que uma pessoa come em um ano.", Bye());
            t.Node("inari", "É o nosso pequeno santuário de Inari, o kami do arroz. Pedimos uma boa colheita e agradecemos quando ela vem.", Bye());

            t.Echo("echoShelter", "echo.farmer.b", A("line_b.complete"), A("acolheu_estrangeiro"));
            t.Echo("echoHand", "echo.farmer.b", A("line_b.complete"), A("acolheu_estrangeiro=false"));
            t.Open("after", nodes: A("battle"));
            t.OpenCarrying("carry", null);
            t.Open("took", nodes: A("side.farmer"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Pescador (linha B)

        private static Ch[] FishermanMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!line_b.contact"), reaches: A("line_b.contact")),
            C("Onde fica o óleo mesmo?", "needAgain", nodes: A("line_b.contact", "!line_b.lit")),
            C("O que fazemos com o estrangeiro?", "decide", nodes: A("line_b.lit", "!line_b.complete")),
            Info("O que há naquela ilha?", "island"),
            Info("Por que há um torii dentro do mar?", "itsu", "lore.itsukushima"),
            Info("Por que ele pode ser suspeito?", "dejima", "lore.dejima"),
            Bye()
        };

        private static Talk Fisherman()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", FishermanMenu());
            t.Node("hi", "Ei, cuidado com as redes! A lanterna do cais está apagada, e o mar hoje não perdoa.", FishermanMenu());
            t.Node("waiting", "Ainda sem óleo? O jarro está junto das casas dos pescadores. Sem luz no cais, os barcos não voltam.", FishermanMenu());
            t.Node("haveOil", "Com o jarro na mão! A lanterna do cais é o lugar dele: encha, acenda e não deixe o vento apagar. Cada instante conta.", FishermanMenu());
            t.Node("lit", "A luz voltou, e os barcos também! Trouxeram um homem de cabelo claro, que fala outra língua, e algo curvo e verde preso na rede. Preciso decidir o que fazer, e não sei como.", FishermanMenu());
            t.Node("afterShelter", "O homem do mar comeu e se aqueceu antes de ir ao magistrado. A vila falou muito, mas ninguém o botou para fora. Você fez bem.", FishermanMenu());
            t.Node("afterHand", "O magistrado já sabe do estrangeiro, e a vila respira. Ainda penso no olhar dele... Mas a prudência protege os que ficam.", FishermanMenu());
            t.Node("gate", "A ponte do mar está aberta! Cuidado com a maré: a ponte é comprida, e o torii fica dentro da água.", FishermanMenu());
            t.Node("after", "O céu abriu! Amanhã os barcos saem com sol. A lanterna do cais fica acesa por sua causa.", FishermanMenu());
            t.Node("carry", "O que você leva aí não ajuda com a lanterna. Mas fique, converse: o mar é bom de ouvir.", FishermanMenu());

            t.Node("need", "A lanterna do cais apagou na tempestade, e os barcos ficaram no escuro, sem achar o porto. O óleo está num jarro junto das casas dos pescadores, a uns vinte passos. Leve, acenda a lanterna e segure a chama contra o vento.", Bye("Vou buscar o óleo."));
            t.Node("needAgain", "O jarro de óleo fica junto das casas dos pescadores, a uns vinte passos da lanterna. Encha a lanterna e acenda, mas proteja a chama do vento.", Bye("Vou buscar."));

            // A decisão (spec D6): as duas saídas terminam no magistrado; o que muda é como o homem é tratado antes.
            t.Node("decide", "Parece holandês. Dizem que eles vêm só para comerciar, mas desde que o cristianismo foi proibido, em 1614, as autoridades desconfiam de todo estrangeiro: pode ser missionário. Vila que esconde um corre risco. O que fazemos?",
                C("Abrigue e alimente: eu mesmo o levo ao magistrado.", "gShelter", nodes: A("line_b.lit", "!line_b.complete"),
                    sets: A("acolheu_estrangeiro"), reaches: A("decision.b.shelter", "line_b.complete")),
                C("Entregue-o logo ao magistrado, é o mais prudente.", "gHand", nodes: A("line_b.lit", "!line_b.complete"),
                    sets: A("acolheu_estrangeiro=false"), reaches: A("decision.b.hand", "line_b.complete")),
                Bye("Ainda não sei."));
            t.Node("gShelter", "Então primeiro a sopa quente, depois o magistrado, com você ao lado dele. Veio na rede junto com ele isto: uma joia curva e verde, como as dos deuses antigos. Leve, ela não é minha.", Bye("Obrigado, pescador."));
            t.Node("gHand", "Prudência, sim. Mando um menino avisar o magistrado agora. O homem não parece mau, mas a vila é maior que um homem. Isto veio na rede com ele: uma joia curva e verde. Leve.", Bye("Obrigado, pescador."));

            t.Node("island", "Aquela ilha das nuvens é de Susanoo, o kami das tempestades e do mar. No alto há um palco de pedra cercado por oito portões, cada um com uma tina de saquê, como na lenda da serpente. Os mais velhos não vão lá.", Bye());
            t.Node("itsu", "Em Itsukushima, na ilha de Miyajima, há um torii assim, dentro do mar. O santuário é de três deusas do mar, nascidas da espada de Susanoo, mastigada pela irmã Amaterasu, numa prova entre os dois.", Bye());
            t.Node("dejima", "Com os Tokugawa, estrangeiro só negocia onde o xogum deixa: os holandeses, por exemplo, só podem negociar em Dejima, uma ilhazinha artificial em Nagasaki. Fora dali, todo forasteiro desperta desconfiança.", Bye());

            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("sea_torii_gate"));
            t.Open("afterShelter", nodes: A("line_b.complete"), flags: A("acolheu_estrangeiro"));
            t.Open("afterHand", nodes: A("line_b.complete"));
            t.Open("lit", nodes: A("line_b.lit", "!line_b.complete"));
            t.Open("haveOil", nodes: A("line_b.contact", "!line_b.lit"), items: A("item.lamp_oil"));
            t.OpenCarrying("carry", A("!line_b.complete"), "item.lamp_oil");
            t.Open("waiting", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Ferreiro (linha A)

        private static Ch[] SmithMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!line_a.contact"), reaches: A("line_a.contact")),
            C("O que falta mesmo?", "needAgain", nodes: A("line_a.contact", "!line_a.charcoal")),
            C("Trouxe o carvão de pinho.", "gotCharcoal", nodes: A("line_a.contact", "!line_a.charcoal"),
                items: A("item.charcoal"), reaches: A("line_a.charcoal")),
            C("Vamos forjar?", "ready", nodes: A("line_a.charcoal", "!line_a.forged"), opens: "line_a"),
            C("A lâmina está pronta. E agora?", "decide", nodes: A("line_a.forged", "!line_a.complete")),
            Info("De onde vem esse aço?", "steel", "lore.tamahagane"),
            Info("O que é a linha na lâmina?", "hamon", "lore.hamon"),
            Info("Existe alguma espada lendária?", "kusanagi", "lore.kusanagi"),
            Bye()
        };

        private static Talk Swordsmith()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", SmithMenu());
            t.Node("hi", "Hm. Visita. Cuidado com as cinzas: o fogo foi embora com a tempestade, e eu fiquei com um martelo sem nada para bater.", SmithMenu());
            t.Node("waiting", "Sem carvão ainda? A pilha fica a poucos passos, aqui perto, na rua. Forja fria não esquenta com conversa.", SmithMenu());
            t.Node("charcoalDone", "O fogo já pegou, olhe a cor. Falta só o aço e a vontade. Diga quando quiser forjar.", SmithMenu());
            t.Node("forgedDone", "Saiu uma lâmina bonita. Olhe a linha que apareceu no fio quando a água a tocou. Agora tenho de falar de uma coisa séria com você.", SmithMenu());
            t.Node("afterCalm", "A lâmina do samurai está com o polidor, e ele que espere. Já a sua, como vai? Corta limpo?", SmithMenu());
            t.Node("afterHaste", "A do samurai foi crua, como ele quis. Deixa para lá: a sua, essa sim, está inteira. Cuide dela.", SmithMenu());
            t.Node("after", "O sol entrou pela porta da forja, e o carvão agora brilha sozinho. Pela primeira vez em dias, o martelo canta.", SmithMenu());
            t.Node("carry", "O que você leva aí não é para a minha forja. Se for carvão de pinho, aí é outra conversa.", SmithMenu());

            t.Node("need", "A tempestade matou o fogo da forja, e aço não se trabalha com fogo morto. Preciso de carvão de pinho. Tem uma pilha a poucos passos daqui, na rua. Traga, e eu acordo a forja.", Bye("Vou buscar o carvão."));
            t.Node("needAgain", "Carvão de pinho, da pilha aqui perto, a poucos passos. Eu espero junto da forja.", Bye("Vou buscar."));
            t.Node("gotCharcoal", "Carvão de pinho, seco e leve. Assim sim! Agora a forja acorda. Quando você quiser, a gente forja: eu vigio o fogo, você bate o aço.", Bye("Obrigado, ferreiro."));
            t.Node("ready", "Vamos. Uma lâmina tem cinco etapas, cada uma na sua hora: aço não perdoa quem pula uma. Eu cuido do fogo, e você bate no ritmo.", Bye("Vamos lá."));

            // A decisão (spec D7): a lâmina do samurai vai ao polidor com calma, ou cru, hoje.
            t.Node("decide", "O samurai do castelo mandou avisar que quer a lâmina hoje, custe o que custar. Mas lâmina que acabou de sair da forja ainda não está pronta: vai ao polidor, que não tem pressa. O que eu faço?",
                C("Mande para o polidor, com calma.", "gCalm", nodes: A("line_a.forged", "!line_a.complete"),
                    sets: A("forja_paciente"), reaches: A("decision.a.calm", "line_a.complete")),
                C("Entregue hoje, como ele pediu.", "gHaste", nodes: A("line_a.forged", "!line_a.complete"),
                    sets: A("forja_paciente=false"), reaches: A("decision.a.haste", "line_a.complete")),
                Bye("Ainda não sei."));
            t.Node("gCalm", "Então vai ao polidor, e o samurai espera o tempo do aço. Esta outra lâmina saiu do mesmo fogo: é sua, uma katana. Leve.", C("Obrigado, ferreiro.", "mirror"));
            t.Node("gHaste", "Hoje, então. A do samurai vai crua, sem polimento: corta, mas fica sem o brilho que o aço merecia. A pressa é dele, não minha. Esta outra, do mesmo fogo, é sua: uma katana. Leve.", C("Obrigado, ferreiro.", "mirror"));
            t.Node("mirror", "E isto. O mestre espelheiro da rua dos artesãos deixou este grande espelho de bronze comigo, para livrar da chuva da tempestade. Se é para o sol voltar, ele não ia se importar que você o levasse.", Bye("Obrigado."));

            t.Node("steel", "O tamahagane eu não faço. Especialistas fundem areia de ferro com carvão num forno de barro, o tatara. Eu recebo o aço, aqueço, martelo e dobro muitas vezes, para tirar as impurezas.", Bye());
            t.Node("hamon", "A linha é o hamon. Antes de temperar a lâmina eu a cubro de argila, grossa nas costas e fina no fio. Na água, o fio endurece, as costas ficam flexíveis, e entre os dois aparece a linha.", Bye());
            t.Node("kusanagi", "Kusanagi! Conta o Kojiki que Susanoo a achou dentro da cauda da serpente de oito cabeças. É um dos três tesouros do imperador, junto com um espelho e uma joia.", Bye());

            t.Open("after", nodes: A("battle"));
            t.Open("afterCalm", nodes: A("line_a.complete"), flags: A("forja_paciente"));
            t.Open("afterHaste", nodes: A("line_a.complete"));
            t.Open("forgedDone", nodes: A("line_a.forged", "!line_a.complete"));
            t.Open("charcoalDone", nodes: A("line_a.charcoal", "!line_a.forged"));
            t.Open("gotCharcoal", nodes: A("line_a.contact", "!line_a.charcoal"), items: A("item.charcoal"),
                reaches: A("line_a.charcoal"));
            t.OpenCarrying("carry", A("!line_a.complete"), "item.charcoal");
            t.Open("waiting", nodes: A("line_a.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Ator de Nô

        private static Ch[] NohMenu() => new[]
        {
            Info("O que é o Nô?", "noh", "lore.noh"),
            Info("Por que vocês usam máscaras?", "mask"),
            Info("Por que há um pinheiro pintado?", "pine"),
            Info("Dança traz o sol de volta?", "dance"),
            Bye()
        };

        private static Talk NohActor()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", NohMenu());
            t.Node("hi", "Ah, um visitante! Mesmo com o céu assim, o palco não fica vazio: logo mais teremos Nô aqui.", NohMenu());
            t.Node("echoBoth", "Ouvi dizer que você escutou a Miko e o Monge. Dois caminhos para o mesmo céu: no palco, a flauta e o tambor também seguem caminhos diferentes e chegam à mesma cena.", NohMenu());
            t.Node("echoMiko", "Ficou só com o caminho da Miko? Um ator também escolhe um papel e o leva até o fim. Só não esqueça que a plateia tem muitos olhos.", NohMenu());
            t.Node("after", "O sol! Hoje a plateia é o céu inteiro. Vou dançar sem máscara, só para ele.", NohMenu());
            t.Node("carry", "Isso que você leva não é adereço de palco. Mas o teatro é feito de coisas estranhas. Pergunte o que quiser.", NohMenu());

            t.Node("noh", "O Nô é um teatro antigo, com dança, canto, flauta e tambor. Foi desenvolvido no século XIV por Kan'ami e seu filho Zeami. Os atores usam máscaras de madeira, e quase não há cenário.", Bye());
            t.Node("mask", "Há cerca de 250 tipos de máscara: deuses, demônios, mulheres, velhos. Com uma pequena inclinação da cabeça, a mesma máscara parece sorrir ou chorar.", Bye());
            t.Node("pine", "O pinheiro pintado no fundo está em todo palco de Nô. Fora ele, quase não há cenário: os gestos e a imaginação do público fazem o resto.", Bye());
            t.Node("dance", "No mito de Amaterasu, uma festa com dança fez os deuses rirem, e o sol voltou do fundo da caverna. O Nô também é dança. Não sei se uma coisa vem da outra, mas gosto de pensar que sim.", Bye());

            t.Echo("echoBoth", "echo.noh.c", A("line_c.complete"), A("dois_caminhos"));
            t.Echo("echoMiko", "echo.noh.c", A("line_c.complete"), A("dois_caminhos=false"));
            t.Open("after", nodes: A("battle"));
            t.OpenCarrying("carry", null);
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Viajante

        private static Ch[] TravelerMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!access_quest"), reaches: A("access_quest")),
            C("Onde ficou a trouxa mesmo?", "needAgain", nodes: A("access_quest", "!access_quest.found")),
            C("Achei a sua trouxa.", "found", nodes: A("access_quest", "!access_quest.found"),
                items: A("item.luggage"), reaches: A("access_quest.found")),
            Info("Por que tanta gente vem ver as flores?", "hanami", "lore.hanami", nodes: A("access_quest.found")),
            Info("A placa de Jizō faz uma pergunta. Você sabe?", "answer", nodes: A("access_quest.found")),
            Bye()
        };

        private static Talk Traveler()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", TravelerMenu());
            t.Node("hi", "Boa viagem! Vim ver as cerejeiras e, de tanto olhar para cima, deixei o vento levar a minha trouxa. Que cabeça a minha!", TravelerMenu());
            t.Node("sent", "Ainda por aqui? A trouxa ficou entre as cerejeiras, uns passos adiante. Se a encontrar, eu agradeço de verdade.", TravelerMenu());
            t.Node("thanks", "Com a trouxa de volta, posso olhar as flores em paz. Pergunte o que quiser: agora eu tenho tempo.", TravelerMenu());
            t.Node("gate", "Soube que a ponte do mar se abriu. Eu fico por aqui: já viajei demais para um ano só.", TravelerMenu());
            t.Node("after", "Que céu! Em toda a minha viagem nunca vi cerejeiras tão bonitas como sob este sol. Valeu esperar a tempestade.", TravelerMenu());
            t.Node("carry", "Isso que você carrega não é a minha trouxa, é? A minha é de pano grosso, com um nó firme. Mas fale.", TravelerMenu());

            t.Node("need", "Ai, a minha trouxa! O vento a levou por entre as cerejeiras enquanto eu olhava as flores. Deve estar presa num galho ou caída no capim, uns passos adiante. Se achar, traga, por favor.", Bye("Vou procurar."));
            t.Node("needAgain", "Entre as cerejeiras, uns passos adiante: pano grosso, nó firme. Se achar, traga.", Bye("Vou procurar."));
            t.Node("found", "Minha trouxa! Tudo o que eu tenho está aí dentro, e eu já a dava por perdida. Obrigado! Agora pergunte das flores, que eu falo.", Bye("Que bom."));
            t.Node("hanami", "Hanami quer dizer ver as flores: a gente se junta sob as cerejeiras para comer, conversar e apreciar. No começo era coisa da corte; depois o povo todo aderiu.", Bye());
            t.Node("answer", "A pergunta da estátua? As flores florescem e caem em poucos dias, e por isso lembram que a vida é passageira. Diga isso a ela.", Bye("Obrigado."));

            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("sea_torii_gate"));
            t.Open("found", nodes: A("access_quest", "!access_quest.found"), items: A("item.luggage"),
                reaches: A("access_quest.found"));
            t.OpenCarrying("carry", A("!access_quest.found"), "item.luggage");
            t.Open("thanks", nodes: A("access_quest.found"));
            t.Open("sent", nodes: A("access_quest"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Náufrago

        // Every greeting reuses the menu: after the decision he still answers who he is (the lore used to be lost).
        private static Ch[] CastawayMenu() => new[]
        {
            Info("Quem é você?", "who", "line_b.castaway"),
            Info("Você está bem?", "well"),
            Bye()
        };

        private static Talk Castaway()
        {
            var t = new Talk();
            t.Node("menu", "O homem de cabelo claro olha o mar, quieto.",
                CastawayMenu());
            t.Node("hi", "Luz... obrigado. Vi a luz, vim. (Navin traduz: ele viu a lanterna acesa e foi por ela que chegou à terra.)",
                CastawayMenu());
            t.Node("echoShelter", "Comida. Fogo. Obrigado, amigo. (Navin traduz: ele agradece o abrigo e a comida, e diz que não vai esquecer.)", CastawayMenu());
            t.Node("echoHand", "Não... culpa. (Navin traduz: ele diz, devagar, que não é culpa sua. Parece cansado, mas sem raiva.)", CastawayMenu());
            t.Node("afterShelter", "Magistrado... amigo vem comigo. (Navin traduz: ele sabe que vai ao magistrado, e fica mais calmo porque você o acompanha.)", CastawayMenu());
            t.Node("afterHand", "Espera... magistrado. (Navin traduz: ele espera o magistrado, em silêncio.)", CastawayMenu());
            t.Node("after", "Sol! (Navin traduz: ele aponta o céu claro e sorri: sol, sol.)", CastawayMenu());
            t.Node("carry", "(Ele olha o que você carrega e balança a cabeça, educado.) Não... meu. (Navin traduz: não é dele.)", CastawayMenu());
            t.Node("who", "Holandês. (Ele bate no peito.) Barco... perdido. (Navin traduz: ele é holandês, e o barco dele se perdeu na tempestade.)", Bye());
            t.Node("well", "Frio. Fome. Vivo. (Navin traduz: ele diz que está com frio e com fome, mas vivo.)", Bye());

            t.Echo("echoShelter", "echo.castaway.b", A("line_b.complete"), A("acolheu_estrangeiro"));
            t.Echo("echoHand", "echo.castaway.b", A("line_b.complete"), A("acolheu_estrangeiro=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("afterShelter", nodes: A("line_b.complete"), flags: A("acolheu_estrangeiro"));
            t.Open("afterHand", nodes: A("line_b.complete"));
            t.OpenCarrying("carry", null);
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Susanoo

        /// <summary>
        /// O fim, no palco de pedra: depois do duelo ele fala mais calmo, entrega a Kusanagi em palavras e comenta, uma por
        /// uma, as três decisões. O poema é "segundo a tradição". Paráfrase nossa.
        /// </summary>
        private static Talk Susanoo()
        {
            var t = new Talk();
            t.Node("menu", "O deus das tempestades olha o mar em silêncio, e as nuvens se abrem devagar em volta dele.", Bye());
            t.Node("hi", "A tempestade passou. Eu a carregava sem saber largar. O espelho, a joia e o ramo me lembraram do céu de onde fui expulso, quando eu ainda era só um irmão.",
                C("Susanoo...", "gift", nodes: A("battle", "!ending"), reaches: A("ending")),
                Bye());
            t.Node("gift", "Em palavras, fique com isto: a espada que achei na cauda da serpente, Kusanagi. É um dos três tesouros do imperador, com o espelho e a joia. Dizem que a tradição um dia ligará os seus aos outros dois.",
                Info("E os seus versos de Izumo?", "waka"),
                C("E a lâmina do ferreiro?", "tA", flags: A("forja_paciente")),
                C("E a lâmina do ferreiro?", "tAo", flags: A("forja_paciente=false")),
                Bye("Até logo, Susanoo."));
            t.Node("waka", "Em Izumo, depois da serpente, fiz uns versos sobre nuvens que sobem e uma cerca de oito camadas. Segundo a tradição, foi o primeiro waka.", Bye());
            t.Node("tA", "Você deixou a lâmina esperar o polidor. Aço apressado quebra, e coração apressado também: eu sei bem.",
                C("E o homem do mar?", "tB", flags: A("acolheu_estrangeiro")),
                C("E o homem do mar?", "tBo", flags: A("acolheu_estrangeiro=false")),
                Bye());
            t.Node("tAo", "Você entregou a lâmina crua, no prazo. Corta, mas a pressa cobra o seu preço: a minha sempre cobrou.",
                C("E o homem do mar?", "tB", flags: A("acolheu_estrangeiro")),
                C("E o homem do mar?", "tBo", flags: A("acolheu_estrangeiro=false")),
                Bye());
            t.Node("tB", "No cais, você abrigou o homem do mar antes de levá-lo ao magistrado. Quem anda no mar é meu parente, e eu agradeço.",
                C("E os kami?", "tC", flags: A("dois_caminhos")),
                C("E os kami?", "tCo", flags: A("dois_caminhos=false")),
                Bye());
            t.Node("tBo", "Você entregou o homem do mar sem demora. A prudência pesa, eu entendo. Mas o mar leva e traz, e ele chegou por ele.",
                C("E os kami?", "tC", flags: A("dois_caminhos")),
                C("E os kami?", "tCo", flags: A("dois_caminhos=false")),
                Bye());
            t.Node("tC", "E você ouviu a Miko e o Monge. Santuário e templo falaram na mesma casa, e a tempestade ouviu.", Bye("Até logo, Susanoo."));
            t.Node("tCo", "Você seguiu só o caminho dos kami. É o meu também, embora haja outro: o do templo, de que você ouviu falar.", Bye("Até logo, Susanoo."));
            t.Node("post", "O portal espera, viajante. O sol volta a cada manhã sem mim: aprendi isso com você.", Bye("Até logo, Susanoo."));
            t.Node("frozen", "A tempestade ainda ruge em mim. Volte quando o céu clarear.", Bye());

            t.Open("post", nodes: A("ending"));
            t.Open("hi", nodes: A("battle"));
            t.Open("frozen");
            return t;
        }
    }
}
