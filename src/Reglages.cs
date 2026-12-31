using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;

class App
{
    public string Nom;          // nom du programme, sans .exe
    public string Titre;        // nom affiché
    public string Chemin;       // sert à retrouver son icône
    public string Dossier = "";         // là où un jeu est installé : son programme peut avoir un autre nom que prévu

    public App(string nom, string titre, string chemin) { Nom = nom; Titre = titre; Chemin = chemin; }
    public bool Est(string nom) { return Nom.Equals(nom, StringComparison.OrdinalIgnoreCase); }
}

// Une place sur un côté de l'écran : l'app qu'on y voit d'abord, puis les suivantes.
class Place : List<App>
{
    public bool A(string nom) { return Exists(a => a.Est(nom)); }

    public override string ToString()
    {
        return Count == 0 ? "" : Count == 1 ? this[0].Titre
             : this[0].Titre + Environment.NewLine + (Count == 2 ? L.F("puis {0}", "then {0}", this[1].Titre) : L.F("puis {0} autres", "then {0} more", Count - 1));
    }
}

// Un jeu ou une app de la liste, avec ses optimisations.
class Profil : App
{
    public const int Gauche = 0, Centre = 1, Droite = 2, Libre = 3;

    public bool Actif = true;           // le bouton ON/OFF
    public Size Taille;                 // la taille voulue, vide si on n'a rien choisi
    public bool Plein;                  // ou tout l'écran
    public int Ou = Libre;              // sa place à l'écran
    public int Voile = 60;              // noirceur autour, en %
    public bool PauseFond = true;       // Wallpaper Engine en pause tant qu'il est ouvert
    public bool AltTab;                 // en plein écran : montrer les apps des côtés par-dessus
    public bool Souris = true;          // en fenêtre : garder la souris dans le jeu pendant qu'on joue
    public readonly List<string> Autres = new List<string>();       // les réglages d'une autre édition, gardés tels quels
    public readonly List<Place>[] Cotes = { new List<Place>(), new List<Place>() };     // gauche, droite

    public Profil(string nom, string titre, string chemin) : base(nom, titre, chemin) { }

    public bool Regle { get { return Plein || !Taille.IsEmpty; } }          // une taille est choisie

    public bool ASurUnCote(string nom) { return Array.Exists(Cotes, c => c.Exists(p => p.A(nom))); }

    // Là où il sera à l'écran. Vide si on n'a rien choisi.
    public Rectangle Cadre(Rectangle ecran)
    {
        return Plein ? ecran : Taille.IsEmpty ? Rectangle.Empty : Format.Placer(ecran, Taille, Ou);
    }
}

// reglages.txt
class Reglages
{
    public readonly List<Profil> Profils = new List<Profil>();
    public string Langue = "";          // « fr », « en », ou vide pour celle de Windows
    public string Apparence = "perkut"; // le thème
    public bool Alerte = true;          // prévenir quand un jeu appelle
    public int Ecran;                   // minutes avant d'assombrir une zone inutilisée, 0 pour OFF
    public int Pause;                   // heures de jeu avant de proposer une pause, 0 pour OFF
    public int Regard;                  // la touche du coup d'œil, 0 pour aucune
    readonly List<string> autres = new List<string>();      // les réglages d'une autre édition, gardés tels quels
    public readonly bool Nouveau;       // premier lancement sur ce PC
    readonly string fichier = Produit.Fichier("reglages.txt");

    public Reglages()
    {
        string[] lignes = File.Exists(fichier) ? File.ReadAllLines(fichier) : new string[0];
        Nouveau = lignes.Length == 0;
        Profil p = null;
        foreach (string ligne in lignes)
        {
            if (ligne.StartsWith("[") && ligne.EndsWith("]"))
            {
                p = new Profil(ligne.Substring(1, ligne.Length - 2), ligne.Substring(1, ligne.Length - 2), "");
                Profils.Add(p);
                continue;
            }
            int egal = ligne.IndexOf('='), n;
            if (egal < 0)
                continue;
            string cle = ligne.Substring(0, egal).Trim(), valeur = ligne.Substring(egal + 1).Trim();
            bool oui = valeur == "oui", nombre = int.TryParse(valeur, out n) && n >= 0;
            if (p == null)              // avant la première app : les réglages généraux
                switch (cle)
                {
                    case "version": break;
                    case "langue": Langue = valeur; break;
                    case "theme": Apparence = valeur; break;
                    case "alerte": Alerte = oui; break;
                    case "ecran": Ecran = nombre ? n : Ecran; break;
                    case "pause": Pause = nombre ? n : Pause; break;
                    case "touche regard": Regard = n; break;
                    case "mises a jour": Maj.Dossier = valeur; break;
                    default: autres.Add(ligne); break;
                }
            else
                switch (cle)
                {
                    case "titre": p.Titre = valeur; break;
                    case "chemin": p.Chemin = valeur; break;
                    case "dossier": p.Dossier = valeur; break;
                    case "actif": p.Actif = oui; break;
                    case "taille": p.Plein = valeur == "plein"; p.Taille = p.Plein ? Size.Empty : Format.Lire(valeur); break;
                    case "place": p.Ou = nombre && n <= 3 ? n : p.Ou; break;
                    case "voile": p.Voile = nombre && n <= 100 ? n : p.Voile; break;
                    case "pause du fond": p.PauseFond = oui; break;
                    case "alt+tab": p.AltTab = oui; break;
                    case "souris": p.Souris = oui; break;
                    case "gauche":
                    case "droite":
                        if (valeur.StartsWith("Perkut."))           // le tableau de bord de Pro : gardé tel quel
                        {
                            p.Autres.Add(ligne);
                            break;
                        }
                        if (valeur != "" && p.Cotes[cle == "gauche" ? 0 : 1].Count < 2)
                            p.Cotes[cle == "gauche" ? 0 : 1].Add(new Place { Lire(valeur) });
                        break;
                    case "gauche puis":
                    case "droite puis":
                        List<Place> cote = p.Cotes[cle == "gauche puis" ? 0 : 1];
                        if (valeur != "" && cote.Count > 0)
                            cote[cote.Count - 1].Add(Lire(valeur));
                        break;
                    default: p.Autres.Add(ligne); break;
                }
        }
        L.Choisir(Langue);
        Themes.Choisir(Apparence);
        if (!Nouveau)
            return;
        Commencer();
        foreach (Profil x in Profils)               // la taille choisie est celle que le jeu a déjà
            Reprendre(x);
        Enregistrer();
    }

    // Premier lancement : les jeux trouvés sur le PC, et une touche qui existe sur ce clavier.
    void Commencer()
    {
        foreach (App a in Jeux.Premiers())
            Profils.Add(new Profil(a.Nom, a.Titre, a.Chemin) { Dossier = a.Dossier, AltTab = !a.Est("cs2") });
        Regard = Touche.SansChevrons ? 0x77 : 0xE2;         // « < » à côté de la touche Maj, sinon F8
    }

    static void Reprendre(Profil p)
    {
        try
        {
            Tailleur t = Tailleur.Pour(p);
            if (t == null || !t.Lire())
                return;
            p.Plein = t.Plein;
            p.Taille = t.Plein ? Size.Empty : t.Taille;
            p.Ou = t.Plein ? p.Ou : t.Ou;
        }
        catch (Exception erreur) { Journal.Noter("Taille de " + p.Titre + " illisible : " + erreur.Message); }
    }

    static App Lire(string valeur)
    {
        string[] v = valeur.Split('|');
        return new App(v[0], v.Length > 1 ? v[1] : v[0], v.Length > 2 ? v[2] : "");
    }

    // Une nouvelle app reprend les optimisations d'une autre, il n'y a plus qu'à ajuster.
    public static Profil Copie(Profil modele, App app)
    {
        Profil p = new Profil(app.Nom, app.Titre, app.Chemin) { Dossier = app.Dossier };
        if (modele == null)
            return p;
        p.Voile = modele.Voile;
        p.PauseFond = modele.PauseFond;
        p.AltTab = modele.AltTab;
        p.Souris = modele.Souris;
        for (int c = 0; c < 2; c++)
            foreach (Place place in modele.Cotes[c])
            {
                Place copie = new Place();
                foreach (App a in place)
                    if (!a.Est(app.Nom))
                        copie.Add(new App(a.Nom, a.Titre, a.Chemin));
                if (copie.Count > 0)
                    p.Cotes[c].Add(copie);
            }
        return p;
    }

    static string Oui(bool b) { return b ? "oui" : "non"; }

    public void Enregistrer()
    {
        List<string> l = new List<string> { "version=1", "langue=" + Langue, "theme=" + Apparence, "alerte=" + Oui(Alerte), "ecran=" + Ecran, "pause=" + Pause, "touche regard=" + Regard };
        l.AddRange(autres);
        if (Maj.Dossier != "")
            l.Add("mises a jour=" + Maj.Dossier);
        foreach (Profil p in Profils)
        {
            l.AddRange(new string[] { "", "[" + p.Nom + "]", "titre=" + p.Titre, "chemin=" + p.Chemin, "actif=" + Oui(p.Actif) });
            if (p.Dossier != "")
                l.Add("dossier=" + p.Dossier);
            if (p.Regle)
                l.Add("taille=" + (p.Plein ? "plein" : p.Taille.Width + "x" + p.Taille.Height));
            l.AddRange(new string[] { "place=" + p.Ou, "voile=" + p.Voile, "pause du fond=" + Oui(p.PauseFond), "alt+tab=" + Oui(p.AltTab), "souris=" + Oui(p.Souris) });
            l.AddRange(p.Autres);
            for (int c = 0; c < 2; c++)
                foreach (Place place in p.Cotes[c])
                    foreach (App a in place)
                        l.Add((c == 0 ? "gauche" : "droite") + (a == place[0] ? "=" : " puis=") + a.Nom + "|" + a.Titre + "|" + a.Chemin);
        }
        try { File.WriteAllLines(fichier, l.ToArray(), Encoding.UTF8); }
        catch (Exception erreur) { Journal.Noter("Réglages non enregistrés : " + erreur.Message); }
    }
}
