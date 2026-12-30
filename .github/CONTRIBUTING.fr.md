# Fabriquer Perkut et s'y retrouver

[English](CONTRIBUTING.md)

Ce dépôt contient le code de Perkut Lite. Pro, encore en cours de travail, n'y est pas.

## Le fabriquer

Rien à installer pour le programme : `construire.cmd` se sert du compilateur C# fourni avec Windows. L'installeur demande [NSIS](https://nsis.sourceforge.io), à prendre avec `winget install NSIS.NSIS`

```
construire.cmd
```

Les fichiers arrivent dans `dist`. L'installeur joint à chaque version est fabriqué par GitHub à partir de ce code, avec la même commande : voir `.github/workflows/installeur.yml`.

## Le code

C# 5 et Windows Forms sur .NET Framework 4.8, déjà présent dans Windows 10 et 11. Aucune bibliothèque ajoutée. Les noms et les commentaires sont en français.

| Fichier | Rôle |
|---|---|
| `Scan.cs` | Les points du scan : comment les lire, les juger et les expliquer |
| `Materiel.cs`, `Port.cs`, `Processus.cs`, `Windows.cs`, `Nvidia.cs` | Lisent les pièces, les programmes ouverts et les réglages |
| `Boutiques.cs`, `Jeux.cs` | Trouvent les jeux installés |
| `Moteur.cs` | Suit la fenêtre au premier plan et applique le profil du jeu |
| `Tailles.cs` | Les formats, la vraie taille de l'écran, et comment CS2, LoL et Valorant reçoivent la leur |
| `Fenetres.cs`, `Voile.cs` | La place des fenêtres et les côtés sombres |
| `Souris.cs` | Garde la souris dans un jeu en fenêtre pendant qu'on joue |
| `Intouchables.cs` | Les programmes que Perkut n'ouvre jamais : jeux de Riot et anti-triche |
| `Maj.cs` | Trouve, vérifie et installe une nouvelle version |
| `Signaler.cs` | Prépare un signalement : ce que l'app passe au navigateur, et rien d'autre |
| `Langues.cs`, `Themes.cs` | Les langues et les couleurs |
| `Fenetre.cs`, `Page*.cs`, `Dessins.cs`, `Controles.cs` | L'interface |

Pour ajouter un point au scan, copie un `Constat` dans `Scan.cs` : une clé, un titre, `Lire`, `Juger`, puis l'explication. Les textes s'écrivent en français et en anglais au même endroit : `L.T("Taille du jeu", "Game size")`.

## Corriger une traduction

Les autres langues sont dans `langues`, un fichier texte par langue : la ligne anglaise, puis sa traduction, puis une ligne vide. Laisse `{0}` et `{1}` là où ils ont un sens, l'app y met une valeur. Un texte sans traduction s'affiche en anglais.

Le plus rapide est de [me dire](https://github.com/DLNKLC/perkut/issues/new/choose) la phrase fausse et la bonne.

## Participer

Un bug, une idée, un PC sur lequel le scan se trompe ? [Ouvre un ticket](https://github.com/DLNKLC/perkut/issues/new/choose). C'est ce qui aide le plus.

Je ne prends pas de « pull request » pour l'instant. Pro partage une partie de ce code, et je ne pourrais pas y mettre le tien sans te faire signer un accord. Ta propre version sous GPL est la bienvenue.
