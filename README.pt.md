![Um jogo no centro de um ecrã de 49 polegadas, uma conversa à esquerda, um navegador à direita. Os lados escurecem enquanto jogas e acendem quando manténs uma tecla premida.](docs/images/demo-en.gif)

# Perkut

[English](README.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Lëtzebuergesch](README.lb.md) | **Português** | [Türkçe](README.tr.md) | [Русский](README.ru.md)

Uma pequena app Windows para quem joga no PC. Faz duas coisas:

- **analisa o teu PC** e mostra o que cada peça ainda pode dar,
- num ecrã largo, **põe o teu jogo no tamanho que quiseres**, com as tuas apps ao lado.

Grátis, Windows 10 e 11, cerca de 400 KB, nove línguas, sem conta.

**[Descarregar o Perkut Lite](../../releases/latest/download/Perkut-Setup.exe)**, ou [experimentar primeiro a demo no navegador](https://dlnklc.github.io/perkut/pt/).

## De onde vem

Tenho um ecrã de 49 polegadas e queria uma coisa simples: o Counter-Strike no centro, o Discord à esquerda, o navegador à direita. O Windows não sabe fazer isso sozinho, por isso fiz uma app.

Depois, os lados acesos incomodavam-me em pleno combate: ela aprendeu a escurecê-los. Depois quis ler uma mensagem sem sair do jogo: ganhou uma tecla para isso.

E então veio a pergunta difícil: como se afina um PC que não se conhece? As minhas definições não são as tuas. Por isso não há aqui uma lista de truques milagrosos. O Perkut compara cada peça do teu PC com o que ela sabe fazer, e mostra-te a diferença.

## A análise

![A análise de um PC de exemplo, com os pontos a melhorar ordenados por efeito](docs/images/scan-pt.webp)

Uma barra por ponto. Quanto mais larga, mais conta no jogo. Quanto mais alta, melhor a peça é aproveitada.

Procura coisas que podem passar despercebidas durante anos:

- um ecrã de 165 Hz que ficou nos 60
- o cabo do ecrã ligado à placa-mãe em vez de à placa gráfica
- memória mais lenta do que aquilo que pagaste, ou um só módulo
- uma placa gráfica presa em quatro linhas por causa da ranhura
- o jogo no disco rígido, com um SSD mesmo ao lado
- um portátil que abre o jogo no chip gráfico errado

Cada ponto traz a razão, os passos e, quando existe, um botão que abre a página certa do Windows. A análise só lê: não muda nada, e o resultado fica no teu PC.

<details>
<summary>Tudo o que ela vê</summary>

| Peça | Pontos |
|---|---|
| Ecrã | Frequência, ligação à placa certa, G-SYNC ou FreeSync |
| Placa gráfica | Idade do controlador, ranhura, Resizable BAR, agendamento por hardware, modo de energia NVIDIA, chip escolhido pelo Windows num portátil |
| Processador | Modo de energia, velocidade máxima, abrandamentos |
| Memória | Quantidade, velocidade, canal duplo, ficheiro de paginação |
| Discos | Windows e jogos num SSD, espaço livre, saúde |
| Rede | Cabo ou Wi-Fi, velocidade do cabo, resposta do router |
| Windows | Modo de Jogo, jogos em janela, gravação contínua, teclas presas, último reinício, sugestões |
| Programas abertos | Processador e memória livres antes de jogar, programas no arranque |

</details>

**Copiar como imagem** transforma o resultado numa imagem para colares onde quiseres: num fórum, no Discord ou aqui, para comunicar um problema.

## O teu jogo num ecrã largo

![A página de um jogo, com o ecrã desenhado à escala: Discord à esquerda, o jogo no centro, um navegador à direita](docs/images/jeu-pt.webp)

Escolhe um tamanho, ou arrasta as margens do jogo no desenho do teu ecrã. Diz o que queres de cada lado. Quando o jogo abre, tudo vai para o sítio, mas só com as apps que já tens abertas.

O Counter-Strike 2, o League of Legends e o Valorant ficam afinados sozinhos. Para os outros jogos, o Perkut diz-te o que escolher nas opções deles e depois coloca a janela. Enquanto apontas, o rato não pode escorregar para fora da janela. Nos menus está livre, para clicares nas apps ao lado. Um jogo que tem de ficar em ecrã inteiro pode ficar, sem margens: as tuas apps aparecem então por cima, com uma tecla ou Alt+Tab.

Há também o tempo de jogo da semana, um lembrete para fazer pausas, a pausa do Wallpaper Engine e uma forma de poupar os ecrãs OLED. E se lhe deres uma imagem tua, a app fica com as cores dela.

## Perkut Pro, em preparação

![Pré-visualização do relatório de um jogo: cinco engasgos vindos da Internet, um do PC, um do jogo](docs/images/bilan-pt.webp)

Ainda estou a trabalhar no Pro: por agora não há nada para descarregar. O que vai trazer:

- Um clique para resolver o que a análise encontrou, e outro para repor tudo como estava.
- De onde vem cada engasgo: o PC, o router, a Internet ou o próprio jogo, com a hora.
- Um painel ao lado do jogo, nunca por cima: imagens por segundo, temperatura, memória, rede.
- Os programas que trabalham em segundo plano abrandam enquanto jogas e depois voltam ao normal.
- A limpeza do disco, incluindo os jogos que já não abres e o espaço que ocupam.

O código dele não será público. Quando estiver pronto, conto vendê-lo. O Lite continuará grátis, com o seu código. Se quiseres saber quando o Pro estiver pronto, segue este repositório com «Watch».

## O que ela não vai fazer

- Prometer-te um número de imagens por segundo.
- Dizer-te para desligar o antivírus, a firewall ou as atualizações do Windows.
- Instalar um controlador, agarrar-se ao teu jogo, ler a memória dele, ou enviar teclas e cliques por ti. Nem sequer abre os programas dos jogos da Riot nem os de um anti-batota. Mesmo assim, só a Valve, a Riot e os outros decidem o que aceitam: não posso prometer nada em nome deles. A Riot não analisou o Perkut.
- Seguir-te. Sem conta, sem publicidade, sem rastreio.

Nunca pede direitos de administrador.

## Instalar

1. Descarrega o **[Perkut-Setup.exe](../../releases/latest/download/Perkut-Setup.exe)** e abre-o.
2. O Windows vai dizer que «protegeu o seu PC», porque a app não está assinada. Um certificado custa dinheiro e este projeto não rende nenhum. Clica em **Mais informações** e depois em **Executar mesmo assim**. Se preferires verificar antes, o GitHub mostra o SHA-256 de cada ficheiro na [página da versão](../../releases/latest): compara com `Get-FileHash Perkut-Setup.exe`
3. Clica em **Analisar o meu PC** e começa pelos pontos de cima.

Para a remover, usa a lista de aplicações instaladas do Windows.

## O que foi testado, e o que não foi

O meu PC, com o Windows 11 e um ecrã de 49 polegadas. E um Windows acabado de instalar, onde uma versão anterior, a 1.1, foi instalada, usada e removida.

Os portáteis, as placas AMD e Intel e os outros ecrãs só foram verificados em simulação. É aí que espero surpresas. Se a análise se enganar no teu PC, diz-me: é o mais útil que podes fazer por este projeto. Na app, **Definições > Comunicar** prepara a mensagem com os dados do teu PC. Tu lês, e depois envias aqui. Também podes [escrevê-la tu](../../issues/new/choose), em português.

<details>
<summary><b>O que ela escreve no teu PC, e como anular</b></summary>

| Definição | Onde | Para voltar atrás |
|---|---|---|
| Tamanho do Counter-Strike 2 | Opções de arranque da Steam, sem mexer nas tuas: `-sw -w 2560 -h 1440 -x 1280 -y 0` | Fica uma cópia de `localconfig.vdf` ao lado |
| Tamanho do League of Legends | `Width`, `Height` e `WindowMode` em `game.cfg` | Escolher outro tamanho |
| Tamanho do Valorant | As linhas de ecrã de `GameUserSettings.ini` | Escolher outro tamanho. Fica uma cópia do ficheiro ao lado |
| Arranque com o Windows | Aplicações de arranque da tua conta | Um botão na app |

As janelas do teu jogo e das tuas apps só são deslocadas, o rato só é retido no jogo enquanto jogas, e os lados escuros são janelas pretas colocadas à frente. Não há nada para anular.

A análise faz um ping ao teu router. A app pergunta ao GitHub uma vez por dia se há uma versão mais recente. É tudo o que sai sozinho do teu PC: um aviso só abre o teu navegador, e nada é enviado até o enviares lá. As definições e o registo estão em `%APPDATA%\Perkut`.

</details>

## O código

C# e Windows Forms, sem nenhuma biblioteca. Compila-se com o compilador que vem com o Windows: vê o [CONTRIBUTING](.github/CONTRIBUTING.md) (em inglês). Os nomes e os comentários estão em francês.

Os textos de cada língua estão em [langues](langues), um ficheiro simples por língua. As traduções foram feitas com uma IA: se uma frase soar mal, corrige-a lá ou [diz-me](../../issues/new/choose).

Faço-a com a ajuda de uma IA e experimento tudo no meu PC. O código está aberto para poderes ler o que ela faz em vez de acreditares em mim.

## Licença

O Lite está sob a [GPL 3](LICENSE): podes ler, mudar e partilhar o código, desde que a tua versão continue aberta com a mesma licença. O nome e o logótipo Perkut ficam reservados. Os tipos de letra do site têm [a sua própria licença](docs/polices).

O Perkut é um projeto independente, sem ligação à Valve, Riot Games, Discord, Google, NVIDIA, Microsoft, Intel, AMD nem às outras marcas citadas. Os nomes pertencem aos seus donos.

Perkut isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.
