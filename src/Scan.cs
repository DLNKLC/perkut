using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// Un point du scan : ce que donne une pièce ou un réglage en ce moment, et ce qu'il pourrait donner.
class Constat
{
    public string Cle, Titre;
    public int Domaine;                         // une des pièces de Scan.Domaines
    public int Poids;                           // ce qu'on y gagne en jeu : 3 beaucoup, 2 un peu, 1 presque rien, 0 le confort seulement
    public bool Info;                           // bon à savoir : ni bien ni mal, on n'y touche pas
    public string Page;                         // l'endroit de Windows où ça se change
    public Func<string, bool> Achat;            // il faut une pièce ou un câble
    public Func<string> Lire;                   // son état, ou nul si ce PC n'est pas concerné
    public Func<string, bool> Juger;            // cet état est-il le meilleur ?
    public Func<string, string> Valeur;         // en deux mots : « 60 Hz sur 240 »
    public Func<string, string> Expliquer;      // en une phrase, quand il peut faire mieux
    public Func<string, string> Faire;          // comment le changer soi-même
    public Func<string, int> Peser;             // un autre poids selon l'état
    public Func<string, double> Part;           // ce qu'il donne, sur ce qu'il pourrait donner

    public string Actuel;
    public bool Lu;                             // le scan en cours est passé par là
    public bool Ignore;                         // « laisse-le comme ça »

    public bool Bon { get { return Actuel != null && Juger(Actuel); } }
    public bool Montre { get { return !Info; } }
    public bool Compte { get { return Montre && Poids > 0 && Actuel != null; } }
    public bool Ameliorable { get { return Montre && Actuel != null && !Bon && !Ignore; } }
    public int Effet { get { return Actuel == null || Peser == null ? Poids : Peser(Actuel); } }
    public bool Payant { get { return Achat != null && Achat(Actuel); } }
    public double Hauteur { get { return Bon ? 1 : Part == null ? 0.42 : Math.Max(0.12, Math.Min(0.85, Part(Actuel))); } }
}

// Compare ce PC à lui-même : chaque pièce est mesurée, puis comparée à ce qu'elle sait faire.
// Le scan lit seulement. Rien n'est changé, rien ne sort du PC.
partial class Scan
{
    public const int Ecran = 0, Carte = 1, Processeur = 2, Memoire = 3, Disques = 4, Reseau = 5, Systeme = 6, Ouverts = 7;

    const string Illisible = "?";
    const string Version = @"Software\Microsoft\Windows\CurrentVersion\", BarreDeJeu = @"Software\Microsoft\GameBar", Graphismes = @"Software\Microsoft\DirectX\UserGpuPreferences";

    public readonly List<Constat> Points = new List<Constat>();
    public DateTime Date;                       // celle du dernier scan, ou le minimum
    string pc = "";
    public string Pc { get { return Regex.Replace(pc, "(\\d+) (Go de mémoire|GB of memory)$", m => L.F("{0} Go de mémoire", "{0} GB of memory", m.Groups[1].Value)); } }      // ce PC en une ligne
    public bool EnCours { get; private set; }
    public bool Complet { get { return EnCours && entier; } }       // un vrai scan, celui qu'on montre
    public int Etape { get; private set; }      // la pièce que le scan regarde
    readonly Reglages reglages;
    readonly Fiche fiche = new Fiche("scan.txt");
    readonly Queue<KeyValuePair<Constat, string>> recus = new Queue<KeyValuePair<Constat, string>>();      // lus à part, un par un
    bool entier;                                // un scan, et pas une simple vérification

    static double Go(long octets) { return octets / 1073741824.0; }
    static string PourCent(double n) { return L.F("{0} %", "{0}%", Math.Round(n)); }

    public static string Domaine(int d)
    {
        return new string[] { L.T("Écran", "Screen"), L.T("Carte graphique", "Graphics card"), L.T("Processeur", "Processor"), L.T("Mémoire", "Memory"), L.T("Disques", "Drives"),
                              L.T("Réseau", "Network"), "Windows", L.T("Programmes ouverts", "Open programs") }[d];
    }

    public Scan(Reglages reglages)
    {
        this.reglages = reglages;
        Construire();
        foreach (Constat p in Points)
        {
            p.Actuel = fiche.Lire("etat " + p.Cle);         // le dernier scan reste affiché
            if (p.Actuel != null && !Lisible(p))
                p.Actuel = null;
            p.Ignore = fiche.Toutes("ignore").Contains(p.Cle);
        }
        DateTime.TryParse(fiche.Lire("date"), CultureInfo.InvariantCulture, DateTimeStyles.None, out Date);
        pc = fiche.Lire("pc") ?? "";
    }

    // Un état écrit par une autre version peut avoir une autre forme.
    static bool Lisible(Constat p)
    {
        try { return p.Valeur(p.Actuel) != null && (p.Bon || p.Expliquer(p.Actuel) != null) && p.Effet >= 0; }
        catch (Exception) { return false; }
    }

    void Construire()
    {
        MettreEcran();
        MettreCarte();
        MettreProcesseur();
        MettreMemoire();
        MettreDisques();
        MettreReseau();
        MettreWindows();
        MettreFond();
    }

    // La langue a changé : les mêmes états, avec leurs textes dans la nouvelle.
    public void Traduire()
    {
        List<Constat> avant = new List<Constat>(Points);
        Points.Clear();
        Construire();
        foreach (Constat p in Points)
        {
            Constat x = avant.Find(a => a.Cle == p.Cle);
            if (x == null)
                continue;
            p.Actuel = x.Actuel;
            p.Lu = x.Lu;
            p.Ignore = x.Ignore;
        }
        if (Date != DateTime.MinValue && !EnCours)
            Lire(Points.FindAll(p => p.Cle == "suggestions"), false);       // son état contient des mots
    }

    // ------------------------------------------------ Les pièces

    void MettreEcran()
    {
        Points.Add(new Constat
        {
            Cle = "frequence", Domaine = Ecran, Poids = 3, Page = "ms-settings:display-advanced", Titre = L.T("Fréquence de l'écran", "Screen refresh rate"),
            Lire = delegate { int n, max; return !Affichage.Frequences(out n, out max) ? null : n + "/" + max; },
            Juger = e => Sur(e, 1) - Sur(e, 0) <= 1,
            Part = e => Sur(e, 0) / Sur(e, 1),
            Valeur = e => L.F("{0} Hz sur {1}", "{0} of {1} Hz", Sur(e, 0), Sur(e, 1)),
            Expliquer = e => L.F("Ton écran affiche {0} images par seconde. Il peut en afficher {1}.", "Your screen shows {0} frames per second. It can show {1}.", Sur(e, 0), Sur(e, 1)),
            Faire = e => L.T("Paramètres > Écran > Affichage avancé : choisis la fréquence la plus haute.", "Settings > Display > Advanced display: pick the highest refresh rate.")
        });
        Points.Add(new Constat
        {
            Cle = "branchement", Domaine = Ecran, Poids = 3, Titre = L.T("Écran branché sur la carte graphique", "Screen plugged into the graphics card"),
            Lire = delegate
            {
                List<CarteVideo> cartes = Materiel.Cartes();
                CarteVideo puissante = cartes.Find(c => c.Dediee);
                if (Materiel.Portable || puissante == null)
                    return null;
                string ici = CarteGraphique.Principale();
                return ici == "" || Materiel.Dediee(ici) || !cartes.Exists(c => c.Nom == ici) ? "oui" : Materiel.Court(ici) + "|" + Materiel.Court(puissante.Nom);
            },
            Juger = e => e == "oui",
            Valeur = e => e == "oui" ? L.T("oui", "yes") : L.T("non", "no"),
            Expliquer = e => L.F("Il est relié à la puce du processeur ({0}), pas à ta {1}.", "It is connected to the processor's own chip ({0}), not to your {1}.", e.Split('|')[0], e.Split('|')[1]),
            Faire = e => L.T("Derrière le PC, branche le câble de l'écran sur la carte graphique, pas sur la carte mère.", "At the back of the PC, plug the screen cable into the graphics card, not the motherboard.")
        });
        Points.Add(new Constat
        {
            Cle = "synchro", Domaine = Ecran, Poids = 2, Titre = L.T("G-SYNC ou FreeSync", "G-SYNC or FreeSync"),
            Lire = delegate { bool? s = Nvidia.Synchro(); return s == null ? null : s.Value ? "oui" : "non"; },
            Juger = e => e == "oui",
            Valeur = e => e == "oui" ? L.T("actif", "on") : L.T("coupé", "off"),
            Expliquer = e => L.T("Il est coupé. L'écran et la carte ne vont pas au même rythme : l'image se déchire ou saccade.", "It is off. The screen and the card run at different paces: the picture tears or stutters."),
            Faire = e => L.T("Active FreeSync ou Adaptive-Sync dans le menu de l'écran, puis G-SYNC dans le panneau de configuration NVIDIA.", "Turn on FreeSync or Adaptive-Sync in the screen's own menu, then G-SYNC in the NVIDIA Control Panel.")
        });
    }

    void MettreCarte()
    {
        Points.Add(new Constat
        {
            Cle = "pilote", Domaine = Carte, Poids = 2, Page = "pilote", Titre = L.T("Pilote de la carte graphique", "Graphics driver"),
            Lire = delegate
            {
                string nom = CarteGraphique.Meilleure();
                DateTime? date = CarteGraphique.DateDuPilote(nom);
                return CarteGraphique.DeSecours(nom) ? "aucun" : date == null ? null : date.Value.ToString("yyyy-MM-dd");
            },
            Juger = e => e != "aucun" && (DateTime.Today - Jour(e)).TotalDays < 240,
            Peser = e => e == "aucun" ? 3 : 2,
            Valeur = e => e == "aucun" ? L.T("absent", "missing") : L.F("du {0}", "from {0}", L.Date(Jour(e))),
            Expliquer = e => e == "aucun" ? L.T("Windows se sert d'un pilote de secours. Les jeux tournent très mal avec lui.", "Windows is using a fallback driver. Games run very badly with it.")
                                          : L.F("Il date du {0}. Les fabricants en sortent un nouveau pour chaque grand jeu.", "It is from {0}. Makers release a new one for every big game.", L.Date(Jour(e))),
            Faire = e => L.T("Prends le dernier sur le site du fabricant, puis redémarre.", "Get the latest from the maker's website, then restart.")
        });
        Points.Add(new Constat
        {
            Cle = "deux cartes", Domaine = Carte, Poids = 3, Page = "ms-settings:display-advancedgraphics", Titre = L.T("Jeux sur la carte graphique puissante", "Games on the powerful graphics card"),
            Lire = delegate
            {
                List<Profil> jeux = reglages.Profils.FindAll(p => File.Exists(p.Chemin));
                if (jeux.Count == 0 || !Materiel.Portable || !Materiel.Cartes().Exists(c => c.Dediee) || !Materiel.Cartes().Exists(c => !c.Dediee))
                    return null;
                return L.Liste(jeux.FindAll(p => !((Registre.Moi(Graphismes, p.Chemin) as string ?? "") + ";").Contains("GpuPreference=2;")).ConvertAll(p => p.Titre));
            },
            Juger = e => e == "",
            Valeur = e => e == "" ? L.T("réglé", "set") : L.T("à régler", "to set"),
            Expliquer = e => L.F("Ton PC a deux puces graphiques, et Windows choisit tout seul pour : {0}.", "Your PC has two graphics chips, and Windows picks one by itself for: {0}.", L.Debut(e, 3)),
            Faire = e => L.T("Paramètres > Écran > Graphiques : ajoute le jeu, puis choisis « Performances élevées ».", "Settings > Display > Graphics: add the game, then choose High performance.")
        });
        Points.Add(new Constat
        {
            Cle = "nvidia", Domaine = Carte, Poids = 1, Titre = L.T("NVIDIA : performances maximales en jeu", "NVIDIA: maximum performance in games"),
            Lire = delegate { return Nvidia.Demander(reglages.Profils); },
            Juger = e => e == "",
            Valeur = e => e == "" ? L.T("réglé", "set") : L.T("à régler", "to set"),
            Expliquer = e => L.F("Dans les jeux légers, la carte baisse sa fréquence. À régler pour : {0}.", "In light games, the card lowers its clock speed. To set for: {0}.", L.Debut(e, 3)),
            Faire = e => L.T("NVIDIA App > Graphismes > le jeu > Mode de gestion de l'alimentation : performances maximales.", "NVIDIA App > Graphics > the game > Power management mode: prefer maximum performance.")
        });
        Points.Add(new Constat
        {
            Cle = "port", Domaine = Carte, Poids = 2, Titre = L.T("Port de la carte graphique", "Graphics card slot"),
            Lire = delegate
            {
                CarteVideo c = Materiel.Cartes().Find(x => x.Dediee);       // certaines n'ont que quatre voies, et les Arc se lisent mal
                return Materiel.Portable || c == null || Regex.IsMatch(c.Nom, @"RX (6[45]00|5300)|GT (1030|7[13]0)|Arc") ? null : Port.Voies(c.Appareil);
            },
            Juger = e => Sur(e, 0) >= Math.Min(8, Sur(e, 1)),
            Part = e => Sur(e, 0) / Sur(e, 1),
            Valeur = e => Sur(e, 0) >= Sur(e, 1) ? "x" + Sur(e, 0) : L.F("x{0} sur x{1}", "x{0} of x{1}", Sur(e, 0), Sur(e, 1)),
            Expliquer = e => Sur(e, 0) == 1 ? L.F("Elle utilise 1 voie au lieu de {0}. Dans les jeux récents, elle attend ses données.", "It uses 1 lane instead of {0}. In recent games, it waits for its data.", Sur(e, 1))
                                               : L.F("Elle utilise {0} voies au lieu de {1}. Dans les jeux récents, elle attend ses données.", "It uses {0} lanes instead of {1}. In recent games, it waits for its data.", Sur(e, 0), Sur(e, 1)),
            Faire = e => L.T("PC éteint, mets-la dans le port long le plus proche du processeur. Un SSD peut aussi lui prendre des voies : le manuel de la carte mère le dit.", "With the PC off, move it to the long slot closest to the processor. An SSD can also take some of its lanes: the motherboard manual tells you.")
        });
        Points.Add(new Constat
        {
            Cle = "rebar", Domaine = Carte, Poids = 1, Titre = "Resizable BAR",
            Lire = delegate
            {
                CarteVideo c = Materiel.Cartes().Find(x => x.Dediee && Port.Extensible(x.Nom));
                long fenetre = c == null ? 0 : Port.Fenetre(c.Appareil);
                return fenetre == 0 ? null : fenetre > 1L << 30 ? "oui" : Materiel.Portable ? null : c.Nom.Contains("Arc") ? "non|3" : c.Nom.Contains("Radeon") ? "non|2" : "non|1";
            },
            Juger = e => e == "oui",
            Peser = e => e == "oui" ? 1 : Nombre(e.Split('|')[1]),
            Valeur = e => e == "oui" ? L.T("actif", "on") : L.T("coupé", "off"),
            Expliquer = e => L.T("Il est coupé. Le processeur voit la mémoire de la carte par petits bouts, et certains jeux y perdent quelques images par seconde.", "It is off. The processor sees the card's memory in small pieces, and some games lose a few frames per second."),
            Faire = e => L.T("Dans le BIOS, active « Above 4G Decoding » puis « Resizable BAR » (« Smart Access Memory » chez AMD). S'il n'y a rien, ta carte mère ne le permet pas.", "In the BIOS, turn on Above 4G Decoding, then Resizable BAR (Smart Access Memory with AMD). If there is nothing, your motherboard does not allow it.")
        });
        Points.Add(new Constat
        {
            Cle = "planification", Domaine = Carte, Poids = 1, Page = "ms-settings:display-advancedgraphics-default", Titre = L.T("Planification GPU matérielle", "Hardware GPU scheduling"),
            Lire = delegate
            {
                if (!Materiel.Dediee(CarteGraphique.Principale()))
                    return null;
                bool? p = Port.Planifiee;
                return p == null ? null : p.Value ? "oui" : Registre.Egal(Registre.Machine(@"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode"), 2) ? "attend" : "non";
            },
            Juger = e => e != "non",
            Valeur = e => e == "oui" ? L.T("active", "on") : e == "attend" ? L.T("au prochain redémarrage", "after the next restart") : L.T("coupée", "off"),
            Expliquer = e => L.T("Elle est coupée. La carte s'organise alors avec l'aide du processeur, et la génération d'images de DLSS ne marche pas.", "It is off. The card then relies on the processor to organise its work, and DLSS frame generation does not work."),
            Faire = e => L.T("Paramètres > Écran > Graphiques > Paramètres par défaut : active-la, puis redémarre.", "Settings > Display > Graphics > Default settings: turn it on, then restart.")
        });
    }

    void MettreProcesseur()
    {
        Points.Add(new Constat
        {
            Cle = "energie", Domaine = Processeur, Poids = 1, Page = "ms-settings:powersleep", Titre = L.T("Mode d'alimentation", "Power mode"),
            Lire = delegate { return Materiel.Portable && !Materiel.SurSecteur ? "batterie" : Energie.Lire(); },
            Juger = e => e == "performances",
            Peser = e => e == "batterie" || e.StartsWith("économie") ? 2 : 1,
            Valeur = e => e == "performances" ? L.T("performances", "performance") : e == "batterie" ? L.T("sur batterie", "on battery") : e.StartsWith("économie") ? L.T("économie", "power saver") : L.T("équilibré", "balanced"),
            Expliquer = e => e == "batterie" ? L.T("Sur batterie, un portable garde sa puissance pour durer.", "On battery, a laptop holds back its power to last longer.")
                           : e.StartsWith("économie") ? L.T("Windows économise l'énergie et ralentit le processeur.", "Windows is saving power and slowing the processor down.")
                                                      : L.T("En mode équilibré, le processeur met un instant à repartir à fond.", "In balanced mode, the processor takes a moment to get back to full speed."),
            Faire = e => e == "batterie" ? L.T("Branche le chargeur, puis refais le scan.", "Plug in the charger, then scan again.")
                                         : L.T("Paramètres > Système > Alimentation : choisis « Meilleures performances ».", "Settings > System > Power: choose Best performance.")
        });
        Points.Add(new Constat
        {
            Cle = "bride", Domaine = Processeur, Poids = 3, Page = "control.exe powercfg.cpl,,3", Titre = L.T("Processeur à pleine vitesse", "Processor at full speed"),
            Lire = delegate { int n = Energie.Maximum(); return n < 0 ? null : n.ToString(); },
            Juger = e => Nombre(e) >= 100,
            Valeur = e => PourCent(Nombre(e)),
            Expliquer = e => L.F("Windows le limite à {0} %. Il perd sa vitesse turbo.", "Windows limits it to {0}%. It loses its turbo speed.", e),
            Faire = e => L.T("Gestion de l'alimentation du processeur > État maximal du processeur : 100 %.", "Processor power management > Maximum processor state: 100%.")
        });
        Points.Add(new Constat
        {
            Cle = "freinage", Domaine = Processeur, Poids = 3, Titre = L.T("Ralentissements du processeur", "Processor slowdowns"),
            Lire = delegate { return Materiel.Ralentissements().ToString(); },
            Juger = e => Nombre(e) < 3,
            Valeur = e => Nombre(e) == 0 ? L.T("aucun en 7 jours", "none in 7 days") : L.F("{0} en 7 jours", "{0} in 7 days", e),
            Expliquer = e => L.F("En 7 jours, la carte mère l'a ralenti à {0} reprises. C'est souvent la chaleur, ou un chargeur trop faible.", "In 7 days, the motherboard slowed it down {0} times. It is often heat, or a charger that is too weak.", e),
            Faire = e => L.T("Dépoussière le PC et vérifie que les ventilateurs tournent. Sur un portable, joue avec le chargeur d'origine.", "Clean out the dust and check that the fans spin. On a laptop, play with the original charger.")
        });
    }

    void MettreMemoire()
    {
        Points.Add(new Constat
        {
            Cle = "memoire taille", Domaine = Memoire, Poids = 2, Titre = L.T("Quantité de mémoire", "Amount of memory"),
            Lire = delegate { int n = Materiel.Installee(); return n == 0 ? null : n.ToString(); },
            Juger = e => Nombre(e) >= 14,
            Part = e => Nombre(e) / 16.0, Achat = e => true,
            Valeur = e => L.F("{0} Go", "{0} GB", e),
            Expliquer = e => L.F("{0} Go, c'est juste pour les jeux récents. Le reste déborde sur le disque, bien plus lent.", "{0} GB is tight for recent games. The rest spills onto the drive, which is much slower.", e),
            Faire = e => L.T("Vise 16 Go, en deux barrettes. En attendant, ferme ton navigateur avant de jouer.", "Aim for 16 GB, as two sticks. Until then, close your browser before you play.")
        });
        Points.Add(new Constat
        {
            Cle = "memoire vitesse", Domaine = Memoire, Poids = 2, Titre = L.T("Vitesse de la mémoire", "Memory speed"),
            Lire = delegate
            {
                List<Barrette> b = Materiel.Barrettes().FindAll(x => x.Reglee > 0 && x.Vendue > 0);
                if (b.Count == 0)
                    return null;
                b.Sort((x, y) => x.Vendue - y.Vendue);      // toutes suivent la plus lente
                return b[0].Reglee + "/" + Math.Max(b[0].Vendue, b[0].Reglee);
            },
            Juger = e => Sur(e, 0) >= Sur(e, 1) * 0.97,
            Part = e => Sur(e, 0) / Sur(e, 1),
            Valeur = e => L.F("{0} MT/s sur {1}", "{0} of {1} MT/s", Sur(e, 0), Sur(e, 1)),
            Expliquer = e => L.F("Elle tourne à {0} MT/s. Tes barrettes sont faites pour {1}.", "It runs at {0} MT/s. Your sticks are made for {1}.", Sur(e, 0), Sur(e, 1)),
            Faire = e => L.T("Dans le BIOS, active le profil XMP, DOCP ou EXPO. S'il n'existe pas, ta carte mère ne le permet pas.", "In the BIOS, turn on the XMP, DOCP or EXPO profile. If there is none, your motherboard does not allow it.")
        });
        Points.Add(new Constat
        {
            Cle = "memoire canaux", Domaine = Memoire, Poids = 2, Titre = L.T("Mémoire en double canal", "Dual channel memory"),
            Lire = delegate
            {
                List<Barrette> b = Materiel.Barrettes();
                return b.Count == 0 ? null : b.Count == 1 ? "une" : b[0].Canal != "" && b.TrueForAll(x => x.Canal == b[0].Canal) ? "meme" : "oui";
            },
            Juger = e => e == "oui",
            Part = e => 0.5, Achat = e => e == "une",
            Valeur = e => e == "oui" ? L.T("oui", "yes") : e == "une" ? L.T("une seule barrette", "a single stick") : L.T("même canal", "same channel"),
            Expliquer = e => e == "une" ? L.T("Avec une seule barrette, la mémoire a deux fois moins de débit.", "With a single stick, memory has half the bandwidth.")
                                        : L.T("Tes barrettes sont sur le même canal : la mémoire a deux fois moins de débit.", "Your sticks share the same channel, so memory has half the bandwidth."),
            Faire = e => e == "une" ? L.T("Ajoute une deuxième barrette identique, si une place est libre.", "Add a second identical stick, if a slot is free.")
                                    : L.T("Déplace une barrette. Le manuel de la carte mère montre les bonnes places, souvent la 2e et la 4e.", "Move one stick. The motherboard manual shows the right slots, often the 2nd and 4th.")
        });
        Points.Add(new Constat
        {
            Cle = "echange", Domaine = Memoire, Poids = 2, Page = "SystemPropertiesPerformance.exe", Titre = L.T("Fichier d'échange", "Page file"),
            Lire = delegate
            {
                string[] f = Registre.Machine(@"SYSTEM\CurrentControlSet\Control\Session Manager\Memory Management", "PagingFiles") as string[];
                return f == null ? null : Array.TrueForAll(f, x => x.Trim() == "") ? "coupé" : "actif";
            },
            Juger = e => e == "actif",
            Valeur = e => e == "actif" ? L.T("actif", "on") : L.T("coupé", "off"),
            Expliquer = e => L.T("Il est coupé. Un jeu peut se fermer d'un coup quand la mémoire est pleine.", "It is off. A game can close suddenly when memory is full."),
            Faire = e => L.T("Avancé > Mémoire virtuelle > Modifier : coche la gestion automatique.", "Advanced > Virtual memory > Change: tick automatic management.")
        });
    }

    void MettreDisques()
    {
        Points.Add(new Constat
        {
            Cle = "windows ssd", Domaine = Disques, Poids = 3, Titre = L.T("Windows sur un SSD", "Windows on an SSD"),
            Lire = delegate { bool? dur = Materiel.DisqueDur(Environment.SystemDirectory); return dur == null ? null : dur.Value ? "non" : "oui"; },
            Juger = e => e == "oui", Achat = e => true,
            Valeur = e => e == "oui" ? "SSD" : L.T("disque dur", "hard drive"),
            Expliquer = e => L.T("Windows est sur un disque dur. Tout le PC l'attend, au démarrage comme en jeu.", "Windows is on a hard drive. The whole PC waits for it, at startup and in games."),
            Faire = e => L.T("Un SSD de 500 Go suffit. Beaucoup de fabricants fournissent l'outil qui copie Windows dessus.", "A 500 GB SSD is enough. Many makers provide the tool that copies Windows onto it.")
        });
        Points.Add(new Constat
        {
            Cle = "jeux ssd", Domaine = Disques, Poids = 2, Titre = L.T("Jeux sur un SSD", "Games on an SSD"),
            Lire = delegate
            {
                List<App> jeux = Jeux.Presents(reglages.Profils);
                if (jeux.Count == 0 || Materiel.DisqueDur(Environment.SystemDirectory) != false)
                    return null;
                return L.Liste(jeux.FindAll(j => Materiel.DisqueDur(j.Chemin) == true).ConvertAll(j => j.Titre));
            },
            Juger = e => e == "",
            Valeur = e => e == "" ? L.T("oui", "yes") : L.F("{0} sur un disque dur", "{0} on a hard drive", e.Split(new string[] { ", " }, StringSplitOptions.None).Length),
            Expliquer = e => L.F("Sur un disque dur : {0}. Les chargements sont longs et l'image peut accrocher.", "On a hard drive: {0}. Loading is slow and the picture can stutter.", L.Debut(e, 3)),
            Faire = e => L.T("Dans Steam : clic droit sur le jeu > Propriétés > Fichiers installés > Déplacer le dossier. Ailleurs, réinstalle-le sur le SSD.", "In Steam: right-click the game > Properties > Installed files > Move install folder. Elsewhere, reinstall it on the SSD.")
        });
        Points.Add(new Constat
        {
            Cle = "place", Domaine = Disques, Poids = 2, Page = Affichage.Windows11 ? "ms-settings:storagerecommendations" : "ms-settings:storagesense",
            Titre = L.T("Place libre sur le disque de Windows", "Free space on the Windows drive"),
            Lire = delegate { DriveInfo d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)); return Math.Round(Go(d.AvailableFreeSpace)) + "/" + Math.Round(Go(d.TotalSize)); },
            Juger = e => Sur(e, 0) >= Math.Min(60, Math.Max(15, Sur(e, 1) * 0.1)),
            Part = e => Sur(e, 0) / Math.Min(60, Math.Max(15, Sur(e, 1) * 0.1)),
            Valeur = e => L.F("{0} Go sur {1}", "{0} of {1} GB", Sur(e, 0), Sur(e, 1)),
            Expliquer = e => L.F("Il reste {0} Go. Presque plein, un SSD ralentit et les mises à jour échouent.", "Only {0} GB left. When almost full, an SSD slows down and updates fail.", Sur(e, 0)),
            Faire = e => L.T("Paramètres > Système > Stockage : Windows propose quoi supprimer.", "Settings > System > Storage: Windows suggests what to remove.")
        });
        Points.Add(new Constat
        {
            Cle = "sante", Domaine = Disques, Poids = 3, Titre = L.T("Santé des disques", "Drive health"),
            Lire = delegate { List<string> l = Materiel.DisquesMalades(); return l == null ? null : L.Liste(l); },
            Juger = e => e == "",
            Valeur = e => e == "" ? L.T("bonne", "good") : L.T("à surveiller", "at risk"),
            Expliquer = e => L.F("Windows signale un problème sur : {0}.", "Windows reports a problem with: {0}.", e),
            Faire = e => L.T("Copie tout de suite tes fichiers importants ailleurs, puis remplace ce disque.", "Copy your important files somewhere else right away, then replace this drive.")
        });
    }

    Liaison liaison;                            // lue une fois par scan, pour les trois points
    List<Lancement> lances;                     // les programmes au démarrage, au dernier passage

    void MettreReseau()
    {
        Points.Add(new Constat
        {
            Cle = "liaison", Domaine = Reseau, Poids = 2, Titre = L.T("Connexion par câble", "Wired connection"),
            Lire = delegate { liaison = Materiel.Reseau(); return liaison == null ? null : liaison.Cable ? "oui" : "non"; },
            Juger = e => e == "oui", Achat = e => true,
            Valeur = e => e == "oui" ? L.T("câble", "cable") : "Wi-Fi",
            Expliquer = e => L.T("Tu joues en Wi-Fi. Le ping peut sauter dès que quelqu'un d'autre s'en sert.", "You play over Wi-Fi. Your ping can jump as soon as someone else uses it."),
            Faire = e => L.T("Tire un câble jusqu'à la box. Trop loin ? Des boîtiers CPL passent par les prises de courant.", "Run a cable to the router. Too far? Powerline adapters use your power sockets.")
        });
        Points.Add(new Constat
        {
            Cle = "cable", Domaine = Reseau, Poids = 1, Titre = L.T("Débit du câble réseau", "Network cable speed"),
            Lire = delegate { return liaison == null || !liaison.Cable || liaison.Debit <= 0 ? null : (liaison.Debit / 1000000).ToString(); },
            Juger = e => Nombre(e) >= 1000, Achat = e => true,
            Part = e => Nombre(e) / 1000.0,
            Valeur = e => Nombre(e) >= 1000 ? L.F("{0} Gb/s", "{0} Gbps", (Nombre(e) / 1000.0).ToString("0.#", L.Culture)) : L.F("{0} Mb/s", "{0} Mbps", e),
            Expliquer = e => L.F("Le câble ou la prise plafonne à {0} Mb/s. Les téléchargements traînent.", "The cable or the port tops out at {0} Mbps. Downloads drag on.", e),
            Faire = e => L.T("Essaie un autre câble, marqué Cat 5e ou Cat 6.", "Try another cable, marked Cat 5e or Cat 6.")
        });
        Points.Add(new Constat
        {
            Cle = "box", Domaine = Reseau, Poids = 2, Titre = L.T("Réponse de la box", "Router response"),
            Lire = delegate
            {
                return liaison == null || liaison.Envois == 0 || liaison.Perdus >= 5 ? null         // certaines box ne répondent jamais
                     : Math.Round(liaison.Moyenne) + "/" + Math.Round(liaison.Maximum) + "/" + liaison.Perdus + "/" + liaison.Envois;
            },
            Juger = e => Sur(e, 2) == 0 && Sur(e, 1) <= 30,
            Valeur = e => Sur(e, 2) == 0 ? Math.Max(1, Sur(e, 0)) + " ms" : Sur(e, 2) == 1 ? L.F("{0} ms, 1 perdu", "{0} ms, 1 lost", Math.Max(1, Sur(e, 0))) : L.F("{0} ms, {1} perdus", "{0} ms, {1} lost", Math.Max(1, Sur(e, 0)), Sur(e, 2)),
            Expliquer = e => Sur(e, 2) == 0 ? L.F("Elle met jusqu'à {0} ms à répondre. En ligne, ça fait des à-coups.", "It takes up to {0} ms to answer. Online, that makes games jumpy.", Sur(e, 1))
                           : Sur(e, 2) == 1 ? L.F("Elle met jusqu'à {0} ms à répondre et perd 1 message sur {1}. En ligne, ça fait des à-coups.", "It takes up to {0} ms to answer and loses 1 message out of {1}. Online, that makes games jumpy.", Sur(e, 1), Sur(e, 3))
                                            : L.F("Elle met jusqu'à {0} ms à répondre et perd {1} messages sur {2}. En ligne, ça fait des à-coups.", "It takes up to {0} ms to answer and loses {1} messages out of {2}. Online, that makes games jumpy.", Sur(e, 1), Sur(e, 2), Sur(e, 3)),
            Faire = e => L.T("Joue avec un câble, ou rapproche-toi de la box et choisis son Wi-Fi 5 GHz.", "Play with a cable, or move closer to the router and use its 5 GHz Wi-Fi.")
        });
    }

    void MettreWindows()
    {
        Points.Add(new Constat
        {
            Cle = "mode jeu", Domaine = Systeme, Poids = 1, Page = "ms-settings:gaming-gamemode", Titre = L.T("Mode Jeu de Windows", "Windows Game Mode"),
            Lire = delegate { return Registre.Egal(Registre.Moi(BarreDeJeu, "AutoGameModeEnabled"), 0) ? "non" : "oui"; },
            Juger = e => e == "oui",
            Valeur = e => e == "oui" ? L.T("actif", "on") : L.T("coupé", "off"),
            Expliquer = e => L.T("Il est coupé. Il empêche Windows d'installer un pilote ou de redémarrer en pleine partie.", "It is off. It keeps Windows from installing a driver or restarting during a match."),
            Faire = e => L.T("Paramètres > Jeux > Mode jeu : active-le.", "Settings > Gaming > Game Mode: turn it on.")
        });
        Points.Add(new Constat
        {
            Cle = "jeux en fenetre", Domaine = Systeme, Poids = 2, Page = "ms-settings:display-advancedgraphics-default", Titre = L.T("Optimisation des jeux en fenêtre", "Optimizations for windowed games"),
            Lire = delegate { return !Affichage.Windows11 ? null : Affichage.Option(Registre.Moi(Graphismes, "DirectXUserGlobalSettings") as string) ? "oui" : "non"; },
            Juger = e => e == "oui",
            Valeur = e => e == "oui" ? L.T("active", "on") : L.T("coupée", "off"),
            Expliquer = e => L.T("Elle est coupée. Elle réduit le retard à l'écran des jeux DirectX 10 et 11 en fenêtre.", "They are off. They reduce display lag for DirectX 10 and 11 games in a window."),
            Faire = e => L.T("Paramètres > Écran > Graphiques > Paramètres par défaut : active-la.", "Settings > Display > Graphics > Default settings: turn them on.")
        });
        Points.Add(new Constat
        {
            Cle = "enregistrement", Domaine = Systeme, Poids = 2, Page = "ms-settings:gaming-gamedvr", Titre = L.T("Enregistrement vidéo en continu", "Constant video recording"),
            Lire = delegate { return Registre.Egal(Registre.Moi(Version + "GameDVR", "HistoricalCaptureEnabled"), 1) ? "actif" : "coupé"; },
            Juger = e => e == "coupé",
            Valeur = e => e == "coupé" ? L.T("coupé", "off") : L.T("actif", "on"),
            Expliquer = e => L.T("Windows filme tes parties en permanence, au cas où. La carte graphique et le disque travaillent pour rien.", "Windows is always filming your games, just in case. The graphics card and the drive work for nothing."),
            Faire = e => L.T("Paramètres > Jeux > Captures : coupe « Enregistrer ce qui s'est passé ».", "Settings > Gaming > Captures: turn off Record what happened.")
        });
        Points.Add(new Constat
        {
            Cle = "remanentes", Domaine = Systeme, Poids = 1, Page = "ms-settings:easeofaccess-keyboard", Titre = L.T("Raccourci des touches rémanentes", "Sticky Keys shortcut"),
            Lire = delegate { int o = Clavier.Remanentes(); return o < 0 || (o & 1) != 0 ? null : (o & 4) != 0 ? "actif" : "coupé"; },      // quelqu'un s'en sert : on n'en parle pas
            Juger = e => e == "coupé",
            Valeur = e => e == "coupé" ? L.T("coupé", "off") : L.T("actif", "on"),
            Expliquer = e => L.T("Cinq appuis sur la touche Maj ouvrent une fenêtre de Windows, même en pleine partie.", "Pressing Shift five times opens a Windows message, even during a match."),
            Faire = e => L.T("Paramètres > Accessibilité > Clavier > Touches rémanentes : coupe le raccourci clavier.", "Settings > Accessibility > Keyboard > Sticky keys: turn off the keyboard shortcut.")
        });
        Points.Add(new Constat
        {
            Cle = "redemarrage", Domaine = Systeme, Poids = 1, Titre = L.T("Dernier redémarrage", "Last restart"),
            Lire = delegate { return (int)Materiel.Allume.TotalDays + (Affichage.RedemarrageAttendu ? "|attendu" : "|"); },
            Juger = e => !e.EndsWith("attendu") && Nombre(e.Split('|')[0]) < 8,
            Valeur = e => e.EndsWith("attendu") ? L.T("attendu", "pending") : Nombre(e.Split('|')[0]) == 0 ? L.T("aujourd'hui ou hier", "today or yesterday") : e.StartsWith("1|") ? L.T("il y a 1 j", "1 day ago") : L.F("il y a {0} j", "{0} days ago", e.Split('|')[0]),
            Expliquer = e => e.EndsWith("attendu") ? L.T("Windows attend un redémarrage pour finir une mise à jour.", "Windows is waiting for a restart to finish an update.")
                           : L.F("Le PC n'a pas redémarré depuis {0} jours. « Arrêter » ne compte pas : Windows garde alors une partie de sa mémoire.", "The PC has not restarted for {0} days. Shut down does not count: Windows then keeps part of its memory.", e.Split('|')[0]),
            Faire = e => L.T("Menu Démarrer > Marche/Arrêt > Redémarrer.", "Start menu > Power > Restart.")
        });
        Points.Add(new Constat
        {
            Cle = "suggestions", Domaine = Systeme, Poids = 0, Page = "ms-settings:privacy-general", Titre = L.T("Suggestions et publicités de Windows", "Windows suggestions and ads"),
            Lire = delegate { return L.Liste(Suggestions.Actives()); },
            Juger = e => e == "",
            Valeur = e => e == "" ? L.T("coupées", "off") : L.T("actives", "on"),
            Expliquer = e => L.F("Actives : {0}.", "On: {0}.", L.Debut(e, 2)),
            Faire = e => L.T("Paramètres > Confidentialité et sécurité > Général, puis Système > Notifications.", "Settings > Privacy & security > General, then System > Notifications.")
        });
        Points.Add(new Constat
        {
            Cle = "integrite", Domaine = Systeme, Info = true, Titre = L.T("Intégrité de la mémoire", "Memory integrity"),
            Lire = delegate { return Registre.Egal(Registre.Machine(@"SYSTEM\CurrentControlSet\Control\DeviceGuard\Scenarios\HypervisorEnforcedCodeIntegrity", "Enabled"), 1) ? "active" : "coupée"; },
            Juger = e => true,
            Valeur = e => e == "active" ? L.T("active", "on") : L.T("coupée", "off"),
            Expliquer = e => e == "active" ? L.T("Elle protège Windows et peut coûter quelques images par seconde. Garde-la : certains jeux en ligne la demandent.", "It protects Windows and can cost a few frames per second. Keep it: some online games require it.")
                                           : L.T("C'est une protection de Windows. Certains jeux en ligne la demandent.", "It is a Windows protection. Some online games require it.")
        });
        Points.Add(new Constat
        {
            Cle = "pointeur", Domaine = Systeme, Info = true, Page = "control.exe main.cpl,,2", Titre = L.T("Précision du pointeur", "Pointer precision"),
            Lire = delegate { return Registre.Moi(@"Control Panel\Mouse", "MouseSpeed") as string == "0" ? "coupée" : "active"; },
            Juger = e => true,
            Valeur = e => e == "active" ? L.T("active", "on") : L.T("coupée", "off"),
            Expliquer = e => e == "active" ? L.T("La souris va plus loin quand tu la bouges vite. Pour les jeux de tir, beaucoup la coupent : à toi de voir.", "The mouse goes further when you move it fast. For shooters, many players turn it off: up to you.")
                                           : L.T("La souris avance toujours pareil, comme beaucoup le préfèrent dans les jeux de tir.", "The mouse always moves the same way, as many prefer in shooters.")
        });
    }

    // Ce qui tourne pendant le scan : deux photos des programmes, à trois secondes d'écart.
    List<Processus> avant, apres;

    void MettreFond()
    {
        Points.Add(new Constat
        {
            Cle = "processeur libre", Domaine = Ouverts, Poids = 2, Titre = L.T("Processeur libre avant de jouer", "Processor free before playing"),
            Lire = delegate
            {
                Stopwatch montre = Stopwatch.StartNew();
                avant = Processus.Tous();
                Thread.Sleep(3000);
                apres = Processus.Tous();
                double duree = montre.Elapsed.TotalSeconds, total = 0;
                if (JeuOuvert || apres.Count == 0)
                    return null;
                Dictionary<string, double> parts = Additionner(delegate(Processus p)
                {
                    Processus a = avant.Find(x => x.Numero == p.Numero && x.Lance == p.Lance);
                    return p.Numero == 0 || a == null ? 0 : (p.Travail - a.Travail) / 1e5 / duree / Environment.ProcessorCount;
                });
                foreach (double part in parts.Values)
                    total += part;
                return Math.Round(total) + "|" + Premiers(parts, 1, PourCent);
            },
            Juger = e => Nombre(e.Split('|')[0]) < 12,
            Part = e => 1 - Nombre(e.Split('|')[0]) / 100.0,
            Valeur = e => L.F("{0} % libre", "{0}% free", 100 - Nombre(e.Split('|')[0])),
            Expliquer = e => L.F("{0} % sont déjà pris, sans aucun jeu : {1}.", "{0}% is already in use, with no game: {1}.", e.Split('|')[0], e.Split('|')[1]),
            Faire = e => L.T("Laisse finir les mises à jour et les analyses, puis ferme ce qui ne sert pas.", "Let updates and scans finish, then close what you do not need.")
        });
        Points.Add(new Constat
        {
            Cle = "memoire libre", Domaine = Ouverts, Poids = 2, Titre = L.T("Mémoire libre avant de jouer", "Memory free before playing"),
            Lire = delegate
            {
                if (JeuOuvert || apres == null || Materiel.Memoire == 0)
                    return null;
                return Materiel.MemoireLibre / 1048576 + "/" + Materiel.Memoire / 1048576 + "|" + Premiers(Additionner(p => p.Memoire / 1048576.0), 300, x => L.Octets((long)(x * 1048576)));
            },
            Juger = e => Sur(e, 0) >= Math.Min(6144, Sur(e, 1) * 0.4),
            Part = e => Sur(e, 0) / Math.Min(6144, Sur(e, 1) * 0.4),
            Valeur = e => L.F("{0} sur {1}", "{0} of {1}", L.Octets((long)Sur(e, 0) << 20), L.Octets((long)Sur(e, 1) << 20)),
            Expliquer = e => L.F("Il reste {0} sans aucun jeu. Les plus gourmands : {1}.", "Only {0} left with no game. The biggest: {1}.", L.Octets((long)Sur(e, 0) << 20), e.Split('|')[1]),
            Faire = e => L.T("Ferme ceux dont tu n'as pas besoin en jouant.", "Close the ones you do not need while playing.")
        });
        Points.Add(new Constat
        {
            Cle = "demarrage", Domaine = Ouverts, Poids = 1, Page = "ms-settings:startupapps", Titre = L.T("Programmes au démarrage", "Startup programs"),
            Lire = delegate
            {
                lances = Demarrage.Tous();
                List<Lancement> l = lances.FindAll(x => x.Actif);
                return l.Count + "|" + L.Liste(l.FindAll(x => x.PeutAttendre).ConvertAll(x => x.Titre));
            },
            Juger = e => e.EndsWith("|"),
            Peser = e => e.Split(new string[] { ", " }, StringSplitOptions.None).Length > 3 ? 2 : 1,
            Valeur = e => e.StartsWith("1|") ? L.T("1 programme", "1 program") : L.F("{0} programmes", "{0} programs", e.Split('|')[0]),
            Expliquer = e => L.F("Ceux-là peuvent attendre que tu les ouvres : {0}.", "These can wait until you open them: {0}.", L.Debut(e.Split('|')[1], 4)),
            Faire = e => L.T("Paramètres > Applications > Démarrage : coupe-les. Ils restent installés.", "Settings > Apps > Startup: turn them off. They stay installed.")
        });
    }

    // ------------------------------------------------ Petites aides

    // « 60/240 » : le premier nombre, le deuxième...
    static double Sur(string etat, int rang)
    {
        double n;
        string[] v = etat.Split('|')[0].Split('/');
        return rang < v.Length && double.TryParse(v[rang], NumberStyles.Float, CultureInfo.InvariantCulture, out n) ? n : 0;
    }

    static int Nombre(string texte) { int n; return int.TryParse(texte, out n) ? n : 0; }

    static DateTime Jour(string texte) { DateTime d; return DateTime.TryParse(texte, CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : DateTime.Today; }

    // Un jeu de la liste est ouvert : le PC n'est pas au repos.
    bool JeuOuvert { get { return reglages.Profils.Exists(p => apres != null && apres.Exists(x => p.Est(x.Nom))); } }

    // Un chiffre par programme, tous ses processus réunis.
    Dictionary<string, double> Additionner(Func<Processus, double> chiffre)
    {
        Dictionary<string, double> d = new Dictionary<string, double>();
        long moi = Process.GetCurrentProcess().Id;
        foreach (Processus p in apres)
        {
            double n = p.Numero == moi || p.Nom == "Idle" ? 0 : chiffre(p), deja;
            if (n <= 0)
                continue;
            d.TryGetValue(p.Nom, out deja);
            d[p.Nom] = deja + n;
        }
        return d;
    }

    // « Google Chrome 2,1 Go, Discord 620 Mo » : les trois premiers, à partir d'un minimum.
    string Premiers(Dictionary<string, double> parts, double minimum, Func<double, string> ecrire)
    {
        Dictionary<string, double> titres = new Dictionary<string, double>();
        foreach (KeyValuePair<string, double> p in parts)
        {
            double deja;
            string titre = Processus.Titre(p.Key, apres.Find(x => x.Nom == p.Key).Numero).Replace(", ", " ").Replace('|', ' ');
            titres.TryGetValue(titre, out deja);
            titres[titre] = deja + p.Value;
        }
        List<KeyValuePair<string, double>> l = new List<KeyValuePair<string, double>>(titres);
        l.RemoveAll(x => x.Value < minimum);
        l.Sort((a, b) => b.Value.CompareTo(a.Value));
        if (l.Count > 3)
            l.RemoveRange(3, l.Count - 3);
        return l.Count == 0 ? L.T("beaucoup de petits programmes", "many small programs") : L.Liste(l.ConvertAll(x => x.Key + " " + ecrire(x.Value)));
    }

    // ------------------------------------------------ Le scan

    public int Total { get { return Points.FindAll(p => p.Compte).Count; } }
    public int Bons { get { return Points.FindAll(p => p.Compte && p.Bon).Count; } }
    public int AAmeliorer { get { return Points.FindAll(p => p.Ameliorable).Count; } }

    // Tout se lit à part. Les résultats arrivent un par un dans la file.
    public void Lancer()
    {
        if (EnCours)
            return;
        Etape = 0;
        foreach (Constat p in Points)
            p.Lu = false;
        Lire(Points, true);
    }

    void Lire(List<Constat> choisis, bool tout)
    {
        EnCours = true;
        entier = tout;
        Constat[] points = choisis.ToArray();
        Fond.Faire(delegate
        {
            foreach (Constat p in points)
            {
                string lu;
                try { lu = p.Lire(); }
                catch (Exception erreur)
                {
                    lu = Illisible;
                    Journal.Noter("Scan, " + p.Cle + " : " + erreur.Message);
                }
                lock (recus)
                    recus.Enqueue(new KeyValuePair<Constat, string>(p, lu));
            }
            lock (recus)
                recus.Enqueue(new KeyValuePair<Constat, string>(null, null));
        });
    }

    // Reçoit les résultats arrivés, « combien » au plus à la fois. Vrai si le travail vient de finir.
    public bool Avancer(int combien)
    {
        for (; combien > 0; combien--)
        {
            KeyValuePair<Constat, string> r;
            lock (recus)
            {
                if (recus.Count == 0)
                    return false;
                r = recus.Dequeue();
            }
            if (r.Key == null)
            {
                EnCours = false;
                if (entier)
                    Finir();
                Enregistrer();
                return true;
            }
            Constat p = Points.Find(x => x.Cle == r.Key.Cle);       // la langue a pu changer entre-temps
            if (p == null)
                continue;
            p.Lu = true;
            Etape = Math.Max(Etape, p.Domaine);
            if (r.Value != Illisible)
                p.Actuel = r.Value;
            else if (entier)
                p.Actuel = null;
        }
        return false;
    }

    void Finir()
    {
        Date = DateTime.Now;
        List<string> pieces = new List<string> { Materiel.Processeur, Materiel.Court(CarteGraphique.Meilleure()), Materiel.Installee() + " Go de mémoire" };
        pieces.RemoveAll(x => x == "");
        pc = L.Liste(pieces);
        Journal.Noter("Scan : " + Bons + " sur " + Total + " au maximum, " + Pc);
        foreach (Constat p in Points)
            if (p.Actuel != null)
                Journal.Noter((p.Bon ? "  bien       " : "  à améliorer ") + p.Cle + " = " + p.Actuel);
    }

    public void Ignorer(Constat p, bool oui)
    {
        p.Ignore = oui;
        Enregistrer();
    }

    void Enregistrer()
    {
        fiche.Mettre("date", Date == DateTime.MinValue ? null : Date.ToString("s", CultureInfo.InvariantCulture));
        fiche.Mettre("pc", pc);
        foreach (Constat p in Points)
            fiche.Mettre("etat " + p.Cle, p.Actuel);
        fiche.Mettre("ignore", Points.FindAll(p => p.Ignore).ConvertAll(p => p.Cle).ToArray());
        fiche.Enregistrer();
    }

    // Ouvre l'endroit de Windows où un point se change.
    public static void Ouvrir(string page)
    {
        if (page == "pilote")
            page = CarteGraphique.Page;
        int espace = page.IndexOf(".exe ") < 0 ? -1 : page.IndexOf(".exe ") + 4;
        ProcessStartInfo c = espace < 0 ? new ProcessStartInfo(page) : new ProcessStartInfo(page.Substring(0, espace), page.Substring(espace + 1));
        c.UseShellExecute = true;
        using (Process.Start(c)) { }
    }
}
