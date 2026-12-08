# Project Atlas

**Game Design Document (GDD)** · Computação Gráfica e Realidade Virtual · Profa. Andréia Formico · Unifor, 2026.2

## 1. Identificação

**Equipe**

- Luis Augusto Marques Costa (2410490)
- Paulo Shizuo Vasconcelos Tatibana (2410463)
- Raul Bordallo Faria (2417148)
- Theo Passos Mota Carneiro (2416515)

**Instituição e curso:** Unifor, Ciência da Computação.

**Objetivo do jogo:** educacional e de impacto cultural. O jogador aprende história e diversidade cultural explorando lugares e épocas recriados.

**Plataforma:** PC (Windows), teclado e mouse ou controle.

**Público-alvo:** a partir de 12 anos.

**Gênero:** exploração, puzzle, RPG educativo, serious game.

> Versão em Markdown do GDD, mantida junto do código. Ela espelha a cópia revisada do GDD no Google Docs ([GDD Project Atlas](https://docs.google.com/document/d/1ph1UuPa7QO3-75LDVzLpsmSEBiY9nmDD8UlOw-H2rHw/edit)); o documento original da equipe não foi alterado. Este texto foi atualizado em 2026-12-07 (título, intro, final, progresso salvo, trilha sonora, duelo e portões opcionais); a versão com as capturas de tela do jogo é entregue em DOCX/PDF, fora do repositório. Toda mudança feita numa das duas versões deve ser repetida na outra. Os detalhes de cada fase (mapa, árvore, roteiro, itens, duelo) estão em [MESOPOTAMIA.md](MESOPOTAMIA.md), [JAPAN.md](JAPAN.md), [GREECE.md](GREECE.md) e [BRAZIL.md](BRAZIL.md).

## 2. Descrição geral

Project Atlas é um jogo 3D em terceira pessoa em que o jogador controla um técnico de um projeto de imersão digital. Esse projeto recria lugares e épocas da história, e cada região é administrada por uma IA que assume a forma de uma figura daquela cultura. Algumas dessas IAs entraram em pane e passaram a distorcer o próprio mundo, e o objetivo do jogador é visitar cada região, entender a cultura local e resolver o problema que a IA criou. São quatro regiões: Uruk, na Mesopotâmia da época do rei Gilgamesh (por volta de 2800 a 2500 a.C.); a Grécia clássica de Atenas e Esparta (século V a.C.); o Japão feudal do começo do período Edo (por volta de 1600 a 1650); e o litoral do Brasil por volta de 1500, numa aldeia inspirada nos povos de língua tupi da costa.

O jogador é acompanhado por Navin, um guia digital que narra os lugares que ele visita e responde perguntas sobre a fase. Em cada região ele explora livremente, conversa com moradores, resolve puzzles baseados em fatos reais, toma decisões e, no fim, enfrenta a IA da região num duelo por turnos em que conhecimento vale mais do que força. O estilo visual é low poly com cores chapadas, e o tom é leve e curioso, sem violência gráfica.

## 3. Fluxo de telas

O jogo abre numa **tela de título** sobre o planeta, com as opções Continuar, Novo jogo (pede confirmação se já existe progresso), Epílogo (liberado depois do final), Créditos, Música (volume) e Sair. Ela também volta com Esc a partir do planeta.

Num jogo novo, o técnico passa primeiro pela **intro no Núcleo de Imersão**, uma cutscene sem controle do jogador. A câmera é o olhar do técnico acordando na cadeira de imersão; a coordenadora do projeto, a Dra. Helena Prado, surge num holograma e explica quem ele é, o que é o Atlas, o que deu errado nas quatro regiões e o prazo para a abertura do museu; o Navin se materializa no console e diz as primeiras falas; por fim, a câmera mergulha no globo do Núcleo. Segurar Esc (ou Start) pula a cena, e a intro só toca uma vez.

Em seguida vem o **menu de seleção de regiões**: um planeta girando no espaço, com estrelas cadentes. O jogador gira a câmera arrastando o mouse, dá zoom com a roda e troca de região com A e D. Ao clicar numa região, o planeta desacelera, a câmera voa até ela e um painel mostra o nome, o lugar e a época, a descrição e os botões Entrar e Voltar. Uma região já concluída aparece como restaurada e não pode ser jogada de novo.

Cada fase começa com a animação do técnico se levantando e o Navin apresentando o lugar. Dentro da fase, Esc abre o **menu de pausa**, um holograma que sai do bracelete do personagem, com as opções Continuar, Quests, Itens, Navegador (chat com o Navin), Diário e Sair do nível, que volta ao planeta depois de uma confirmação. Não há tela de Game Over separada: quem perde o duelo volta para a área antes da arena e tenta de novo, sem perder nada. Quem vence atravessa um portal que leva de volta ao planeta, e a região fica marcada como restaurada.

O progresso é salvo entre sessões. Quando as quatro regiões estão restauradas, o planeta anuncia e carrega o **final**: cartões em preto ("Quatro regiões restauradas. Nenhuma IA desligada."), um passeio de câmera pelo museu, com uma ala por região (o chefe, a relíquia e a placa) e um átrio com o globo, o Navin e uma turma de escola, e depois o título e os créditos. Ao fim, o jogo volta para a tela de título.

![Figura 4. Fluxo de telas.](../img/fluxo-telas.png)

## 4. Diagramas de fluxo da game home

Todas as fases seguem o mesmo molde. O jogador chega, recebe o objetivo do Navin e pode explorar livremente. Perto da chegada há um portão de entrada que pergunta sobre um fato visto na exploração; ele é **opcional** e não tranca nada: quem acerta ganha o respeito de quem perguntou, e quem não sabe pode fazer uma quest curta que ensina a resposta. A primeira missão é descobrir o que está acontecendo, conversando com os moradores. Depois vem um ponto central, de onde saem três linhas de missão que podem ser feitas em qualquer ordem. Cada linha tem contato com um NPC, uma rota (a coisa que falta está em outro lugar do mapa), um puzzle e uma decisão, e termina com um dos três fragmentos da fase.

O portão final abre com **um** fragmento, para que o jogador nunca fique preso por causa de uma linha difícil. Na Mesopotâmia isso basta para chegar ao duelo; no Japão e na Grécia, o puzzle final (e portanto o duelo) pede os três, porque o próprio mito precisa deles. Cada fragmento vira um "Lembrar" no duelo, e as decisões mudam a força desses golpes e algumas falas, mas nunca o final.

![Figura 6. Molde das fases.](../img/padrao-fases.png)

Na Mesopotâmia, a IA em forma de Gilgamesh congelou Uruk e o jogador recupera os pedaços da tábua de lápis-lazúli nas linhas da escrita, da cevada e do céu. No Japão, a tempestade de Susanoo esconde o sol e o jogador reúne o espelho, a joia e o ramo de sakaki do mito da caverna de Amaterasu. Na Grécia, Zeus quebrou a coroa de oliveira dos Jogos Olímpicos e suspendeu a trégua sagrada, e o jogador busca um ramo em Atenas, um em Esparta e um no que as duas cidades têm em comum. No Brasil, a IA que vestiu o nome do trovão, Tupã, prendeu uma cratera numa noite sem fim, e o jogador reúne o que o ritual do Pajé pede: a igaçaba de cauim, a cabaça de água da nascente e o maracá. É a única fase sem portões: a cratera fica aberta desde o começo, e as linhas dão vantagem no duelo em vez de permissão para entrar. O roteiro resumido de cada fase está no Anexo A.

![Figura 7. Árvore da Mesopotâmia.](../img/mesopotamia-arvore.png)

![Figura 8. Árvore do Japão.](../img/japao-arvore.png)

![Figura 9. Árvore da Grécia.](../img/grecia-arvore.png)

![Figura 10. Árvore do Brasil.](../img/brasil-arvore.png)

## 5. Mecânicas e gameplay

O jogador interage com o mundo por eventos: entrar numa área dispara a narração do Navin e avança a missão, apertar a tecla de interação abre um diálogo, e escolhas de diálogo e puzzles resolvidos alcançam os próximos nós da árvore da fase.

### 5.1 Mecânicas principais

- **Interação com o ambiente:** exploração livre em terceira pessoa, pontos de interesse que disparam a narração do Navin, diálogos com escolhas, objetos de missão recolhidos no mapa, minijogos ligados à cultura e um duelo por turnos. Os minijogos de cada fase: em Uruk, refazer um recibo de rações em base 60 (sinais de 1, 10 e 60), equilibrar a viga do shaduf e montar o mosaico de cones; no Japão, forjar a katana na ordem certa, manter acesa no vento a chama da lanterna do porto, a purificação no chōzuya e a cena do sakaki na rocha sagrada; na Grécia, contar os óstracos de um ostracismo, manter a falange em linha, devolver a cada deus o seu símbolo e erguer a coluna caída; no Brasil, fazer a farinha de mandioca na ordem certa, subir o rio de canoa e pintar a peça com urucum e jenipapo.
- **Objetivos do jogador:** recuperar os três fragmentos de cada fase, entendendo a cultura local para resolver o problema causado pela IA da região, e devolver a região ao normal.
- **Desafios e dificuldades:** perguntas sobre fatos vistos na exploração, rotas em que o jogador precisa descobrir onde está o que falta, minijogos que usam o que foi visto, decisões com consequência no duelo e um chefe cujas ações exigem respostas sobre a fase. Ninguém fica preso: nenhuma conversa tranca o caminho, quem não sabe algo recebe uma quest ou uma dica que ensina, e a trilha da missão (tecla V) mostra o caminho até o próximo objetivo.
- **Sistema de progresso:** fases escolhidas livremente no planeta; dentro de cada fase, nós da árvore alcançados, três fragmentos, uma arma da época ganha numa das linhas e consumíveis das side quests; o rastreador de quests mostra o próximo objetivo e o diário guarda o que foi aprendido. As regiões concluídas ficam salvas entre sessões; quem sai no meio de uma região recomeça aquela região.

### 5.2 Controles e interface

- **Esquema de controle:** WASD movimenta, Shift corre, mouse gira a câmera, Page Up e Page Down dão zoom, E conversa com NPCs e usa objetos, teclas 1 a 4 escolhem respostas, V mostra a trilha até o objetivo, Esc abre a pausa ou fecha o diálogo. Também funciona com controle (analógico, botão Oeste para falar, D-pad para cima para a trilha, Start para pausar).
- **HUD:** rastreador da missão atual no canto superior direito, com a distância até o objetivo; faixa dos fragmentos no centro do topo, que só aparece depois do primeiro fragmento; itens de missão carregados no canto inferior direito; aviso de "Aperte E / X para conversar" perto de NPCs e objetos; avisos de nova missão; balões de fala do Navin e dos NPCs; e o menu de pausa em holograma. Não há barra de vida na exploração; barras só aparecem no duelo.

### 5.3 Duelo por turnos

O duelo é o mesmo sistema nas quatro fases. A barra do chefe mede o traço em que a IA ficou presa (Medo de Gilgamesh, Fúria de Susanoo, Ira de Zeus, Trovão de Tupã) e a do jogador mede a sua resistência (Determinação, Serenidade ou Coragem). A cada turno o jogador escolhe entre **Atacar** (a arma da época, que quase não abala o chefe), **Lembrar** (gasta um fragmento e tira muito da barra; a decisão tomada na linha muda a força do golpe) e **Itens** (os consumíveis das side quests). Quando o chefe fraqueja, ele testa o jogador com perguntas sobre a fase. Os golpes do chefe têm nome e efeito próprio (a Muralha Eterna de Gilgamesh, a Tempestade sem fim de Susanoo, a Investida de Zeus, o Trovão sem nuvem de Tupã). Na vitória, a arma do técnico se desfaz em luz e ele faz uma saudação; na derrota, ele cai e volta para antes da arena.

## 6. Narrativa e experiência do jogador

- **História principal:** o técnico é chamado para consertar regiões de um mundo digital cujas IAs se corromperam ao assumir a forma de figuras da história e dos mitos, antes da abertura do museu do projeto. Cada fase é uma história curta e fechada, sempre resolvida pelo conhecimento sobre aquela cultura: Gilgamesh aceita que sua imortalidade está na história escrita, Susanoo se reconcilia e entrega a espada Kusanagi, Zeus recebe a coroa de oliveira e devolve a trégua, Tupã reconhece que o nome do trovão não era dele e a noite da cratera amanhece. Nenhuma IA é desligada: no final, as quatro aparecem no museu.
- **Missões e objetivos secundários:** side quests curtas com moradores (moldar um tijolo em Uruk, a casa de chá no Japão, o teatro em Atenas, o escambo do pau-brasil no Brasil) que dão consumíveis opcionais para o duelo, e a exploração opcional antes do portão de entrada.
- **Personagens principais e motivações:** o técnico quer restaurar as regiões; a Dra. Helena Prado coordena o projeto e o chama de volta; Navin quer ensinar e guiar; cada chefe é uma IA presa a um traço do personagem que imita (o medo da morte de Gilgamesh, a impulsividade de Susanoo, a ira de Zeus, o trovão sem fim de Tupã).
- **Tom e atmosfera:** lúdico e educativo, com mistério leve. Os mitos são contados como mitos, a história é apresentada com as datas aproximadas e as simplificações do mapa são avisadas pelo próprio Navin. O jogo lembra o que o jogador fez: as falas dos NPCs mudam conforme a missão, os itens carregados e as decisões tomadas, e cada decisão é comentada pelo menos uma vez.

## 7. Animação e personagens

### 7.1 Personagens e suas funções

- **Protagonista:** o técnico, com uma roupa por região (mesopotâmica, grega, japonesa e brasileira) sobre o mesmo corpo e o mesmo esqueleto.
- **Navin:** guia que segue o jogador, olha na mesma direção que ele e fala por balões de fala.
- **Dra. Helena Prado:** coordenadora do projeto, que aparece em holograma na intro e narra o final.
- **NPCs:** moradores de cada cultura com diálogos (em Uruk, Escriba, Agricultor, Sacerdote de Anu, Sacerdotisa de Inanna, Guarda do Portão, Porteiro do Eanna, Barqueiro e Mercador; no Japão, Ferreiro, Miko, Monge, Pescador e o náufrago holandês; na Grécia, Oleiro, Jovem Espartana, Sacerdotisa de Atena e Marinheiro; no Brasil, Agricultora, Pescador, Artesã e Pajé) e moradores ambientais animados. Em Uruk, só quem tem diálogo usa roupa colorida, para o jogador saber com quem pode falar.
- **Chefes:** Gilgamesh, Susanoo, Zeus e Tupã, um por fase, sobre o mesmo esqueleto.
- **Ambiente e efeitos:** fogo de braseiros, fumaça de telhados, areia ao vento, pássaros, rio animado por shader, tempestade com raios na ilha de Susanoo, noite com vaga-lumes e relâmpagos na cratera do Brasil.
- **Interação:** NPCs viram para o jogador ao conversar, a câmera enquadra o diálogo, e entrar num ponto de interesse faz o Navin narrar o lugar.

### 7.2 Animação dos personagens

- **Técnicas utilizadas:** keyframes gerados por scripts Python no Blender (Idle, Walk, Run e Sprint do protagonista); clipes de duelo feitos pelo animador da equipe e transferidos osso a osso para as quatro roupas por script (retarget no espaço do mundo); clipe de abertura vindo do Mixamo (baseado em captura de movimento); e animação procedural em C# (pose do braço na pausa, objetos flutuando, luzes tremendo, raios, câmeras das cutscenes).
- **Idle:** sim, com respiração e troca de peso.
- **Walking / Running:** sim, Walk, Run e Sprint numa blend tree 1D pela velocidade.
- **Jumping:** não há pulo.
- **Ataques / interação com objetos:** interação por diálogo e o gesto de levantar o bracelete na pausa. No duelo, o protagonista tem guarda, ataque com a arma de cada região (cimitarra, katana, lança e escudo, arco e flecha, com a arma presa à mão quadro a quadro), reação a dano, "Lembrar" (levanta o bracelete), derrota e vitória (a arma se dissolve em partículas antes da saudação). Os chefes têm Idle, Attack, Cast, Hit, Stagger e Defeat.
- **Expressões faciais:** não usadas (estilo low poly).
- **Transformações geométricas:** translação (movimento, portões da arena que sobem), rotação (planeta do menu, NPCs e Navin virando para o jogador) e escala (balões de fala surgindo, objetos que se materializam nas cutscenes).
- **Interpolação:** linear (Lerp), esférica com quatérnios (Slerp), SmoothStep e SmoothDamp para suavizar câmera e interface, e curvas de animação.
- **Sprites pixelizados:** não usados.

### 7.3 Controle da física e feedback visual

- **Feedback pela animação:** a região volta a viver quando a fase é resolvida (canais correndo e fumaça voltando em Uruk, tempestade passando no Japão, raios parando na Grécia, a noite da cratera amanhecendo no Brasil); NPCs viram para o jogador; o Navin mostra que está pensando antes de responder. No duelo, cada golpe é uma pequena cena em quatro tempos (carga, soltura, viagem e impacto), com shaders próprios de energia, partículas, distorção e marcas no chão, e o mundo escurece durante o golpe para os efeitos brilharem.
- **IK e dinâmica:** IK de duas articulações nas pernas no gerador de poses do Blender; no Unity, a pose do braço na pausa é aplicada direto nos ossos (cinemática direta). Não há simulação dinâmica de personagens.
- **Colisão:** CharacterController (cápsula) no jogador; colisores de cápsula, caixa e malha nos cenários; caixas invisíveis como gatilhos de pontos de interesse e da arena; colisões invisíveis em rampas e margens de rio; SphereCast para a câmera e o Navin não atravessarem paredes; um NavMesh por fase para a trilha da missão.

## 8. Inteligência artificial e interação

- **Comportamento dos NPCs:** diálogos em árvore com escolhas, escritos pela equipe a partir de fatos conferidos; o NPC vira para o jogador e a câmera enquadra a conversa. A fala de entrada é escolhida pelo estado do jogo (missão atual, itens carregados, decisões e o que já foi dito). Quem não tem nada para o jogador decidir fala sozinho, num balão, quando ele se aproxima; ao fim de cada conversa o NPC se despede.
- **Reação ao jogador:** os NPCs reagem às escolhas de diálogo, aos itens que o jogador traz e, nas linhas de missão, às decisões do jogador; alguns comentam eventos da missão sem que o jogador pergunte; o Navin segue o jogador desviando de obstáculos e reage aos lugares visitados.
- **IA generativa:** sim, para texto. O Navin usa o Gemini para narrar cada lugar só com os fatos cadastrados e para responder perguntas no chat da pausa, com um contexto que cresce conforme o jogador avança. Os botões rápidos ("O que faço agora?", "O que está faltando?", "O que já aprendi?") respondem a partir do progresso real da fase. Sem internet ou sem chave, ele usa respostas fixas. Imagens e áudio não são gerados por IA.

## 9. Arte e sons

- **Estilo artístico:** 3D low poly com cores chapadas, com referência em Breath of the Wild; modelos próprios no Blender e pacotes gratuitos de licença aberta.
- **Paleta e identidade visual:** cada região tem a sua: tons de barro, palha e azul lápis-lazúli em Uruk; vermelho dos torii, rosa das cerejeiras e branco do castelo no Japão; mármore branco, verde-oliva e azul do Egeu na Grécia; vermelho de urucum, preto de jenipapo e o verde da Mata Atlântica no Brasil. A interface usa o holograma ciano do bracelete, e o duelo usa painéis em tom de pergaminho.
- **Sons e trilha sonora:** a trilha está implementada. Um tocador de música único passa de cena em cena e escolhe a faixa pelo momento: duelo, depois zona do mapa, depois exploração, com crossfade entre faixas e volume reduzido na pausa; o volume é ajustado na tela de título. Há faixas para o Japão (várias, por zona), a Grécia e a Mesopotâmia; o Brasil, a intro e o final ainda estão sem música, e os efeitos sonoros de interação e feedback ainda não foram feitos.

## 10. Tecnologias e ferramentas utilizadas

- **Motor gráfico:** Unity 6 (6000.3.2f1) com URP.
- **Linguagens:** C# no jogo e Python nos scripts de geração do Blender.
- **Modelagem e animação:** Blender 4.2.
- **IA:** API do Gemini para o Navin.
- **Outras:** Input System, TextMeshPro, uGUI, AI Navigation (NavMesh), Unity Test Framework, Git e GitHub, Trello.
- **Sistemas de som:** áudio nativo do Unity (AudioSource), com um tocador de música próprio e uma biblioteca de faixas por cena e por zona; as faixas são carregadas em streaming.

## 11. Considerações finais

O molde comum das fases facilita adicionar regiões: o Brasil entrou seguindo a mesma estrutura, só que sem portões, e outras culturas podem ser incluídas sem mudar os sistemas. Desde a versão anterior deste documento entraram a tela de título, a intro e o final, o progresso salvo entre sessões, a trilha sonora e o duelo por turnos completo nas quatro fases. Entre as próximas melhorias estão os efeitos sonoros, a música do Brasil, da intro e do final, salvar o progresso no meio de uma região, modelos definitivos para os personagens que ainda usam um modelo provisório e testes de desempenho numa build. Como os fatos de cada fase vêm de fontes listadas e o Navin só responde com o que foi cadastrado, o jogo pode ser usado em aulas de história e em pesquisas sobre o uso de modelos de linguagem com respostas presas a fontes, por exemplo medindo o que o jogador aprendeu pelas perguntas do duelo.

## Anexo A: Roteiros das fases

Resumo de uma página por fase. O roteiro nó por nó, os itens, as decisões e o duelo de cada fase estão nos documentos de design (Docs/design). Os quatro roteiros estão implementados no jogo.

### A.1 Mesopotâmia: A Tábua de Lápis-Lazúli

**Premissa:** Uruk, por volta de 2700 a.C. A IA em forma de Gilgamesh, de luto por Enkidu e com medo da morte, congelou a cidade para que nada mude. Os três fragmentos são pedaços da tábua de lápis-lazúli onde a história da cidade está escrita.

**Entrada:** o portão da cidade fica aberto desde o começo; o Guarda do Portão pergunta, por orgulho, de que é feita a muralha e quem a ergueu, e quem não sabe pode ajudar o Barqueiro. A primeira missão leva o jogador até a casa do rei: no pátio, o Portão do Eanna se fecha e o Porteiro avisa que ninguém entra sem conhecer Uruk. O Mercado é o ponto central.

**Linhas:** Escrita (Escriba): trazer argila fresca do canal, refazer um recibo de rações em base 60 e decidir entre copiar a verdade ou a ordem do rei. Cevada (Agricultor): buscar o balde de junco, equilibrar a viga do shaduf até o sulco encher, decidir se divide a água com a aldeia de junco e ganhar a cimitarra. Céu (Sacerdote de Anu): levar brasas do braseiro diante do Eanna, reacender o Templo Branco e decidir se ouve também a Sacerdotisa de Inanna.

**Final:** o Portão do Eanna abre com um fragmento; no pátio a Sacerdotisa conta o resto da epopeia, vem o mosaico de cones e o duelo de memória contra Gilgamesh, cuja barra é o Medo. Depois da vitória, Gilgamesh e o Barqueiro esperam o jogador no topo do zigurate, onde fica o portal de saída, e a cidade volta a viver.

### A.2 Japão Feudal: O Sol Escondido

**Premissa:** começo do período Edo, por volta de 1600 a 1650. A IA em forma de Susanoo repete o mito: uma tempestade sem fim esconde o sol. Os três fragmentos são o espelho, a joia magatama e o ramo de sakaki, os objetos que, no mito, trouxeram Amaterasu de volta.

**Entrada:** a estátua de Jizō do cruzamento pergunta sobre as cerejeiras (opcional); quem não sabe ajuda o Viajante. A primeira missão é perguntar a qualquer morador o que está acontecendo no vale. A barraca de chá do cruzamento é o ponto central.

**Linhas:** Aço (Ferreiro): buscar carvão de pinho, forjar a lâmina na ordem certa, decidir entre calma e pressa e ganhar a katana. Mar e arroz (Pescador): buscar o óleo, manter acesa no vento a chama da lanterna do porto e decidir se acolhe um náufrago holandês. Fé (Miko): fazer a purificação no chōzuya e decidir se conta que ouviu também o Monge do templo budista.

**Final:** o Torii do Mar abre a ponte até a ilha com um dos objetos; diante da rocha sagrada, com os três, o jogador monta o ramo de sakaki com a joia e o espelho e enfrenta Susanoo num duelo de serenidade, cuja barra é a Fúria. O sol volta e Susanoo entrega a espada Kusanagi.

### A.3 Grécia Antiga: A Coroa de Oliveira

**Premissa:** século V a.C., Atenas e Esparta. A IA em forma de Zeus, cansada das brigas entre as cidades, quebrou a coroa de oliveira dos Jogos Olímpicos e suspendeu a trégua sagrada. Os três fragmentos são os ramos da coroa.

**Entrada:** a herma do cruzamento pergunta qual deusa deu a oliveira a Atenas (opcional); quem não sabe ajuda o Viajante. A primeira missão é perguntar a qualquer morador o que está acontecendo nas estradas. O próprio cruzamento é o ponto central.

**Linhas:** Voto (Oleiro, Atenas): contar os óstracos de uma votação e decidir entre votar por conta própria ou seguir o Oleiro. Treino (Jovem Espartana): pegar a lança e o escudo no suporte de armas, montar a falange, decidir se ajuda quem caiu na corrida e ganhar a lança e o escudo. Deuses de todos (Sacerdotisa de Atena): trazer a cesta de símbolos, devolver a cada deus o seu símbolo e decidir se ouve também o lado de Poseidon.

**Final:** um ramo abre a escadaria da montanha; no templo em ruínas, com os três ramos, o jogador ergue a coluna caída e enfrenta Zeus num duelo de coragem, cuja barra é a Ira. Zeus recebe a coroa e a trégua volta.

### A.4 Brasil: A Noite que não Acaba

**Premissa:** litoral da Mata Atlântica, por volta de 1500. A aldeia é inspirada nos povos de língua tupi da costa, como os tupinambás, sem representar um povo específico. A IA tomou uma cratera a sudeste e vestiu o nome que as pessoas dão ao trovão, Tupã: lá é sempre noite, o remanso da lagoa parou, a fogueira da praça não pega e o cauim azedou. Os três fragmentos são os objetos que o ritual do Pajé pede.

**Entrada:** não há portão. A primeira quest acontece dentro da aldeia: perguntar a qualquer morador o que está acontecendo e ouvir do Pajé o que o ritual pede. A praça da aldeia é o ponto central.

**Linhas:** Terra (Agricultora): decidir entre voltar à roça velha ou abrir roça nova na mata, fazer a farinha de mandioca na ordem certa no tipiti e ganhar a igaçaba de cauim. Água (Pescador): subir o rio de canoa, encher a cabaça na nascente, decidir se poupa o remanso e ganhar o arco e flecha. Fogo (Artesã e Pajé): pintar a peça com urucum e jenipapo e decidir se o Pajé canta sozinho ou com a aldeia, ganhando o maracá.

**Final:** a cratera fica aberta desde o começo, e a missão de enfrentar Tupã aparece quando as três linhas fecham; cada objeto vale uma vantagem no duelo, cuja barra é o Trovão. Tupã reconhece que o nome não era dele, a noite da cratera amanhece e o Navin lembra que os povos indígenas não ficaram no passado.

## Referências

- Gilgamesh. Wikipedia. https://en.wikipedia.org/wiki/Gilgamesh
- World History Encyclopedia: Gilgamesh. https://www.worldhistory.org/Gilgamesh/
- Amaterasu. Wikipedia. https://en.wikipedia.org/wiki/Amaterasu
- Susanoo-no-Mikoto. Wikipedia. https://en.wikipedia.org/wiki/Susanoo-no-Mikoto
- Kusanagi no Tsurugi. Wikipedia. https://en.wikipedia.org/wiki/Kusanagi_no_Tsurugi
- Herma. Wikipedia. https://en.wikipedia.org/wiki/Herma
- Olympic truce. Wikipedia. https://en.wikipedia.org/wiki/Olympic_truce
- Kotinos. Wikipedia. https://en.wikipedia.org/wiki/Kotinos
- Fontes do Japão feudal: Docs/JAPAN.md e Docs/JAPAN_FACTCHECK.md.
- Fontes da Grécia: Docs/GREECE_FACTCHECK.md.
- Tupã (mythology). Wikipedia. https://en.wikipedia.org/wiki/Tup%C3%A3_(mythology)
- Cauim. Wikipedia. https://en.wikipedia.org/wiki/Cauim
- IBGE. Censo 2022: Brasil tem 391 etnias e 295 línguas indígenas. https://agenciadenoticias.ibge.gov.br/en/agencia-news/2184-news-agency/news/44866-2022-census-brazil-has-391-indigenous-ethnicities-and-295-indigenous-languages
- Fontes do Brasil: Docs/BRAZIL.md e Docs/BRAZIL_NARRATIVE_SPEC.md.
