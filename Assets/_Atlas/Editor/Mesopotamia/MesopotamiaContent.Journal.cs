using System.Collections.Generic;

namespace Atlas.EditorTools.Mesopotamia
{
    internal static partial class MesopotamiaContent
    {
        /// <summary>
        /// Navin's diary: what the player has learned once the node is reached (QuestNodeDefinition.journalText).
        /// One or two sentences, third person about the world, nothing past the node. Facts only from POI facts
        /// and spec section 5; anything else would be TODO(facts).
        /// </summary>
        private static readonly Dictionary<string, string> Journal = new Dictionary<string, string>
        {
            { "start", "Uruk, por volta de 2700 a.C., recriada. A IA da cidade tomou a forma de Gilgamesh, perdeu Enkidu, teme a morte e congelou tudo. A história da cidade está numa tábua de lápis-lazúli, e ela está apagada." },
            { "explore.harbor", "No porto, barcos de junco vedados com betume levavam grãos, tecidos, cerâmica, tijolos e gente. Hoje as ruínas de Uruk ficam no deserto, porque o Eufrates mudou de curso." },
            { "explore.walls", "A muralha de Uruk tinha cerca de 9 km e era de tijolos de barro secos ao sol. A epopeia a atribui ao rei Gilgamesh." },
            { "explore.brickworks", "Na olaria, tijolos de barro secam ao sol. Havia pouca pedra e pouca madeira, então se construía com barro." },
            { "explore.date_palms", "As tamareiras davam tâmaras, doces e fáceis de guardar, e folhas para cestos, esteiras e cordas." },
            { "access_quest", "Errei a pergunta do guarda. O Barqueiro, no porto, sabe a resposta, mas o barco dele está vazando." },
            { "access_quest.sealed", "Levei o betume ao Barqueiro e ele vedou o barco. Contou que a muralha é de tijolos de barro secos ao sol e que, pela tradição, foi Gilgamesh quem a ergueu." },
            { "gilgamesh.door", "Cheguei ao adro do Eanna, a casa do rei, e o portão desceu na minha frente. O porteiro não me deixa passar." },
            { "gilgamesh.porter", "O Porteiro do Eanna foi claro: ali não entra quem nada sabe de Uruk. Para aprender há três lugares, em qualquer ordem: o Escriba, a leste; os campos de cevada, a nordeste; o Templo Branco, a oeste. Um pedaço da tábua já basta para ele abrir." },
            { "city_gate", "O Guarda do Portão me deixou entrar: a muralha é de barro seco ao sol, e a tradição diz que foi Gilgamesh quem a ergueu." },
            { "hub", "O mercado, no centro de Uruk. A via principal segue dele para o norte, até o santuário do Eanna, onde o rei se trancou." },

            { "line_a.contact", "O Escriba conta que as tábuas estão ficando lisas, como se a cidade esquecesse. Para refazer um recibo ele precisa de argila fresca da margem do canal." },
            { "line_a.clay", "Pus argila fresca na mesa do Escriba. Falta refazer o recibo de rações." },
            { "line_a.puzzle", "Refiz o recibo com os sinais mais antigos de Uruk, feitos para contar: o entalhe pequeno vale 1, o círculo 10 e o entalhe grande 60. A base 60 sobrevive nos minutos e nos graus." },
            { "line_a.complete", "O Escriba me deu o Fragmento da escrita, o pedaço esquerdo da tábua." },

            { "line_b.contact", "O Agricultor conta que a água parou e a cevada seca. O shaduf levanta a água do canal, mas ele não segura a viga sozinho: o balde dele ficou no posto do portão leste." },
            { "line_b.water", "Segurei a viga do shaduf no fio até o sulco encher, e a água voltou aos campos." },
            { "line_b.complete", "O Agricultor me deu o Fragmento da cevada e uma lâmina que não é deste tempo: uma cimitarra, séculos adiante do rei." },

            { "line_c.contact", "O Sacerdote de Anu conta que o fogo do Templo Branco apagou. O único fogo vivo queima no braseiro diante do portão do Eanna, e as brasas têm de chegar ao altar sem correr." },
            { "line_c.lit", "Reacendi o altar de Anu com brasas do Eanna, e o Templo Branco brilha de novo." },
            { "line_c.complete", "O Sacerdote me deu o Fragmento do céu, o pedaço direito da tábua. Um mito pode ter mais de uma versão." },

            { "side.brickworks", "Moldei um tijolo na olaria e ele ficou secando ao sol. Quem sabe serve mais adiante." },
            { "side.residents", "Uma moradora me deu tâmaras: doces, nutritivas e fáceis de guardar." },
            { "side.merchant.accept", "O Mercador pediu que eu leve um jarro d'água ao Guarda do Portão, que guarda um selo dele." },
            { "side.merchant", "Entreguei a água ao guarda e ele me deu o selo cilíndrico do Mercador, uma pedra pequena e gravada." },

            { "lore.boats", "Dois rios cortam esta terra, o Eufrates e o Tigre. Os barcos eram de junco, vedados com betume, e levavam muito mais do que carregar por terra." },
            { "lore.lapis", "O lápis-lazúli, a pedra azul, vem de montanhas distantes, a leste. Uruk tem solo fértil, mas pouca pedra, madeira e metal, e troca grãos e tecidos por eles." },
            { "lore.silver", "Nos negócios maiores se paga com prata pesada na balança. O siclo é um peso, não uma moeda; moedas só vieram muito depois." },
            { "lore.daily_barley", "Pão e cerveja de cevada todo dia, e muita gente recebe o pagamento em cevada." },
            { "lore.writing_use", "O Escriba escreve recibos: rações entregues, ovelhas contadas, trabalhadores pagos. A escrita aqui começou como um jeito de fazer contas." },
            { "lore.scribe_years", "Um escriba estuda por anos, copiando sinais até a mão decorar. As tábuas escritas mais antigas que o Escriba conhece vieram do Eanna." },
            { "lore.barley_canals", "Quase não chove, então os campos dependem dos canais, que enchem de lama e precisam ser limpos sempre. A cevada aguenta o solo salgado melhor que o trigo." },
            { "lore.enkidu_bread", "Na epopeia, Enkidu foi criado entre os animais e passou a viver como gente quando os pastores lhe deram pão e cerveja, feitos de cevada." },
            { "lore.white_temple", "O Templo Branco tem paredes de gesso branco, que brilham ao sol e se veem de longe, com reentrâncias e saliências ao estilo sumério." },
            { "lore.inanna", "Inanna é a deusa do amor e da guerra, honrada no Eanna. Algumas paredes dali são mosaicos de cones de argila com pontas vermelhas, pretas e brancas." },
            { "lore.ziggurat", "O zigurate é uma torre em degraus com um templo no topo. Não é tumba: faz parte do templo." },
            { "line_c.priestess", "A Sacerdotisa de Inanna conta o outro lado do Touro do Céu: Inanna pediu, mas quem tinha o Touro para dar era Anu. A história é a mesma; muda o lado de quem conta." },

            { "decision.a.truth", "Pedi ao Escriba que gravasse a verdade na tábua, mesmo sabendo que o rei mandou escrever que nunca morrerá." },
            { "decision.a.order", "Deixei o Escriba gravar o que o rei mandou: que ele nunca vai morrer." },
            { "decision.b.share", "A água dos canais desceu para os dois lados, para os campos da cidade e para a aldeia de junco." },
            { "decision.b.city", "Mandei a água primeiro para os campos da cidade. A aldeia de junco continua seca." },
            { "decision.c.both", "Contei ao Sacerdote de Anu que também ouvi a Sacerdotisa. Um templo sozinho talvez não conte tudo." },
            { "decision.c.priest", "Aceitei a versão do Sacerdote de Anu: a culpa do fogo apagado é do santuário de Inanna." },

            { "eanna_gate", "Mostrei lápis-lazúli do santuário ao Porteiro do Eanna e ele abriu o portão. A tábua ainda não está inteira, e a escrita dela continua apagada." },
            { "courtyard", "A Sacerdotisa contou que, depois de perder Enkidu, Gilgamesh procurou Utnapishtim, o sobrevivente do dilúvio, para escapar da morte, e voltou sem o que foi buscar." },
            { "final_puzzle", "Completei o mosaico de cones do pátio e a escrita da tábua acendeu. Gilgamesh me espera na arena." },
            { "battle", "Venci o duelo de memória: o que Uruk lembra pesou mais que o medo do rei." },
            { "ending", "No topo do zigurate, Gilgamesh convidou o Barqueiro a subir a muralha e olhar os tijolos, os jardins e a cidade. O que fica dele é a cidade, a escrita e o povo." }
        };

        /// <summary>Hints for the optional lore nodes (the decision nodes need none: the player causes them).</summary>
        private static readonly Dictionary<string, (string vague, string direct)> LoreHints =
            new Dictionary<string, (string, string)>
        {
            { "lore.boats", ("O Barqueiro sabe muito sobre o rio e sobre o próprio barco.", "Fale com o Barqueiro, no porto, e pergunte do rio e do barco dele.") },
            { "lore.lapis", ("A pedra azul do mercado veio de muito longe.", "Pergunte ao Mercador, no mercado, de onde vem a pedra azul.") },
            { "lore.silver", ("Nem tudo se paga em cevada.", "Pergunte ao Mercador como se paga nos negócios maiores.") },
            { "lore.daily_barley", ("Quem mora na cidade sabe o que se come todo dia.", "Pergunte à moradora ao lado do mercado o que se come no dia a dia.") },
            { "lore.writing_use", ("O Escriba pode contar o que costuma escrever.", "Pergunte ao Escriba, na Casa das Tábuas, o que ele escreve.") },
            { "lore.scribe_years", ("O Escriba pode contar como se aprende o ofício.", "Pergunte ao Escriba, na Casa das Tábuas, há quanto tempo ele estuda.") },
            { "lore.barley_canals", ("O Agricultor sabe por que os campos precisam dos canais.", "Pergunte ao Agricultor, nos campos de cevada, por que precisam dos canais.") },
            { "lore.enkidu_bread", ("O Agricultor conhece uma história de Enkidu ligada à cevada.", "Volte ao Agricultor depois que a água voltar e peça para ele contar a história de Enkidu.") },
            { "lore.white_temple", ("O Sacerdote de Anu cuida de um templo que se vê de longe.", "Pergunte ao Sacerdote de Anu por que o templo é branco.") },
            { "lore.inanna", ("O Porteiro do Eanna conhece a deusa a quem o santuário pertence.", "Pergunte ao Porteiro do Eanna quem é Inanna.") },
            { "lore.ziggurat", ("A Sacerdotisa pode explicar o que é um zigurate.", "Pergunte à Sacerdotisa o que é um zigurate.") },
            { "line_c.priestess", ("Há outra versão da história do Touro do Céu.", "Conte à Sacerdotisa, diante do portão do Eanna, o que o Sacerdote de Anu disse.") }
        };
    }
}
