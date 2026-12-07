using UnityEditor;
using UnityEngine;

namespace Atlas.EditorTools.Story
{
    /// <summary>
    /// Everything the player reads in the two cutscenes: the intro (the Núcleo do Atlas, where the technician wakes,
    /// the coordinator explains, Navin comes online and the globe opens) and the ending (the museum). One source,
    /// written into the scenes by the two builders (<see cref="IntroSceneBuilder"/>, <see cref="EndingSceneBuilder"/>).
    /// <para>
    /// The premise is the GDD's (section 2 and 6, annex A); the per-region resolutions are the ones each level ends on.
    /// No historical claim here goes beyond what the levels' own content already states.
    /// </para>
    /// </summary>
    internal static class StoryContent
    {
        public const string Coordinator = "Dra. Helena Prado";
        public const string Navin = "Navin";

        public struct Line
        {
            public string speaker, text;
            public Line(string speaker, string text) { this.speaker = speaker; this.text = text; }
        }

        // ================================================================ intro

        /// <summary>Typed on black while the sync finishes, before the technician opens their eyes.</summary>
        public static readonly string[] IntroCards =
        {
            "PROJETO ATLAS  //  LABORATÓRIO DE IMERSÃO",
            "Técnico de campo na cadeira 01. Sincronizando...",
            "Sincronização completa.",
        };

        /// <summary>
        /// One entry per shot, in order: waking in the cradle, turning to the coordinator as she appears, the four
        /// regions on alarm, the coordinator's charge, Navin coming online at his console, the globe opening, the dive.
        /// The builder places each shot's poses and what appears in it; this holds what is said over it.
        /// </summary>
        public static readonly Line[][] IntroShotLines =
        {
            new[]
            {
                new Line(Coordinator, "Técnico? Está me ouvindo? A sincronização demorou mais do que devia, mas você está inteiro."),
            },
            new[]
            {
                new Line(Coordinator, "Aqui, à sua direita. Bem-vindo ao Núcleo do Atlas."),
                new Line(Coordinator, "Seu corpo ficou aqui fora, na cadeira de imersão. Aí dentro, em cada região, o Atlas veste você com a roupa da época."),
            },
            new[]
            {
                new Line(Coordinator, "O Atlas recria lugares e épocas da história. Cada região é cuidada por uma IA que assume a forma de alguém daquela cultura."),
                new Line(Coordinator, "Quatro delas levaram o papel a sério demais. Uruk congelou, a trégua da Grécia acabou, o sol do Japão sumiu e uma cratera no Brasil não sai mais da noite."),
            },
            new[]
            {
                new Line(Coordinator, "Não dá para desligá-las: cada IA é a própria região. Elas precisam lembrar do que a cultura delas ensina."),
                new Line(Coordinator, "Converse com os moradores e junte os três fragmentos de cada região. No fim, a IA vai te desafiar, e ganha quem sabe mais."),
                new Line(Coordinator, "E temos prazo: quando as quatro estiverem estáveis, o Atlas vai para um museu, aberto a qualquer pessoa."),
            },
            new[]
            {
                new Line(Coordinator, "Você não vai sozinho. Liberando o Navegador."),
                new Line(Navin, "...sinal. Sinal! Ah, você deve ser o técnico. Oi! Eu sou o Navin, o Navegador do Atlas."),
                new Line(Navin, "Eu conto o que é cada lugar quando a gente chega nele. Se tiver dúvida, me chame no menu de pausa, no Esc."),
                new Line(Navin, "E uma promessa: eu só falo o que está registrado sobre cada região. Se eu não souber, eu digo que não sei."),
            },
            new[]
            {
                new Line(Coordinator, "Abrindo a transferência. Escolha a região que quiser, na ordem que quiser. Eu acompanho daqui de fora."),
                new Line(Navin, "Segura firme. Primeira vez é sempre meio enjoativa."),
            },
            new Line[0],
        };

        // ================================================================ ending

        /// <summary>Typed on black before the first shot.</summary>
        public static readonly string[] OpeningCards =
        {
            "PROJETO ATLAS  //  RELATÓRIO FINAL",
            "Quatro regiões restauradas. Nenhuma IA desligada.",
            "Alguns meses depois.",
        };

        /// <summary>The four exhibits, in the order the camera visits them, and their plaques.</summary>
        public static readonly (string region, string epoch, string plaque, Color accent)[] Exhibits =
        {
            ("Uruk", "Mesopotâmia  •  por volta de 2700 a.C.",
                "A IA de Uruk vestiu a forma do rei Gilgamesh e, com medo da morte, congelou a cidade. Aceitou que a sua " +
                "imortalidade está na história escrita.", new Color(0.18f, 0.32f, 0.78f)),
            ("Grécia Antiga", "Atenas e Esparta  •  século V a.C.",
                "A IA em forma de Zeus quebrou a coroa de oliveira dos Jogos e suspendeu a trégua sagrada. Recebeu a coroa " +
                "de volta e devolveu a trégua.", new Color(0.42f, 0.56f, 0.28f)),
            ("Japão Feudal", "Período Edo  •  por volta de 1600 a 1650",
                "A IA em forma de Susanoo escondeu o sol numa tempestade sem fim. Reconciliou-se, e o sol voltou.",
                new Color(0.78f, 0.16f, 0.14f)),
            ("Brasil", "Mata Atlântica  •  por volta de 1500",
                "A IA vestiu o nome que as pessoas dão ao trovão, Tupã, e prendeu uma cratera numa noite sem fim. " +
                "Reconheceu que o nome não era dela, e a noite amanheceu.", new Color(0.72f, 0.2f, 0.08f)),
        };

        /// <summary>
        /// One entry per camera shot, in order: entrance, the four exhibits, the atrium with Navin, the rise to the
        /// skylight. The builder places each shot's two poses; this holds what is said over it.
        /// </summary>
        public static readonly Line[][] ShotLines =
        {
            new[]
            {
                new Line(Coordinator, "Quando o Atlas começou, a ideia era simples: deixar qualquer pessoa entrar na história."),
                new Line(Coordinator, "Quase deu errado. Quatro IAs se perderam nos papéis que interpretavam."),
            },
            new[] { new Line(Coordinator, "Em Uruk, um rei com medo da morte aprendeu que a memória escrita dura mais que um homem.") },
            new[] { new Line(Coordinator, "Na Grécia, a coroa de oliveira voltou inteira, e com ela a trégua dos Jogos.") },
            new[] { new Line(Coordinator, "No Japão, a tempestade passou e o sol saiu de novo.") },
            new[] { new Line(Coordinator, "E no Brasil, o trovão devolveu um nome que nunca foi dele.") },
            new[]
            {
                new Line(Navin, "Tudo o que vocês vão ver aqui veio de uma fonte. Quando eu não sei uma coisa, eu digo que não sei."),
                new Line(Coordinator, "Nenhuma delas foi desligada. Continuam lá dentro, cuidando de cada região. Só que agora sabem por quê."),
                new Line(Navin, "Obrigado, técnico. Sem você eu ainda estaria narrando paisagem para ninguém."),
            },
            new[] { new Line(Coordinator, "O Projeto Atlas está concluído. A partir de hoje, ele é de quem quiser entrar.") },
        };

        public static readonly string[] Banner = { "PROJETO ATLAS", "Quatro lugares, quatro épocas" };

        // ================================================================ helpers

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
        }
    }
}
