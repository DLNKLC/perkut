![Un gioco al centro di uno schermo da 49 pollici, una chat a sinistra, un browser a destra. I lati si scuriscono mentre giochi e si illuminano quando tieni premuto un tasto.](docs/images/demo-en.gif)

# Perkut

[English](README.md) | [Français](README.fr.md) | [Deutsch](README.de.md) | [Español](README.es.md) | **Italiano** | [Lëtzebuergesch](README.lb.md) | [Português](README.pt.md) | [Türkçe](README.tr.md) | [Русский](README.ru.md)

Una piccola app Windows per chi gioca su PC. Fa due cose:

- **scansiona il tuo PC** e ti mostra cosa può ancora dare ogni pezzo,
- su uno schermo largo, **porta il gioco alla dimensione che vuoi**, con le tue app accanto.

Gratis, Windows 10 e 11, circa 400 KB, nove lingue, nessun account.

**[Scarica Perkut Lite](../../releases/latest/download/Perkut-Setup.exe)**, oppure [prova prima la demo nel browser](https://dlnklc.github.io/perkut/it/).

## Da dove viene

Ho uno schermo da 49 pollici e volevo una cosa semplice: Counter-Strike al centro, Discord a sinistra, il browser a destra. Windows da solo non lo sa fare, quindi ho fatto un'app.

Poi i lati accesi mi davano fastidio in pieno scontro: ha imparato a scurirli. Poi ho voluto leggere un messaggio senza uscire dal gioco: ha avuto un tasto per farlo.

E poi è arrivata la domanda difficile: come si regola un PC che non conosci? Le mie impostazioni non sono le tue. Per questo qui non c'è una lista di trucchi miracolosi. Perkut confronta ogni pezzo del tuo PC con ciò che sa fare, e ti mostra la differenza.

## La scansione

![La scansione di un PC d'esempio, con i punti da migliorare ordinati per effetto](docs/images/scan-it.webp)

Una barra per punto. Più è larga, più conta in gioco. Più è alta, meglio il pezzo è sfruttato.

Cerca cose che si possono non notare per anni:

- uno schermo da 165 Hz rimasto a 60
- il cavo dello schermo collegato alla scheda madre invece che alla scheda video
- memoria che va più piano di quanto hai pagato, o un solo modulo
- una scheda video bloccata su quattro linee per colpa dello slot
- il gioco sul disco rigido, con un SSD proprio lì accanto
- un portatile che avvia il gioco sul chip grafico sbagliato

Ogni punto ha il suo perché, i passi da fare e, quando esiste, un pulsante che apre la pagina giusta di Windows. La scansione legge soltanto: non cambia niente, e il risultato resta sul tuo PC.

<details>
<summary>Tutto quello che guarda</summary>

| Pezzo | Punti |
|---|---|
| Schermo | Frequenza, collegamento alla scheda giusta, G-SYNC o FreeSync |
| Scheda video | Età del driver, slot, Resizable BAR, pianificazione hardware, modalità di alimentazione NVIDIA, chip scelto da Windows su un portatile |
| Processore | Modalità di alimentazione, velocità massima, rallentamenti |
| Memoria | Quantità, velocità, doppio canale, file di paging |
| Dischi | Windows e giochi su un SSD, spazio libero, salute |
| Rete | Cavo o Wi-Fi, velocità del cavo, risposta del router |
| Windows | Modalità gioco, giochi in finestra, registrazione continua, tasti permanenti, ultimo riavvio, suggerimenti |
| Programmi aperti | Processore e memoria liberi prima di giocare, programmi all'avvio |

</details>

**Copia come immagine** trasforma il risultato in un'immagine da incollare dove vuoi: su un forum, su Discord o qui per segnalare un problema.

## Il tuo gioco su uno schermo largo

![La pagina di un gioco, con lo schermo disegnato in scala: Discord a sinistra, il gioco al centro, un browser a destra](docs/images/jeu-it.webp)

Scegli una dimensione, o trascina i bordi del gioco sul disegno del tuo schermo. Di' cosa vuoi da ogni lato. Quando il gioco si apre, tutto va al suo posto, ma solo le app che hai già aperto.

Counter-Strike 2, League of Legends e Valorant si impostano da soli. Per gli altri giochi, Perkut ti dice cosa scegliere nelle opzioni, poi sistema la finestra. Mentre miri, il mouse non può scivolare fuori dalla finestra. Nei menu è libero, così puoi cliccare sulle app accanto. Un gioco che deve restare a schermo intero può farlo, senza bordi: le tue app compaiono allora sopra, con un tasto o Alt+Tab.

C'è anche il tempo di gioco della settimana, un promemoria per le pause, la pausa di Wallpaper Engine e un modo per risparmiare gli schermi OLED. E se le dai una tua immagine, l'app ne prende i colori.

## Perkut Pro, in lavorazione

![Anteprima del resoconto di una partita: cinque scatti da Internet, uno dal PC, uno dal gioco](docs/images/bilan-it.webp)

Sto ancora lavorando su Pro: per ora non c'è niente da scaricare. Cosa aggiungerà:

- Un clic per sistemare ciò che la scansione ha trovato, e uno per rimettere tutto com'era.
- Da dove viene ogni scatto: il PC, il router, Internet o il gioco stesso, con l'ora.
- Un pannello accanto al gioco, mai sopra: immagini al secondo, temperatura, memoria, rete.
- I programmi che lavorano in sottofondo rallentano mentre giochi, poi tornano come prima.
- La pulizia del disco, compresi i giochi che non apri più e lo spazio che occupano.

Il suo codice non sarà pubblico. Quando sarà finita, conto di venderla. Lite resterà gratis, con il suo codice. Se vuoi sapere quando Pro è pronta, segui questo repository con «Watch».

## Cosa non farà

- Prometterti un numero di immagini al secondo.
- Dirti di spegnere l'antivirus, il firewall o gli aggiornamenti di Windows.
- Installare un driver, agganciarsi al tuo gioco, leggerne la memoria, o inviare tasti e clic al posto tuo. Non apre nemmeno i programmi dei giochi Riot né quelli di un anti-cheat. Però solo Valve, Riot e gli altri decidono cosa accettano: non posso promettere niente a nome loro. Riot non ha esaminato Perkut.
- Seguirti. Nessun account, nessuna pubblicità, nessun tracciamento.

Non chiede mai i diritti di amministratore.

## Installarla

1. Scarica **[Perkut-Setup.exe](../../releases/latest/download/Perkut-Setup.exe)** e aprilo.
2. Windows dirà che «ha protetto il PC», perché l'app non è firmata. Un certificato costa, e questo progetto non fa guadagnare. Clicca su **Ulteriori informazioni**, poi su **Esegui comunque**. Se preferisci controllare prima, GitHub mostra lo SHA-256 di ogni file nella [pagina della versione](../../releases/latest): confrontalo con `Get-FileHash Perkut-Setup.exe`
3. Clicca su **Scansiona il mio PC** e comincia dai punti in alto.

Per toglierla, usa l'elenco delle app installate di Windows.

## Cosa è stato provato, e cosa no

Il mio PC, con Windows 11 e uno schermo da 49 pollici. E un Windows appena installato, dove una versione precedente, la 1.1, è stata installata, usata e tolta.

I portatili, le schede AMD e Intel e gli altri schermi sono stati controllati solo in simulazione. È lì che mi aspetto sorprese. Se la scansione sbaglia sul tuo PC, dimmelo: è la cosa più utile che puoi fare per questo progetto. Nell'app, **Impostazioni > Segnala** prepara il messaggio con i dati del tuo PC. Tu lo rileggi, poi lo invii qui. Puoi anche [scriverlo tu](../../issues/new/choose), in italiano.

<details>
<summary><b>Cosa scrive sul tuo PC, e come annullarlo</b></summary>

| Impostazione | Dove | Per tornare indietro |
|---|---|---|
| Dimensione di Counter-Strike 2 | Opzioni di avvio di Steam, senza toccare le tue: `-sw -w 2560 -h 1440 -x 1280 -y 0` | Una copia di `localconfig.vdf` resta accanto |
| Dimensione di League of Legends | `Width`, `Height` e `WindowMode` in `game.cfg` | Scegliere un'altra dimensione |
| Dimensione di Valorant | Le righe dello schermo in `GameUserSettings.ini` | Scegliere un'altra dimensione. Una copia del file resta accanto |
| Avvio con Windows | App di avvio del tuo account | Un pulsante nell'app |

Le finestre del gioco e delle app vengono solo spostate, il mouse è trattenuto nel gioco solo mentre giochi, e i lati scuri sono finestre nere messe davanti. Non c'è niente da annullare.

La scansione fa un ping al tuo router. L'app chiede a GitHub una volta al giorno se c'è una versione più recente. È tutto ciò che esce da solo dal tuo PC: una segnalazione apre solo il browser, e non parte niente finché non la invii lì. Le impostazioni e il registro sono in `%APPDATA%\Perkut`.

</details>

## Il codice

C# e Windows Forms, senza librerie. Si compila con il compilatore incluso in Windows: vedi [CONTRIBUTING](.github/CONTRIBUTING.md) (in inglese). I nomi e i commenti sono in francese.

I testi di ogni lingua sono in [langues](langues), un semplice file per lingua. Le traduzioni sono state fatte con un'IA: se una frase suona male, correggila lì o [dimmelo](../../issues/new/choose).

La faccio con l'aiuto di un'IA, e provo tutto sul mio PC. Il codice è aperto: puoi leggere cosa fa invece di credermi sulla parola.

## Licenza

Lite è sotto [GPL 3](LICENSE): puoi leggere, modificare e condividere il codice, purché la tua versione resti aperta con la stessa licenza. Il nome e il logo Perkut restano riservati. I caratteri del sito hanno [la loro licenza](docs/polices).

Perkut è un progetto indipendente, senza legami con Valve, Riot Games, Discord, Google, NVIDIA, Microsoft, Intel, AMD né con gli altri marchi citati. I loro nomi appartengono ai rispettivi proprietari.

Perkut isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.
