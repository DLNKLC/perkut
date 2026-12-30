![Un jeu au milieu d'un écran de 49 pouces, une discussion à gauche, un navigateur à droite. Les côtés s'assombrissent pendant la partie et se rallument quand on garde une touche enfoncée.](docs/images/demo-fr.gif)

# Perkut

[English](README.md) | **Français** | [Deutsch](README.de.md) | [Español](README.es.md) | [Italiano](README.it.md) | [Lëtzebuergesch](README.lb.md) | [Português](README.pt.md) | [Türkçe](README.tr.md) | [Русский](README.ru.md)

Une petite app Windows pour ceux qui jouent sur PC. Elle fait deux choses :

- elle **scanne ton PC** et te montre ce que chaque pièce peut encore donner,
- sur un écran large, elle **met ton jeu à la taille que tu veux**, avec tes apps à côté.

Gratuite, Windows 10 et 11, environ 400 Ko, neuf langues, aucun compte.

**[Télécharger Perkut Lite](../../releases/latest/download/Perkut-Setup.exe)**, ou [essayer d'abord la démo dans ton navigateur](https://dlnklc.github.io/perkut/fr/).

## D'où ça vient

J'ai un écran de 49 pouces et je voulais un truc simple : Counter-Strike au milieu, Discord à gauche, le navigateur à droite. Windows ne sait pas le faire tout seul, alors j'ai fait une app pour ça.

Ensuite, les côtés allumés me gênaient en plein combat : elle a appris à les assombrir. Puis j'ai voulu lire un message sans quitter le jeu : elle a eu une touche pour ça.

Et là, la question plus difficile : comment régler un PC qu'on ne connaît pas ? Mes réglages ne sont pas les tiens. Il n'y a donc pas de liste d'astuces miracles ici. Perkut compare chaque pièce de ton PC à ce qu'elle sait faire, et te montre l'écart.

## Le scan

![Le scan d'un PC d'exemple : 21 points sur 29 au maximum, et les points à améliorer classés par effet](docs/images/scan-fr.webp)

Une barre par point. Plus elle est large, plus elle compte en jeu. Plus elle est haute, mieux la pièce est exploitée.

Il cherche des choses qu'on peut rater pendant des années :

- un écran de 165 Hz resté à 60
- le câble de l'écran branché sur la carte mère au lieu de la carte graphique
- de la mémoire qui tourne moins vite que ce que tu as payé, ou une seule barrette
- une carte graphique bloquée sur quatre voies à cause de son port
- le jeu installé sur le disque dur, avec un SSD juste à côté
- un portable qui lance le jeu sur la mauvaise puce graphique

Chaque point a son explication, la marche à suivre et, quand elle existe, un bouton qui ouvre la bonne page de Windows. Le scan ne fait que lire : il ne change rien, et le résultat reste sur ton PC.

<details>
<summary>Tout ce qu'il regarde</summary>

| Pièce | Points |
|---|---|
| Écran | Fréquence, branchement sur la bonne carte, G-SYNC ou FreeSync |
| Carte graphique | Âge du pilote, port, Resizable BAR, planification matérielle, mode d'alimentation NVIDIA, puce choisie par Windows sur un portable |
| Processeur | Mode d'alimentation, vitesse maximale, ralentissements |
| Mémoire | Quantité, vitesse, double canal, fichier d'échange |
| Disques | Windows et jeux sur SSD, place libre, santé |
| Réseau | Câble ou Wi-Fi, débit du câble, réponse de la box |
| Windows | Mode Jeu, jeux en fenêtre, enregistrement en continu, touches rémanentes, dernier redémarrage, suggestions |
| Programmes ouverts | Processeur et mémoire libres avant de jouer, programmes au démarrage |

</details>

**Copier en image** transforme le résultat en une image à coller où tu veux : sur un forum, dans un Discord, ou ici pour signaler un problème.

## Ton jeu sur un écran large

![La page d'un jeu, avec l'écran dessiné à l'échelle : Discord à gauche, le jeu au milieu, un navigateur à droite](docs/images/jeu-fr.webp)

Choisis une taille, ou tire les bords du jeu sur le dessin de ton écran. Dis ce que tu veux de chaque côté. Quand le jeu s'ouvre, tout se met en place, mais seulement avec les apps que tu as déjà ouvertes.

Counter-Strike 2, League of Legends et Valorant se règlent tout seuls. Pour les autres jeux, Perkut te dit quoi choisir dans leurs options, puis place la fenêtre. Pendant que tu vises, la souris ne peut pas glisser hors de la fenêtre. Dans les menus elle est libre, pour cliquer sur les apps à côté. Un jeu qui doit rester en plein écran peut le rester, en mode sans bordures : tes apps passent alors par-dessus avec une touche ou Alt+Tab.

Il y a aussi le temps de jeu de la semaine, un rappel de pause, la pause de Wallpaper Engine et de quoi ménager un écran OLED. Et si tu lui donnes une image à toi, l'app prend ses couleurs.

## Perkut Pro, en cours de travail

![Aperçu du bilan d'une partie : cinq accrocs venus d'Internet, un du PC, un du jeu](docs/images/bilan-fr.webp)

Je travaille encore sur Pro : il n'y a rien à télécharger pour l'instant. Ce qu'elle ajoutera :

- Un clic pour régler ce que le scan a trouvé, et un autre pour tout remettre comme avant.
- D'où vient chaque accroc : le PC, la box, Internet ou le jeu lui-même, avec l'heure.
- Un tableau de bord à côté du jeu, jamais par-dessus : images par seconde, température, mémoire, réseau.
- Les programmes qui travaillent en fond ralentiront pendant que tu joues, puis repartiront comme avant.
- Le ménage du disque, avec les jeux que tu n'ouvres plus et la place qu'ils prennent.

Son code ne sera pas public. Une fois finie, je compte la vendre. Lite restera gratuite, avec son code. Pour savoir quand Pro est prête, abonne-toi au dépôt avec le bouton « Watch ».

## Ce qu'elle ne fera pas

- Te promettre un nombre d'images par seconde.
- Te dire de couper ton antivirus, ton pare-feu ou les mises à jour de Windows.
- Installer un pilote, se greffer sur ton jeu, lire sa mémoire, ou envoyer des touches et des clics à ta place. Il n'ouvre même pas les programmes des jeux de Riot ni ceux d'un anti-triche. Mais seuls Valve, Riot et les autres décident de ce qu'ils acceptent : je ne peux rien garantir à leur place. Riot n'a pas examiné Perkut.
- Te suivre. Ni compte, ni publicité, ni mesure d'audience.

Elle ne demande jamais les droits administrateur.

## L'installer

1. Télécharge **[Perkut-Setup.exe](../../releases/latest/download/Perkut-Setup.exe)** et ouvre-le.
2. Windows dira qu'il « a protégé votre ordinateur », parce que l'app n'est pas signée. Un certificat coûte de l'argent et ce projet n'en rapporte pas. Clique sur **Informations complémentaires**, puis sur **Exécuter quand même**. Si tu préfères vérifier avant, GitHub affiche l'empreinte SHA-256 de chaque fichier sur la [page de la version](../../releases/latest) : compare avec `Get-FileHash Perkut-Setup.exe`
3. Clique sur **Scanner mon PC** et commence par les points du haut.

Pour l'enlever, passe par les applications installées de Windows.

## Ce qui a été testé, et ce qui ne l'a pas été

Mon PC, avec Windows 11 et un écran de 49 pouces. Et un Windows tout neuf, où une version plus ancienne, la 1.1, a été installée, utilisée puis enlevée.

Les portables, les cartes AMD et Intel et les autres écrans n'ont été vérifiés qu'en simulation. C'est là que j'attends des surprises. Si le scan se trompe sur ton PC, dis-le-moi : c'est ce que tu peux faire de plus utile pour ce projet. Dans l'app, **Réglages > Signaler** prépare le message, avec les infos de ton PC. Tu le relis, puis tu l'envoies ici. Tu peux aussi [l'écrire toi-même](../../issues/new/choose), dans ta langue.

<details>
<summary><b>Ce qu'elle écrit sur ton PC, et comment l'annuler</b></summary>

| Réglage | Où | Pour revenir en arrière |
|---|---|---|
| Taille de Counter-Strike 2 | Options de lancement de Steam, sans toucher aux tiennes : `-sw -w 2560 -h 1440 -x 1280 -y 0` | Une copie de `localconfig.vdf` est gardée à côté |
| Taille de League of Legends | `Width`, `Height` et `WindowMode` dans `game.cfg` | Choisir une autre taille |
| Taille de Valorant | Les lignes d'affichage de `GameUserSettings.ini` | Choisir une autre taille. Une copie du fichier est gardée à côté |
| Démarrage avec Windows | Applications au démarrage de ton compte | Un bouton dans l'app |

Les fenêtres de ton jeu et de tes apps sont seulement déplacées, la souris est seulement retenue dans le jeu pendant que tu joues, et les côtés sombres sont des fenêtres noires posées devant. Il n'y a rien à annuler.

Le scan interroge ta box. L'app demande une fois par jour à GitHub s'il existe une version plus récente. C'est tout ce qui sort tout seul de ton PC : un signalement ouvre seulement ton navigateur, et rien ne part avant que tu l'envoies là-bas. Les réglages et le journal sont dans `%APPDATA%\Perkut`.

</details>

## Le code

C# et Windows Forms, sans aucune bibliothèque. Il se fabrique avec le compilateur fourni par Windows : voir [CONTRIBUTING](.github/CONTRIBUTING.fr.md). Les noms et les commentaires sont en français.

Les textes de chaque langue sont dans [langues](langues), un simple fichier par langue. Les traductions ont été faites avec une IA : si une phrase sonne faux dans la tienne, corrige-la là ou [dis-le-moi](../../issues/new/choose).

Je la fais avec l'aide d'une IA, et j'essaie tout sur mon PC. Le code est ouvert : tu peux lire ce qu'elle fait au lieu de me croire sur parole.

## Licence

Lite est sous [GPL 3](LICENSE) : tu peux lire, modifier et partager le code, à condition que ta version reste ouverte sous la même licence. Le nom et le logo Perkut restent réservés. Les polices du site ont [leur propre licence](docs/polices).

Perkut est un projet indépendant, sans lien avec Valve, Riot Games, Discord, Google, NVIDIA, Microsoft, Intel, AMD, ni les autres marques citées. Leurs noms appartiennent à leurs propriétaires.

Perkut isn't endorsed by Riot Games and doesn't reflect the views or opinions of Riot Games or anyone officially involved in producing or managing Riot Games properties. Riot Games, and all associated properties are trademarks or registered trademarks of Riot Games, Inc.
