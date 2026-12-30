![Ein Spiel in der Mitte eines 49-Zoll-Bildschirms, links ein Chat, rechts ein Browser. Die Seiten werden beim Spielen dunkel und leuchten auf, wenn man eine Taste gedrückt hält.](docs/images/demo-en.gif)

# Perkut

[English](README.md) | [Français](README.fr.md) | **Deutsch** | [Español](README.es.md) | [Italiano](README.it.md) | [Lëtzebuergesch](README.lb.md) | [Português](README.pt.md) | [Türkçe](README.tr.md) | [Русский](README.ru.md)

Eine kleine Windows-App für alle, die am PC spielen. Sie macht zwei Dinge:

- Sie **scannt deinen PC** und zeigt, was jedes Teil noch hergibt.
- Auf einem breiten Bildschirm **bringt sie dein Spiel auf die Größe, die du willst**, mit deinen Apps daneben.

Kostenlos, Windows 10 und 11, etwa 400 KB, neun Sprachen, kein Konto.

**[Perkut Lite herunterladen](../../releases/latest/download/Perkut-Setup.exe)** oder erst [die Demo im Browser ausprobieren](https://dlnklc.github.io/perkut/de/).

## Wie es dazu kam

Ich habe einen 49-Zoll-Bildschirm und wollte etwas Einfaches: Counter-Strike in der Mitte, Discord links, den Browser rechts. Windows kann das nicht von selbst, also habe ich eine App dafür gemacht.

Dann störten mich mitten im Gefecht die hellen Seiten: Die App hat gelernt, sie abzudunkeln. Dann wollte ich eine Nachricht lesen, ohne das Spiel zu verlassen: Dafür bekam sie eine Taste.

Und dann kam die schwierigere Frage: Wie stellt man einen PC ein, den man nicht kennt? Meine Einstellungen sind nicht deine. Deshalb gibt es hier keine Liste mit Wundertricks. Perkut vergleicht jedes Teil deines PCs mit dem, was es kann, und zeigt dir den Abstand.

## Der Scan

![Der Scan eines Beispiel-PCs, mit den Punkten zum Verbessern, nach Wirkung sortiert](docs/images/scan-de.webp)

Ein Balken pro Punkt. Je breiter, desto wichtiger im Spiel. Je höher, desto besser wird das Teil genutzt.

Er sucht Dinge, die man jahrelang übersehen kann:

- einen 165-Hz-Bildschirm, der auf 60 steht
- das Bildschirmkabel im Mainboard statt in der Grafikkarte
- Speicher, der langsamer läuft, als du bezahlt hast, oder nur ein Riegel
- eine Grafikkarte, die wegen ihres Steckplatzes auf vier Lanes festhängt
- das Spiel auf der Festplatte, obwohl daneben eine SSD steckt
- einen Laptop, der das Spiel auf dem falschen Grafikchip startet

Zu jedem Punkt gibt es den Grund, die Schritte und, wenn es ihn gibt, einen Knopf, der die richtige Windows-Seite öffnet. Der Scan liest nur: Er ändert nichts, und das Ergebnis bleibt auf deinem PC.

<details>
<summary>Alles, was er prüft</summary>

| Teil | Punkte |
|---|---|
| Bildschirm | Bildwiederholrate, Anschluss an der richtigen Karte, G-SYNC oder FreeSync |
| Grafikkarte | Alter des Treibers, Steckplatz, Resizable BAR, GPU-Planung, NVIDIA-Energiemodus, der Chip, den Windows am Laptop wählt |
| Prozessor | Energiemodus, maximale Geschwindigkeit, Drosselung |
| Speicher | Menge, Geschwindigkeit, Dual Channel, Auslagerungsdatei |
| Laufwerke | Windows und Spiele auf einer SSD, freier Platz, Zustand |
| Netzwerk | Kabel oder WLAN, Tempo des Kabels, Antwort des Routers |
| Windows | Spielmodus, Spiele im Fenster, ständige Aufzeichnung, Einrastfunktion, letzter Neustart, Vorschläge |
| Offene Programme | freier Prozessor und Speicher vor dem Spielen, Autostart-Programme |

</details>

**Als Bild kopieren** macht aus dem Ergebnis ein Bild, das du überall einfügen kannst: in einem Forum, auf Discord oder hier in einer Meldung.

## Dein Spiel auf einem breiten Bildschirm

![Die Seite eines Spiels, der Bildschirm maßstabsgetreu: Discord links, das Spiel in der Mitte, ein Browser rechts](docs/images/jeu-de.webp)

Wähle eine Größe oder zieh in der Zeichnung an den Rändern des Spiels. Leg fest, was auf jede Seite kommt. Wenn das Spiel startet, rückt alles an seinen Platz, aber nur die Apps, die schon offen sind.

Counter-Strike 2, League of Legends und Valorant werden für dich eingestellt. Bei anderen Spielen sagt dir Perkut, was du in den Optionen wählst, und rückt dann das Fenster zurecht. Während du zielst, kann die Maus nicht aus dem Fenster rutschen. In Menüs ist sie frei, damit du die Apps daneben anklicken kannst. Ein Spiel, das im Vollbild bleiben muss, darf das, rahmenlos: Deine Apps erscheinen dann mit einer Taste oder Alt+Tab darüber.

Dazu gibt es die Spielzeit der Woche, eine Erinnerung an Pausen, eine Pause für Wallpaper Engine und Abdunkeln für OLED-Bildschirme. Und wenn du der App ein eigenes Bild gibst, nimmt sie seine Farben an.

## Perkut Pro, in Arbeit

![Vorschau eines Spielberichts: fünf Ruckler vom Internet, einer vom PC, einer vom Spiel](docs/images/bilan-de.webp)

An Pro arbeite ich noch, es gibt also noch nichts herunterzuladen. Was dazukommt:

- Ein Klick, um einzustellen, was der Scan gefunden hat, und einer, um alles zurückzusetzen.
- Woher jeder Ruckler kommt: vom PC, vom Router, vom Internet oder vom Spiel selbst, mit Uhrzeit.
- Ein Dashboard neben dem Spiel, nie darüber: Bilder pro Sekunde, Temperatur, Speicher, Netzwerk.
- Programme, die im Hintergrund arbeiten, werden beim Spielen gebremst und danach wieder freigegeben.
- Aufräumen auf dem Laufwerk, auch mit den Spielen, die du nicht mehr öffnest, und dem Platz, den sie belegen.

Der Code von Pro wird nicht öffentlich. Wenn es fertig ist, möchte ich es verkaufen. Lite bleibt kostenlos, mit seinem Code. Wenn du wissen willst, wann Pro fertig ist, beobachte dieses Repository über „Watch“.

## Was die App nicht macht

- Dir eine Zahl an Bildern pro Sekunde versprechen.
- Dir raten, Virenschutz, Firewall oder Windows-Updates auszuschalten.
- Einen Treiber installieren, sich in dein Spiel einklinken, seinen Speicher lesen oder für dich Tasten und Klicks senden. Sie öffnet nicht einmal die Programme der Riot-Spiele oder eines Anti-Cheats. Trotzdem entscheiden nur Valve, Riot und die anderen, was sie akzeptieren: Ich kann nichts in ihrem Namen versprechen. Riot hat Perkut nicht geprüft.
- Dich verfolgen. Kein Konto, keine Werbung, kein Tracking.

Sie fragt nie nach Administratorrechten.

## Installieren

1. Lade **[Perkut-Setup.exe](../../releases/latest/download/Perkut-Setup.exe)** herunter und öffne die Datei.
2. Windows meldet „Der Computer wurde durch Windows geschützt“, weil die App nicht signiert ist. Ein Zertifikat kostet Geld, und dieses Projekt bringt keines ein. Klick auf **Weitere Informationen**, dann auf **Trotzdem ausführen**. Wenn du vorher prüfen willst: GitHub zeigt den SHA-256 jeder Datei auf der [Seite der Version](../../releases/latest). Vergleiche ihn mit `Get-FileHash Perkut-Setup.exe`
3. Klick auf **Meinen PC scannen** und fang mit den obersten Punkten an.

Entfernen kannst du sie über die installierten Apps in Windows.

## Was getestet ist und was nicht

Mein eigener PC mit Windows 11 und einem 49-Zoll-Bildschirm. Und ein ganz neues Windows, auf dem eine frühere Version, die 1.1, installiert, benutzt und wieder entfernt wurde.

Laptops, Karten von AMD und Intel und andere Bildschirme habe ich nur simuliert. Dort rechne ich mit Überraschungen. Wenn der Scan sich bei deinem PC irrt, sag es mir: Mehr kannst du für dieses Projekt nicht tun. In der App bereitet **Einstellungen > Melden** die Nachricht vor, mit den Angaben zu deinem PC. Du liest sie und schickst sie hier ab. Du kannst sie auch [selbst schreiben](../../issues/new/choose), auf Deutsch.

<details>
<summary><b>Was die App auf deinen PC schreibt, und wie du es zurücknimmst</b></summary>

| Einstellung | Wo | Zurück |
|---|---|---|
| Größe von Counter-Strike 2 | Startoptionen von Steam, deine eigenen bleiben: `-sw -w 2560 -h 1440 -x 1280 -y 0` | Eine Kopie von `localconfig.vdf` liegt daneben |
| Größe von League of Legends | `Width`, `Height` und `WindowMode` in `game.cfg` | Andere Größe wählen |
| Größe von Valorant | Die Anzeige-Zeilen von `GameUserSettings.ini` | Andere Größe wählen. Eine Kopie der Datei liegt daneben |
| Start mit Windows | Autostart-Apps deines Kontos | Ein Schalter in der App |

Die Fenster deines Spiels und deiner Apps werden nur verschoben, die Maus wird nur während des Spielens im Spiel gehalten, und die dunklen Seiten sind nur schwarze Fenster davor. Da gibt es nichts zurückzunehmen.

Der Scan pingt deinen Router an. Die App fragt GitHub einmal am Tag, ob es eine neuere Version gibt. Mehr verlässt deinen PC nicht von selbst: Eine Meldung öffnet nur deinen Browser, und nichts wird gesendet, bevor du es dort abschickst. Einstellungen und Protokoll liegen in `%APPDATA%\Perkut`.

</details>

## Der Code

C# und Windows Forms, ohne Bibliotheken, gebaut mit dem Compiler, der in Windows steckt: siehe [CONTRIBUTING](.github/CONTRIBUTING.md) (Englisch). Namen und Kommentare sind auf Französisch.

Die Texte jeder Sprache liegen in [langues](langues), eine einfache Datei pro Sprache. Die Übersetzungen stammen von einer KI: Wenn ein Satz schief klingt, korrigier ihn dort oder [sag es mir](../../issues/new/choose).

Ich mache die App mit Hilfe einer KI und probiere alles auf meinem PC aus. Der Code ist offen, damit du nachlesen kannst, was sie tut, statt mir zu glauben.

## Lizenz

Lite steht unter der [GPL 3](LICENSE): Du darfst den Code lesen, ändern und weitergeben, solange deine Version unter derselben Lizenz offen bleibt. Der Name und das Logo Perkut bleiben geschützt. Die Schriften der Website haben [ihre eigene Lizenz](docs/polices).

Perkut ist ein unabhängiges Projekt ohne Verbindung zu Valve, Riot Games, Discord, Google, NVIDIA, Microsoft, Intel, AMD oder den anderen genannten Marken. Ihre Namen gehören ihren Inhabern.

Perkut isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.
