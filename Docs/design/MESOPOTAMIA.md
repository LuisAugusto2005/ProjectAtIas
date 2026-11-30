# Árvore de Quests de Uruk

> Fluxo da fase de Uruk montado sobre a cena `Mesopotamia.unity` da main. Cada nó da árvore é um tipo de etapa amarrado a uma zona real do mapa, e o roteiro preenche esses nós com a história de Gilgamesh.

Versão visual: [artefato em modo escuro](https://claude.ai/artifact/3EPfvhKzo1ir8wnw2F94H8) e imagens em `Docs/img/mesopotamia-*.png`. O GDD geral está em [README.md](README.md).

## 1. Mapa: zonas da cena

| Zona | Coordenadas | O que tem na cena | NPC com diálogo | POI (Navin) | Papel na árvore |
|---|---|---|---|---|---|
| Chegada | x 0 · z 0 | Plataforma inicial, portão do deserto, Navin nasce do lado do jogador | Navin | — | Início e objetivo |
| Porto | x 20 · z −24 | 4 cais, barcos de junco, potes, caixotes e barris; pote de betume no cais do leste | Barqueiro | Porto de Uruk | Exploração opcional e quest de acesso |
| Portão | x −6 · z 16 | Muralha com 61 trechos, 19 torres e 3 portões | Guarda do Portão | Muralhas de Uruk | Portão de entrada |
| Olaria | x −44 · z 6 | Tijolos secando ao sol; forma de tijolo (side quest) | — | Olaria | Exploração opcional |
| Mercado | x −10 · z 32 | Poço; Guia antigo por perto | Mercador, Moradora das Tâmaras | Mercado | Hub |
| Bairros | x −8 · z 62 | 15 quarteirões de tijolo, 47 moradores animados | — | Casas de Tijolo de Barro | Cotidiano |
| Leste | x 47 · z 95 | Casa das Tábuas, mesa do Escriba (2,4 m); argila na margem do canal, 23 m a leste (x 68 · z 96) | Escriba | Casa das Tábuas, Canais da Cidade | Linha A · Escrita |
| Nordeste | x 131 · z 164 | 24 campos de cevada, canal de irrigação, o shaduf (minijogo do equilíbrio); balde no posto do portão leste, 18 m dali (x 119 · z 150) | Agricultor | Canais e Campos de Cevada | Linha B · Cevada |
| Oeste | x −95 · z 26 a 150 | Aldeia de junco (rio abaixo, é sobre ela que o `partilha` decide), Distrito de Anu com terraço, Templo Branco e altar, Eufrates além do portão oeste | Sacerdote de Anu | Casa de Junco, Templo Branco, Rio Eufrates | Linha C · Céu |
| Eanna | x −8 · z 110 | Pátio, colunatas, braseiros, mosaico de cones, muros e portão; braseiro diante do portão (fonte das brasas) | Sacerdotisa (diante do portão, depois no pátio), Porteiro do Eanna | Eanna, Zigurate do Eanna | Portão final e antecâmara |
| Arena | x −8 · z 136 | BossArena com portão que sobe, barreiras e pontos de chefe e jogador (desligada) | — | — | Duelo |
| Zigurate | x −8 · z 184 | Escadarias, rampas e o Santuário e Portal no topo | Gilgamesh e Barqueiro no topo, depois do duelo | — | Desfecho e saída da fase |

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
  G1["Portão da cidade, sempre aberto<br/>Guarda do Portão pergunta por orgulho"]:::dlg
  Q0["Quest de acesso<br/>Barqueiro no Porto"]:::dlg
  H(("Hub: Mercado<br/>rastreador liga")):::hub
  NAV["Pause menu a qualquer momento:<br/>chat com o Navin sobre o nó atual"]:::dlg
  S --> N1 --> H
  N1 -.->|opcional| EXO
  N1 -.->|opcional| G1
  EXO -.->|dá a resposta| G1
  G1 -.->|ainda não sabe| Q0
  Q0 -.-> G1
  NAV -.-> H
  subgraph LA ["Linha A · Leste · Escrita"]
    A1["NPC Escriba<br/>as tábuas estão se apagando"]:::dlg
    A2["Rota: argila fresca<br/>da margem do canal até a mesa"]:::exp
    A3["Minijogo: recibo de rações<br/>sinais 1, 10 e 60"]:::puz
    A4{"Copiar a verdade<br/>ou a ordem do rei?"}:::dec
    A5[/"Fragmento da escrita<br/>forte ou fraco · flag memoria_fiel"/]:::rew
    A1 --> A2 --> A3 --> A4
    A4 -->|verdade| A5
    A4 -->|ordem do rei| A5
  end
  H --> A1
  subgraph LB ["Linha B · Nordeste · Cevada"]
    B1["NPC Agricultor<br/>os canais pararam"]:::dlg
    B2["Rota: balde de junco<br/>no posto do portão leste"]:::exp
    B3["Minijogo: equilibrar a viga<br/>do shaduf até o sulco encher"]:::puz
    B4{"Dividir a água<br/>com a aldeia de junco?"}:::dec
    B5[/"Fragmento da cevada + cimitarra<br/>flag partilha"/]:::rew
    B1 --> B2 --> B3 --> B4
    B4 -->|divide| B5
    B4 -->|não divide| B5
  end
  H --> B1
  subgraph LC ["Linha C · Oeste · Céu"]
    C1["NPC Sacerdote de Anu<br/>o templo apagou"]:::dlg
    C2["Rota: brasas do braseiro<br/>diante do portão do Eanna"]:::exp
    C3["Reacender o altar de Anu<br/>sem correr"]:::puz
    C4{"Contar que ouviu<br/>também a Sacerdotisa?"}:::dec
    C5[/"Fragmento do céu<br/>flag ouviu_os_dois"/]:::rew
    C1 --> C2 --> C3 --> C4
    C4 -->|ouve os dois| C5
    C4 -->|só o Sacerdote| C5
  end
  H --> C1
  SQ["Side quests opcionais<br/>moradores, olaria, mercado, aprendiz"]:::exp
  H -.-> SQ
  G2{"Portão do Eanna<br/>tem ao menos 1 fragmento?"}:::dec
  A5 --> G2
  B5 --> G2
  C5 --> G2
  G2 -.->|volta pelos outros| H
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
  Z --> END(["O convite do rei<br/>no topo do zigurate, portal, volta ao planeta"]):::hub
  classDef hub fill:#3a3020,stroke:#d6b04f,color:#f3e6c4
  classDef dlg fill:#1d2a3d,stroke:#7fa7e0,color:#dfe8f5
  classDef exp fill:#22301a,stroke:#9cbf72,color:#e3eed8
  classDef puz fill:#3a2214,stroke:#d98a5f,color:#f6dfd2
  classDef dec fill:#3a3208,stroke:#e0c24a,color:#fff3b0
  classDef rew fill:#2b1f40,stroke:#a98be0,color:#e9e2f4
  classDef bat fill:#4a1f1a,stroke:#e06a50,color:#ffe9e2
```

A exploração fora da muralha é opcional, e o portão da cidade também: ele fica aberto desde o primeiro minuto, e quem quiser entra direto. O Guarda do Portão pergunta por orgulho, não por ofício. Quem visita a muralha ou a olaria chega sabendo a resposta (tijolos de barro secos ao sol; a tradição diz que foi Gilgamesh) e o guarda o trata como gente de casa; quem erra cai numa quest curta e opcional com o Barqueiro: buscar o pote de betume no cais para vedar o barco de junco dele, e ele conta a resposta. Ninguém fica preso nem atrás de uma conversa, e o jogador aprende que explorar rende informação útil.

Cada linha é uma **rota** (o NPC diz do que precisa, a coisa está em outro lugar, e a caminhada é o conteúdo). Só dois minijogos, onde o próprio fato é o quebra-cabeça: o recibo de rações (linha A) e o mosaico de cones (final). As decisões só aparecem depois do trabalho da linha, e toda fala tem uma saída sem condição ("Ainda não sei").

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
| Mercador | `Merchant` | Hub: lápis-lazúli de montanhas distantes e cobre de fora. Empresta o jarro d'água (troca pelo selo). |
| Escriba | `Scribe` | Linha A, a escrita como memória. Também conta como se aprende o ofício (o Aprendiz saiu: repetia o mestre na mesma mesa). |
| Agricultor | `Farmer` | Linha B, a cevada, a água e quem pertence à cidade. Entrega a cimitarra. |
| Sacerdote de Anu | `Priest of Anu` | Linha C, o céu e os deuses. |
| Sacerdotisa de Inanna | `Priestess` | A outra versão do mito na Linha C e quem prepara o duelo no pátio. |
| Porteiro do Eanna | `Temple Guard` | Portão final: reconhece o lápis-lazúli do santuário e abre com um pedaço que seja. |
| Moradores | 47 `Morador`; a `Moradora das Tâmaras` (`Resident`) perto do mercado | Cotidiano; a moradora dá tâmaras. |

### Nó por nó

Ids finais em `Docs/MESOPOTAMIA_NARRATIVE_SPEC.md` §3. Texto dos nós e dos diálogos: `Editor/Mesopotamia/MesopotamiaContent.cs` (fonte única; **Atlas > Mesopotamia > Update All Content** grava nos assets).

| Nó | Como se alcança | O jogador aprende | Sai com |
|---|---|---|---|
| `start` | Começo da cena. Navin, com texto fixo (`navigatorLine`): Uruk por volta de 2700 a.C., o rei virou Gilgamesh, perdeu Enkidu, tem medo da morte, congelou a cidade. Pede os 3 pedaços da tábua. | Onde e quando estamos. | Objetivo principal |
| `explore.harbor/walls/brickworks/date_palms` (opcionais) | Entrar no POI. **Porto:** barcos de junco vedados com betume. **Muralha:** tijolos de barro secos ao sol; a tradição diz que foi Gilgamesh. **Olaria:** tijolo seco ao sol. **Tamareiras:** tâmaras do dia a dia. | Materiais de uma cidade com pouca pedra e pouca madeira. | Resposta do portão |
| `city_gate` (opcional) | Resposta certa ao Guarda do Portão: "tijolos de barro secos ao sol; a tradição diz que foi o rei Gilgamesh". O portão nunca está trancado — o que se ganha é o respeito dele. | Reforça o fato. | O guarda passa a tratar o jogador como gente de casa |
| `access_quest` | Resposta errada ou "Não sei". O Barqueiro precisa do pote de betume (cais do leste) para vedar o barco de junco; depois conta a resposta e diz que já levou "um rei triste até o fim do mundo, e de volta". | O rio como estrada. | Resposta do portão |
| `gilgamesh.door` | Entrar no adro do Eanna (POI `uruk_eanna`). Nó de cena, sem objetivo. | — | O portão do Eanna **fecha** e o Porteiro fala sozinho |
| `gilgamesh.porter` | O fim da fala livre do Porteiro (ou a opção "Eu vim falar com o rei." no diálogo dele). | Nesta casa só entra quem sabe de Uruk; há três lugares onde se aprende. | Missão 1 concluída; as três linhas abrem |
| `hub` | Entrar no mercado. Não espera o guarda: depende só de `start`. | Comércio com terras distantes. | Rastreador com as 3 linhas |
| `line_a.contact → clay → puzzle → complete` | Falar com o Escriba; pegar argila na margem do canal (23 m a leste da mesa) e pôr na mesa dele; minijogo do recibo de rações (entalhe pequeno 1, círculo 10, entalhe grande 60); decisão: gravar a verdade ou a ordem do rei de que ele nunca vai morrer. | A escrita protocuneiforme, de tábuas achadas no Eanna, nasceu para fazer contas; a base 60 sobrevive nos minutos e nos graus (Navin). | `fragment_a`, flag `memoria_fiel` |
| `line_b.contact → water → complete` | Falar com o Agricultor; buscar o balde de junco no posto do portão leste (18 m); minijogo do shaduf: segurar esquerda e direita para manter a viga no fio até o sulco encher; ele conta que Enkidu, criado entre os animais, passa a viver entre as pessoas quando os pastores lhe dão pão e cerveja; decisão: dividir a água com a aldeia de junco, rio abaixo? | Irrigação, o shaduf que levanta a água de um nível para o outro, cevada como base da comida. | `fragment_b`, `item.scimitar` (Navin comenta o anacronismo), flag `partilha` |
| `line_c.contact → lit → complete` | Falar com o Sacerdote de Anu (Anu mandou o Touro do Céu a pedido de Inanna; ele culpa o santuário dela); levar brasas do braseiro **diante do portão do Eanna** até o altar, andando; decisão: aceitar a versão dele ou contar que ouviu também a Sacerdotisa (só aparece depois de falar com ela, diante do portão). | Anu, Inanna, mitos com mais de uma versão. | `fragment_c`, flag `ouviu_os_dois` |
| `side.brickworks` | Usar a forma de tijolo na olaria. | Tijolo seco ao sol. | `item.brick` |
| `side.residents` | A Moradora das Tâmaras, perto do mercado. | Tâmaras, pão e cerveja no dia a dia. | `item.dates` |
| `side.merchant` | Levar o jarro d'água do Mercador ao Guarda do Portão, que guardava o selo dele. | — | `item.cylinder_seal` |
| `eanna_gate` | Falar com o Porteiro do Eanna com **ao menos um** fragmento. Ele tem saudação própria para três, para cada par e para cada fragmento sozinho, mas a ação é a mesma. | — | Portão aberto; a Sacerdotisa entra no pátio |
| `courtyard` | Falar com a Sacerdotisa no pátio: depois de perder Enkidu, Gilgamesh procurou Utnapishtim, o sobrevivente do dilúvio, e voltou sem o que buscava. | O mito do dilúvio. | — |
| `final_puzzle` | Minijogo do mosaico de cones (vermelho, preto e branco). | Mosaicos de cones de argila. | Tábua inteira; duelo liberado |
| `battle` | Vencer o duelo de memória (seção 5). | Revisa a fase. | Gilgamesh e o Barqueiro sobem ao topo do zigurate |
| `ending` | No topo do zigurate, ao lado do portal, falar com Gilgamesh: ele aponta a muralha e convida o Barqueiro a ir até ela, subir e olhar os tijolos, os jardins, os campos (paráfrase nossa do fim da epopeia); a tábua volta para a caixa. Navin fecha: a epopeia chegou até nós em tábuas de argila; a cópia mais completa veio da biblioteca de Assurbanipal, em Nínive. | A imortalidade de Gilgamesh é a história escrita. | Portal aberto, volta ao planeta |

> Gilgamesh foi provavelmente um rei real de Uruk no período Dinástico Inicial (entre cerca de 2800 e 2500 a.C.), e uma inscrição posterior atribui a ele a muralha. A epopeia foi escrita séculos depois; a versão mais completa tem 12 tábuas e veio da biblioteca de Assurbanipal, em Nínive. O jogo usa a época do rei como cenário e a epopeia como enredo. O episódio de Shamhat fica de fora; o Touro do Céu e Humbaba são contados, não lutados.

## 4. Fragmentos e arma

| Linha | Item | Tipo | Descrição para o Blender | Efeito no duelo |
|---|---|---|---|---|
| A | Fragmento da escrita | Fragmento (Linha A) | Pedaço esquerdo da tábua de lápis-lazúli: 15×20 cm inteira, azul profundo com pontos dourados de pirita e linhas de cuneiforme. Modelar a tábua inteira e cortar em três. | Lembrar da escrita. Copiou a verdade: forte. Copiou a ordem do rei: fraco, e Gilgamesh usa a mentira contra o jogador uma vez |
| B | Fragmento da cevada | Fragmento (Linha B) | Pedaço do meio da mesma tábua. | Lembrar da cevada. Se dividiu a água, a aldeia de junco ajuda por um turno |
| B | Cimitarra | Arma (Linha B) | Lâmina curva de um gume, alargando perto da ponta, 80 a 90 cm, guarda curta e reta, cabo em couro, pomo simples. Metal escurecido com rachaduras emissivas em azul lápis-lazúli (efeito glitch: objeto fora do tempo). Modelo novo: a roupa mesopotâmica não tem arma. | Atacar, sempre disponível e fraco contra o Medo |
| C | Fragmento do céu | Fragmento (Linha C) | Pedaço direito da mesma tábua. | Lembrar do céu. Se ouviu os dois lados, Sacerdote e Sacerdotisa também recuperam Determinação |

Três tipos de item (spec D5):

- **Objetivo:** os três fragmentos (`fragment_a/b/c`), guardados para sempre, na HUD do topo. A faixa só aparece a partir do primeiro pedaço: três vagas vazias na primeira hora são um placar de zero.
- **Missão:** na bolsa (vários ao mesmo tempo, HUD de baixo à direita; "Largar aqui" na aba Itens), devolvido quando a missão acaba: `item.bitumen` (pote de betume), `item.clay` (argila fresca), `item.bucket` (balde de junco), `item.eanna_ember` (brasas, apagam com o tempo, mais rápido correndo, e ao largar o pote), `item.water_jar` (jarro do Mercador). Cada fonte só oferece o item enquanto a missão está ativa e tem uma opção "Devolver".
- **Guardados** (`keptItem`): `item.scimitar` (arma) e os itens do duelo `item.dates`, `item.brick`, `item.cylinder_seal`. Ficam na aba Itens, fora da HUD dos fragmentos.

Os objetos de onde se pegam os itens são cubos provisórios (decisão do usuário), postos por **Atlas > Mesopotamia > Setup Content In Scene**. Os ícones são gerados por código (`MesopotamiaItemIcons`).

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

## 7. O que falta

- Integração (`feature/mesopotamia_narrative`): depois de juntar os ramos de conteúdo e sistemas, atribuir `keptItem`, `navigatorLine`, `requiresNodes` e `requiresFlags` direto (hoje são postos por reflexão) e rodar **Update All Content** e **Setup Content In Scene** de novo; desligar `ignoreQuestRequirements` e `grantTestRewards` no `Duelo de Memória`.
- Falta conferir no editor onde caíram o pote de betume e a forma de tijolo, e o `POI - Olaria`: as posições vêm de âncoras da cena e de um raio até o chão. (A margem de argila, o balde e o shaduf já foram conferidos em 2026-11-25, com fotos e folga até o chão.)
- O minijogo do shaduf não foi jogado com as mãos: falta sentir se 6 s de equilíbrio, faixa 0,22 e queda 0,55 são o ajuste certo.
- O Guia antigo do mercado se sobrepõe ao Navin. Falta decidir se sai.
- A roupa mesopotâmica não tem arma: a cimitarra é um modelo novo.

### Fatos a conferir (`TODO(facts)`)

- Revestimento de tijolo cozido na muralha da cidade de Uruk: não confirmado, fica fora dos textos.
- O episódio do pão e da cerveja de Enkidu: usado sem números ("sete jarras") até conferir a tábua II da versão babilônica antiga.

### Fontes

- [Gilgamesh (Wikipedia)](https://en.wikipedia.org/wiki/Gilgamesh)
- [World History Encyclopedia: Gilgamesh](https://www.worldhistory.org/Gilgamesh/)
- [Sickle sword (Wikipedia)](https://en.wikipedia.org/wiki/Sickle_sword)
- [Scimitar (Wikipedia)](https://en.wikipedia.org/wiki/Scimitar)
- [CDLI: Uruk metrological systems](https://cdli.ox.ac.uk/wiki/uruk_metrological_systems)

---

**Notes for coding agents (English).** Node ids in section 3 are the ids to use in the level asset (`QuestNodeDefinition.id`). Player-facing text stays in PT-BR. Follow `Docs/WORKFLOW.md`; reuse the systems built for Mesopotamia (quest state, tracker, pause menu, `LevelSession.ReachNode`). Scenes generated by an editor builder must be changed through the builder, not by hand.

## Narrativa v2: o mundo reage (2026-11-23)

Plano em `MESOPOTAMIA_NARRATIVE_V2.md`; o conteúdo vive em `Editor/Mesopotamia/MesopotamiaContent*.cs`.

- **Quests:** três principais, em ordem de história. `discovery` ("Descubra o que está acontecendo em Uruk") tem um passo só, `gilgamesh.porter`: o jogador segue a via até a casa do rei e, no adro, o portão se fecha e o Porteiro explica que ali não entra quem nada sabe de Uruk. `knowledge` ("Adquirir conhecimento") são as três linhas — O Escriba, O canal, O Templo Branco — e nenhuma existe antes dessa recusa. `duel` ("Enfrentar Gilgamesh") é entrar, o pátio e o mosaico, o duelo e o convite; ela fica escondida (`showWhenNodes`) até os três conhecimentos, ou até o jogador já estar dentro. O portão da cidade e o mercado estão fora do rastreador: são lugares, não passos. Secundárias, visíveis só depois do primeiro passo: `boatman` (`access_quest` > `access_quest.sealed`), `merchant` (`side.merchant.accept` > `side.merchant`), `brickworks`, `residents`.
- **Contato:** `line_*.contact` e `access_quest` vêm da escolha "como posso ajudar", nunca do "olá". Os três POIs de quest antigos foram apagados.
- **Diário:** todo nó do jogo, exceto os marcadores `echo.*`, tem `journalText`; lições contadas só em conversa e desfechos de decisão têm nós próprios (`lore.*`, `decision.*`, `line_c.priestess`, `access_quest.sealed`).
- **Matriz de estados:** cada NPC e coisa tem entradas por estado (antes, depois, com o item pedido, com outro item, cada decisão, depois de `eanna_gate`, depois de `battle`). Os ecos das decisões tocam uma vez (`echo.*`). A matriz está em `MesopotamiaContentCheck`.
- **Janelas de coleta:** pote de betume, argila, balde, brasas e jarro d'água só se pegam enquanto a própria missão está aberta e fecham quando ela termina.
- **Mundo:** chama do altar (`line_c.lit`), argila na mesa (`line_a.clay`), lama e água nas comportas (`line_b.water`), fumaça dos telhados (`battle`).
- **Fim:** Gilgamesh fala da tábua, da água e dos deuses conforme as flags `memoria_fiel`, `partilha` e `ouviu_os_dois`; o Barqueiro responde ao convite; o cartão final resume as três decisões.
