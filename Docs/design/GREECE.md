# Árvore de Quests da Grécia Antiga

> Fluxo da fase da Grécia montado sobre a cena `Greece.unity` da main. Cada nó da árvore é um tipo de etapa amarrado a uma zona real do mapa, e o roteiro preenche esses nós com Atenas, Esparta e a trégua sagrada de Zeus.

Versão visual: [artefato em modo escuro](https://claude.ai/artifact/NrLuNTiztvusJ84T5ieVtJ) e imagens em `Docs/img/grecia-*.png`. O GDD geral está em [README.md](README.md).

## 1. Mapa: zonas da cena

Mapa refeito em 2026-11-22: uma faixa de terra em forma de ampulheta entre um golfo (oeste) e montanhas (leste), com o cruzamento na parte estreita. Área jogável de 500 x 560 m (antes 800 x 800).

| Zona | Coordenadas | O que tem na cena | NPC com diálogo | POI (Navin) | Papel na árvore |
|---|---|---|---|---|---|
| Cruzamento | x 0 · z 0 | Plataforma entre oliveirais, fonte, herma e marcos; estradas pra Atenas (norte), Esparta (sul), Pireu (oeste) e a arena (leste) | — | Oliveirais (oeste, leste e sul) | Início, portão de entrada e hub |
| Atenas | x 5 · z 168 | Muralhas com portão sul e portão sudoeste (Longas Muralhas), bairros de casas com pátio, Pnyx, ágora com stoa, tholos, fonte, barracas e fornos de oleiro, teatro encaixado na encosta sul da Acrópole | Oleiro; cidadãos sem diálogo | Portão Sul, Portão das Longas Muralhas, Pnyx, Ágora, Teatro de Dioniso | Linha A · Voto |
| Acrópole de Atenas | x 22 · z 170 | Rochedo com penhascos e muralha, escadaria monumental a oeste, Propileu, templo de Atena Nike, Partenon, Erecteion, estátua de Atena, altar | — (precisa da Sacerdotisa de Atena) | Acrópole | Linha C · Deuses de todos |
| Pireu | x −110 · z −16 | Porto no golfo a oeste do cruzamento: cais com muro de pedra, stoa do mercado, estaleiros com trirremes, armazéns, ruas em grade; as Longas Muralhas sobem até o portão sudoeste de Atenas | — (precisa do Marinheiro) | Porto do Pireu, Portão das Longas Muralhas | Linha C (decisão) |
| Esparta | x −95 a 52 · z −95 a −232 | Quatro vilarejos sem muralha no vale do Eurotas, praça, campo de treino, refeitório comum, trigais e sítios | Jovem Espartana; espartanos sem diálogo | Esparta, Campo de Treino | Linha B · Treino |
| Santuários de Esparta | x 58 · z −172 e x −52 · z −196 | Santuário de Ártemis Órtia na beira do rio (leste); acrópole baixa com o templo de Atena Calcieco (sudoeste) | — | Ártemis Órtia, Acrópole de Esparta | Linha C · Deuses de todos |
| Montanha da arena | x 78 a 224 · z −6 (leste) | Escadaria reta de 6 lances subindo uma crista, monte de topo plano com a plataforma de templo em ruínas, tambores de coluna caídos (desligada) | — | — | Portão final, antecâmara e duelo |

## 2. Árvore de decisão

![Árvore da fase](../img/grecia-arvore.png)

```mermaid
%%{init: {'theme':'dark','themeVariables':{'fontFamily':'trebuchet ms, verdana, arial, sans-serif','fontSize':'14px','lineColor':'#a39b8e','primaryTextColor':'#ebe6dc','clusterBkg':'#201e1a','clusterBorder':'#4a453d','edgeLabelBackground':'#23211d'}}}%%
flowchart TD
  S(["Início da fase<br/>cruzamento dos oliveirais"]):::hub
  N1["Navin mostra os raios de Zeus<br/>e pede os 3 ramos da coroa"]:::dlg
  subgraph EXO ["Exploração opcional perto do cruzamento"]
    direction LR
    O1["Oliveirais"]:::exp
    O2["Portão de Atenas"]:::exp
    O3["Vilarejos de Esparta"]:::exp
    O4["Estrada da montanha"]:::exp
  end
  G1{"Herma do cruzamento<br/>pergunta da oliveira"}:::dec
  Q0["Quest de acesso<br/>o Viajante da estrada"]:::dlg
  H(("Hub: cruzamento<br/>rastreador liga")):::hub
  NAV["Pause menu a qualquer momento:<br/>chat com o Navin sobre o nó atual"]:::dlg
  S --> N1 --> G1
  N1 -.->|opcional| EXO
  EXO -.->|dá a resposta| G1
  G1 -->|responde certo| H
  G1 -->|ainda não sabe| Q0
  Q0 --> G1
  NAV -.-> H
  subgraph LA ["Linha A · Norte · Atenas · Voto"]
    A1["NPC Oleiro<br/>a Assembleia se calou"]:::dlg
    A2["Investigar<br/>ágora, Pnyx, teatro"]:::exp
    A3["Puzzle: contar os óstracos<br/>da votação"]:::puz
    A4{"Escrever o nome<br/>que o Oleiro pediu?"}:::dec
    A5[/"Ramo de Atenas<br/>forte ou fraco · flag voto_proprio"/]:::rew
    A1 --> A2 --> A3 --> A4
    A4 -->|vota por conta própria| A5
    A4 -->|segue o Oleiro| A5
  end
  H --> A1
  subgraph LB ["Linha B · Sul · Esparta · Treino"]
    B1["NPC Jovem Espartana<br/>o treino parou"]:::dlg
    B2["Investigar<br/>vilarejos, campo, refeitório"]:::exp
    B3["Puzzle: montar a falange<br/>escudo cobrindo o vizinho"]:::puz
    B4{"Na corrida, voltar<br/>pra ajudar quem caiu?"}:::dec
    B5[/"Ramo de Esparta + lança e escudo<br/>flag falange"/]:::rew
    B1 --> B2 --> B3 --> B4
    B4 -->|ajuda| B5
    B4 -->|segue sozinho| B5
  end
  H --> B1
  subgraph LC ["Linha C · Acrópoles e Pireu · Deuses de todos"]
    C1["NPC Sacerdotisa de Atena<br/>os templos apagaram"]:::dlg
    C2["Investigar<br/>Acrópole, Atena Calcieco, Ártemis"]:::exp
    C3["Puzzle: devolver a cada deus<br/>o seu símbolo"]:::puz
    C4{"Ouvir também<br/>o lado de Poseidon?"}:::dec
    C5[/"Ramo dos deuses<br/>flag ouviu_os_dois"/]:::rew
    C1 --> C2 --> C3 --> C4
    C4 -->|ouve os dois| C5
    C4 -->|só Atena| C5
  end
  H --> C1
  SQ["Side quests opcionais<br/>teatro, refeitório, oliveirais, Pireu"]:::exp
  H -.-> SQ
  G2{"Pé da escadaria<br/>tem os 3 ramos?"}:::dec
  A5 --> G2
  B5 --> G2
  C5 --> G2
  G2 -->|falta algum| H
  G2 -->|sim| E1["Plataforma do templo em ruínas<br/>a coroa se refaz"]:::dlg
  E1 --> P4["Puzzle final<br/>erguer as colunas caídas"]:::puz
  P4 --> AR{"Arena tranca<br/>BossArena"}:::dec
  AR --> BT[["Duelo de coragem<br/>contra Zeus"]]:::bat
  SQ -.->|itens| BT
  A4 -.->|flag| BT
  B4 -.->|flag| BT
  C4 -.->|flag| BT
  BT -->|derrota| RS["Volta ao pé do templo<br/>ResetArena"]:::dlg
  RS --> E1
  BT -->|vitória| Z["Os raios param<br/>a trégua volta"]:::rew
  Z --> END(["Zeus recebe a coroa<br/>portal no templo, volta ao planeta"]):::hub
  classDef hub fill:#3a3020,stroke:#d6b04f,color:#f3e6c4
  classDef dlg fill:#1d2a3d,stroke:#7fa7e0,color:#dfe8f5
  classDef exp fill:#22301a,stroke:#9cbf72,color:#e3eed8
  classDef puz fill:#3a2214,stroke:#d98a5f,color:#f6dfd2
  classDef dec fill:#3a3208,stroke:#e0c24a,color:#fff3b0
  classDef rew fill:#2b1f40,stroke:#a98be0,color:#e9e2f4
  classDef bat fill:#4a1f1a,stroke:#e06a50,color:#ffe9e2
```

A exploração perto do cruzamento é opcional. A herma, pilar de pedra com a cabeça de Hermes que os gregos punham nos cruzamentos, pergunta qual deusa deu a oliveira a Atenas. Quem visitou os oliveirais sabe; quem não sabe ajuda o Viajante e aprende. O próprio cruzamento é o hub, porque as três estradas saem dali.

## 3. Roteiro: A Coroa de Oliveira

**Premissa.** Grécia no período clássico, século V a.C. Atenas e Esparta eram rivais e viviam de jeitos muito diferentes: Atenas votava as leis na Assembleia da Pnyx e se cercava de muralhas; Esparta tinha dois reis, educava os meninos na agogê e por muito tempo não teve muralhas. Mesmo assim, as duas dividiam a língua, os deuses e os Jogos Olímpicos, feitos em honra a Zeus em Olímpia. Durante os Jogos valia uma trégua sagrada, a ekecheiria, pra atletas e público viajarem em segurança, e o vencedor ganhava uma coroa de oliveira selvagem, o kotinos.

A IA que recria a região assumiu a forma de Zeus. Cansado de ver as cidades brigando, ele quebrou a coroa em três ramos, suspendeu a trégua e lança raios sobre as estradas. O jogador recolhe um ramo em Atenas, um em Esparta e um no que as duas têm em comum, e leva a coroa refeita ao templo em ruínas da montanha. Zeus não é vencido pela força: o jogador mostra que cidades diferentes podem conviver.

### Elenco

| Personagem | Asset na cena | Papel na história |
|---|---|---|
| Navin | `Navig` | O Navigator, igual em todas as fases. |
| Zeus | novo (chefe) | A IA corrompida. Rei dos deuses, em honra de quem eram os Jogos e a trégua. |
| Viajante | novo (um dos cidadãos) | Quest de acesso. |
| Herma | objeto novo | Portão de entrada: pilar de Hermes no cruzamento; Navin lê a pergunta. |
| Oleiro | `Oleiro` | Linha A. Cerâmica pintada, ostracismo e a decisão do voto. |
| Cidadãos da Pnyx | cidadãos sem diálogo | Linha A. A Assembleia e quem podia votar. |
| Jovem Espartana | `Jovem Espartana` | Linha B. Agogê, treino das meninas, cidade sem muralhas. Entrega lança e escudo. |
| Espartano que cai | um dos espartanos | Linha B. O companheiro da decisão na corrida. |
| Sacerdotisa de Atena | nova (Acrópole) | Linha C. Atena, a oliveira e a disputa com Poseidon. |
| Marinheiro do Pireu | novo | Linha C. O lado de Poseidon: o mar e as trirremes fizeram Atenas forte. |

### Nó por nó

| Nó da árvore | O que acontece | O jogador aprende | Sai com |
|---|---|---|---|
| Início `start` | Navin acorda o jogador entre os oliveirais. Raios caem sobre as estradas. Navin conta dos Jogos, da trégua e da coroa partida, e pede os três ramos. | Onde e quando estamos: duas cidades, um mundo grego. | Objetivo principal |
| Exploração opcional `explore.*` | **Oliveirais:** o azeite e a disputa entre Atena e Poseidon. **Portão de Atenas:** as muralhas de Temístocles. **Vilarejos de Esparta:** uma cidade sem muralhas. **Estrada da montanha:** o templo em ruínas lá no alto. | Primeiro contraste entre as duas cidades. | Resposta da herma |
| Herma `herm_gate` | A herma pergunta qual deusa deu a oliveira a Atenas. | Reforça o fato visto. | Estradas abertas |
| Quest de acesso `access_quest` | O Viajante perdeu o caminho por causa dos raios. Quem o leva até os oliveirais ouve o mito da oliveira. | O mito de Atena e Poseidon. | Resposta da herma |
| Hub `hub` | No cruzamento, Navin liga o rastreador e aponta as três estradas. | — | Rastreador |
| Linha A · Voto `line_a.*` | A Assembleia se calou. O Oleiro explica o ostracismo. Puzzle: contar os óstracos e descobrir quem seria afastado da cidade por dez anos. Decisão: o Oleiro pede que o jogador escreva o nome de um rival dele. Votar por conta própria ou seguir o Oleiro? Na Pnyx, Navin lembra quem podia e quem não podia votar. | Democracia direta, ostracismo, cerâmica pintada e os limites da cidadania ateniense. | Ramo A, flag `voto_proprio` |
| Linha B · Treino `line_b.*` | O treino parou. A Jovem Espartana conta da agogê e do treino das meninas e entrega a lança e o escudo. Puzzle: montar a falange, cada escudo protegendo o vizinho. Decisão: na corrida pelos vilarejos, um espartano cai. Voltar pra ajudar ou seguir sozinho? | Agogê, refeitório comum, dois reis, cidade sem muralhas e a falange. | Ramo B, lança e escudo, flag `falange` |
| Linha C · Deuses de todos `line_c.*` | Os templos apagaram. A Sacerdotisa de Atena mostra que Atena é honrada nas duas cidades: no Partenon e no templo de Atena Calcieco, em Esparta; Ártemis Órtia também. Puzzle: devolver a cada deus o seu símbolo (oliveira e coruja de Atena, tridente de Poseidon, raio de Zeus, arco de Ártemis). Decisão: a Sacerdotisa conta a vitória de Atena sobre Poseidon. Ouvir também o Marinheiro do Pireu, pra quem o mar fez Atenas forte? | Os deuses em comum, o Partenon, as trirremes e mitos com mais de um lado. | Ramo C, flag `ouviu_os_dois` |
| Side quests `side.*` | **Teatro:** máscaras e as Grandes Dionísias. **Refeitório:** a refeição comum dos espartanos. **Oliveirais:** colher azeitonas. **Pireu:** conhecer uma trirreme. | Cotidiano e arte. | Itens de batalha |
| Pé da escadaria `stair_gate` | Os três ramos afastam os raios da escadaria da arena. | — | Acesso ao templo |
| Templo em ruínas `summit` | Na plataforma, os ramos se trançam na coroa. Puzzle final: erguer de novo as colunas do templo com os tambores caídos. | Colunas dóricas e templos gregos. | Coroa refeita |
| Duelo `battle` | Zeus tranca a plataforma. Duelo de coragem (seção 6). | Revisa a fase. | — |
| Desfecho `ending` | Zeus recebe a coroa e a trégua volta. Navin conta que os Jogos honravam Zeus em Olímpia, onde ficava a estátua dele feita por Fídias, o mesmo escultor do Partenon, e que a trégua protegia os viajantes, mas não acabou com as guerras: Atenas e Esparta lutaram na Guerra do Peloponeso. O portal se abre no templo. | O que une povos diferentes, e por que é difícil. | Fim da fase |

> O mapa junta duas cidades que ficavam a cerca de 150 km uma da outra, e o contexto base do nível já diz isso. Zeus e a disputa entre Atena e Poseidon são contados como mitos. A trégua protegia os Jogos e os viajantes, e o jogo não afirma que ela acabava com as guerras. A democracia ateniense aparece com os seus limites: mulheres, estrangeiros e escravizados não votavam.

## 4. Fragmentos e arma

| Linha | Item | Tipo | Descrição para o Blender | Efeito no duelo |
|---|---|---|---|---|
| A | Ramo de Atenas | Fragmento (Linha A) | Um terço da coroa de oliveira selvagem: folhas estreitas, verde-acinzentadas por cima e prateadas por baixo. A coroa inteira tem uns 20 cm; modelar inteira e cortar em três. | Lembrar de Atenas. Votou por conta própria: forte. Seguiu o Oleiro: fraco, e Zeus usa o voto do rancor contra o jogador uma vez |
| B | Ramo de Esparta | Fragmento (Linha B) | Segundo terço da mesma coroa. | Lembrar de Esparta. Se ajudou quem caiu, o companheiro protege o jogador por um turno |
| B | Lança e escudo | Arma (Linha B) | Já existem na roupa grega (`Spear` e `Shield`). Sem modelo novo: só ficam escondidos até o fim da Linha B. | Atacar, sempre disponível e fraco contra a Ira |
| C | Ramo dos deuses | Fragmento (Linha C) | Último terço da mesma coroa. | Lembrar dos deuses. Se ouviu o lado de Poseidon, Sacerdotisa e Marinheiro também recuperam Coragem |

Objetos de cenário dos puzzles, sem inventário: os óstracos da ágora, os escudos de treino do campo, as lamparinas e os símbolos dos deuses na Acrópole.

A lança e o escudo redondo do hoplita combinam com o século V a.C. Eles já estão modelados na roupa grega; o que muda é que passam a aparecer só depois da Linha B, como a cimitarra na Mesopotâmia e a katana no Japão.

## 5. Duelo contra Zeus

Barras: **Ira** (chefe) e **Coragem** (jogador).

![Duelo](../img/grecia-duelo.png)

```mermaid
%%{init: {'theme':'dark','themeVariables':{'fontFamily':'trebuchet ms, verdana, arial, sans-serif','fontSize':'14px','lineColor':'#a39b8e','primaryTextColor':'#ebe6dc','clusterBkg':'#201e1a','clusterBorder':'#4a453d','edgeLabelBackground':'#23211d'}}}%%
flowchart LR
  i(["Arena tranca"]):::hub --> p{"Turno do jogador"}:::dec
  p -->|Atacar com a lança| r["Resolve o efeito"]:::puz
  p -->|Lembrar: usa um ramo| r
  p -->|Item| r
  p -->|Perguntar| qq{"Acertou?"}:::dec
  qq -->|sim| r2["Golpe crítico"]:::rew
  qq -->|não| r
  r2 --> hp
  r --> hp{"Ira do chefe zerou?"}:::dec
  hp -->|sim| v(["Vitória: Clear"]):::hub
  hp -->|não| t["Turno de Zeus"]:::bat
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

- **Atacar** com a lança: sempre disponível, baixa pouco a Ira.
- **Lembrar:** usa um ramo (Atenas, Esparta ou deuses de todos) e baixa muito a Ira.
- **Perguntar:** pergunta tirada dos fatos dos POIs. Acertar vale golpe crítico.
- **Item:** consumíveis opcionais das side quests (azeitonas dos oliveirais, por exemplo).
- Golpes de Zeus: Raio, Trovão do Olimpo, Juízo dos deuses.

### Flags

- `voto_proprio`: votou por conta própria, o Lembrar de Atenas é forte. Seguiu o Oleiro, ele é fraco e Zeus usa o voto do rancor contra o jogador uma vez.
- `falange`: o Lembrar de Esparta traz o companheiro, que protege o jogador por um turno.
- `ouviu_os_dois`: o Lembrar dos deuses também recupera Coragem.
- Nenhuma flag muda o final. Elas mudam a força dos ramos e algumas falas.

## 6. Contexto do Navin por nó (pause menu)

O menu e o chat são iguais em todas as fases (ver README). O que muda é o contexto liberado:

| Nó alcançado | Contexto liberado pro chat | Ainda escondido |
|---|---|---|
| Início | Persona, premissa, os Jogos e a trégua, objetivo dos 3 ramos e as zonas do mapa | O conteúdo das linhas |
| Exploração e herma | Fatos dos POIs visitados, a pergunta da herma e onde achar a resposta | A resposta, se o jogador não viu |
| Hub | As 3 linhas, o NPC e a zona de cada uma | Os puzzles |
| Linha ativa | O problema da linha, os POIs que ajudam, a dica em dois níveis | A solução pronta |
| Linha completa | O que foi aprendido, a decisão tomada e o ramo | — |
| Pé da escadaria | Quantos ramos o jogador tem e quais faltam | — |
| Templo e duelo | As colunas, como funcionam os golpes e os itens | As respostas das perguntas do duelo |
| Fim | Resumo de tudo, Olímpia e a Guerra do Peloponeso | — |

## 7. Antes de implementar

### Conteúdo

- Só 2 NPCs têm diálogo (Oleiro e Jovem Espartana). Faltam o Viajante, a Sacerdotisa de Atena e o Marinheiro do Pireu.
- A herma do cruzamento não existe na cena.
- Os 12 nós do `Greece.asset` são todos de exploração: ainda não há quests, ramos nem decisões.
- Lança e escudo aparecem na roupa desde o início.
- Modelos novos: a coroa de oliveira, cortada em três ramos. As ferramentas dos puzzles são objetos de cenário.

### Sistemas e cena

- A Grécia não tem botão no planeta: o `SampleScene` só liga Japão, Brasil e Mesopotâmia.
- A cena é gerada pelo `GreeceSceneBuilder`: edição manual se perde no próximo build. Os tambores de coluna caídos já existem e servem pro puzzle final.
- O `PROGRESS.md` não tem a seção da Grécia que o código cita.
- Faltam os mesmos sistemas da Mesopotâmia: flags, portões condicionais, puzzles, inventário e duelo. A arena está desligada.

### Fatos a conferir antes de virar `facts`

- A estátua de Zeus em Olímpia feita por Fídias e as datas da Guerra do Peloponeso (431 a 404 a.C.).
- O escudo do hoplita protegendo o vizinho na falange (puzzle da Linha B).
- Os símbolos dos deuses usados no puzzle da Linha C.

### Fontes

- [Herma (Wikipedia)](https://en.wikipedia.org/wiki/Herma)
- [Olympic truce (Wikipedia)](https://en.wikipedia.org/wiki/Olympic_truce)
- [Kotinos (Wikipedia)](https://en.wikipedia.org/wiki/Kotinos)

---

**Notes for coding agents (English).** Node ids in section 3 are the ids to use in the level asset (`QuestNodeDefinition.id`). Player-facing text stays in PT-BR. Follow `Docs/WORKFLOW.md`; reuse the systems built for Mesopotamia (quest state, tracker, pause menu, `LevelSession.ReachNode`). Scenes generated by an editor builder must be changed through the builder, not by hand.
