# Building Perkut and finding your way around

[Français](CONTRIBUTING.fr.md)

This is the code of Perkut Lite. Pro, still in the works, is not in here.

## Building it

There is nothing to install for the program: `construire.cmd` uses the C# compiler that ships with Windows. The installer needs [NSIS](https://nsis.sourceforge.io), which you can get with `winget install NSIS.NSIS`

```
construire.cmd
```

The files end up in `dist`. The installer attached to each release is built by GitHub from this code, with the same command: see `.github/workflows/installeur.yml`.

## The code

C# 5 and Windows Forms on .NET Framework 4.8, already part of Windows 10 and 11. No added library. Names and comments are in French.

| File | Role |
|---|---|
| `Scan.cs` | The points of the scan: how to read, judge and explain them |
| `Materiel.cs`, `Port.cs`, `Processus.cs`, `Windows.cs`, `Nvidia.cs` | Read the parts, the open programs and the settings |
| `Boutiques.cs`, `Jeux.cs` | Find the installed games |
| `Moteur.cs` | Follows the foreground window and applies the game's profile |
| `Tailles.cs` | Formats, the real size of the screen, and how CS2, LoL and Valorant get theirs |
| `Fenetres.cs`, `Voile.cs` | Window positions and dark sides |
| `Souris.cs` | Keeps the mouse inside a windowed game while you play |
| `Intouchables.cs` | The programs Perkut never opens: Riot games and anti-cheats |
| `Maj.cs` | Finds, checks and installs a new version |
| `Signaler.cs` | Prepares a report: what the app sends to the browser, and nothing else |
| `Langues.cs`, `Themes.cs` | The languages and the colors |
| `Fenetre.cs`, `Page*.cs`, `Dessins.cs`, `Controles.cs` | The interface |

To add a point to the scan, copy a `Constat` in `Scan.cs`: a key, a title, `Lire` (read), `Juger` (judge), then the explanation. Texts are written in French and English in the same place: `L.T("Taille du jeu", "Game size")`.

## Correcting a translation

The other languages are in `langues`, one text file per language: the English line, then its translation, then an empty line. Leave `{0}` and `{1}` where they make sense, the app puts a value there. A text with no translation shows in English.

The quickest way is to [tell me](https://github.com/DLNKLC/perkut/issues/new/choose) the wrong sentence and the right one.

## Taking part

A bug, an idea, a PC the scan gets wrong? [Open an issue](https://github.com/DLNKLC/perkut/issues/new/choose). That is what helps the most.

I don't take pull requests for now. Pro shares part of this code, and I would not be able to use yours in it without asking you to sign something. Your own version under the GPL is welcome.
