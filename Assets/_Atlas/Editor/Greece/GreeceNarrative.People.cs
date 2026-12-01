using System;
using Atlas.Dialogue;
using Atlas.EditorTools.Content;
using UnityEditor;
using UnityEngine;
using static Atlas.EditorTools.Content.DialogueAuthoring;

namespace Atlas.EditorTools.Greece
{
    /// <summary>
    /// The talkers of the Ancient Greece level. Each Talk is a state matrix: the openers are the rows (first match
    /// wins, most specific first), the greeting nodes are the lines. Node 0 is the neutral menu used when nothing
    /// matches. Spec: Docs/GREECE_NARRATIVE_SPEC.md; facts: Docs/GREECE_FACTCHECK.md.
    /// </summary>
    internal static partial class GreeceNarrative
    {
        /// <summary>Every item the player carries for a mission (KeyItem.missionItem).</summary>
        private static readonly string[] MissionItems = { "item.symbols" };

        /// <summary>A <see cref="DialogueAuthoring.Talk"/> that knows this level's mission items.</summary>
        internal sealed class Talk : DialogueAuthoring.Talk
        {
            public Talk() : base(MissionItems) { }
        }

        private const string DialogueAssetFolder = "Assets/_Atlas/Environment/Greece/Dialogue";

        /// <summary>Asset file (Assets/_Atlas/Environment/Greece/Dialogue), name shown in game, nodes.</summary>
        public static readonly (string file, string speaker, Func<DialogueNode[]> nodes)[] Dialogues =
        {
            ("Potter", "Oleiro", () => Potter().Nodes()),
            ("Spartan Girl", "Jovem Espartana", () => SpartanGirl().Nodes()),
            ("Priestess", "Sacerdotisa de Atena", () => Priestess().Nodes()),
            ("Sailor", "Marinheiro", () => Sailor().Nodes()),
            ("Traveler", "Viajante", () => Traveler().Nodes()),
            ("Licon", "Lícon", () => Licon().Nodes()),
            ("Olive Picker", "Colhedora de Azeitonas", () => OlivePicker().Nodes()),
            ("Veteran", "Veterano", () => Veteran().Nodes()),
            ("Actor", "Ator", () => Actor().Nodes()),
            ("Zeus", "Zeus", () => Zeus().Nodes()),
            // Coisas, não pessoas: o jogador aperta E nelas igual. Ver PropInteractable.
            ("Herm", "Herma", () => Herm().Nodes()),
            ("Ostraka Urn", "Urna dos óstracos", () => OstrakaUrn().Nodes()),
            ("Weapon Rack", "Suporte de armas", () => WeaponRack().Nodes()),
            ("Symbols Basket", "Cesta de símbolos", () => SymbolsBasket().Nodes()),
            ("Athena Altar", "Altar de Atena", () => AthenaAltar().Nodes()),
            ("Truce Stone", "Marco da trégua", () => TruceStone().Nodes()),
            ("Fallen Column", "Coluna caída", () => FallenColumn().Nodes())
        };

        internal static Talk TalkFor(string file)
        {
            switch (file)
            {
                case "Potter": return Potter();
                case "Spartan Girl": return SpartanGirl();
                case "Priestess": return Priestess();
                case "Sailor": return Sailor();
                case "Traveler": return Traveler();
                case "Licon": return Licon();
                case "Olive Picker": return OlivePicker();
                case "Veteran": return Veteran();
                case "Actor": return Actor();
                case "Zeus": return Zeus();
                case "Herm": return Herm();
                case "Ostraka Urn": return OstrakaUrn();
                case "Weapon Rack": return WeaponRack();
                case "Symbols Basket": return SymbolsBasket();
                case "Athena Altar": return AthenaAltar();
                case "Truce Stone": return TruceStone();
                case "Fallen Column": return FallenColumn();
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
            Debug.Log($"[Greece] {Dialogues.Length} dialogues written from GreeceNarrative.");
        }

        private static void EnsureDialogueFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            EnsureDialogueFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        // ------------------------------------------------ Oleiro (linha A)

        private static Ch[] PotterMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!line_a.contact"), reaches: A("line_a.contact")),
            C("Onde fica a urna mesmo?", "needAgain", nodes: A("line_a.contact", "!line_a.counted")),
            C("Contei os votos.", "decide", nodes: A("line_a.counted", "!line_a.complete")),
            Info("Para que servem esses cacos?", "ostraca", "lore.ostracism"),
            Info("O que são os desenhos nos vasos?", "vases", "lore.pottery"),
            Info("Quem pode votar?", "citizens", "lore.citizens"),
            Bye()
        };

        private static Talk Potter()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", PotterMenu());
            t.Node("hi", "Bem-vindo à ágora! Hoje devia ser dia de ostracismo, de a cidade inteira votar. Mas com esses raios ninguém mais fala de política, só do céu.", PotterMenu());
            t.Node("waiting", "A urna está perto do altar, no meio da praça. Os cacos se espalharam quando o raio caiu: separe cada um pelo nome riscado nele.", PotterMenu());
            t.Node("counted", "Empate, é? Quatro para o Dêmon e quatro para o Fílon. Então o meu caco decide. E eu tenho um favor para pedir.", PotterMenu());
            t.Node("afterOwn", "Pensei bem e escrevi o nome em que acredito, com a minha mão torta mesmo. Não foi o do Fílon. O rancor passa; o voto fica com a cidade.", PotterMenu());
            t.Node("afterPotter", "O Fílon está riscado no meu caco. Não me olhe assim: ele me roubou fregueses a vida inteira. Mas confesso que o caco pesa na mão.", PotterMenu());
            t.Node("gate", "Dizem que os raios largaram a escadaria da montanha. Zeus está perdendo a paciência ou ganhando juízo?", PotterMenu());
            t.Node("after", "O céu limpou! A Assembleia volta a se reunir na Pnyx. Você devia ver: milhares de cidadãos numa colina só, votando de mão erguida.", PotterMenu());
            t.Node("carry", "Isso que você carrega não é cerâmica, então não sei dizer quanto vale. O que deseja?", PotterMenu());

            t.Node("need", "Hoje é dia de ostracismo: cada cidadão risca num caco o nome de quem quer afastar da cidade. Mas um raio derrubou a urna e a contagem parou. Ela está perto do altar, no meio da ágora. Conta os votos para nós?", Bye("Vou contar."));
            t.Node("needAgain", "Perto do altar, no meio da praça. Separe os cacos pelo nome. Eu fico aqui: forno não se vigia sozinho.", Bye("Vou lá."));

            // A decisão: o caco do Oleiro desempata. Ele pede o nome do rival; o voto é dele.
            t.Node("decide", "Empate, e eu ainda não votei. Só que eu pinto vasos, não escrevo direito. Risque aqui no meu caco: FÍLON. Ele me roubou fregueses a vida inteira. Escreve?",
                C("Escrever FÍLON, como ele pediu.", "gPotter", nodes: A("line_a.counted", "!line_a.complete"),
                    sets: A("voto_proprio=false"), reaches: A("decision.a.potter", "line_a.complete")),
                C("Devolver o caco: o voto é seu.", "gOwn", nodes: A("line_a.counted", "!line_a.complete"),
                    sets: A("voto_proprio"), reaches: A("decision.a.own", "line_a.complete")),
                Bye("Ainda não sei."));
            t.Node("gPotter", "Pronto: FÍLON. Obrigado, estrangeiro. Olhe, isto caiu do céu junto com o raio que derrubou a urna: um ramo de oliveira selvagem. Não é meu. Leve.", Bye("Obrigado, Oleiro."));
            t.Node("gOwn", "Hm. Tem razão: o caco é meu, e o voto também. Vou pensar no que é bom para a cidade, não no meu forno. Tome isto, que caiu do céu com o raio: um ramo de oliveira selvagem.", Bye("Obrigado, Oleiro."));

            t.Node("ostraca", "São óstracos, cacos de vaso quebrado. No ostracismo, cada cidadão escreve num deles o nome de quem quer afastar. Quem tiver mais votos passa dez anos longe de Atenas.", Bye());
            t.Node("vases", "Nas figuras negras, pinto as figuras em preto sobre o barro alaranjado. Nas figuras vermelhas é o contrário: o fundo fica preto e as figuras ficam da cor do barro.", Bye());
            t.Node("citizens", "Só os cidadãos: homens adultos, filhos de pai e mãe atenienses. Mulheres, estrangeiros e escravizados não votam. Você, por exemplo, só conta os votos dos outros.", Bye());

            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("stair_gate"));
            t.Open("afterOwn", nodes: A("line_a.complete"), flags: A("voto_proprio"));
            t.Open("afterPotter", nodes: A("line_a.complete"));
            t.Open("counted", nodes: A("line_a.counted"));
            t.OpenCarrying("carry", A("!line_a.complete"));
            t.Open("waiting", nodes: A("line_a.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Jovem Espartana (linha B)

        private static Ch[] GirlMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!line_b.contact"), reaches: A("line_b.contact")),
            C("Onde ficam as lanças?", "needAgain", nodes: A("line_b.contact", "!line_b.armed")),
            C("Entrar na falange.", "ready", nodes: A("line_b.armed", "!line_b.phalanx"), opens: "line_b"),
            C("Voltei da corrida.", "gHelp", nodes: A("line_b.race", "!line_b.complete"), flags: A("falange"),
                reaches: A("line_b.complete")),
            C("Voltei da corrida.", "gAlone", nodes: A("line_b.race", "!line_b.complete"), flags: A("falange=false"),
                reaches: A("line_b.complete")),
            Info("As meninas também treinam?", "girls", "lore.girls"),
            Info("O que é a agogê?", "agoge", "lore.agoge"),
            Info("Por que Esparta não tem muralhas?", "walls", "lore.walls"),
            Info("Por que o escudo cobre o vizinho?", "aspis", "lore.aspis", nodes: A("line_b.armed")),
            Bye()
        };

        private static Talk SpartanGirl()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", GirlMenu());
            t.Node("hi", "Saudações, viajante! Era para estarmos treinando, mas cada raio que cai desmancha a fila. Em Esparta, as meninas também treinam, sabia?", GirlMenu());
            t.Node("waiting", "As lanças e os escudos ficam no suporte, na outra ponta do campo. Pegue um par e volte: falta um escudo na fila.", GirlMenu());
            t.Node("armed", "Agora sim, de aspis e lança! Venha para a fila: o seu escudo cobre o meu lado, e o do outro cobre o seu.", GirlMenu());
            t.Node("phalanxDone", "A fila aguentou! Agora a corrida: até o poço de Pitane, o vilarejo a noroeste, e de volta. O prêmio é um ramo de oliveira que caiu com um raio. Vá!", GirlMenu());
            t.Node("raced", "Voltou da corrida! Eu vi a poeira lá do campo. Conta: como foi?", GirlMenu());
            t.Node("afterHelp", "O Lícon não para de falar de você. Aqui ninguém esquece quem voltou para buscar um companheiro.", GirlMenu());
            t.Node("afterAlone", "Você foi rápido, isso ninguém nega. O Lícon chegou depois, sozinho, mancando, e não disse nada.", GirlMenu());
            t.Node("gate", "Dizem que os raios largaram a escadaria da montanha. Se for subir, vá com o escudo no braço.", GirlMenu());
            t.Node("after", "O céu abriu! Amanhã o treino volta, e a corrida também. Venha correr com a gente.", GirlMenu());
            t.Node("carry", "Isso que você carrega não é lança nem escudo. Mas fale: espartano escuta pouco, só que escuta.", GirlMenu());

            t.Node("need", "Os raios espantaram os meninos, e a falange não fecha: falta um escudo na fila. Pegue lança e escudo no suporte, na outra ponta do campo, e entre na fila comigo.", Bye("Vou pegar."));
            t.Node("needAgain", "No suporte, na outra ponta do campo de treino. Lança na mão direita, escudo no braço esquerdo.", Bye("Vou lá."));
            t.Node("ready", "Escudo no braço esquerdo. Ele cobre metade de você e metade de quem está à sua esquerda. Se você abrir, ele fica sem proteção. Fila!", Bye("Vamos."));
            t.Node("gHelp", "Você voltou para levantar o Lícon. Chegou depois, mas chegou com ele. Na falange é assim: ninguém fica para trás. O ramo é seu.", Bye("Obrigado."));
            t.Node("gAlone", "Você chegou primeiro, e chegou sozinho. Corrida se ganha assim. Falange, não. Mas prêmio é prêmio: o ramo é seu.", Bye("Obrigado."));

            t.Node("girls", "Corremos e fazemos exercícios desde cedo. Em muitas outras cidades gregas isso seria estranho, mas aqui é costume.", Bye());
            t.Node("agoge", "Por volta dos sete anos, os meninos começam a agogê, a educação espartana. Vivem em grupos e treinam corrida, luta e resistência.", Bye());
            t.Node("walls", "Por muito tempo, Esparta não teve muralhas. A cidade é um conjunto de vilarejos espalhados pelo vale do rio Eurotas.", Bye());
            t.Node("aspis", "O escudo fica no braço esquerdo e cobre também o vizinho da esquerda. Por isso a fila escorrega para a direita: cada um procura o escudo do outro.", Bye());

            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("stair_gate"));
            t.Open("afterHelp", nodes: A("line_b.complete"), flags: A("falange"));
            t.Open("afterAlone", nodes: A("line_b.complete"));
            t.Open("raced", nodes: A("line_b.race"));
            t.Open("phalanxDone", nodes: A("line_b.phalanx"));
            t.Open("armed", nodes: A("line_b.armed"));
            t.OpenCarrying("carry", A("!line_b.complete"));
            t.Open("waiting", nodes: A("line_b.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Lícon (a decisão da linha B)

        private static Ch[] LiconMenu() => new[]
        {
            C("Voltar e ajudar o Lícon a levantar.", "gHelp", nodes: A("line_b.phalanx", "!line_b.race"),
                sets: A("falange"), reaches: A("decision.b.help", "line_b.race")),
            C("Seguir correndo: a corrida é sua.", "gAlone", nodes: A("line_b.phalanx", "!line_b.race"),
                sets: A("falange=false"), reaches: A("decision.b.alone", "line_b.race")),
            Info("Você está bem?", "well"),
            Bye()
        };

        private static Talk Licon()
        {
            var t = new Talk();
            t.Node("menu", "Um jovem espartano sentado na terra, massageando o tornozelo.", LiconMenu());
            t.Node("hi", "Ai! Tropecei numa pedra, e o tornozelo não quer saber de corrida. Vai, corre! Ou... me dá uma mão?", LiconMenu());
            t.Node("echoHelp", "Ela te deu o ramo? Bom. Contei para o campo inteiro que você voltou para me buscar. Os meninos não acreditaram.", LiconMenu());
            t.Node("echoAlone", "Ela te deu o ramo? Você correu bem. Eu cheguei depois, mancando. Da próxima vez, corro do seu lado.", LiconMenu());
            t.Node("afterHelp", "O tornozelo já melhorou. Valeu por voltar: eu ia mancar até Pitane sozinho.", LiconMenu());
            t.Node("afterAlone", "O tornozelo melhora. Você ganhou a corrida, eu ganhei uma pedra no caminho.", LiconMenu());
            t.Node("after", "O tornozelo sarou, e o céu também! Amanhã eu corro, e desta vez olho para o chão.", LiconMenu());
            t.Node("carry", "O que você carrega aí? Se não for atadura, não me ajuda muito.", LiconMenu());

            t.Node("gHelp", "Você voltou! Apoio no seu ombro... isso. Chegamos juntos, devagar, mas juntos. Agora vá falar com ela.", Bye("Vamos juntos."));
            t.Node("gAlone", "Isso, corre! Ganha por nós dois. Eu chego depois, mancando. Vai!", Bye("Até lá."));
            t.Node("well", "Vou ficar. O tornozelo inchou, mas espartano não chora. Só reclama um pouco.", Bye());

            t.Echo("echoHelp", "echo.licon.b", A("line_b.complete"), A("falange"));
            t.Echo("echoAlone", "echo.licon.b", A("line_b.complete"), A("falange=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("afterHelp", nodes: A("line_b.race"), flags: A("falange"));
            t.Open("afterAlone", nodes: A("line_b.race"));
            t.OpenCarrying("carry", null);
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Sacerdotisa de Atena (linha C)

        private static Ch[] PriestessMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!line_c.contact"), reaches: A("line_c.contact")),
            C("Onde caíram os símbolos?", "needAgain", nodes: A("line_c.contact", "!line_c.symbols")),
            C("O altar está completo. E agora?", "decide", nodes: A("line_c.symbols", "!line_c.complete")),
            Info("Para quem é o Partenon?", "parthenon", "lore.parthenon"),
            Info("Esparta também honra Atena?", "chalkioikos", "lore.chalkioikos"),
            Info("Quem é Ártemis Órtia?", "artemis", "lore.artemis"),
            Bye()
        };

        private static Talk Priestess()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", PriestessMenu());
            t.Node("hi", "Bem-vindo à Acrópole. Sou sacerdotisa de Atena. Desde que os raios começaram, o altar está vazio, e isso me tira o sono.", PriestessMenu());
            t.Node("waiting", "A cesta de símbolos rolou até o Propileu, a entrada da Acrópole, do outro lado. Traga ao altar e devolva cada um ao seu deus.", PriestessMenu());
            t.Node("haveSymbols", "Você achou a cesta! Agora, no altar: cada símbolo com o seu deus. Atena, Poseidon, Zeus e Ártemis esperam.", PriestessMenu());
            t.Node("symbolsDone", "O altar está completo de novo. Agora quero contar a história da oliveira, e saber o que você pensa dela.", PriestessMenu());
            t.Node("afterBoth", "Você ouviu o Marinheiro e voltou para me contar. Atena venceu a disputa, mas o mar também fez Atenas. As duas coisas podem ser verdade.", PriestessMenu());
            t.Node("afterAthena", "Atena deu a oliveira, e Atenas é dela. Fico feliz que você pense como eu. O ramo está em boas mãos.", PriestessMenu());
            t.Node("gate", "Dizem que os raios largaram a escadaria da montanha. Que Atena guie os seus passos lá em cima.", PriestessMenu());
            t.Node("after", "O céu limpou, e o altar brilha ao sol. Atena e Zeus, filha e pai, voltaram a se olhar. Obrigada, viajante.", PriestessMenu());
            t.Node("carry", "O que você carrega não é oferenda. Se tiver algo a dizer aos deuses, diga com as mãos livres.", PriestessMenu());

            t.Node("need", "Os raios de Zeus derrubaram os símbolos dos deuses do altar, e a cesta rolou até o Propileu, a entrada da Acrópole. Traga a cesta e devolva cada símbolo ao seu deus, aqui no altar.", Bye("Vou buscar."));
            t.Node("needAgain", "Perto do Propileu, a entrada da Acrópole, no lado oeste, onde chega a escadaria. É uma cesta pequena, com as figuras dentro.", Bye("Vou lá."));

            // A decisão: o segundo lado só existe para quem ouviu o Marinheiro (line_c.sailor).
            t.Node("decide", "Atena e Poseidon disputaram esta cidade. Ele bateu o tridente na rocha e fez brotar água salgada; ela fez nascer uma oliveira, e venceu. O presente dela era o melhor, não era?",
                C("O presente de Atena era o melhor.", "gAthena", nodes: A("line_c.symbols", "!line_c.complete"),
                    sets: A("ouviu_os_dois=false"), reaches: A("decision.c.athena", "line_c.complete")),
                C("Ouvi também o Marinheiro: o mar fez Atenas forte.", "gBoth", nodes: A("line_c.symbols", "!line_c.complete", "line_c.sailor"),
                    sets: A("ouviu_os_dois"), reaches: A("decision.c.both", "line_c.complete")),
                Bye("Ainda não sei."));
            t.Node("gAthena", "Então estamos de acordo: a oliveira é de Atena, e Atenas também. Leve este ramo, que caiu da coroa partida aqui no altar. Ele é dos deuses, de todos os gregos.", Bye("Obrigado, Sacerdotisa."));
            t.Node("gBoth", "O Marinheiro disse isso? Ele tem razão: foram as trirremes que salvaram a cidade em Salamina. Atena venceu o mito, mas Poseidon ficou no porto. Leve o ramo: é dos deuses, de todos.", Bye("Obrigado, Sacerdotisa."));

            t.Node("parthenon", "O Partenon é de Atena, a protetora da cidade. Foi construído entre 447 e 432 antes de Cristo, em mármore. E era pintado de cores vivas: o branco de hoje é obra do tempo.", Bye());
            t.Node("chalkioikos", "Honra! Na acrópole de Esparta fica o templo de Atena Calcieco, da Casa de Bronze, com as paredes cobertas de placas de bronze. A mesma deusa, nas duas cidades.", Bye());
            t.Node("artemis", "Ártemis é a deusa caçadora, irmã de Apolo, sempre com o arco. Em Esparta, o santuário de Ártemis Órtia fica na beira do rio, e lá se acharam milhares de pequenas oferendas.", Bye());

            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("stair_gate"));
            t.Open("afterBoth", nodes: A("line_c.complete"), flags: A("ouviu_os_dois"));
            t.Open("afterAthena", nodes: A("line_c.complete"));
            t.Open("symbolsDone", nodes: A("line_c.symbols"));
            t.Open("haveSymbols", nodes: A("line_c.contact"), items: A("item.symbols"));
            t.OpenCarrying("carry", A("!line_c.complete"), "item.symbols");
            t.Open("waiting", nodes: A("line_c.contact"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Marinheiro (a outra voz da linha C)

        private static Ch[] SailorMenu() => new[]
        {
            Info("A Sacerdotisa contou a vitória de Atena.", "poseidon", "line_c.sailor", nodes: A("line_c.contact")),
            Info("O que é uma trirreme?", "trireme", "lore.trireme"),
            Info("O mar fez Atenas forte?", "salamis", "lore.salamis"),
            Bye()
        };

        private static Talk Sailor()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", SailorMenu());
            t.Node("hi", "Bom dia, viajante! Com esses raios, nenhuma trirreme sai do porto, e os remadores estão de braços cruzados no cais.", SailorMenu());
            t.Node("echoOwn", "Soube da contagem na ágora. Dizem que o Oleiro escreveu o próprio caco, sem rancor. Assim é que se vota.", SailorMenu());
            t.Node("echoPotter", "Soube da contagem na ágora: o Fílon foi riscado por rancor de vizinho. Na Assembleia é igual: tem voto pela cidade e voto pela briga.", SailorMenu());
            t.Node("gate", "Dizem que os raios largaram a escadaria da montanha. Se Zeus está se acalmando, amanhã a frota sai.", SailorMenu());
            t.Node("after", "O céu limpou! A frota sai cedo amanhã. Poseidon e Zeus são irmãos, sabia? Hoje parecem de bem.", SailorMenu());
            t.Node("carry", "Isso que você carrega não é remo nem rede. Mas sente aí, o porto é de todo mundo.", SailorMenu());

            t.Node("poseidon", "A vitória de Atena? Ela deu a oliveira, e a cidade é dela, tudo bem. Mas pergunte a qualquer remador: quem salvou Atenas foi o mar. Poseidon perdeu o mito e ganhou o porto.", Bye("Obrigado, Marinheiro."));
            t.Node("trireme", "Uma trirreme é um navio de guerra movido a remo, com três fileiras de remadores de cada lado. Estreita e rápida, com um aríete de bronze na proa.", Bye());
            t.Node("salamis", "Na batalha de Salamina, em 480 antes de Cristo, as trirremes de Atenas e dos aliados venceram a frota persa. Depois disso, Atenas viveu do mar.", Bye());

            t.Echo("echoOwn", "echo.sailor.a", A("line_a.complete"), A("voto_proprio"));
            t.Echo("echoPotter", "echo.sailor.a", A("line_a.complete"), A("voto_proprio=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("stair_gate"));
            t.OpenCarrying("carry", null);
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Viajante (quest de acesso)

        private static Ch[] TravelerMenu() => new[]
        {
            C("Como posso ajudar?", "need", nodes: A("!access_quest.asked"), reaches: A("access_quest", "access_quest.asked")),
            C("Para onde vamos mesmo?", "needAgain", nodes: A("access_quest.asked", "!access_quest.found")),
            Info("Conte a história da oliveira.", "myth", "lore.olive_myth", nodes: A("access_quest.found")),
            Info("A herma faz uma pergunta. Você sabe?", "answer", nodes: A("access_quest.found")),
            Info("O que é uma herma?", "herm", "lore.herm"),
            Info("Por que os raios?", "olympia", "lore.olympia"),
            Bye()
        };

        private static Talk Traveler()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", TravelerMenu());
            t.Node("hi", "Ai, que susto! Cada raio que cai na estrada me faz esquecer para onde eu ia. Para os oliveirais, acho. Ou eram os vinhedos?", TravelerMenu());
            t.Node("sent", "Ainda por aqui? Me leve até os oliveirais, ao norte, por favor. Vá na frente, que eu vou atrás, longe dos raios.", TravelerMenu());
            t.Node("grove", "Os oliveirais! Obrigado por me trazer. Debaixo destas árvores eu me lembro de tudo, até de uma história antiga. Quer ouvir?", TravelerMenu());
            t.Node("echoBoth", "Soube que você ouviu a Sacerdotisa e o Marinheiro. A história da oliveira tem dois deuses, e quem ouve os dois entende melhor a cidade.", TravelerMenu());
            t.Node("echoAthena", "Soube que você ficou com o lado de Atena. É o lado da oliveira, e eu, que agora vivo debaixo delas, não posso reclamar.", TravelerMenu());
            t.Node("gate", "Dizem que os raios largaram a escadaria da montanha. Eu fico aqui com as oliveiras, obrigado.", TravelerMenu());
            t.Node("after", "O céu limpou! Agora consigo andar pela estrada sem esquecer para onde vou. Bom, quase.", TravelerMenu());
            t.Node("carry", "Isso que você carrega não é meu. Eu só carrego as minhas sandálias e um medo enorme de raio.", TravelerMenu());

            t.Node("need", "Os raios! Eu ia para os oliveirais e me perdi de tanto susto. Me leva até lá? Fica logo ao norte, pela estrada de Atenas. Vá na frente, que eu sigo você.", Bye("Venha comigo."));
            t.Node("needAgain", "Os oliveirais, ao norte, pela estrada de Atenas. Vá na frente, que eu sigo.", Bye("Vamos."));
            t.Node("myth", "Atena e Poseidon disputaram Atenas. Poseidon bateu o tridente na rocha e fez brotar água salgada. Atena fez nascer uma oliveira, e venceu. É o que contam.", Bye());
            t.Node("answer", "A pergunta da herma? Qual deusa deu a oliveira a Atenas: Atena, claro. Diga isso a ela.", Bye("Obrigado."));
            t.Node("herm", "É um pilar de pedra com a cabeça de Hermes, o deus dos viajantes e dos caminhos. Os gregos punham hermas nos cruzamentos e à beira das estradas.", Bye());
            t.Node("olympia", "Os Jogos Olímpicos são em honra a Zeus, e durante eles vale uma trégua sagrada para quem viaja. Sem trégua, olha aí: raio na estrada.", Bye());

            t.Echo("echoBoth", "echo.traveler.c", A("line_c.complete"), A("ouviu_os_dois"));
            t.Echo("echoAthena", "echo.traveler.c", A("line_c.complete"), A("ouviu_os_dois=false"));
            t.Open("after", nodes: A("battle"));
            t.Open("gate", nodes: A("stair_gate"));
            t.Open("grove", nodes: A("access_quest.found"));
            t.OpenCarrying("carry", A("!access_quest.found"));
            t.Open("sent", nodes: A("access_quest.asked"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Colhedora de Azeitonas (secundária)

        private static Ch[] PickerMenu() => new[]
        {
            C("Posso ajudar na colheita?", "pick", nodes: A("!side.olives"), reaches: A("side.olives")),
            Info("Para que tanta azeitona?", "oil", "lore.oil"),
            Info("Uma oliveira demora para crescer?", "slow"),
            Bye()
        };

        private static Talk OlivePicker()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", PickerMenu());
            t.Node("hi", "Bom dia! Os raios espantaram os outros colhedores, e as azeitonas não esperam. A gente bate nos galhos com a vara, e elas caem no pano.", PickerMenu());
            t.Node("took", "As azeitonas caíram bem? Guarde as que eu dei: aguentam a viagem melhor que pão.", PickerMenu());
            t.Node("echoBoth", "Soube que você ouviu os dois lados da disputa da oliveira. Eu só ouço o lado das árvores, mas achei bonito.", PickerMenu());
            t.Node("echoAthena", "Soube que você ficou com Atena na história da oliveira. Eu também: sem ela, de que eu viveria?", PickerMenu());
            t.Node("after", "O céu abriu, e os outros colhedores voltaram. Este ano o azeite vai ser bom.", PickerMenu());
            t.Node("carry", "O que você carrega não cabe na minha cesta. Mas fique, a sombra das oliveiras é de graça.", PickerMenu());

            t.Node("pick", "Pegue a vara... isso, bata no galho. Viu como caem? Leve um punhado: azeitona é comida de viagem.", Bye("Obrigado!"));
            t.Node("oil", "O azeite serve para tudo: comida, luz das lamparinas e cuidado com o corpo. Nas Panateneias, a festa de Atena, os vencedores ganham ânforas cheias de azeite.", Bye());
            t.Node("slow", "Demora, sim: uma oliveira leva anos para dar azeitona, e vive séculos. Quem planta oliveira planta para os netos.", Bye());

            t.Echo("echoBoth", "echo.picker.c", A("line_c.complete"), A("ouviu_os_dois"));
            t.Echo("echoAthena", "echo.picker.c", A("line_c.complete"), A("ouviu_os_dois=false"));
            t.Open("after", nodes: A("battle"));
            t.OpenCarrying("carry", null);
            t.Open("took", nodes: A("side.olives"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Veterano do refeitório (secundária)

        private static Ch[] VeteranMenu() => new[]
        {
            C("Aceito uma tigela.", "bowl", nodes: A("!side.mess"), reaches: A("side.mess")),
            Info("Que lugar é este?", "syssitia", "lore.syssitia"),
            Info("Quem manda em Esparta?", "kings", "lore.kings"),
            Bye()
        };

        private static Talk Veteran()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", VeteranMenu());
            t.Node("hi", "Hm. Estrangeiro no refeitório. Aqui os homens de Esparta comem juntos, todo dia. Com raio ou sem raio, o caldo não espera.", VeteranMenu());
            t.Node("took", "O caldo negro desceu? Ninguém gosta do gosto na primeira vez. Nem na segunda.", VeteranMenu());
            t.Node("echoHelp", "Soube da corrida. O Lícon chegou com você ao lado, e não sozinho. Bom. É isso que a fila ensina.", VeteranMenu());
            t.Node("echoAlone", "Soube da corrida. Você chegou primeiro, e o Lícon mancando atrás. Corrida se ganha assim; batalha, não.", VeteranMenu());
            t.Node("after", "O céu abriu. Hoje o caldo vai ser servido no sol, e até parece mais gostoso. Parece.", VeteranMenu());
            t.Node("carry", "O que você carrega não se come. Então não é assunto deste refeitório.", VeteranMenu());

            t.Node("bowl", "Tome. Caldo negro, o prato mais famoso de Esparta. Dizem que quem não é espartano não aguenta o gosto. Prove e me diga.", Bye("Obrigado... acho."));
            t.Node("syssitia", "É o sissítio, o refeitório comum. Os homens de Esparta comem juntos, em grupos, e cada um contribui com a sua parte da comida.", Bye());
            t.Node("kings", "Esparta tem dois reis ao mesmo tempo, de duas famílias. Dois, sim. Ninguém aqui acha estranho.", Bye());

            t.Echo("echoHelp", "echo.veteran.b", A("line_b.complete"), A("falange"));
            t.Echo("echoAlone", "echo.veteran.b", A("line_b.complete"), A("falange=false"));
            t.Open("after", nodes: A("battle"));
            t.OpenCarrying("carry", null);
            t.Open("took", nodes: A("side.mess"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Ator do teatro (secundária)

        private static Ch[] ActorMenu() => new[]
        {
            C("Posso ver uma máscara?", "mask", nodes: A("!side.theater"), reaches: A("side.theater")),
            Info("Como é o teatro grego?", "theater", "lore.theater"),
            Info("Quem escreve as peças?", "authors"),
            Bye()
        };

        private static Talk Actor()
        {
            var t = new Talk();
            t.Node("menu", "Pois não?", ActorMenu());
            t.Node("hi", "Ah, plateia! Mesmo com raios, ensaiamos: as Grandes Dionísias não vão esperar o céu se acalmar.", ActorMenu());
            t.Node("took", "Cuide bem da máscara. No palco, ela é o rosto e a voz do personagem.", ActorMenu());
            t.Node("echoOwn", "Soube que na ágora o Oleiro votou por conta própria. Daria uma boa comédia: o homem que ia votar por rancor e mudou de ideia.", ActorMenu());
            t.Node("echoPotter", "Soube que na ágora um caco foi escrito por rancor. Tragédia ou comédia? Aristófanes faria uma comédia, com certeza.", ActorMenu());
            t.Node("after", "O céu abriu! Hoje a plateia vai encher a encosta inteira. Fique para a peça.", ActorMenu());
            t.Node("carry", "Isso que você carrega não é adereço de teatro. Mas no teatro tudo vira adereço. Pergunte.", ActorMenu());

            t.Node("mask", "Tome esta, do coro. Com uma máscara, um ator vira rei, deus, velha ou soldado. Leve: dizem que dá coragem a quem a segura.", Bye("Obrigado!"));
            t.Node("theater", "Tragédias e comédias, apresentadas nos festivais de Dioniso, como as Grandes Dionísias. Os atores são homens e usam máscaras, e a plateia senta nos degraus da encosta.", Bye());
            t.Node("authors", "Ésquilo, Sófocles e Eurípides escreveram tragédias; Aristófanes, comédias. Todos tiveram peças apresentadas aqui, em Atenas.", Bye());

            t.Echo("echoOwn", "echo.actor.a", A("line_a.complete"), A("voto_proprio"));
            t.Echo("echoPotter", "echo.actor.a", A("line_a.complete"), A("voto_proprio=false"));
            t.Open("after", nodes: A("battle"));
            t.OpenCarrying("carry", null);
            t.Open("took", nodes: A("side.theater"));
            t.Open("hi");
            return t;
        }

        // ------------------------------------------------ Zeus

        /// <summary>
        /// O fim, na plataforma do templo: depois do duelo ele recebe a coroa e comenta, uma por uma, as três decisões.
        /// Olímpia e Fídias vêm dos fatos do POI do templo.
        /// </summary>
        private static Talk Zeus()
        {
            var t = new Talk();
            t.Node("menu", "O rei dos deuses olha as duas cidades lá embaixo, em silêncio. As nuvens se abrem devagar em volta dele.", Bye());
            t.Node("hi", "Eu quebrei a coroa porque as cidades só sabiam brigar. E você me traz os três ramos, de Atenas, de Esparta e dos deuses de todos, trançados de novo.",
                C("Esta coroa é sua.", "gift", nodes: A("battle", "!ending"), reaches: A("ending")),
                Bye());
            t.Node("gift", "Uma coroa de oliveira selvagem, como a que se dá ao vencedor em Olímpia, nos meus Jogos. Lá existe uma estátua minha, feita por Fídias. A trégua volta.",
                C("E o voto em Atenas?", "tA", flags: A("voto_proprio")),
                C("E o voto em Atenas?", "tAo", flags: A("voto_proprio=false")),
                Bye("Até logo, Zeus."));
            t.Node("tA", "Em Atenas, você devolveu o caco ao dono. Um voto é de quem vota: até eu, que sou rei, gosto de ver isso.",
                C("E a corrida em Esparta?", "tB", flags: A("falange")),
                C("E a corrida em Esparta?", "tBo", flags: A("falange=false")),
                Bye());
            t.Node("tAo", "Em Atenas, você escreveu num caco o rancor de outro. Cidades se perdem assim, um caco por vez. Mas quem erra uma vez ainda aprende.",
                C("E a corrida em Esparta?", "tB", flags: A("falange")),
                C("E a corrida em Esparta?", "tBo", flags: A("falange=false")),
                Bye());
            t.Node("tB", "Em Esparta, você voltou para buscar quem caiu. A falange é isso: o escudo de um cobre o outro.",
                C("E os deuses?", "tC", flags: A("ouviu_os_dois")),
                C("E os deuses?", "tCo", flags: A("ouviu_os_dois=false")),
                Bye());
            t.Node("tBo", "Em Esparta, você correu sozinho e ganhou. Mas sozinho ninguém segura uma falange.",
                C("E os deuses?", "tC", flags: A("ouviu_os_dois")),
                C("E os deuses?", "tCo", flags: A("ouviu_os_dois=false")),
                Bye());
            t.Node("tC", "E você ouviu Atena e Poseidon. Minha filha e meu irmão brigam desde sempre; quem ouve os dois entende a cidade.", Bye("Até logo, Zeus."));
            t.Node("tCo", "Você ficou com o lado da minha filha, Atena. É um bom lado. Meu irmão, Poseidon, discordaria.", Bye("Até logo, Zeus."));
            t.Node("post", "O portal espera, viajante. As cidades vão brigar de novo, eu sei. Mas agora sei também que podem conviver.", Bye("Até logo, Zeus."));
            t.Node("frozen", "As nuvens ainda roncam em mim. Volte quando o céu clarear.", Bye());

            t.Open("post", nodes: A("ending"));
            t.Open("hi", nodes: A("battle"));
            t.Open("frozen");
            return t;
        }
    }
}
