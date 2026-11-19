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

> Versão em Markdown do GDD, mantida junto do código. Ela espelha a cópia revisada do GDD no Google Docs ([GDD Project Atlas, revisão de 2026-11-19](https://docs.google.com/document/d/1ph1UuPa7QO3-75LDVzLpsmSEBiY9nmDD8UlOw-H2rHw/edit)); o documento original da equipe não foi alterado. Toda mudança feita numa das duas versões deve ser repetida na outra. Os detalhes de cada fase (mapa, árvore, roteiro, itens, duelo) estão em [MESOPOTAMIA.md](MESOPOTAMIA.md), [JAPAN.md](JAPAN.md) e [GREECE.md](GREECE.md).

## 2. Descrição geral

Project Atlas é um jogo 3D em terceira pessoa em que o jogador controla um técnico de um projeto de imersão digital. Esse projeto recria lugares e épocas da história, e cada região é administrada por uma IA que assume a forma de uma figura daquela cultura. Algumas dessas IAs entraram em pane e passaram a distorcer o próprio mundo, e o objetivo do jogador é visitar cada região, entender a cultura local e resolver o problema que a IA criou. São quatro regiões: Uruk, na Mesopotâmia da época do rei Gilgamesh (por volta de 2800 a 2500 a.C.); a Grécia clássica de Atenas e Esparta (século V a.C.); o Japão feudal do começo do período Edo (por volta de 1600 a 1650); e o Brasil de um povo indígena, ainda em definição.

O jogador é acompanhado por Navin, um guia digital que narra os lugares que ele visita e responde perguntas sobre a fase. Em cada região ele explora livremente, conversa com moradores, resolve puzzles baseados em fatos reais, toma decisões e, no fim, enfrenta a IA da região num duelo por turnos em que conhecimento vale mais do que força. O estilo visual é low poly com cores chapadas, e o tom é leve e curioso, sem violência gráfica.

## 3. Fluxo de telas

O jogo abre com a animação do técnico se levantando e um NPC especial que explica o contexto. Em seguida vem o menu de seleção de regiões: um planeta girando no espaço, com estrelas cadentes. O jogador gira a câmera arrastando o mouse e dá zoom com a roda. Ao clicar numa região, o planeta desacelera, a câmera voa até ela e um painel mostra o nome, a descrição e o botão para entrar na fase.

Dentro da fase, Esc abre o menu de pausa, um holograma que sai do bracelete do personagem, com as opções Continuar, Quests, Navegador (chat com o Navin) e Sair do nível, que volta ao planeta depois de uma confirmação. Não há tela de Game Over separada: quem perde o duelo volta para a área antes da arena e tenta de novo. Quem vence atravessa um portal que leva de volta ao planeta. Uma tela de título dedicada ainda está em definição pela equipe.

![Fluxo de telas](../img/fluxo-telas.png)

```mermaid
flowchart LR
  A(["Abertura<br/>técnico se levanta, NPC explica"]) --> P["Planeta<br/>seleção de regiões"]
  P -->|entrar| F["Fase"]
  F -->|Esc| M{"Pausa<br/>holograma do bracelete"}
  M -->|Continuar| F
  M -->|Quests / Navegador| M
  M -->|Sair do nível| P
  F --> D[["Duelo"]]
  D -->|derrota| F
  D -->|vitória: portal| P
```

## 4. Diagramas de fluxo da game home

Todas as fases seguem o mesmo molde. O jogador chega, recebe o objetivo do Navin e pode explorar livremente antes de passar por um portão de entrada que pergunta sobre um fato visto na exploração; quem não sabe faz uma quest curta que ensina a resposta. Depois do portão vem um ponto central, de onde saem três linhas de missão que podem ser feitas em qualquer ordem. Cada linha tem contato com um NPC, investigação, puzzle e uma decisão, e termina com um dos três fragmentos da fase. Com os três fragmentos, o portão final se abre para a área do chefe, onde há um último puzzle e o duelo. As decisões mudam a força dos fragmentos no duelo e algumas falas, mas nunca o final.

![Molde das fases](../img/padrao-fases.png)

Na Mesopotâmia, a IA em forma de Gilgamesh congelou Uruk e o jogador recupera os pedaços da tábua de lápis-lazúli nas linhas da escrita, da cevada e do céu. No Japão, a tempestade de Susanoo esconde o sol e o jogador reúne o espelho, a joia e o ramo de sakaki do mito da caverna de Amaterasu. Na Grécia, Zeus quebrou a coroa de oliveira dos Jogos Olímpicos e suspendeu a trégua sagrada, e o jogador busca um ramo em Atenas, um em Esparta e um no que as duas cidades têm em comum. O roteiro resumido de cada fase está no Anexo A.

| Mesopotâmia | Japão Feudal | Grécia Antiga |
|---|---|---|
| ![Árvore da Mesopotâmia](../img/mesopotamia-arvore.png) | ![Árvore do Japão](../img/japao-arvore.png) | ![Árvore da Grécia](../img/grecia-arvore.png) |

## 5. Mecânicas e gameplay

O jogador interage com o mundo por eventos: entrar numa área dispara a narração do Navin e avança a missão, apertar a tecla de interação abre um diálogo, e escolhas de diálogo e puzzles resolvidos alcançam os próximos nós da árvore da fase.

### 5.1 Mecânicas principais

- **Interação com o ambiente:** exploração livre em terceira pessoa, pontos de interesse que disparam a narração do Navin, diálogos com escolhas, puzzles ligados à cultura (contar em base 60, forjar uma katana na ordem certa, contar votos num ostracismo) e um duelo por turnos.
- **Objetivos do jogador:** recuperar os três fragmentos de cada fase, entendendo a cultura local para resolver o problema causado pela IA da região, e devolver a região ao normal.
- **Desafios e dificuldades:** portões que exigem um fato aprendido, puzzles que usam o que foi visto na exploração, decisões com consequência no duelo e um chefe cujas ações exigem respostas sobre a fase. Ninguém fica preso: quem não sabe algo recebe uma quest ou uma dica que ensina.
- **Sistema de progresso:** fases escolhidas livremente no planeta; dentro de cada fase, nós da árvore alcançados, três fragmentos e uma arma da época ganha numa das linhas; rastreador de quests mostra o próximo objetivo.

### 5.2 Controles e interface

- **Esquema de controle:** WASD movimenta, Shift corre, mouse gira a câmera, Page Up e Page Down dão zoom, E conversa com NPCs, teclas 1 a 4 escolhem respostas, Esc abre a pausa ou fecha o diálogo. Também funciona com controle (analógico, botão Oeste para falar, Start para pausar).
- **HUD:** rastreador da quest atual no canto superior direito, aviso de "conversar" perto de NPCs, balões de fala do Navin e dos NPCs, e o menu de pausa em holograma. Não há barra de vida na exploração; barras só aparecem no duelo.

## 6. Narrativa e experiência do jogador

- **História principal:** o técnico é chamado para consertar regiões de um mundo digital cujas IAs se corromperam ao assumir a forma de figuras da história e dos mitos. Cada fase é uma história curta e fechada, sempre resolvida pelo conhecimento sobre aquela cultura: Gilgamesh aceita que sua imortalidade está na história escrita, Susanoo se reconcilia e entrega a espada Kusanagi, Zeus recebe a coroa de oliveira e devolve a trégua.
- **Missões e objetivos secundários:** side quests curtas com moradores (moldar um tijolo em Uruk, a casa de chá no Japão, o teatro em Atenas) que dão consumíveis opcionais para o duelo, e a exploração opcional antes do portão de entrada.
- **Personagens principais e motivações:** o técnico quer restaurar as regiões; Navin quer ensinar e guiar; cada chefe é uma IA presa a um traço do personagem que imita (o medo da morte de Gilgamesh, a impulsividade de Susanoo, a ira de Zeus).
- **Tom e atmosfera:** lúdico e educativo, com mistério leve. Os mitos são contados como mitos, a história é apresentada com as datas aproximadas e as simplificações do mapa são avisadas pelo próprio Navin.

## 7. Animação e personagens

### 7.1 Personagens e suas funções

- **Protagonista:** o técnico, com uma roupa por região (mesopotâmica, grega e japonesa) sobre o mesmo corpo e o mesmo esqueleto.
- **Navin:** guia que segue o jogador, olha na mesma direção que ele e fala por balões de fala.
- **NPCs:** moradores de cada cultura com diálogos (Escriba, Agricultor e Sacerdote de Anu em Uruk; Ferreiro, Miko e Pescador no Japão; Oleiro e Jovem Espartana na Grécia) e moradores ambientais animados.
- **Chefes:** Gilgamesh, Susanoo e Zeus, um por fase.
- **Ambiente e efeitos:** fogo de braseiros, fumaça de telhados, areia ao vento, pássaros, rio animado por shader, tempestade com raios na ilha de Susanoo.
- **Interação:** NPCs viram para o jogador ao conversar, a câmera enquadra o diálogo, e entrar num ponto de interesse faz o Navin narrar o lugar.

### 7.2 Animação dos personagens

- **Técnicas utilizadas:** keyframes gerados por scripts Python no Blender (Idle, Walk, Run e Sprint do protagonista), clipe de abertura vindo do Mixamo (baseado em captura de movimento) e animação procedural em C# (pose do braço na pausa, objetos flutuando, luzes tremendo, raios).
- **Idle:** sim, com respiração e troca de peso.
- **Walking / Running:** sim, Walk, Run e Sprint numa blend tree 1D pela velocidade.
- **Jumping:** não há pulo.
- **Ataques / interação com objetos:** interação por diálogo e o gesto de levantar o bracelete na pausa; ataques no duelo serão por interface de turnos.
- **Expressões faciais:** não usadas (estilo low poly).
- **Transformações geométricas:** translação (movimento, portões da arena que sobem), rotação (planeta do menu, NPCs e Navin virando para o jogador) e escala (balões de fala e painéis surgindo).
- **Interpolação:** linear (Lerp), esférica com quatérnios (Slerp), SmoothStep e SmoothDamp para suavizar câmera e interface, e curvas de animação.
- **Sprites pixelizados:** não usados.

### 7.3 Controle da física e feedback visual

- **Feedback pela animação:** a região volta a viver quando a fase é resolvida (canais correndo e fumaça voltando em Uruk, tempestade passando no Japão, raios parando na Grécia); NPCs viram para o jogador; o Navin mostra que está pensando antes de responder.
- **IK e dinâmica:** IK de duas articulações nas pernas no gerador de poses do Blender; no Unity, a pose do braço na pausa é aplicada direto nos ossos (cinemática direta). Não há simulação dinâmica de personagens.
- **Colisão:** CharacterController (cápsula) no jogador; colisores de cápsula, caixa e malha nos cenários; caixas invisíveis como gatilhos de pontos de interesse e da arena; colisões invisíveis em rampas e margens de rio; SphereCast para a câmera e o Navin não atravessarem paredes.

## 8. Inteligência artificial e interação

- **Comportamento dos NPCs:** diálogos em árvore com escolhas, escritos pela equipe a partir de fatos conferidos; o NPC vira para o jogador e a câmera enquadra a conversa.
- **Reação ao jogador:** os NPCs reagem às escolhas de diálogo e, nas linhas de missão, às decisões do jogador; o Navin segue o jogador desviando de obstáculos e reage aos lugares visitados.
- **IA generativa:** sim, para texto. O Navin usa o Gemini para narrar cada lugar só com os fatos cadastrados e para responder perguntas no chat da pausa, com um contexto que cresce conforme o jogador avança. Sem internet ou sem chave, ele usa respostas fixas. Imagens e áudio não são gerados por IA.

## 9. Arte e sons

- **Estilo artístico:** 3D low poly com cores chapadas, com referência em Breath of the Wild; modelos próprios no Blender e pacotes gratuitos de licença aberta.
- **Paleta e identidade visual:** cada região tem a sua: tons de barro, palha e azul lápis-lazúli em Uruk; vermelho dos torii, rosa das cerejeiras e branco do castelo no Japão; mármore branco, verde-oliva e azul do Egeu na Grécia. A interface usa o holograma ciano do bracelete.
- **Sons e trilha sonora:** ainda não implementados; a equipe vai definir trilha ambiente por região e efeitos de interação e feedback.

## 10. Tecnologias e ferramentas utilizadas

- **Motor gráfico:** Unity 6 (6000.3.2f1) com URP.
- **Linguagens:** C# no jogo e Python nos scripts de geração do Blender.
- **Modelagem e animação:** Blender 4.2.
- **IA:** API do Gemini para o Navin.
- **Outras:** Input System, TextMeshPro, Git e GitHub, Trello.
- **Sistemas de som:** a definir.

## 11. Considerações finais

O molde comum das fases facilita adicionar regiões: o Brasil entra seguindo a mesma estrutura, e outras culturas podem ser incluídas sem mudar os sistemas. Entre as próximas melhorias estão salvar o progresso, a trilha sonora e o duelo por turnos completo. Como os fatos de cada fase vêm de fontes listadas e o Navin só responde com o que foi cadastrado, o jogo pode ser usado em aulas de história e em pesquisas sobre o uso de modelos de linguagem com respostas presas a fontes, por exemplo medindo o que o jogador aprendeu pelas perguntas do duelo.

## Anexo A: Roteiros das fases

Resumo de uma página por fase. O roteiro nó por nó, os itens, as decisões e o duelo de cada fase estão nos documentos de design (Docs/design). Os roteiros do Japão e da Grécia são propostas em revisão pela equipe.

### A.1 Mesopotâmia: A Tábua de Lápis-Lazúli

**Premissa:** Uruk, por volta de 2700 a.C. A IA em forma de Gilgamesh, de luto por Enkidu e com medo da morte, congelou a cidade para que nada mude. Os três fragmentos são pedaços da tábua de lápis-lazúli onde a história da cidade está escrita.

**Entrada:** o Guarda do Portão pergunta de que é feita a muralha e quem a ergueu; quem não sabe ajuda o Barqueiro. O Mercado é o ponto central.

**Linhas:** Escrita (Escriba): refazer um recibo de cevada em base 60 e decidir entre copiar a verdade ou a ordem do rei. Cevada (Agricultor): levar a água com o shaduf, decidir se divide a água com a aldeia de junco e ganhar a cimitarra. Céu (Sacerdote de Anu): reacender o Templo Branco e decidir se ouve também a Sacerdotisa de Inanna.

**Final:** o Portão do Eanna abre com os três fragmentos; no pátio vem o mosaico de cones e o duelo de memória contra Gilgamesh, cuja barra é o Medo. O rei sobe na muralha, a tábua volta para ela e a cidade volta a viver.

### A.2 Japão Feudal: O Sol Escondido

**Premissa:** começo do período Edo, por volta de 1600 a 1650. A IA em forma de Susanoo repete o mito: uma tempestade sem fim esconde o sol. Os três fragmentos são o espelho, a joia magatama e o ramo de sakaki, os objetos que, no mito, trouxeram Amaterasu de volta.

**Entrada:** a estátua de Jizō do cruzamento pergunta sobre as cerejeiras; quem não sabe ajuda o Viajante. A barraca de chá do cruzamento é o ponto central.

**Linhas:** Aço (Ferreiro): forjar a lâmina na ordem certa, decidir entre calma e pressa e ganhar a katana. Mar e arroz (Pescador): acender as lanternas do porto e decidir se acolhe um náufrago holandês. Fé (Miko): fazer a purificação, subir o caminho dos torii e decidir se ouve também o Monge do templo budista.

**Final:** o Torii do Mar abre a ponte até a ilha; diante da rocha sagrada o jogador monta o ramo de sakaki com a joia e o espelho, e enfrenta Susanoo num duelo de serenidade, cuja barra é a Fúria. O sol volta e Susanoo entrega a espada Kusanagi.

### A.3 Grécia Antiga: A Coroa de Oliveira

**Premissa:** século V a.C., Atenas e Esparta. A IA em forma de Zeus, cansada das brigas entre as cidades, quebrou a coroa de oliveira dos Jogos Olímpicos e suspendeu a trégua sagrada. Os três fragmentos são os ramos da coroa.

**Entrada:** a herma do cruzamento pergunta qual deusa deu a oliveira a Atenas; quem não sabe ajuda o Viajante. O próprio cruzamento é o ponto central.

**Linhas:** Voto (Oleiro, Atenas): contar os óstracos de uma votação e decidir entre votar por conta própria ou seguir o Oleiro. Treino (Jovem Espartana): montar a falange, decidir se ajuda quem caiu na corrida e ganhar a lança e o escudo. Deuses de todos (Sacerdotisa de Atena): devolver a cada deus o seu símbolo e decidir se ouve também o lado de Poseidon.

**Final:** os ramos abrem a escadaria da montanha; no templo em ruínas o jogador ergue as colunas caídas e enfrenta Zeus num duelo de coragem, cuja barra é a Ira. Zeus recebe a coroa e a trégua volta.

## Referências

- Gilgamesh. Wikipedia. https://en.wikipedia.org/wiki/Gilgamesh
- World History Encyclopedia: Gilgamesh. https://www.worldhistory.org/Gilgamesh/
- Amaterasu. Wikipedia. https://en.wikipedia.org/wiki/Amaterasu
- Susanoo-no-Mikoto. Wikipedia. https://en.wikipedia.org/wiki/Susanoo-no-Mikoto
- Kusanagi no Tsurugi. Wikipedia. https://en.wikipedia.org/wiki/Kusanagi_no_Tsurugi
- Herma. Wikipedia. https://en.wikipedia.org/wiki/Herma
- Olympic truce. Wikipedia. https://en.wikipedia.org/wiki/Olympic_truce
- Kotinos. Wikipedia. https://en.wikipedia.org/wiki/Kotinos
- Fontes do Japão feudal: `Docs/JAPAN.md`.
