# Árvore de Quests do Japão Feudal

> **Implementado (2026-11-26).** A implementação segue [../JAPAN_NARRATIVE_SPEC.md](../JAPAN_NARRATIVE_SPEC.md), que adapta este roteiro à estrutura atual da Mesopotâmia e aplica a checagem de fatos [../JAPAN_FACTCHECK.md](../JAPAN_FACTCHECK.md). Onde divergirem, vale a spec. As coordenadas da tabela abaixo são antigas: valem as de `Docs/JAPAN.md`.

> Fluxo da fase do Japão montado sobre a cena `Japan.unity` da main. Cada nó da árvore é um tipo de etapa amarrado a uma zona real do mapa, e o roteiro preenche esses nós com o mito de Susanoo e do sol escondido.

Versão visual: [artefato em modo escuro](https://claude.ai/artifact/5fk3MZLqucUjoJmi2vzoKQ) e imagens em `Docs/img/japao-*.png`. O GDD geral está em [README.md](README.md).

## 1. Mapa: zonas da cena

| Zona | Coordenadas | O que tem na cena | NPC com diálogo | POI (Navin) | Papel na árvore |
|---|---|---|---|---|---|
| Cruzamento | x 0 · z 0 | Plataforma de chegada, cerejeiras, duas estátuas de Jizō sob um telhado, marco de estrada, barraca de chá | Viajante (sem diálogo) | Cerejeiras | Início, portão de entrada e hub |
| Cidade-castelo | x 0 a 30 · z 40 a 140 | Rua de machiya, mercado, torre de vigia de incêndio, forja, residências de samurai | Ferreiro | Cidade-Castelo, Forja de Espadas | Linha A · Aço |
| Castelo | x 8 · z 222 | Colina com fosso, base de pedra ishigaki, torre de cinco telhados com shachihoko, escadaria a leste | Samurai | Castelo | Linha A · Aço |
| Santuário Inari | x −178 · z 160 | Túnel de torii vermelhos, salões, chōzuya, raposas, palco de Nô, mirante do Fuji | Miko, Ator de Nô | Santuário Inari, Palco de Nô, Monte Fuji | Linha C · Fé |
| Templo | x −185 · z −25 | Portão, salão principal, pagode de cinco andares, sino, jardim seco de 15 pedras | Monge | Templo Budista, Jardim Zen | Linha C · Fé (decisão) |
| Casa de chá | x −103 · z −105 | Cerca de bambu, casa com nijiriguchi, lago com ponte vermelha, tsukubai | Mestre do Chá | Casa de Chá | Side quest |
| Bambuzal | x −177 · z −146 | Bambuzal denso com caminho | — | Bambuzal | Side quest |
| Vila de arrozais | x 12 · z −185 | Uns 70 arrozais alagados, roda d'água, minka de palha, kura, pequeno santuário de Inari | Agricultora | Arrozais, Vila dos Agricultores | Linha B · Mar e arroz |
| Vila de pescadores | x 190 · z 42 | Três píeres, lanterna de pedra do porto, barcos, varais de rede | Pescador | Vila de Pescadores | Linha B · Mar e arroz |
| Torii do Mar | x 224 · z −154 | Torii vermelho de 15 m dentro da água, no meio da ponte | — | Torii do Mar | Portão final |
| Ilha de Susanoo | x 311 · z −154 | Escadaria em zigue-zague, palco octogonal com oito portões e oito tinas de saquê, rocha sagrada com shimenawa, tempestade (desligada) | — | Ilha de Susanoo | Antecâmara e duelo |

## 2. Árvore de decisão

![Árvore da fase](../img/japao-arvore.png)

```mermaid
%%{init: {'theme':'dark','themeVariables':{'fontFamily':'trebuchet ms, verdana, arial, sans-serif','fontSize':'14px','lineColor':'#a39b8e','primaryTextColor':'#ebe6dc','clusterBkg':'#201e1a','clusterBorder':'#4a453d','edgeLabelBackground':'#23211d'}}}%%
flowchart TD
  S(["Início da fase<br/>cruzamento das cerejeiras"]):::hub
  N1["Navin mostra a tempestade<br/>e pede os 3 objetos do mito"]:::dlg
  subgraph EXO ["Exploração opcional perto do cruzamento"]
    direction LR
    O1["Cerejeiras"]:::exp
    O2["Cidade-castelo"]:::exp
    O3["Arrozais"]:::exp
    O4["Bambuzal"]:::exp
  end
  G1{"Estátua de Jizō<br/>no cruzamento"}:::dec
  Q0["Quest de acesso<br/>o Viajante do cruzamento"]:::dlg
  H(("Hub: barraca de chá<br/>rastreador liga")):::hub
  NAV["Pause menu a qualquer momento:<br/>chat com o Navin sobre o nó atual"]:::dlg
  S --> N1 --> G1
  N1 -.->|opcional| EXO
  EXO -.->|dá a resposta| G1
  G1 -->|responde certo| H
  G1 -->|ainda não sabe| Q0
  Q0 --> G1
  NAV -.-> H
  subgraph LA ["Linha A · Norte · Aço"]
    A1["NPC Ferreiro<br/>a forja apagou na tempestade"]:::dlg
    A2["Investigar<br/>cidade-castelo, castelo, forja"]:::exp
    A3["Puzzle: forjar a lâmina<br/>na ordem certa"]:::puz
    A4{"Forjar com calma<br/>ou com pressa?"}:::dec
    A5[/"Espelho de bronze + katana<br/>forte ou fraco · flag forja_paciente"/]:::rew
    A1 --> A2 --> A3 --> A4
    A4 -->|com calma| A5
    A4 -->|com pressa| A5
  end
  H --> A1
  subgraph LB ["Linha B · Sul e Leste · Mar e arroz"]
    B1["NPC Pescador<br/>os barcos não voltam"]:::dlg
    B2["Investigar<br/>vila de pescadores, arrozais"]:::exp
    B3["Puzzle: acender as lanternas<br/>do porto na ordem certa"]:::puz
    B4{"Acolher o náufrago<br/>estrangeiro?"}:::dec
    B5[/"Joia magatama<br/>flag acolheu_estrangeiro"/]:::rew
    B1 --> B2 --> B3 --> B4
    B4 -->|acolhe| B5
    B4 -->|entrega às autoridades| B5
  end
  H --> B1
  subgraph LC ["Linha C · Noroeste e Oeste · Fé"]
    C1["NPC Miko<br/>os kami não respondem"]:::dlg
    C2["Investigar<br/>santuário, Nô, Fuji, templo"]:::exp
    C3["Puzzle: purificação<br/>e o caminho dos torii"]:::puz
    C4{"Ouvir também<br/>o Monge do templo?"}:::dec
    C5[/"Ramo de sakaki<br/>flag dois_caminhos"/]:::rew
    C1 --> C2 --> C3 --> C4
    C4 -->|ouve os dois| C5
    C4 -->|só a Miko| C5
  end
  H --> C1
  SQ["Side quests opcionais<br/>casa de chá, bambuzal, cerejeiras"]:::exp
  H -.-> SQ
  G2{"Torii do Mar<br/>tem os 3 objetos?"}:::dec
  A5 --> G2
  B5 --> G2
  C5 --> G2
  G2 -->|falta algum| H
  G2 -->|sim| E1["Topo da ilha<br/>rocha sagrada com a shimenawa"]:::dlg
  E1 --> P4["Puzzle final<br/>pendurar joia e espelho no sakaki"]:::puz
  P4 --> AR{"Arena tranca<br/>BossArena"}:::dec
  AR --> BT[["Duelo de serenidade<br/>contra Susanoo"]]:::bat
  SQ -.->|itens| BT
  A4 -.->|flag| BT
  B4 -.->|flag| BT
  C4 -.->|flag| BT
  BT -->|derrota| RS["Volta ao topo da escadaria<br/>ResetArena"]:::dlg
  RS --> E1
  BT -->|vitória| Z["A tempestade passa<br/>o sol volta"]:::rew
  Z --> END(["Susanoo entrega a Kusanagi<br/>portal no palco, volta ao planeta"]):::hub
  classDef hub fill:#3a3020,stroke:#d6b04f,color:#f3e6c4
  classDef dlg fill:#1d2a3d,stroke:#7fa7e0,color:#dfe8f5
  classDef exp fill:#22301a,stroke:#9cbf72,color:#e3eed8
  classDef puz fill:#3a2214,stroke:#d98a5f,color:#f6dfd2
  classDef dec fill:#3a3208,stroke:#e0c24a,color:#fff3b0
  classDef rew fill:#2b1f40,stroke:#a98be0,color:#e9e2f4
  classDef bat fill:#4a1f1a,stroke:#e06a50,color:#ffe9e2
```

A exploração perto do cruzamento é opcional. A estátua de Jizō, protetor dos viajantes, só abençoa a estrada de quem responde uma pergunta sobre as cerejeiras. Quem não sabe ajuda o Viajante e aprende o mesmo fato. A barraca de chá do próprio cruzamento vira o hub, e os três caminhos saem dali.

## 3. Roteiro: O Sol Escondido

**Premissa.** Japão no começo do período Edo, por volta de 1600 a 1650, a longa paz depois de Sekigahara. A IA que recria a região assumiu a forma de Susanoo, o kami das tempestades e do mar. No mito, as bagunças de Susanoo fizeram sua irmã Amaterasu, a deusa do sol, se esconder numa caverna, e o mundo ficou escuro. A IA repete o mito: uma tempestade sem fim cobre a ilha no mar e o sol sumiu do vale.

O mesmo mito conta como o sol voltou. Os deuses penduraram contas magatama e um grande espelho num ramo de sakaki diante da caverna e fizeram uma festa com uma dança que fez todos rirem. Curiosa, Amaterasu espiou, viu o próprio brilho no espelho e saiu; uma corda shimenawa foi esticada pra ela não voltar. O jogador recolhe os mesmos três objetos (o espelho, a joia e o ramo de sakaki) e recria a cena diante da rocha sagrada da ilha. Susanoo não é vencido pela força: no mito, depois de expulso do céu, ele vira herói e entrega a espada Kusanagi a Amaterasu como reconciliação.

### Elenco

| Personagem | Asset na cena | Papel na história |
|---|---|---|
| Navin | `Navig` | O Navigator, igual em todas as fases. |
| Susanoo | novo (chefe) | A IA corrompida. Kami das tempestades, impetuoso, mas capaz de se reconciliar. |
| Viajante | Viajante do cruzamento (sem diálogo) | Quest de acesso: precisa de diálogo novo. |
| Estátua de Jizō | objeto da cena | Portão de entrada: Navin lê a pergunta escrita na plaquinha da estátua. |
| Ferreiro | `Ferreiro` | Linha A. Tamahagane, hamon e a lenda da Kusanagi. Entrega a katana. |
| Samurai | `Samurai` | Linha A. Daimyō, xogum, daishō e a pressa que gera a decisão. |
| Pescador | `Pescador` | Linha B. O mar, o torii de Itsukushima e a ilha de Susanoo. |
| Agricultora | `Agricultora` | Linha B. Arrozais, koku e o santuário de Inari da vila. |
| Náufrago holandês | novo | Linha B. A decisão de acolhida; no período Edo, holandeses só negociavam em Dejima. |
| Miko | `Miko` | Linha C. Purificação, Inari e o mito da caverna. |
| Ator de Nô | `Ator de Nô` | Linha C. Máscaras e o palco; liga a dança do mito ao teatro. |
| Monge | `Monge` | Linha C. A outra fé: budismo e xintoísmo convivem. |
| Mestre do Chá | `Mestre do Chá` | Side quest. Na nijiriguchi todos se abaixam: todos iguais. |

### Nó por nó

| Nó da árvore | O que acontece | O jogador aprende | Sai com |
|---|---|---|---|
| Início `start` | Navin acorda o jogador no cruzamento. A sudeste, uma tempestade não para e o céu escureceu. Navin conta o mito da caverna e pede os três objetos. | Onde e quando estamos: a paz do período Edo. | Objetivo principal |
| Exploração opcional `explore.*` | **Cerejeiras:** o hanami e as flores que duram poucos dias. **Cidade-castelo:** machiya e noren. **Arrozais:** o koku. **Bambuzal:** a princesa Kaguya. | Primeiro olhar sobre o Japão Edo. | Resposta do Jizō |
| Estátua de Jizō `jizo_gate` | A plaquinha pergunta por que as flores de cerejeira lembram que a vida é passageira. | Reforça o fato visto. | A bênção da estrada |
| Quest de acesso `access_quest` | O Viajante perdeu a bagagem na ventania. Quem ajuda ouve dele a resposta sobre as cerejeiras. | O hanami. | Resposta do Jizō |
| Hub `hub` | Na barraca de chá do cruzamento, Navin liga o rastreador e mostra os três caminhos. | — | Rastreador |
| Linha A · Aço `line_a.*` | A tempestade apagou a forja, onde o espelho de bronze do santuário estava sendo polido. Puzzle: forjar na ordem certa (tamahagane, aquecer, dobrar, cobrir de argila grossa nas costas e fina no fio, temperar) até aparecer o hamon. O Ferreiro devolve o espelho e entrega uma katana. Decisão: o Samurai quer a lâmina já, pra enfrentar a tempestade. Forjar com calma, como manda o ofício, ou com pressa? | Tamahagane, hamon, daishō e samurais que viraram guardas na paz Tokugawa. | Espelho de bronze, katana, flag `forja_paciente` |
| Linha B · Mar e arroz `line_b.*` | A lanterna de pedra do cais apagou e os barcos não acham o porto. Puzzle: acender as lanternas na ordem certa pra guiar os barcos. A Agricultora explica o koku. Um barco traz um náufrago holandês, e a rede do Pescador traz a joia magatama. Decisão: acolher o náufrago e ajudá-lo a seguir viagem, ou entregá-lo às autoridades? | Arquipélago, peixe e arroz, o koku e o comércio limitado a Dejima. | Joia magatama, flag `acolheu_estrangeiro` |
| Linha C · Fé `line_c.*` | Os kami não respondem à Miko. Puzzle: a purificação no chōzuya (mão esquerda, mão direita, boca) e a subida pelo caminho de torii. O Ator de Nô mostra as máscaras; Navin lembra que, no mito, foi uma festa com dança que trouxe o sol de volta. Decisão: a Miko diz que só os kami acalmam a tempestade. Ouvir também o Monge do templo budista? | Kami, torii, purificação, Nô e a convivência entre xintoísmo e budismo. | Ramo de sakaki, flag `dois_caminhos` |
| Side quests `side.*` | **Casa de chá:** o Mestre explica a nijiriguchi e serve matcha. **Bambuzal:** o conto do cortador de bambu. **Cerejeiras:** um hanami com os moradores. | Cotidiano e arte. | Itens de batalha |
| Torii do Mar `sea_torii_gate` | O torii marca a entrada do espaço sagrado. Com os três objetos, a tempestade abre a ponte até a ilha. | O torii de Itsukushima. | Acesso à ilha |
| Topo da ilha `summit` | Diante da rocha sagrada envolta na shimenawa, o jogador pendura a joia em cima e o espelho no meio do ramo de sakaki, como no mito. | O mito da caverna. | A cena recriada |
| Duelo `battle` | Susanoo tranca o palco das oito tinas. Duelo de serenidade (seção 6). | Revisa a fase. | — |
| Desfecho `ending` | A tempestade passa, o sol volta e o Fuji aparece no horizonte. Susanoo entrega a Kusanagi: espelho, joia e espada, os três tesouros sagrados do imperador. Navin conta que, segundo a tradição, Susanoo compôs em Izumo o primeiro poema waka. O portal se abre no palco de pedra. | Os três tesouros e o Susanoo herói. | Fim da fase |

> Os mitos vêm do Kojiki (712) e do Nihon Shoki (720) e são contados como mitos. O mapa junta num vale lugares que ficavam longe uns dos outros, e o contexto base do nível já diz isso. Susanoo não é tratado como vilão: ele é impetuoso, mas também é o herói que venceu a serpente Yamata no Orochi. A dança do mito é citada sem detalhes.

## 4. Fragmentos e arma

| Linha | Item | Tipo | Descrição para o Blender | Efeito no duelo |
|---|---|---|---|---|
| A | Espelho de bronze | Fragmento (Linha A) | Disco de uns 20 cm, verso com relevos, frente polida com material metálico reflexivo. Precisa de um ponto de encaixe pra ser pendurado no meio do ramo de sakaki. | Lembrar do espelho. Forjou com calma: forte. Com pressa: o espelho sai mal polido e o Lembrar fica fraco |
| A | Katana | Arma (Linha A) | Já existe no modelo `Japan.glb`, com bainha preta, presa no obi do lado esquerdo. Sem modelo novo: só fica escondida até o fim da Linha A. | Atacar, sempre disponível e fraco contra a Fúria |
| B | Joia magatama | Fragmento (Linha B) | Contas curvas em forma de vírgula, verde-jade, num cordão; 3 a 5 cm cada. Ponto de encaixe pra ser pendurada no alto do ramo. | Lembrar da joia. Se acolheu o náufrago, ele distrai Susanoo por um turno |
| C | Ramo de sakaki | Fragmento (Linha C) | Galho de uns 50 cm com folhas verde-escuras, ovais e brilhantes, com dois pontos de encaixe (joia em cima, espelho no meio). | Lembrar do sakaki. Se ouviu o Monge, Miko e Monge também recuperam Serenidade |

Objetos de cenário dos puzzles, sem inventário: a argila e a bigorna da forja, as lanternas do cais, a concha do chōzuya.

A katana combina com o período Edo, quando os samurais usavam o par daishō (katana e wakizashi). Ela já está modelada na roupa japonesa; o que muda é que ela passa a aparecer só depois da Linha A, como a cimitarra na Mesopotâmia e a lança na Grécia.

## 5. Duelo contra Susanoo

Barras: **Fúria** (chefe) e **Serenidade** (jogador).

![Duelo](../img/japao-duelo.png)

```mermaid
%%{init: {'theme':'dark','themeVariables':{'fontFamily':'trebuchet ms, verdana, arial, sans-serif','fontSize':'14px','lineColor':'#a39b8e','primaryTextColor':'#ebe6dc','clusterBkg':'#201e1a','clusterBorder':'#4a453d','edgeLabelBackground':'#23211d'}}}%%
flowchart LR
  i(["Arena tranca"]):::hub --> p{"Turno do jogador"}:::dec
  p -->|Atacar com a katana| r["Resolve o efeito"]:::puz
  p -->|Lembrar: usa um objeto| r
  p -->|Item| r
  p -->|Perguntar| qq{"Acertou?"}:::dec
  qq -->|sim| r2["Golpe crítico"]:::rew
  qq -->|não| r
  r2 --> hp
  r --> hp{"Fúria do chefe zerou?"}:::dec
  hp -->|sim| v(["Vitória: Clear"]):::hub
  hp -->|não| t["Turno de Susanoo"]:::bat
  t --> hj{"Serenidade do jogador acabou?"}:::dec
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

- **Atacar** com a katana: sempre disponível, baixa pouco a Fúria.
- **Lembrar:** usa um objeto (espelho, joia ou sakaki) e baixa muito a Fúria.
- **Perguntar:** pergunta tirada dos fatos dos POIs. Acertar vale golpe crítico.
- **Item:** consumíveis opcionais das side quests (o matcha da casa de chá, por exemplo).
- Golpes de Susanoo: Tempestade sem fim, Expulsão do céu, Oito cabeças.

### Flags

- `forja_paciente`: com calma, o Lembrar do espelho é forte. Com pressa, o espelho sai mal polido e o Lembrar fica fraco.
- `acolheu_estrangeiro`: o Lembrar da joia traz o náufrago, que distrai Susanoo por um turno.
- `dois_caminhos`: o Lembrar do sakaki também recupera Serenidade.
- Nenhuma flag muda o final. Elas mudam a força dos objetos e algumas falas.

## 6. Contexto do Navin por nó (pause menu)

O menu e o chat são iguais em todas as fases (ver README). O que muda é o contexto liberado:

| Nó alcançado | Contexto liberado pro chat | Ainda escondido |
|---|---|---|
| Início | Persona, premissa, o mito da caverna, objetivo dos 3 objetos e as zonas do mapa | O conteúdo das linhas |
| Exploração e Jizō | Fatos dos POIs visitados, a pergunta do Jizō e onde achar a resposta | A resposta, se o jogador não viu |
| Hub | As 3 linhas, o NPC e a zona de cada uma | Os puzzles |
| Linha ativa | O problema da linha, os POIs que ajudam, a dica em dois níveis | A solução pronta |
| Linha completa | O que foi aprendido, a decisão tomada e o objeto | — |
| Torii do Mar | Quantos objetos o jogador tem e quais faltam | — |
| Ilha e duelo | A cena do sakaki, como funcionam os golpes e os itens | As respostas das perguntas do duelo |
| Fim | Resumo de tudo, os três tesouros e o primeiro waka | — |

## 7. Antes de implementar

### Conteúdo

- Os 17 nós do `Japan.asset` são todos de exploração: ainda não há quests, objetos nem decisões.
- O Viajante não tem diálogo, e o Náufrago holandês não existe.
- A estátua de Jizō precisa de interação (a pergunta).
- Modelos novos: espelho, magatama e ramo de sakaki. As ferramentas dos puzzles são objetos de cenário.
- A katana aparece na roupa desde o início.

### Sistemas e cena

- A cena é gerada pelo `JapanSceneBuilder`: edição manual na cena se perde no próximo build. NPCs, POIs e objetos novos entram pelo builder.
- Os dados do nível são criados uma vez e mantidos, então os nós novos podem ir direto no `Japan.asset`.
- Faltam os mesmos sistemas da Mesopotâmia: flags, portões condicionais, puzzles, inventário e duelo.
- A arena está desligada (`armed = 0`).

### Fatos a conferir antes de virar `facts`

- Jizō como protetor dos viajantes e o sakaki com tiras de papel nos rituais.
- O destino dado a náufragos estrangeiros no período Edo.
- A lista de fatos ainda não conferidos no fim do `Docs/JAPAN.md`.

### Fontes

- [Amaterasu (Wikipedia)](https://en.wikipedia.org/wiki/Amaterasu)
- [Susanoo-no-Mikoto (Wikipedia)](https://en.wikipedia.org/wiki/Susanoo-no-Mikoto)
- [Kusanagi no Tsurugi (Wikipedia)](https://en.wikipedia.org/wiki/Kusanagi_no_Tsurugi)
- [Yamata no Orochi (Wikipedia)](https://en.wikipedia.org/wiki/Yamata_no_Orochi)

---

**Notes for coding agents (English).** Node ids in section 3 are the ids to use in the level asset (`QuestNodeDefinition.id`). Player-facing text stays in PT-BR. Follow `Docs/WORKFLOW.md`; reuse the systems built for Mesopotamia (quest state, tracker, pause menu, `LevelSession.ReachNode`). Scenes generated by an editor builder must be changed through the builder, not by hand.
