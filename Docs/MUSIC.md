# Trilha sonora

Toda a música do jogo fica num único arquivo: `Assets/_Atlas/Resources/MusicLibrary.asset`. Para abrir, use o menu **Atlas > Music > Open Music Library**. Nenhuma cena precisa ser mexida: o tocador (`MusicDirector`) se cria sozinho quando o jogo começa e passa de uma cena para a outra.

## Trocar uma música

1. Coloque o arquivo (mp3, ogg ou wav) dentro de `Assets/_Atlas/Audio/Musics/<Região>/`. Ele é importado em streaming automaticamente.
2. Abra a biblioteca e arraste o arquivo para o campo **Clip** da situação desejada.
3. Ajuste o **Volume** daquela faixa, se precisar.

Isso também funciona com o jogo rodando no editor: a música troca na hora, com crossfade. Só lembre que mudanças feitas em Play Mode num asset continuam salvas depois que você para.

Deixar um campo **Clip** vazio significa "sem música nesta situação".

## O que toca em cada momento

Cada cena tem uma entrada na lista **Scenes** (o `Scene Name` é o nome do arquivo `.unity`, sem a extensão):

| Campo | Quando toca |
|---|---|
| **Battle** | durante o duelo contra a IA. Se estiver vazio, continua a música que já estava tocando |
| **Zones** | quando o jogador está dentro do círculo da zona. Se duas zonas se sobrepõem, vale a menor |
| **Exploration** | no resto da cena |

A ordem de prioridade é: duelo, depois zona, depois exploração.

## Zonas

- **Atlas > Music > Add Zone Here (Scene View)** cria uma zona na cena aberta, no ponto para onde a Scene view está olhando.
- **Atlas > Music > Show Zones In Scene View** liga e desliga os círculos. Arraste a bolinha do centro para mover a zona e a bolinha da borda para mudar o tamanho. Um círculo laranja indica uma zona sem música.
- Só x e z importam; a altura é ignorada.

## Ajustes gerais (topo da biblioteca)

- **Music Enabled**: desliga toda a música sem apagar nada.
- **Master Volume**: volume geral.
- **Crossfade Seconds**: quanto tempo uma faixa leva para se misturar com a próxima.
- **Paused Volume**: quanto a música abaixa com o menu de pausa aberto.
- **Zone Exit Margin**: quantos metros depois da borda a zona ainda segura a música, para ela não ficar trocando quando se anda bem na borda.
- **Resume Tracks**: ao voltar para uma faixa na mesma cena, ela continua de onde parou.

## Para programadores

- `MusicDirector.Instance.PlayOverride(clip)` e `ClearOverride()` tocam uma música por cima de tudo (por exemplo, no final de uma fase).
- `MusicDirector.UserVolume` (de 0 a 1, salvo em PlayerPrefs) serve para um slider de opções.
- Para músicas em loop, prefira as versões `_Loop.ogg`: o mp3 costuma deixar um pequeno silêncio no ponto do loop.
