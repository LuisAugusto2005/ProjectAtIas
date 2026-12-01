# Árvore de Quests do Brasil

> **Implementado em 2026-11-30**, e revisado no mesmo dia: o Portão de Cristal que barrava a cratera foi
> **removido** — a cratera entra-se a qualquer momento, o duelo pode ser tentado sem nada, e o que as quests
> dão é vantagem dentro da luta, não permissão de entrar. O documento técnico da fase é
> [../BRAZIL.md](../BRAZIL.md). Este arquivo é o roteiro: quests, rotas, minijogos, decisões e duelo. O contrato de
> implementação, com os ids dos nós e dos itens, está em [BRAZIL_NARRATIVE_SPEC.md](../BRAZIL_NARRATIVE_SPEC.md);
> onde os dois divergirem, **vale a spec**.

> Mesmo molde da Mesopotâmia e do Japão: um hub, três linhas em qualquer ordem e um duelo por turnos — mas
> **sem porta nenhuma**, e sem o puzzle final: a última missão da fase é o próprio duelo, e ela é dada quando as
> três linhas fecham. O GDD geral está em [GDD.md](GDD.md).

## 1. Mapa: zonas da cena

Coordenadas reais da cena gerada pelo `BrazilSceneBuilder` (norte = +Z, metros, spawn na origem).

| Zona | Coordenadas | O que tem na cena | NPC com diálogo | POI (Navin) | Papel na árvore |
|---|---|---|---|---|---|
| Clareira de chegada | x 0 · z 0 | Plataforma de pedra pintada de urucum e jenipapo, pedras fincadas, árvores marcantes, cinco trilhas | — | Mata Atlântica | Início e hub |
| Aldeia | x 0 · z 105 | Paliçada com três portões, cinco malocas, praça com fogueira e bancos, moquém, igaçabas de cauim, pilão, varais | Morubixaba, Pajé, Artesã, Ancião | Povos Tupi, Aldeia e Malocas, Pintura e Cerâmica, Língua Tupi | Linha C · Fogo · e as duas side quests da praça |
| Roça de mandioca | x 95 · z 105 | Mandiocal entre troncos queimados (coivara), casa de farinha: tipiti, rodo de ralar, cocho, forno de barro, cestos | Agricultora | Roça de Mandioca | Linha A · Terra |
| Porto de canoas | x −73 · z 108 | Canoas de casca e de tronco, uma canoa sendo feita, armadilhas de cestaria, abrigo | — | Rio e Canoas | Linha B · Água |
| Cachoeira | x −134 · z 234 | Rio caindo de um paredão de 30 m, poço, borrifo | — | Cachoeira da Serra | Linha B · Água · e a side quest das ervas |
| Lagoa e acampamento de pesca | x −112 · z −62 / −78 · z −54 | Redes em forquilhas, moquém, canoas, armadilhas, aguapés, taboas | Pescador | Rede de Dormir | Linha B · Água (decisão) |
| Ponte de tronco e mirante da pedra | x −88 · z 40 / −178 · z 18 | Tronco gigante caído atravessando o rio; pedra de granito de 32 m acima da copa, com rampa longa | — | Mata Atlântica (no alto) | Linha B · rota · e a side quest das ervas |
| Bosque de pau-brasil | x 55 · z −45 | Pau-brasis, toras derrubadas com o miolo vermelho, tocos | — | Pau-Brasil | Side quest do escambo |
| Cratera de Tupã | x 128 · z −112 | Buraco de 26 m: paredes de cristal roxo, rampa em espiral pela parede norte, três poças que brilham, monte de musgo com uma espiral; noite própria (lua, estrelas, vaga-lumes, relâmpagos) | — (Tupã, no monte, depois do duelo) | Cratera de Tupã | O duelo. **Sem porta**: entra-se a qualquer momento |

## 2. Árvore de decisão

![Árvore da fase](../img/brasil-arvore.png)

```mermaid
%%{init: {'theme':'dark','themeVariables':{'fontFamily':'trebuchet ms, verdana, arial, sans-serif','fontSize':'14px','lineColor':'#a39b8e','primaryTextColor':'#ebe6dc','clusterBkg':'#201e1a','clusterBorder':'#4a453d','edgeLabelBackground':'#23211d'}}}%%
flowchart TD
  S(["Início da fase<br/>clareira das cinco trilhas"]):::hub
  N1["Navin mostra o trovão<br/>a sudeste, com o céu limpo"]:::dlg
  subgraph EXO ["Exploração: a mata toda aberta, em qualquer ordem"]
    direction LR
    O1["Aldeia e praça"]:::exp
    O2["Roça e casa de farinha"]:::exp
    O3["Rio, lagoa, cachoeira"]:::exp
    O4["Bosque de pau-brasil"]:::exp
  end
  Q0["Quest 1 · descoberta · passo 1<br/>pergunte na aldeia<br/>o que está acontecendo"]:::dlg
  PJ["Quest 1 · passo 2<br/>o Pajé diz o que o ritual pede:<br/>o que a terra dá, o que a água traz,<br/>o que o fogo acaba"]:::dlg
  H(("Hub: praça da aldeia<br/>rastreador liga")):::hub
  NAV["Pause menu a qualquer momento:<br/>chat com o Navin sobre o nó atual"]:::dlg
  S --> N1 --> EXO
  N1 --> Q0 --> PJ --> H
  EXO -.->|opcional, em qualquer ordem| Q0
  NAV -.-> H
  subgraph LA ["Linha A · Terra · Leste"]
    A1["Agricultora<br/>o cauim azedou nas igaçabas"]:::dlg
    A2{"Abrir roça nova na mata<br/>ou voltar à roça velha?"}:::dec
    A3["Minijogo: a farinha<br/>(Sequence)"]:::puz
    A4[/"Igaçaba de cauim<br/>flag mata_poupada"/]:::rew
    A1 --> A2 --> A3 --> A4
  end
  subgraph LB ["Linha B · Água · Oeste e Noroeste"]
    B1["Pescador<br/>o remanso da lagoa parou<br/>e entrega a cabaça vazia"]:::dlg
    B3["Minijogo: pescar o que restou<br/>no fundo do remanso (Fishing)"]:::puz
    B4["Subir o rio até a nascente<br/>e encher a cabaça"]:::exp
    B2{"De volta ao Pescador:<br/>deixar o remanso em paz<br/>ou tirar o peixe que ficou?"}:::dec
    B5[/"Cabaça de água da nascente<br/>arco e flecha · flag remanso_poupado"/]:::rew
    B1 --> B3 --> B4 --> B2 --> B5
  end
  subgraph LC ["Linha C · Fogo · Norte"]
    C1["Artesã<br/>a fogueira da praça não pega<br/>e a peça não queima"]:::dlg
    C2["Buscar barro no barranco<br/>e a cabaça do maracá"]:::exp
    C3["Minijogo: urucum e jenipapo<br/>sobre o fundo branco (Mosaic)"]:::puz
    C4{"O Pajé canta sozinho<br/>ou a aldeia vai junto?"}:::dec
    C5[/"Maracá<br/>flag festa_da_aldeia"/]:::rew
    C1 --> C2 --> C3 --> C4 --> C5
  end
  H --> A1
  H --> B1
  H --> C1
  SQ["Side quests opcionais<br/>escambo, nomes da mata, ervas da pedra"]:::exp
  H -.-> SQ
  G2{"Quest 3 · trovao<br/>as TRÊS linhas prontas?<br/>(showWhenNodes)"}:::dec
  A4 --> G2
  B5 --> G2
  C5 --> G2
  G2 -->|falta alguma: missão escondida| H
  G2 -->|sim: a missão aparece| E1["Descer a rampa<br/>até o fundo da cratera"]:::dlg
  H ==>|"a cratera NUNCA está trancada:<br/>dá para descer e tentar a qualquer momento"| E1
  E1 --> AR{"Arena tranca<br/>BossArena"}:::dec
  AR --> BT[["Duelo contra Tupã"]]:::bat
  A4 -.->|"Lembrar"| BT
  B5 -.->|"Lembrar"| BT
  C5 -.->|"Lembrar"| BT
  SQ -.->|consumíveis| BT
  A2 -.->|flag| BT
  B2 -.->|flag| BT
  C4 -.->|flag| BT
  BT -->|derrota| RS["Volta ao pé da rampa<br/>ResetArena · nada se perde"]:::dlg
  RS --> E1
  BT -->|vitória| Z["O trovão se afasta<br/>a noite da cratera amanhece"]:::rew
  Z --> END(["Portal no monte<br/>volta ao planeta"]):::hub
  classDef hub fill:#3a3020,stroke:#d6b04f,color:#f3e6c4
  classDef dlg fill:#1d2a3d,stroke:#7fa7e0,color:#dfe8f5
  classDef exp fill:#22301a,stroke:#9cbf72,color:#e3eed8
  classDef puz fill:#3a2214,stroke:#d98a5f,color:#f6dfd2
  classDef dec fill:#3a3208,stroke:#e0c24a,color:#fff3b0
  classDef rew fill:#2b1f40,stroke:#a98be0,color:#e9e2f4
  classDef bat fill:#4a1f1a,stroke:#e06a50,color:#ffe9e2
```

A mata toda está aberta desde o primeiro minuto, em qualquer ordem: a aldeia, a roça, o rio, a lagoa e o bosque de
pau-brasil são **lugares**, não etapas — **e a cratera também**. A fase não tem nenhuma porta trancada: a rampa
desce até o fundo desde o primeiro minuto e quem quiser pode ir enfrentar Tupã sem nada na mão.

O que a fase controla não é a entrada, é **quando a missão é dada e com o que o jogador chega**. "Enfrentar Tupã"
só aparece no rastreador quando as três linhas fecham (`showWhenNodes`), e cada linha fechada é uma vantagem
dentro da luta: cada fragmento é um "Lembrar", cada decisão é o bónus ou o contragolpe daquele "Lembrar", as side
quests são o comando "Itens" e cada nó de ensino alcançado é uma pergunta a mais no "Perguntar". Quem desce de
mãos vazias só tem Atacar contra uma barra de 240 — e perder não custa nada: a arena devolve o jogador ao pé da
rampa. É a lógica de Uruk sem a tranca do Eanna.

## 3. Roteiro: A Noite que não Acaba

**Premissa.** A Mata Atlântica no litoral do Brasil, por volta de 1500, quando chegaram os primeiros europeus. A
aldeia é inspirada, de forma simplificada, nos povos de língua tupi da costa, como os tupinambás, pelos relatos do
século XVI e por estudos posteriores; não representa um povo específico, e o contexto base da fase já diz isso.

A IA que recria a região se instalou na cratera a sudeste e **vestiu o nome que as pessoas dão ao trovão**. Lá é
sempre noite e o trovão ressoa com o céu limpo. Desde que começou, a mata saiu de prumo: o remanso da lagoa parou,
a fogueira da praça não pega e o cauim azedou nas igaçabas.

> **Sobre o nome.** Navin é explícito, e nenhuma fala da fase diz o contrário: Tupã é um nome ligado ao trovão em
> tupi e guarani. Numa carta de 1549, o padre Nóbrega escreveu que os tupinambás chamavam o trovão de Tupã; depois,
> jesuítas como Anchieta passaram a usar o nome para o Deus cristão ao ensinar em tupi, e por isso os historiadores
> discutem o que o nome queria dizer antes disso. Em muitas tradições guarani, o criador é Nhanderu. O chefe da fase
> **não** é "o deus supremo dos tupis": é a IA usando um nome emprestado, e o Navin diz isso na cara dela.

### Elenco

| Personagem | Asset na cena | Papel na história |
|---|---|---|
| Navin | `Navig` | O Navigator, igual em todas as fases. |
| Tupã | novo (chefe) | A IA que tomou a cratera e o nome do trovão. Não é vencida na força. |
| Morubixaba | `Morubixaba` | Hub. O chefe que reúne a praça; a decisão da festa passa por ele. |
| Pajé | `Pajé` | Diz o que o ritual pede e fecha a Linha C. A decisão de quem canta é dele. |
| Artesã | `Artesã` | Linha C. Urucum, jenipapo, barro e o fogo que queima a peça. |
| Agricultora | `Agricultora` | Linha A. Coivara, mandioca-brava, tipiti e o cauim. |
| Pescador | `Pescador` | Linha B. Canoa, armadilhas, moquém; entrega o arco e flecha. |
| Ancião | `Ancião` | Side quest dos nomes da mata. |
| Marinheiros | novo | Side quest do escambo, no bosque de pau-brasil. |

### Nó por nó

| Nó | O que acontece | O jogador aprende | Sai com |
|---|---|---|---|
| `start` | Navin acorda o jogador na plataforma pintada da clareira. A sudeste, trovão com o céu limpo. | Onde e quando estamos. | Objetivo principal |
| `explore.*` (12 nós, já existem) | Mata Atlântica, povos tupi, aldeia, pintura, língua, roça, rio, rede, pau-brasil, cachoeira, cratera. Opcionais, em qualquer ordem. | Os fatos dos 11 POIs. | Perguntas do duelo |
| `aldeia.news` | A aldeia fica logo ao norte do spawn, e é para lá que o jogador olha. Ele pergunta a qualquer uma das seis pessoas o que está acontecendo, e cada uma responde do seu canto: o cauim azedou, o fogo da praça não pega, o remanso parou. Todas apontam o sudeste — e todas apontam o Pajé. | Que o trovão não é chuva: ficou, e mexeu com a vida de todo mundo. | **Fim do primeiro passo** |
| `explore.cratera` (já existe) | O jogador chega à beira da cratera e o POI narra. Nada o barra: a rampa em espiral desce até o fundo, e Tupã está lá. | A cratera tem noite própria. | — |
| `paje.ritual` | O Pajé, diante da maloca do norte, diz o que o ritual pede: o que a terra dá, o que a água traz e o que o fogo acaba. **Fim da quest `descoberta`**, e as três linhas abrem. | O maracá e os cantos. | Hub e rastreador |
| `line_a.*` · **Terra** | O cauim azedou nas igaçabas e a roça não rende. A Agricultora precisa de massa de mandioca nova. Decisão na coivara: queimar um trecho de mata virgem, que dá raiz grande e rápida, ou voltar à roça velha e esperar a capoeira. Na casa de farinha, a farinha inteira na ordem certa (**Sequence**): ralar, encher o tipiti, puxar a ponta, torrar. | Coivara, mandioca-brava e o ácido cianídrico, o tipiti, a farinha, o cauim e as igaçabas. | `fragment_a` **Igaçaba de cauim**, flag `mata_poupada` |
| `line_b.*` · **Água** | O remanso da lagoa parou e o peixe sumiu. Decisão na lagoa: deixar o remanso parado em paz e subir o rio para pescar longe, ou armar as cestarias ali e tirar o peixe que ficou. A água boa só vem da nascente, e o puzzle é a **pesca** (**Fishing**, no estilo do Stardew Valley): o peixe que restou está no fundo e não se deixa segurar, porque o remanso está morrendo — e é por isso que a cabaça da nascente é o remédio, não o pré-requisito. | Canoas de casca e de tronco, armadilhas, moquém, e que a floresta protege as nascentes. | `fragment_b` **Cabaça de água da nascente**, o **arco e flecha**, flag `remanso_poupado` |
| `line_c.*` · **Fogo** | A fogueira da praça não pega e a peça da Artesã não queima. Rota: barro no barranco do rio, cabaça para o corpo do maracá, sementes do mandiocal. Pintura em vermelho de urucum e preto de jenipapo sobre o fundo branco (**Mosaic**) e a queima. Decisão do Pajé: ele canta sozinho diante da cratera, como sempre, ou a aldeia inteira vai junto, com cauim e festa na praça. | Urucum, jenipapo, o sentido dos desenhos, a cerâmica tupiguarani, o maracá e a praça como lugar das reuniões e das festas. | `fragment_c` **Maracá**, flag `festa_da_aldeia` |
| `side.escambo.*` | Marinheiros desembarcaram no bosque e querem toras de ibirapitanga em troca de machados e facas. **Receipt**: a conta do escambo. Decisão `escambo`. | Pau-brasil, ibirapitanga, a tinta vermelha, o escambo e a origem do nome do país. | `item.peixe` |
| `side.nomes.*` | Na roda de bancos, o Ancião pede que o jogador diga os nomes da mata: tucano, arara, tatu, capivara, jacaré, mandioca. Só diálogo. | Palavras tupi no português, a língua geral e o nheengatu. | `item.farinha` |
| `side.ervas.*` | O Pajé manda buscar as folhas que só nascem na pedra alta, acima da copa; a subida é pela rampa do mirante. | O que o pajé faz e a mata vista de cima. | `item.ervas` |
| `battle` | Duelo contra Tupã no fundo da cratera (seção 5). Exige **só `start`**: a luta está de pé desde o primeiro minuto. A missão é que espera as três linhas. | Revisa a fase. | — |
| `ending` | O trovão se afasta e a noite da cratera amanhece: o primeiro sol dentro do buraco. Navin conta a discussão dos historiadores sobre o nome e fecha com o fato que a fase guardou para o fim: os povos indígenas não ficaram no passado — no Censo de 2022 cerca de 1,7 milhão de pessoas se declararam indígenas; o Censo de 2010 contou 305 povos e 274 línguas. O portal abre no monte. | Que a fase falava de gente viva. | Fim da fase |

## 4. Objetos, arma e decisões

| Linha | Objeto | Tipo | Descrição para o Blender | Efeito no duelo |
|---|---|---|---|---|
| A · Terra | Igaçaba de cauim | `fragment_a` | Pote de barro grande e bojudo, uns 40 cm, pintado de vermelho e preto sobre fundo branco, boca larga e tampa de folha. | Lembrar da terra. `mata_poupada`: forte. Mata nova queimada: o cauim azedou, fraco, e Tupã revida. |
| B · Água | Cabaça de água da nascente | `fragment_b` | Cabaça de uns 25 cm com gargalo, cordão de fibra de tucum, rolha de sabugo, molhada. | Lembrar da água. `remanso_poupado`: forte. Mandou esvaziar o remanso: a água lembra de um lugar que se deixou morrer, fraca. |
| B · Água | Arco e flecha | Arma | **Já existe** na roupa `PlayerBrazil`, nas costas. Sem modelo novo: só fica escondido até `line_b.complete`. | Atacar: sempre disponível, baixa pouco o Trovão. |
| C · Fogo | Maracá | `fragment_c` | Cabaça num cabo de uns 40 cm, sementes dentro, penas amarradas no topo, corpo pintado de vermelho e preto. | Lembrar do fogo. `festa_da_aldeia`: também devolve Coragem. Pajé sozinho: bate mais forte, mas não cura. |

Itens de missão (sacola, um ou vários, devolvidos ao usar): `item.raizes` (raízes de mandioca), `item.barro`, `item.cabaca` (vazia), `item.sementes`, `item.folhas`,
`item.toras`. Itens guardados (`keptItem`): `item.arco`, `item.peixe`, `item.farinha`, `item.ervas`.

Objetos de cenário dos puzzles, sem inventário: o tipiti e o rodo da casa de farinha, as varas e o fogo da canoa, o
forno da Artesã, o monte de musgo da cratera.

### As três decisões (mais a do escambo)

| Flag | Opção A | Opção B | Onde ecoa |
|---|---|---|---|
| `mata_poupada` | Voltar à roça velha e esperar a capoeira: mais caminhada, cauim bom. | Queimar um trecho de mata virgem: rápido, e a Agricultora comenta que a mata não volta no mesmo ano. | Agricultora e Morubixaba (`echo.a`) |
| `remanso_poupado` | Deixar o remanso em paz e pescar rio acima: mais remo, menos peixe. | Armar as cestarias no remanso parado e tirar o que ainda há. | Pescador e Pajé (`echo.b`) |
| `festa_da_aldeia` | A aldeia inteira vai junto, com cauim e festa na praça. | O Pajé canta sozinho, como sempre. | Pajé e Artesã (`echo.c`) |
| `escambo` | Fazer a troca: toras por machados e facas. | Recusar e mandar os marinheiros embora. | Ancião (`echo.escambo`) |

Nenhuma flag muda o final. Elas mudam a força dos objetos no duelo e algumas falas, como no Japão e em Uruk.

## 5. Duelo contra Tupã

Barras: **Trovão** (chefe) e **Coragem** (jogador).

![Duelo](../img/brasil-duelo.png)

```mermaid
%%{init: {'theme':'dark','themeVariables':{'fontFamily':'trebuchet ms, verdana, arial, sans-serif','fontSize':'14px','lineColor':'#a39b8e','primaryTextColor':'#ebe6dc','clusterBkg':'#201e1a','clusterBorder':'#4a453d','edgeLabelBackground':'#23211d'}}}%%
flowchart LR
  i(["Arena tranca"]):::hub --> p{"Turno do jogador"}:::dec
  p -->|Atacar com o arco| r["Resolve o efeito"]:::puz
  p -->|Lembrar: usa um objeto| r
  p -->|Item| r
  p -->|Perguntar| qq{"Acertou?"}:::dec
  qq -->|sim| r2["Golpe crítico"]:::rew
  qq -->|não| r
  r2 --> hp
  r --> hp{"Trovão zerou?"}:::dec
  hp -->|sim| v(["Vitória: Clear"]):::hub
  hp -->|não| t["Turno de Tupã"]:::bat
  t --> hj{"Coragem do jogador acabou?"}:::dec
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

- **Atacar** com o arco e flecha: sempre disponível, baixa pouco o Trovão.
- **Lembrar:** usa um dos objetos (igaçaba, cabaça, maracá) e baixa muito. Um por luta.
- **Perguntar:** pergunta tirada dos `facts` dos POIs, presa ao nó de exploração que a ensinou. Acertar vale golpe
  crítico; o duelo guarda a última pergunta para o fim (`finalQuestion`).
- **Item:** os consumíveis das side quests (peixe moqueado, farinha, ervas).
- Golpes de Tupã, por fase: `Trovão sem nuvem` (`Storm`), `Relâmpago` (`Strike`), `Noite sem fim` (`Wall`),
  `Vento da serra` (`Gale`). Três fases, com perguntas entre elas.

### Desfecho

Tupã não cai na força: quando o Trovão zera, o estrondo se afasta serra acima e a noite da cratera abre no primeiro
amanhecer. O chefe reconhece que o nome não era dele. O portal abre no monte de musgo.

## 6. Contexto do Navin por nó (pause menu)

O menu e o chat são iguais em todas as fases (ver [GDD.md](GDD.md)). O que muda é o contexto liberado:

| Nó alcançado | Contexto liberado pro chat | Ainda escondido |
|---|---|---|
| `start` | Persona, premissa, as zonas do mapa e o trovão a sudeste | Que o ritual existe |
| `explore.*` | Fatos dos POIs visitados | O conteúdo das linhas |
| `paje.ritual` | As três linhas, o NPC e a zona de cada uma, e que a cratera já está aberta | Os puzzles |
| Linha ativa | O problema da linha, os POIs que ajudam, a dica em dois níveis | A solução pronta |
| Linha completa | O que foi aprendido, a decisão tomada e o objeto | — |
| `battle` | Quantos objetos o jogador tem e o que cada um vale na luta, os golpes e os itens | As respostas das perguntas |
| `ending` | Resumo da fase, a discussão sobre o nome Tupã e os números do Censo | — |

## 7. Antes de implementar

### Conteúdo

- Os 12 nós do `Levels/Brazil.asset` são todos de exploração: não há quests, itens, flags nem decisões.
- **Conteúdo novo que a cena não tem:** os marinheiros do escambo (NPC novo, no molde do `Castaway` do Japão); o
  props de interação para o tipiti, a canoa pela metade, o barranco de barro e o forno da Artesã.
- Modelos novos: igaçaba, cabaça e maracá. O arco e flecha já está na roupa.
- As seis pessoas ganham `farewell` e `NpcAside` no modelo da Mesopotâmia, que é a versão mais nova.

### Sistemas e cena

- A cena é gerada pelo `BrazilSceneBuilder`: edição manual se perde no próximo build. Tudo entra pelo builder ou por
  um menu de setup (`Atlas > Brazil > ...`), como no Japão.
- A arena da cratera está **desarmada** (`armed = false`, `BrazilSceneBuilder.Crater.cs`), e os `gates`,
  `fightBlockers`, `bossSpawnPoint` e `playerStartPoint` já estão ligados.
- Falta no nível: `Brazil_NavMesh.asset` (o `QuestTrailSetup.AddTo` resolve), `Levels/BrazilBattle.asset`, uma
  `LevelConfig` do Brasil no `BattleSetup`, ícones de item, e a pasta `Audio/Musics/Brazil` está vazia — a entrada
  do Brasil no `MusicLibrary.asset` existe sem nenhum clipe.
- Registrar a fase no `LevelPlaythroughTests.Levels()` (uma linha) e copiar o `JapanSceneWiringTests` para um
  `BrazilSceneWiringTests`.
- Quatro estações, uma por linha mais a do escambo: `Sequence` (farinha, no tipiti), `Fishing` (pesca, no
  Pescador), `Mosaic` (pintura, na Artesã), `Receipt` (escambo, nos Marinheiros). Nenhuma é dona do próprio
  alvo. O `Fishing` é um tipo **novo**, acrescentado ao fim do enum para esta fase (nunca no meio: o kind é
  serializado como int em todas as cenas); o `Balance` ficou sendo só o shaduf de Uruk.

### Fatos a conferir antes de virar fala — `TODO(facts)`

Os `facts` dos 11 POIs de `BrazilContent.cs` são a base, e tudo neste roteiro sai deles. Estes três pontos **não**
estão nos POIs e precisam de conferência com o time antes de entrar em qualquer fala:

- A roça velha deixada em descanso (a "capoeira") e o tempo que a mata leva para voltar. O POI da roça descreve a
  coivara e o plantio, mas não o pousio — e a decisão da Linha A depende dele.
- O preparo do cauim. A fala atual do Morubixaba diz "bebida fermentada que as mulheres preparam"; o roteiro não vai
  além disso, e não deve ir sem conferir.
- Quem derrubava e carregava as toras no escambo — o POI do pau-brasil diz que os portugueses davam ferramentas e
  objetos aos indígenas, que cortavam e carregavam os troncos; qualquer detalhe a mais precisa de fonte.

### Fontes

Os relatos e estudos já citados em [../BRAZIL.md](../BRAZIL.md): Hans Staden (1557), Jean de Léry (1578), as cartas
jesuíticas (Nóbrega, 1549; Anchieta), a carta de Pero Vaz de Caminha (1500) e os Censos do IBGE de 2010 e 2022.

---

**Notes for coding agents (English).** Node ids in section 3 are the ids to use in `Levels/Brazil.asset`
(`QuestNodeDefinition.id`). Player-facing text stays in PT-BR. Follow `Docs/WORKFLOW.md` and reuse the systems built
for Mesopotamia and Japan (quest state, tracker, pause menu, `LevelSession.ReachNode`, `MinigameStation`,
`BattleDefinition`, `DialogueAuthoring.Talk`). The scene is generated by `BrazilSceneBuilder`, so every scene change
goes through the builder or an `Atlas > Brazil > ...` setup menu, never by hand. Tupã is the AI wearing the name
people give the thunder, never "the supreme Tupi god": keep the framing of `Docs/BRAZIL.md`.
