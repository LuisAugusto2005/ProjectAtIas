using Atlas.Core;
using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools
{
    /// <summary>
    /// The Mesopotamia boss fight (Gilgamesh). Created once by BattleSetup; <c>Atlas/Mesopotamia/Update Battle
    /// Content</c> rewrites every content field of the asset from here (narrative v2), so edit here, not in the inspector.
    /// Every question comes from a POI's facts (Environment/Mesopotamia/POI) or from the handoff's section 10.
    /// </summary>
    public static class MesopotamiaBattleContent
    {
        private const string AssetPath = "Assets/_Atlas/Levels/MesopotamiaBattle.asset";

        [MenuItem("Atlas/Mesopotamia/Update Battle Content")]
        public static void UpdateAsset()
        {
            var d = AssetDatabase.LoadAssetAtPath<BattleDefinition>(AssetPath);
            if (d == null) { Debug.LogError($"[Battle] {AssetPath} não encontrado."); return; }
            Fill(d);
            EditorUtility.SetDirty(d);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Battle] {d.questions.Length} perguntas escritas em {AssetPath}.");
        }

        public static void Fill(BattleDefinition d)
        {
            d.bossName = "Gilgamesh";
            d.bossTitle = "Rei de Uruk";
            d.bossBarLabel = "Medo";
            d.bossMax = 240;
            d.playerBarLabel = "Determinação";
            d.playerMax = 100;

            d.attackName = "Atacar";
            d.attackDescription = "Um golpe direto. Está sempre à mão, mas o Medo do rei quase não cede à força.";
            d.attackMin = 14;
            d.attackMax = 18;
            d.memoryCommandName = "Lembrar";
            d.memoryCommandDescription = "Use um fragmento da tábua de lápis-lazúli. Cada fragmento é lembrado uma vez por duelo e abala muito o rei.";
            d.itemCommandName = "Itens";
            d.itemCommandDescription = "Use o que os moradores de Uruk te deram. Cada item serve uma vez.";

            d.correctAnswerDamage = 30;
            d.correctAnswerHeal = 10;
            d.finalQuestion = true;
            d.wrongFinalRecovery = 0.15f;
            d.finalQuestionLine = "Uma última pergunta. Se você lembrar, eu deixo Uruk voltar a viver.";
            d.correctLine = "Você... lembra. Como pode uma lembrança doer mais que uma lâmina?";
            d.wrongLine = "Viu? Até você esquece. Só eu posso guardar Uruk, parada para sempre.";

            d.introLine = "Você juntou os pedaços da tábua. Mas Uruk vai ficar como está: nada muda, nada morre. Nem eu.";
            d.victoryLine = "Minha cidade... é ela que lembra de mim. As muralhas, as tábuas, as pessoas.";
            d.navigatorVictoryLine = "Conseguimos! Ele entendeu: o que fica para sempre é a história escrita e a cidade que a guarda.";
            d.defeatLine = "Viu? Tudo para. Tudo fica como está.";
            d.navigatorDefeatLine = "Respira. Você não perdeu: o rei só lembrou você de que ainda falta algo. Pense no que a cidade te contou e tente de novo.";
            // Memória vence força: a primeira vez que o jogador usa Atacar, e a volta depois de uma derrota.
            Mesopotamia.MesopotamiaContent.SetField(d, "firstAttackNavigatorLine", "Viu? Força quase não abala o Medo dele. Memória vence força: use Lembrar com os fragmentos.");
            Mesopotamia.MesopotamiaContent.SetField(d, "retryNavigatorLine", "De novo! Agora você já conhece o rei, então vou pular a explicação. Lembre do que a cidade te contou.");
            d.tutorialNavigatorLine = "A barra lá em cima é o Medo dele. Atacar tira pouco; lembrar o que você viveu em Uruk tira muito. E quando ele fraquejar, vai te testar com perguntas.";
            d.noMemoriesHint = "Recupere os fragmentos nas quests de Uruk.";
            d.bossRecoveredNavigatorLine = "Ele se recuperou um pouco. Continue lembrando de Uruk, você está perto!";

            var wall = new BossMove { name = "Muralha eterna", line = "Minhas muralhas nunca vão cair!", minDamage = 7, maxDamage = 11, guardPercent = 50, visual = BossMoveVisual.Wall, weight = 1f };
            var strike = new BossMove { name = "Golpe do rei", line = "", minDamage = 9, maxDamage = 13, visual = BossMoveVisual.Strike, weight = 1f };
            var lament = new BossMove { name = "Lamento por Enkidu", line = "Enkidu... até ele se foi.", minDamage = 10, maxDamage = 14, visual = BossMoveVisual.Lament, weight = 1.4f };
            var flood = new BossMove { name = "Busca pelo dilúvio", line = "Vou achar o caminho do sobrevivente do dilúvio!", minDamage = 12, maxDamage = 16, visual = BossMoveVisual.Flood, weight = 1.5f };

            d.phases = new[]
            {
                new BossPhase
                {
                    name = "A muralha", startsAt = 1f, questionCount = 0,
                    auraColor = new Color(1f, 0.76f, 0.38f),
                    moves = new[] { wall, strike },
                },
                new BossPhase
                {
                    name = "O lamento", startsAt = 0.66f, questionCount = 2,
                    quizLine = "Você diz que conhece a minha cidade? Então responda, viajante.",
                    openingLine = "Enkidu, meu amigo, também se foi. Por isso nada pode mudar!",
                    auraColor = new Color(0.35f, 0.5f, 1f),
                    moves = new[] { lament, wall },
                },
                new BossPhase
                {
                    name = "O dilúvio", startsAt = 0.33f, questionCount = 2,
                    quizLine = "Ainda de pé? Vamos ver o quanto você lembra de Uruk.",
                    openingLine = "Utnapishtim sobreviveu ao dilúvio. Eu também vou escapar da morte!",
                    auraColor = new Color(0.3f, 0.85f, 1f),
                    moves = new[] { flood, lament },
                },
            };

            d.memories = new[]
            {
                new BattleMemory
                {
                    itemId = "fragment_a", displayName = "Fragmento da escrita",
                    description = "A escrita nasceu na Mesopotâmia para registrar contas. Lembrar dela abala o rei.",
                    power = 45, flag = "memoria_fiel", bonusIfFlagTrue = MemoryBonus.ExtraPower, bonusAmount = 15,
                    bonusLine = "Você copiou a verdade na tábua, e a verdade pesa mais!",
                    powerIfFlagFalse = 20, counterDamageIfFlagFalse = 10,
                    counterLine = "Você mesmo escreveu o que eu mandei: que eu nunca vou morrer!",
                },
                new BattleMemory
                {
                    itemId = "fragment_b", displayName = "Fragmento da cevada",
                    description = "Os canais levavam a água do rio até a cevada, o principal cereal. Sem ela, nada de pão nem cerveja.",
                    power = 40, flag = "partilha", bonusIfFlagTrue = MemoryBonus.Assist, bonusAmount = 20,
                    bonusLine = "Você dividiu a água, e a aldeia de junco veio ajudar!",
                    powerIfFlagFalse = 40,
                },
                new BattleMemory
                {
                    itemId = "fragment_c", displayName = "Fragmento do céu",
                    description = "Anu, Inanna e os mitos que têm mais de uma versão.",
                    power = 40, flag = "ouviu_os_dois", bonusIfFlagTrue = MemoryBonus.Heal, bonusAmount = 25,
                    bonusLine = "Você ouviu os dois lados: Sacerdote e Sacerdotisa renovam sua determinação!",
                    powerIfFlagFalse = 40,
                },
            };

            d.items = new[]
            {
                new BattleItem { itemId = "item.dates", displayName = "Tâmaras", description = "Doces e nutritivas. Recuperam 30 de Determinação.", effect = BattleItemEffect.Heal, amount = 30 },
                new BattleItem { itemId = "item.brick", displayName = "Tijolo de barro", description = "Um tijolo seco ao sol vira escudo: bloqueia o próximo golpe do rei.", effect = BattleItemEffect.Shield },
                new BattleItem { itemId = "item.cylinder_seal", displayName = "Selo cilíndrico", description = "Fortalece o próximo Lembrar em 20.", effect = BattleItemEffect.Boost, amount = 20 },
            };

            d.questions = new[]
            {
                Q("uruk_walls", "Na Epopeia de Gilgamesh, a quem são atribuídas as muralhas de Uruk?",
                    "Na Epopeia de Gilgamesh, um dos textos literários mais antigos que se conhece, as muralhas de Uruk são atribuídas ao rei Gilgamesh.",
                    "Ao rei Gilgamesh", "Ao deus Anu", "Ao rei Ur-Nammu", "Aos mercadores do porto"),
                Q("uruk_walls", "Qual era, aproximadamente, o comprimento da muralha de Uruk?",
                    "A muralha da cidade tinha cerca de 9 quilômetros de comprimento.",
                    "Cerca de 9 quilômetros", "Cerca de 1 quilômetro", "Cerca de 50 quilômetros", "Cerca de 200 metros"),
                Q("mesopotamia_houses", "De que era feita a maioria das casas?",
                    "A maioria das casas era feita de tijolos de barro secos ao sol, um material barato e fácil de produzir.",
                    "Tijolos de barro secos ao sol", "Blocos de pedra", "Troncos de madeira", "Placas de metal"),
                Q("mesopotamia_writing", "O que os escribas pressionavam na argila mole para escrever?",
                    "Os escribas pressionavam um junco cortado em placas de argila mole, formando marcas em forma de cunha.",
                    "Um junco cortado", "Uma pena com tinta", "Um pincel de pelos", "Um cinzel de ferro"),
                Q("mesopotamia_writing", "No começo, para que servia principalmente a escrita cuneiforme?",
                    "No começo, a escrita servia principalmente para registrar contas, como entregas de cevada e animais.",
                    "Registrar contas, como entregas de cevada", "Escrever poemas de amor", "Desenhar mapas", "Mandar cartas a outros reis"),
                Q("mesopotamia_writing", "O nome cuneiforme vem do latim cuneus. O que essa palavra significa?",
                    "O nome cuneiforme vem do latim cuneus, que significa cunha: o formato das marcas na argila.",
                    "Cunha", "Argila", "Escriba", "Rio"),
                QN("line_a.puzzle", "Os números antigos da Mesopotâmia usavam qual base?",
                    "Os números antigos usavam base 60 (sexagesimal), não base 10.",
                    "Base 60", "Base 10", "Base 2", "Base 100"),
                QN("line_a.puzzle", "Onde a base 60 da Mesopotâmia ainda aparece hoje?",
                    "A base 60 ainda aparece nos 60 minutos de uma hora e nos 360 graus de um círculo.",
                    "Nos 60 minutos de uma hora", "Nos 10 dedos das mãos", "Nos 7 dias da semana", "Nos 100 centavos de um real"),
                Q("mesopotamia_irrigation", "Por que a cevada era o principal cereal no sul da Mesopotâmia?",
                    "A cevada tolera o solo salgado melhor do que o trigo. Com ela se fazia pão e cerveja.",
                    "Tolera o solo salgado melhor que o trigo", "Cresce sem nenhuma água", "Só crescia no inverno", "Vinha pronta de outras terras"),
                Q("mesopotamia_irrigation", "Por que os canais de irrigação precisavam ser limpos com frequência?",
                    "Os canais precisavam ser limpos com frequência, porque acumulavam lama.",
                    "Porque acumulavam lama", "Porque secavam todo inverno", "Porque os peixes os entupiam", "Porque o rei mandava"),
                Q("mesopotamia_euphrates", "O nome Mesopotâmia vem do grego. O que ele significa?",
                    "Mesopotâmia significa terra entre rios: ela ficava entre o Tigre e o Eufrates.",
                    "Terra entre rios", "Terra do sol", "Cidade das muralhas", "Mar de areia"),
                Q("mesopotamia_euphrates", "Entre quais dois rios ficava a Mesopotâmia?",
                    "A Mesopotâmia ficava entre dois grandes rios: o Tigre e o Eufrates.",
                    "Tigre e Eufrates", "Nilo e Jordão", "Indo e Ganges", "Amazonas e Negro"),
                Q("uruk_harbor", "Por que as ruínas de Uruk hoje ficam no deserto, longe do rio?",
                    "O curso do Eufrates mudou ao longo dos séculos. O lugar é conhecido hoje como Warka, no sul do Iraque.",
                    "O curso do Eufrates mudou com os séculos", "A cidade foi levada para lá", "O mar secou", "Os moradores desviaram o rio"),
                Q("mesopotamia_market", "De onde vinha o lápis-lazúli, a pedra azul tão valorizada?",
                    "O lápis-lazúli vinha das montanhas do atual Afeganistão, trocado por cereais e tecidos.",
                    "Das montanhas do atual Afeganistão", "Do fundo do Eufrates", "Das olarias de Uruk", "Das ilhas da Grécia"),
                Q("mesopotamia_market", "Nos negócios maiores, como se pagava?",
                    "A prata era pesada numa balança; o siclo era uma medida de peso, não uma moeda. Moedas só surgiram muitos séculos depois.",
                    "Com prata pesada numa balança", "Com moedas de ouro", "Com notas de papel", "Com conchas do mar"),
                Q("uruk_white_temple", "Por que o Templo Branco brilhava ao sol e podia ser visto de longe?",
                    "Suas paredes eram cobertas de gesso branco, por isso ele brilhava ao sol.",
                    "As paredes eram cobertas de gesso branco", "Era feito de ouro", "Tinha fogueiras acesas o dia todo", "Era coberto de espelhos"),
                Q("uruk_white_temple", "A qual deus era dedicado o Templo Branco?",
                    "O Templo Branco ficava no alto do zigurate de Anu, o deus do céu.",
                    "Anu, o deus do céu", "Nanna, o deus da lua", "Utnapishtim", "Enkidu"),
                Q("uruk_eanna", "O que significa o nome Eanna?",
                    "Eanna significa casa do céu. Era o grande santuário da deusa Inanna.",
                    "Casa do céu", "Casa das tábuas", "Porta do rio", "Muralha eterna"),
                Q("uruk_eanna", "Como eram decoradas algumas paredes do Eanna?",
                    "Algumas paredes tinham mosaicos de cones de argila, com as pontas pintadas de vermelho, preto e branco.",
                    "Com mosaicos de cones de argila", "Com pinturas a óleo", "Com azulejos de vidro", "Com placas de bronze"),
                Q("uruk_canals", "Por que Uruk já foi comparada a uma Veneza no deserto?",
                    "Uruk era cortada por canais que traziam a água do Eufrates para dentro da cidade.",
                    "Era cortada por canais", "Tinha gôndolas de madeira", "Ficava numa ilha", "Era cercada pelo mar"),
                Q("mesopotamia_reed_house", "Com que material eram feitas as casas dos pântanos, como o mudhif?",
                    "Feixes de junco eram amarrados e curvados em arcos, formando um teto arredondado.",
                    "Feixes de junco", "Tijolos cozidos", "Blocos de pedra", "Madeira de cedro"),
                Q("uruk_ziggurat", "Os zigurates eram tumbas de reis?",
                    "Não: zigurates não eram tumbas, faziam parte do complexo do templo. No topo ficava um templo.",
                    "Não, faziam parte do complexo do templo", "Sim, cada rei tinha o seu", "Sim, só para sacerdotes", "Não, eram fortalezas"),
                Q("mesopotamia_date_palms", "Por que as tâmaras eram tão importantes?",
                    "As tâmaras eram um alimento doce e nutritivo, fácil de guardar.",
                    "Eram doces, nutritivas e fáceis de guardar", "Eram usadas como dinheiro", "Serviam para fazer tijolos", "Só os reis podiam comer"),
                QN("line_c.contact", "Na Epopeia, quem envia o Touro do Céu contra Gilgamesh?",
                    "Na Epopeia de Gilgamesh, Anu envia o Touro do Céu contra Gilgamesh a pedido de Inanna.",
                    "Anu, a pedido de Inanna", "Enkidu", "Utnapishtim", "O Escriba"),
                // Ensinadas só em conversa: sorteadas depois que o nó que as conta foi alcançado.
                QN("lore.enkidu_bread", "Na epopeia, o que fez Enkidu passar a viver como gente?",
                    "Os pastores deram a Enkidu pão e cerveja, os dois feitos de cevada.",
                    "Pão e cerveja dados pelos pastores", "Uma coroa de ouro", "Um banho no Eufrates", "Uma ordem do rei"),
                QN("lore.silver", "Nos negócios maiores, o que era o siclo?",
                    "O siclo era uma medida de peso de prata, não uma moeda.",
                    "Um peso de prata", "Uma moeda de bronze", "Um tipo de barco", "Uma tábua de argila"),
                QN("courtyard", "A quem Gilgamesh foi pedir para aprender a não morrer?",
                    "Depois de perder Enkidu, Gilgamesh procurou Utnapishtim, o sobrevivente do dilúvio, e voltou sem o que foi buscar.",
                    "A Utnapishtim, o sobrevivente do dilúvio", "A Anu, o deus do céu", "Ao Escriba de Uruk", "Ao Guarda do Portão"),
                QN("line_c.priestess", "Segundo a Sacerdotisa, quem tinha o Touro do Céu para dar?",
                    "Inanna pediu, mas era Anu quem tinha o Touro do Céu para dar: o mito muda conforme o lado de quem conta.",
                    "Anu", "Inanna", "Enkidu", "O Escriba"),
                QN("lore.boats", "Como os barcos de junco eram vedados para a água não entrar?",
                    "Os barcos eram de junco, vedados com betume.",
                    "Com betume", "Com cera de abelha", "Com argila seca", "Com folhas de tamareira"),
            };
        }

        /// <summary>Like <see cref="Q"/>, but drawn only after the player has reached <paramref name="teachingNode"/>.</summary>
        private static BattleQuestion QN(string teachingNode, string question, string explanation, params string[] answers)
        {
            var q = Q("", question, explanation, answers);
            Mesopotamia.MesopotamiaContent.SetField(q, "teachingNode", teachingNode);
            return q;
        }

        /// <summary>The first answer is the right one; the fight shuffles them.</summary>
        private static BattleQuestion Q(string poi, string question, string explanation, params string[] answers) =>
            new BattleQuestion { poiId = poi, question = question, explanation = explanation, answers = answers, correctIndex = 0 };
    }
}
