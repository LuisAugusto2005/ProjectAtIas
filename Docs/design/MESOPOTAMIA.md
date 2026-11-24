# Árvore de Quests de Uruk

> Fluxo da fase de Uruk montado sobre a cena `Mesopotamia.unity` da main. Cada nó da árvore é um tipo de etapa amarrado a uma zona real do mapa, e o roteiro preenche esses nós com a história de Gilgamesh.

Versão visual: [artefato em modo escuro](https://claude.ai/artifact/3EPfvhKzo1ir8wnw2F94H8) e imagens em `Docs/img/mesopotamia-*.png`. O GDD geral está em [README.md](README.md).

## 1. Mapa: zonas da cena

| Zona | Coordenadas | O que tem na cena | NPC com diálogo | POI (Navin) | Papel na árvore |
|---|---|---|---|---|---|
| Chegada | x 0 · z 0 | Plataforma inicial, portão do deserto, Navin nasce do lado do jogador | Navin | — | Início e objetivo |
| Porto | x 20 · z −24 | 4 cais, 10 barcos de junco, 8 quffas, potes, caixotes e barris | Barqueiro | Porto de Uruk | Exploração opcional e quest de acesso |
| Portão | x −6 · z 16 | Muralha com 61 trechos, 19 torres e 3 portões | Guarda do Portão | Muralhas de Uruk | Portão de entrada |
| Mercado | x −10 · z 32 | Poço; Guia antigo por perto; olaria a oeste | Mercador (diálogo pronto, NPC não colocado) | Mercado | Hub |
| Bairros | x −8 · z 62 | 15 quarteirões de tijolo, 47 moradores animados | — (moradores sem diálogo) | Casas de Tijolo de Barro | Side quests |
| Leste | x 47 · z 95 | Casa das Tábuas, canais e pontes | Escriba (Aprendiz sem diálogo) | Casa das Tábuas, Canais da Cidade | Linha A · Escrita |
| Nordeste | x 131 · z 164 | 24 campos de cevada, shaduf, canal de irrigação, tamareiras | Agricultor | Canais e Campos de Cevada, Tamareiras | Linha B · Cevada |
| Oeste | x −95 · z 26 a 150 | Aldeia de junco, Distrito de Anu com terraço e Templo Branco, Eufrates além do portão oeste | Sacerdote de Anu | Casa de Junco, Templo Branco, Rio Eufrates | Linha C · Céu |
| Eanna | x −8 · z 110 | Pátio, colunatas, 6 braseiros, mosaico de cones, muros e portão | Sacerdotisa, Guarda do Eanna | Eanna, Zigurate do Eanna | Portão final e antecâmara |
| Arena | x −8 · z 136 | BossArena com portão que sobe, barreiras e pontos de chefe e jogador (desligada) | — | — | Duelo |
| Zigurate | x −8 · z 184 | Escadarias, rampas e o Santuário e Portal no topo | — | — | Saída da fase |

## 2. Árvore de decisão

![Árvore da fase](../img/mesopotamia-arvore.png)

```mermaid
%%{init: {'theme':'dark','themeVariables':{'fontFamily':'trebuchet ms, verdana, arial, sans-serif','fontSize':'14px','lineColor':'#a39b8e','primaryTextColor':'#ebe6dc','clusterBkg':'#201e1a','clusterBorder':'#4a453d','edgeLabelBackground':'#23211d'}}}%%
flowchart TD
  S(["Início da fase<br/>plataforma ao sul"]):::hub
  N1["Navin se apresenta<br/>e pede os 3 pedaços da tábua"]:::dlg
  subgraph EXO ["Exploração opcional fora da muralha"]
    direction LR
    O1["Porto"]:::exp
    O2["Muralha"]:::exp
    O3["Olaria"]:::exp
    O4["Tamareiras"]:::exp
  end
  G1{"Portão da cidade<br/>Guarda do Portão"}:::dec
  Q0["Quest de acesso<br/>Barqueiro no Porto"]:::dlg
  H(("Hub: Mercado<br/>rastreador liga")):::hub
  NAV["Pause menu a qualquer momento:<br/>chat com o Navin sobre o nó atual"]:::dlg
  S --> N1 --> G1
  N1 -.->|opcional| EXO
  EXO -.->|dá a resposta| G1
  G1 -->|responde certo| H
  G1 -->|ainda não sabe| Q0
  Q0 --> G1
  NAV -.-> H
  subgraph LA ["Linha A · Leste · Escrita"]
    A1["NPC Escriba<br/>as tábuas estão se apagando"]:::dlg
    A2["Investigar<br/>Casa das Tábuas, canais"]:::exp
    A3["Puzzle: recibo de cevada<br/>em base 60"]:::puz
    A4{"Copiar a verdade<br/>ou a ordem do rei?"}:::dec
    A5[/"Fragmento da escrita<br/>forte ou fraco · flag memoria_fiel"/]:::rew
    A1 --> A2 --> A3 --> A4
    A4 -->|verdade| A5
    A4 -->|ordem do rei| A5
  end
  H --> A1
  subgraph LB ["Linha B · Nordeste · Cevada"]
    B1["NPC Agricultor<br/>os canais pararam"]:::dlg
    B2["Investigar<br/>irrigação, shaduf, tamareiras"]:::exp
    B3["Puzzle: levar a água<br/>com shaduf e comportas"]:::puz
    B4{"Dividir a água<br/>com a aldeia de junco?"}:::dec
    B5[/"Fragmento da cevada + cimitarra<br/>flag partilha"/]:::rew
    B1 --> B2 --> B3 --> B4
    B4 -->|divide| B5
    B4 -->|não divide| B5
  end
  H --> B1
  subgraph LC ["Linha C · Oeste · Céu"]
    C1["NPC Sacerdote de Anu<br/>o templo apagou"]:::dlg
    C2["Investigar<br/>Templo Branco, junco, Eufrates"]:::exp
    C3["Puzzle: subir o terraço<br/>e reacender o templo"]:::puz
    C4{"Ouvir também<br/>a Sacerdotisa?"}:::dec
    C5[/"Fragmento do céu<br/>flag ouviu_os_dois"/]:::rew
    C1 --> C2 --> C3 --> C4
    C4 -->|ouve os dois| C5
    C4 -->|só o Sacerdote| C5
  end
  H --> C1
  SQ["Side quests opcionais<br/>moradores, olaria, mercado, aprendiz"]:::exp
  H -.-> SQ
  G2{"Portão do Eanna<br/>tem os 3 fragmentos?"}:::dec
  A5 --> G2
  B5 --> G2
  C5 --> G2
  G2 -->|falta algum| H
  G2 -->|sim| E1["Pátio do Eanna<br/>Sacerdotisa conta o resto da epopeia"]:::dlg
  E1 --> P4["Puzzle final<br/>mosaico de cones"]:::puz
  P4 --> AR{"Arena tranca<br/>BossArena"}:::dec
  AR --> BT[["Duelo de memória<br/>contra Gilgamesh"]]:::bat
  SQ -.->|itens| BT
  A4 -.->|flag| BT
  B4 -.->|flag| BT
  C4 -.->|flag| BT
  BT -->|derrota| RS["Volta ao pátio<br/>ResetArena"]:::dlg
  RS --> E1
  BT -->|vitória| Z["Arena abre<br/>rampa do zigurate libera"]:::rew
  Z --> END(["A tábua na muralha<br/>portal no topo, volta ao planeta"]):::hub
  classDef hub fill:#3a3020,stroke:#d6b04f,color:#f3e6c4
  classDef dlg fill:#1d2a3d,stroke:#7fa7e0,color:#dfe8f5
  classDef exp fill:#22301a,stroke:#9cbf72,color:#e3eed8
  classDef puz fill:#3a2214,stroke:#d98a5f,color:#f6dfd2
  classDef dec fill:#3a3208,stroke:#e0c24a,color:#fff3b0
  classDef rew fill:#2b1f40,stroke:#a98be0,color:#e9e2f4
  classDef bat fill:#4a1f1a,stroke:#e06a50,color:#ffe9e2
```

A exploração fora da muralha é opcional. Quem visita um dos quatro pontos já chega ao portão sabendo a resposta. Quem vai direto erra ou não sabe, e cai numa quest curta com o Barqueiro que ensina o mesmo fato. Ninguém fica preso, e o jogador aprende que explorar rende informação útil.

## 3. Roteiro: A Tábua de Lápis-Lazúli

**Premissa.** Uruk, sul da Mesopotâmia, por volta de 2700 a.C. A IA que recria a cidade assumiu a forma de Gilgamesh. Como na epopeia, esse Gilgamesh perdeu o amigo Enkidu e passou a ter medo da morte. Pra que nada morra, ele decidiu que nada em Uruk vai mudar: os canais pararam, as tábuas de argila estão se apagando e o Templo Branco ficou mudo. O jogador precisa recuperar os 3 pedaços da tábua de lápis-lazúli onde está escrita a história da cidade. No fim, o que vence o rei não é força: é a ideia de que a imortalidade dele está na cidade, na escrita e nas pessoas.

A epopeia começa e termina convidando o leitor a subir na muralha de Uruk e cita uma tábua de lápis-lazúli guardada numa caixa onde a história de Gilgamesh está escrita. Os 3 fragmentos são essa tábua.

### Elenco

| Personagem | Asset na cena | Papel na história |
|---|---|---|
| Navin | `Navig` | O Navigator, igual em todas as fases. A persona vive só em `Atlas.Core.NavigatorPersona`. |
| Gilgamesh | novo (chefe) | A IA corrompida. Rei, construtor da muralha segundo a tradição, de luto por Enkidu, quer uma Uruk congelada. |
| Barqueiro | `Boatman` | Quest de acesso. Lembra Urshanabi, o barqueiro que leva Gilgamesh pelo mar e volta com ele a Uruk. |
| Guarda do Portão | `Gate Guard` | Portão de entrada: só deixa entrar quem sabe o que sustenta a cidade. |
| Mercador | `Merchant` (precisa ser colocado) | Hub: lápis-lazúli, cobre e madeira vêm de povos distantes. |
| Escriba e Aprendiz | `Scribe`, Aprendiz sem diálogo | Linha A, a escrita como memória. |
| Agricultor | `Farmer` | Linha B, a cevada, a água e quem pertence à cidade. Entrega a cimitarra. |
| Sacerdote de Anu | `Priest of Anu` | Linha C, o céu e os deuses. |
| Sacerdotisa de Inanna | `Priestess` | A outra versão do mito na Linha C e quem prepara o duelo no pátio. |
| Guarda do Eanna | `Temple Guard` | Portão final: junta os 3 fragmentos. |
| Moradores | 47 `Morador` | Cotidiano e side quests curtas. |

### Nó por nó

| Nó da árvore | O que acontece | O jogador aprende | Sai com |
|---|---|---|---|
| Início `start` | Navin acorda o jogador na plataforma, explica o que aconteceu com o rei e pede os 3 pedaços da tábua. | Onde e quando estamos. | Objetivo principal |
| Exploração opcional `explore.*` | **Porto:** barcos de junco e quffas. **Muralha:** a tradição diz que Gilgamesh a construiu. **Olaria:** tijolos de barro secando ao sol. **Tamareiras:** tâmaras do dia a dia. | Materiais de uma cidade sem pedra nem madeira. | Resposta do portão |
| Portão da cidade `city_gate` | O Guarda pergunta de que é feita a muralha e quem a ergueu. | Reforça o fato visto. | Acesso |
| Quest de acesso `access_quest` | O Barqueiro pede ajuda com uma quffa e conta a resposta. Comenta que já levou um rei triste até o fim do mundo e de volta. | O rio como estrada. | Resposta do portão |
| Hub `hub` | O Mercador mostra lápis-lazúli de montanhas distantes e cobre trazido de fora. O rastreador abre as 3 linhas. | Comércio e contato com outros povos. | Rastreador |
| Linha A · Escrita `line_a.*` | As tábuas do Escriba estão ficando lisas. Puzzle: refazer um recibo de cevada com os números antigos (prego vale 1, cunha deitada vale 10, base 60). Decisão: o rei mandou escrever que nunca vai morrer. Copiar a verdade ou a ordem do rei? | A escrita nasceu em Uruk pra fazer contas. A base 60 sobrevive nos minutos e nos graus. | Fragmento A, flag `memoria_fiel` |
| Linha B · Cevada `line_b.*` | Os canais pararam e a cevada seca. Puzzle: levar a água com o shaduf e as comportas. O Agricultor conta que, na epopeia, Enkidu passa a viver entre as pessoas depois de comer pão e beber cerveja de cevada, e entrega uma lâmina estranha, longa demais pra colheita: a cimitarra. Decisão: dividir a água com a aldeia de junco dos pântanos? | Irrigação, cevada como base da comida, povos diferentes no mesmo rio. | Fragmento B, cimitarra, flag `partilha` |
| Linha C · Céu `line_c.*` | O Templo Branco apagou. O Sacerdote de Anu conta, sem luta, que Anu mandou o Touro do Céu contra Gilgamesh a pedido de Inanna. Puzzle: subir o terraço e reacender o templo. Decisão: o Sacerdote culpa o santuário de Inanna. Aceitar a versão dele ou ouvir a Sacerdotisa antes? | Anu, Inanna, o templo como centro da cidade e mitos com mais de uma versão. | Fragmento C, flag `ouviu_os_dois` |
| Side quests `side.*` | **Aprendiz:** lição da casa das tábuas. **Olaria:** moldar um tijolo. **Moradores:** o dia a dia. **Mercador:** trocar algo por um selo cilíndrico. | Cotidiano de Uruk. | Itens de batalha |
| Portão do Eanna `eanna_gate` | O Guarda do Eanna junta os 3 pedaços e a tábua quase completa abre o portão. | — | Acesso ao pátio |
| Pátio do Eanna `courtyard` | A Sacerdotisa conta o resto: depois de perder Enkidu, Gilgamesh procurou Utnapishtim, o sobrevivente do dilúvio, e falhou. Puzzle final: o mosaico de cones. | O mosaico de cones de argila e o mito do dilúvio. | Tábua montada |
| Duelo `battle` | Gilgamesh tranca a arena. Duelo de memória (seção 6). | Revisa a fase. | — |
| Desfecho `ending` | O rei sobe na muralha e repete o convite que abre a epopeia. A tábua vai pra caixa na muralha, os canais voltam a correr e Navin conta como essa história chegou até nós em tábuas de argila. O portal no topo do zigurate se abre. | A imortalidade de Gilgamesh é a história escrita. | Fim da fase |

> Gilgamesh foi provavelmente um rei real de Uruk no período Dinástico Inicial (entre cerca de 2800 e 2500 a.C.), e uma inscrição posterior atribui a ele a muralha. A epopeia foi escrita séculos depois; a versão mais completa tem 12 tábuas e veio da biblioteca de Assurbanipal, em Nínive. O jogo usa a época do rei como cenário e a epopeia como enredo. O episódio de Shamhat fica de fora; o Touro do Céu e Humbaba são contados, não lutados.

## 4. Fragmentos e arma

| Linha | Item | Tipo | Descrição para o Blender | Efeito no duelo |
|---|---|---|---|---|
| A | Fragmento da escrita | Fragmento (Linha A) | Pedaço esquerdo da tábua de lápis-lazúli: 15×20 cm inteira, azul profundo com pontos dourados de pirita e linhas de cuneiforme. Modelar a tábua inteira e cortar em três. | Lembrar da escrita. Copiou a verdade: forte. Copiou a ordem do rei: fraco, e Gilgamesh usa a mentira contra o jogador uma vez |
| B | Fragmento da cevada | Fragmento (Linha B) | Pedaço do meio da mesma tábua. | Lembrar da cevada. Se dividiu a água, a aldeia de junco ajuda por um turno |
| B | Cimitarra | Arma (Linha B) | Lâmina curva de um gume, alargando perto da ponta, 80 a 90 cm, guarda curta e reta, cabo em couro, pomo simples. Metal escurecido com rachaduras emissivas em azul lápis-lazúli (efeito glitch: objeto fora do tempo). Modelo novo: a roupa mesopotâmica não tem arma. | Atacar, sempre disponível e fraco contra o Medo |
| C | Fragmento do céu | Fragmento (Linha C) | Pedaço direito da mesma tábua. | Lembrar do céu. Se ouviu os dois lados, Sacerdote e Sacerdotisa também recuperam Determinação |

**Revisto em 2026-11-23 (checkpoint 16):** as ferramentas dos puzzles entram no inventário, uma por vez, e é justamente carregá-las que faz a linha existir — o jarro d'água até a mesa do Escriba, o balde até o shaduf, as brasas do Eanna até o Templo Branco. Duas delas estragam no caminho se o jogador correr. A cimitarra foi aposentada: `Atacar` é uma ação do duelo, sem item por trás, e com isso cai também o anacronismo de ~3.500 anos. Nenhuma decisão dá troféu — ela fica guardada numa flag.

A cimitarra é uns 3.500 anos mais nova que Gilgamesh (os primeiros registros são do século IX d.C.). O grupo escolheu mantê-la; o anacronismo vira parte da história: o mundo é uma recriação com defeito, e Navin comenta ao pegar o item que a lâmina veio de muitos séculos depois. A arma da época seria a espada-foice, que aparece na Estela dos Abutres por volta de 2500 a.C.

## 5. Duelo contra Gilgamesh

Barras: **Medo** (chefe) e **Determinação** (jogador).

![Duelo](../img/mesopotamia-duelo.png)

```mermaid
%%{init: {'theme':'dark','themeVariables':{'fontFamily':'trebuchet ms, verdana, arial, sans-serif','fontSize':'14px','lineColor':'#a39b8e','primaryTextColor':'#ebe6dc','clusterBkg':'#201e1a','clusterBorder':'#4a453d','edgeLabelBackground':'#23211d'}}}%%
flowchart LR
  i(["Arena tranca"]):::hub --> p{"Turno do jogador"}:::dec
  p -->|Atacar com a cimitarra| r["Resolve o efeito"]:::puz
  p -->|Lembrar: usa um fragmento| r
  p -->|Item| r
  p -->|Perguntar| qq{"Acertou?"}:::dec
  qq -->|sim| r2["Golpe crítico"]:::rew
  qq -->|não| r
  r2 --> hp
  r --> hp{"Medo do chefe zerou?"}:::dec
  hp -->|sim| v(["Vitória: Clear"]):::hub
  hp -->|não| t["Turno de Gilgamesh"]:::bat
  t --> hj{"Determinação do jogador acabou?"}:::dec
  hj -->|não| p
  hj -->|sim| d(["Derrota: ResetArena"]):::bat
  classDef hub fill:#3a3020,stroke:#d6b04f,color:#f3e6c4
  classDef dlg fill:#1d2a3d,stroke:#7fa7e0,color:#dfe8f5
  classDef exp fill:#22301a,stroke:#9cbf72,color:#e3eed8
  classDef puz fill:#3a2214,stroke:#d98a5f,color:#f6dfd2
  classDef dec fill:#3a3208,stroke:#e0c24a,color:#fff3b0
  classDef rew fill:#2b1f40,stroke:#a98be0,color:#e9e2f4
  classDef bat fill:#4a1f1a,stroke:#e06a50,color:#ffe9e2
```

### Ações

- **Atacar** com a cimitarra: sempre disponível, baixa pouco o Medo.
- **Lembrar:** usa um fragmento (escrita, cevada ou céu) e baixa muito o Medo.
- **Perguntar:** pergunta tirada dos fatos dos POIs. Acertar vale golpe crítico.
- **Item:** consumíveis opcionais das side quests (tâmaras, tijolo, selo cilíndrico).
- Golpes do rei: Muralha eterna, Lamento por Enkidu, Busca pelo dilúvio.

### Flags

- `memoria_fiel`: copiou a verdade, o Lembrar da escrita é forte. Copiou a ordem do rei, ele é fraco e Gilgamesh usa a mentira contra o jogador uma vez.
- `partilha`: o Lembrar da cevada chama a aldeia de junco, que ajuda por um turno.
- `ouviu_os_dois`: o Lembrar do céu também recupera Determinação.
- Nenhuma flag muda o final. Elas mudam a força dos fragmentos e algumas falas.

## 6. Contexto do Navin por nó (pause menu)

O menu e o chat são iguais em todas as fases (ver README). O que muda é o contexto liberado:

| Nó alcançado | Contexto liberado pro chat | Ainda escondido |
|---|---|---|
| Início | Persona, premissa, objetivo dos 3 fragmentos e as zonas do mapa | O conteúdo das linhas |
| Exploração e portão | Fatos dos POIs visitados, a pergunta do Guarda e onde achar a resposta | A resposta, se o jogador não viu |
| Hub | As 3 linhas, o NPC e a zona de cada uma, o Mercador | Os puzzles |
| Linha ativa | O problema da linha, os POIs que ajudam, a dica em dois níveis | A solução pronta |
| Linha completa | O que foi aprendido, a decisão tomada e o fragmento | — |
| Portão do Eanna | Quantos fragmentos o jogador tem e quais faltam | — |
| Pátio e duelo | Utnapishtim e o dilúvio, como funcionam os golpes e os itens | As respostas das perguntas do duelo |
| Fim | Resumo de tudo e como a epopeia chegou até nós | — |

## 7. Antes de implementar

### Conteúdo

- ~~O Mercador tem diálogo pronto, mas não existe NPC dele no mercado.~~ **Corrigido em 2026-11-23 (checkpoint 17):** o `Npc(group, "Mercador", …)` está no `Build Map` desde antes disso; o que falta é reconstruir a cena, que foi montada antes dessa linha entrar.
- ~~O Aprendiz de Escriba~~ e os 47 moradores não têm diálogo. **O Aprendiz ganhou fala no checkpoint 17** (`side.apprentice`: a lição de por que se conta de sessenta em sessenta). Os moradores continuam mudos, e `side.residents` passa pelo POI dos bairros em vez de por eles.
- O Guia antigo do mercado se sobrepõe ao Navin. Falta decidir se sai. **Desarmado no checkpoint 17:** ele alcançava `city_gate` e `hub` só por conversar, o que virou um furo quando o portão passou a ter pergunta.
- ~~Ainda não existem os nós `access_quest`, `explore.brickworks`, `*.investigate/puzzle/decision` e `side.*`.~~ **Todos existem desde os checkpoints 16 e 17.**
- A roupa mesopotâmica não tem arma: a cimitarra é um modelo novo.

### Sistemas e cena

- ~~Hoje falar com o Escriba, o Agricultor ou o Sacerdote entrega o fragmento direto, sem puzzle nem decisão (tapa-buraco).~~ **Refeito nos checkpoints 16 e 17:** cada linha é `contato → investigação → puzzle → decisão → conclusão`, a ferramenta vem do lugar que a tem, e a decisão fica atrás do puzzle.
- O branch de quests entrou na main sem ter sido compilado nem testado.
- Faltam: flags nas escolhas de diálogo, portões condicionais, os puzzles, inventário com itens e o duelo por turnos.
- Ligar `armed` na BossArena só quando o duelo estiver conectado.

### Fatos a conferir antes de virar `facts`

- O episódio do pão e da cerveja de Enkidu e a tábua de lápis-lazúli do prólogo: conhecidos, mas não confirmados nas fontes consultadas.
- Betume nas quffas (fala do Barqueiro).

### Fontes

- [Gilgamesh (Wikipedia)](https://en.wikipedia.org/wiki/Gilgamesh)
- [World History Encyclopedia: Gilgamesh](https://www.worldhistory.org/Gilgamesh/)
- [Sickle sword (Wikipedia)](https://en.wikipedia.org/wiki/Sickle_sword)
- [Scimitar (Wikipedia)](https://en.wikipedia.org/wiki/Scimitar)

---

**Notes for coding agents (English).** Node ids in section 3 are the ids to use in the level asset (`QuestNodeDefinition.id`). Player-facing text stays in PT-BR. Follow `Docs/WORKFLOW.md`; reuse the systems built for Mesopotamia (quest state, tracker, pause menu, `LevelSession.ReachNode`). Scenes generated by an editor builder must be changed through the builder, not by hand.
