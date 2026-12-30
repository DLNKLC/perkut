using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

// La page d'un jeu : sa taille, sa place, les apps à côté et ce qui se passe pendant qu'on joue.
partial class Fenetre
{
    static readonly int[] Niveaux = { 0, 40, 60, 80, 100 };

    Label titre, etat, message, conseil;
    Apercu apercu;
    Bouton agir, retirer;
    readonly List<Bouton> formats = new List<Bouton>();
    Bouton[] positions;
    TextBox largeur, hauteur;
    Interrupteur fond, altTab, souris;
    Size formatsPour;               // l'écran pour lequel les boutons de format sont faits
    Tailleur tailleur;              // ce que le jeu choisi fera à son prochain lancement, relu quand on arrive sur la page
    Profil lu;
    string occupe;                  // un changement de taille est en cours : ce qui se passe

    void CreerJeu()
    {
        Page(pageVide, L.T("Ajoute ton premier jeu", "Add your first game"), null);
        Ecrire(pageVide, L.T("Lance un jeu puis clique sur le bouton : il apparaît dans la liste des apps ouvertes. Choisis ensuite sa taille à l'écran et les apps à mettre à côté.",
                             "Start a game then click the button: it shows up in the list of open apps. Then choose its size on screen and the apps to put beside it."), 28, 60, 560, 48, Theme.Discret);
        Bouton premier = Creer(pageVide, L.T("Ajouter un jeu", "Add a game"), 28, 124, 170, 38);
        premier.Genre = Bouton.Fort;
        premier.Click += delegate { Plus_tard(Ajouter); };

        Page(pageJeu, null, null);
        titre = Ecrire(pageJeu, "", 28, 16, 560, 32, Theme.Texte);
        titre.Font = new Font("Segoe UI Semibold", 15f);
        titre.AutoEllipsis = true;
        etat = Ecrire(pageJeu, "", 28, 48, 660, 22, Theme.Discret);
        retirer = Creer(pageJeu, L.T("Retirer", "Remove"), 618, 16, 84, 30);
        retirer.ForeColor = Theme.Discret;
        retirer.Genre = Bouton.Plat;
        retirer.Click += delegate { Retirer(); };

        apercu = new Apercu { Bounds = new Rectangle(P(28), P(78), P(674), P(236)), Icone = c => Icone(c, 32) };
        for (int c = 0; c < 2; c++)
            for (int r = 0; r < 2; r++)
            {
                int cote = c, rang = r;
                apercu.Places[c, r].Click += delegate { ChoisirPlace(cote, rang); };
            }
        apercu.Change += delegate { DessinerTaille(); };
        apercu.Fini += TailleChangee;
        pageJeu.Controls.Add(apercu);

        message = Ecrire(pageJeu, "", 28, 320, 470, 38, Theme.Discret);
        message.TextAlign = ContentAlignment.MiddleLeft;
        agir = Creer(pageJeu, "", 512, 322, 190, 34);
        agir.Click += delegate { Agir(); };
        Ecrire(pageJeu, "", 28, 370, 674, 1, Theme.Texte).BackColor = Theme.Filet;

        Intitule(pageJeu, L.T("Taille du jeu", "Game size"), null, 382);
        largeur = Case(556, 382);
        Ecrire(pageJeu, "x", 620, 382, 18, 34, Theme.Discret).TextAlign = ContentAlignment.MiddleCenter;
        hauteur = Case(640, 382);
        Intitule(pageJeu, L.T("Sa place à l'écran", "Its place on screen"), null, 428);
        positions = Choix(pageJeu, 428, 702, 78, new string[] { L.T("Gauche", "Left"), L.T("Centre", "Centre"), L.T("Droite", "Right"), L.T("Libre", "Free") },
              () => choisi == null || choisi.Plein ? -1 : choisi.Ou, delegate(int i) { choisi.Ou = i; TailleChangee(); });
        Intitule(pageJeu, L.T("Assombrir autour du jeu", "Dim around the game"), null, 474);
        Choix(pageJeu, 474, 702, 62, new string[] { "OFF", L.F("{0} %", "{0}%", 40), L.F("{0} %", "{0}%", 60), L.F("{0} %", "{0}%", 80), L.T("Noir", "Black") },
              () => choisi == null ? -1 : Array.IndexOf(Niveaux, choisi.Voile),
              delegate(int i) { choisi.Voile = Niveaux[i]; mode.Appliquer(choisi, false); mode.MontrerVoile(choisi); });
        int y = 520;                    // la même ligne pour les deux : un jeu est en fenêtre ou en plein écran
        souris = Ligne(L.T("En pleine partie : la souris reste dans le jeu", "While playing: the mouse stays in the game"), y,
                       delegate(bool oui) { choisi.Souris = oui; mode.Appliquer(choisi, false); conseil.Text = Conseil(); });
        altTab = Ligne(L.T("En plein écran : mes apps par-dessus, avec Alt+Tab ou le coup d'œil", "In full screen: my apps on top, with Alt+Tab or a glance"), y,
                       delegate(bool oui) { choisi.AltTab = oui; occupe = null; mode.Appliquer(choisi, true); DessinerJeu(); });
        if (Steam.FondAnime)
            fond = Ligne(L.T("Mettre Wallpaper Engine en pause", "Pause Wallpaper Engine"), y + 46, delegate(bool oui) { choisi.PauseFond = oui; mode.Appliquer(choisi, false); });
        conseil = Petit(Ecrire(pageJeu, "", 28, 668, 674, 20, Theme.Discret));
    }

    Interrupteur Ligne(string nom, int y, Action<bool> changer)
    {
        Label l = Intitule(pageJeu, nom, null, y);
        Interrupteur i = Basculer(pageJeu, 644, y + 4, nom, changer);
        i.Tag = l;
        return i;
    }

    static void Montrer(Interrupteur i, bool oui) { i.Visible = ((Label)i.Tag).Visible = oui; }

    bool EnFenetre { get { return choisi.Regle && !choisi.Plein; } }

    // Une case pour écrire un nombre de pixels.
    TextBox Case(int x, int y)
    {
        Carte c = new Carte { BackColor = Theme.Creux, Bounds = new Rectangle(P(x), P(y), P(62), P(34)) };
        TextBox t = new TextBox { BorderStyle = BorderStyle.None, BackColor = Theme.Creux, ForeColor = Theme.Texte, TextAlign = HorizontalAlignment.Center, MaxLength = 5 };
        t.SetBounds(P(6), P(9), P(50), P(20));
        t.KeyPress += (envoyeur, e) => e.Handled = !char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar);
        t.KeyDown += (envoyeur, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; LireCases(); } };
        t.Leave += delegate { LireCases(); };
        c.Click += delegate { t.Focus(); };
        c.Controls.Add(t);
        pageJeu.Controls.Add(c);
        c.BringToFront();
        return t;
    }

    // Une taille écrite à la main.
    void LireCases()
    {
        Rectangle e = Screen.PrimaryScreen.Bounds;
        Size t = Format.Lire(largeur.Text + "x" + hauteur.Text), avant = choisi == null ? Size.Empty : choisi.Cadre(e).Size;
        if (choisi == null || t == avant || (t.IsEmpty && !choisi.Regle && largeur.Text == ""))
            return;
        if (!t.IsEmpty)
        {
            t = new Size(Math.Min(t.Width, e.Width), Math.Min(t.Height, e.Height));
            choisi.Plein = t == e.Size;
            choisi.Taille = choisi.Plein ? Size.Empty : t;
            choisi.Ou = choisi.Ou == Profil.Libre ? Profil.Centre : choisi.Ou;
        }
        TailleChangee();
    }

    void CreerFormats()
    {
        Size e = Screen.PrimaryScreen.Bounds.Size;
        if (formatsPour == e)
            return;
        formatsPour = e;
        foreach (Bouton b in formats)
            b.Dispose();
        formats.Clear();
        List<Format> l = Format.Pour(e);
        l.Insert(0, new Format { Nom = L.T("Plein écran", "Full screen") });
        int x = 546, plein = Math.Max(96, (int)(TextRenderer.MeasureText(l[0].Nom, Font).Width / echelle) + 14);       // assez large dans toutes les langues
        for (int i = l.Count - 1; i >= 0; i--)
        {
            Format f = l[i];
            int large = i == 0 ? plein : 58;
            Bouton b = Creer(pageJeu, f.Nom, x -= large + 4, 382, large, 34);
            b.Tag = f.Taille;
            b.Click += delegate
            {
                choisi.Plein = f.Taille.IsEmpty;
                choisi.Taille = f.Taille;
                choisi.Ou = choisi.Ou == Profil.Libre && !choisi.Plein ? Profil.Centre : choisi.Ou;
                TailleChangee();
            };
            formats.Add(b);
        }
    }

    // La taille ou la place vient de changer : on la garde, on la montre, et on voit s'il faut prévenir le jeu.
    void TailleChangee()
    {
        occupe = null;
        mode.Appliquer(choisi, true);
        mode.MontrerVoile(choisi);
        DessinerJeu();
    }

    void DessinerJeu()
    {
        if (visible != pageJeu)
            return;
        if (lu != choisi)
        {
            lu = choisi;
            occupe = null;
            RelireTaille();
        }
        titre.Text = choisi.Titre;
        altTab.Actif = choisi.AltTab;
        souris.Actif = choisi.Souris;
        if (fond != null)
            fond.Actif = choisi.PauseFond;
        CreerFormats();
        foreach (Action a in relire)
            a();
        apercu.Couvre = CouvreTout();
        apercu.Montrer(choisi, Screen.PrimaryScreen.Bounds, mode.PlaceActuelle(choisi), false);
        DessinerTaille();
        conseil.Text = Conseil();
        AfficherEtat();
    }

    void RelireTaille()
    {
        tailleur = Tailleur.Pour(choisi);
        try
        {
            if (tailleur != null && !tailleur.Lire())
                tailleur = null;
        }
        catch (Exception erreur)
        {
            Journal.Noter("Taille de " + choisi.Titre + " illisible : " + erreur.Message);
            tailleur = null;
        }
    }

    // Les boutons de format, les cases et le message, pendant qu'on tire aussi.
    void DessinerTaille()
    {
        Rectangle e = Screen.PrimaryScreen.Bounds;
        Size t = choisi.Cadre(e).Size;
        foreach (Bouton b in formats)
            b.Genre = choisi.Regle && (b.Tag.Equals(Size.Empty) ? choisi.Plein : !choisi.Plein && b.Tag.Equals(choisi.Taille)) ? Bouton.Choisi : Bouton.Normal;
        foreach (Bouton b in positions)
            b.Enabled = !choisi.Plein;
        Montrer(souris, EnFenetre);
        Montrer(altTab, !EnFenetre);
        if (!largeur.Focused)
            largeur.Text = choisi.Regle ? t.Width.ToString() : "";
        if (!hauteur.Focused)
            hauteur.Text = choisi.Regle ? t.Height.ToString() : "";
        SuivreJeu();
    }

    bool AAppliquer { get { return tailleur != null && choisi.Regle && !tailleur.Pareil(choisi, Screen.PrimaryScreen.Bounds); } }

    void SuivreJeu()
    {
        double semaine = mode.Temps.Entre(choisi.Nom, Temps.Lundi(), DateTime.Today);
        Mettre(etat, mode.Etat(choisi) + (semaine >= 60 ? "  " + L.F("Cette semaine : {0}.", "This week: {0}.", Temps.Ecrire(semaine)) : ""));
        bool attention;
        Mettre(message, Message(out attention));
        message.ForeColor = attention ? Theme.Attention : Theme.Discret;
        string bouton = AAppliquer ? L.F("Appliquer à {0}", "Apply to {0}", choisi.Est("cs2") ? "CS2" : choisi.Est("League of Legends") ? "LoL" : choisi.Titre)
                                   : L.T("Placer les apps", "Place the apps");
        if (agir.Text != bouton)
            agir.Text = bouton;
        agir.Genre = AAppliquer ? Bouton.Fort : Bouton.Normal;
        agir.Enabled = occupe == null || !occupe.EndsWith("...");
    }

    // Ce qu'il y a à savoir sur la taille choisie : ce qu'il reste à faire, sinon si les apps tiennent à côté.
    string Message(out bool attention)
    {
        attention = false;
        if (occupe != null)
            return occupe;
        string nom = choisi.Titre;
        if (!choisi.Regle)
        {
            attention = CouvreTout();
            return attention ? L.F("{0} prend tout l'écran : choisis un format pour laisser de la place à tes apps.", "{0} fills the whole screen: pick a format to leave room for your apps.", nom)
                 : L.T("Choisis un format, ou tire les bords du jeu sur le dessin.", "Pick a format, or drag the edges of the game on the drawing.");
        }
        string serre = TropEtroit();
        if (serre != null)
        {
            attention = true;
            return serre;
        }
        if (AAppliquer)
            return tailleur.Plein ? tailleur.SansBords ? L.F("{0} est encore réglé en plein écran sans bordures.", "{0} is still set to full screen, borderless.", nom)
                                                       : L.F("{0} est encore réglé en plein écran.", "{0} is still set to full screen.", nom)
                 : tailleur.Taille.IsEmpty ? L.F("{0} suit encore ses propres réglages.", "{0} still follows its own settings.", nom)
                                           : L.F("{0} est encore réglé en {1}.", "{0} is still set to {1}.", nom, Format.Ecrire(tailleur.Taille));
        if (choisi.Ou == Profil.Libre && !choisi.Plein && tailleur == null)
            return L.T("Place libre : Perkut ne déplace pas ce jeu.", "Free place: Perkut does not move this game.");
        if (tailleur != null)
            return L.F("{0} s'ouvrira à cette taille.", "{0} will open at this size.", nom);
        if (choisi.Plein)
            return L.T("Dans les options du jeu, choisis « Fenêtré sans bordure » pour garder tes apps à portée.", "In the game's options, choose borderless windowed to keep your apps within reach.");
        return L.F("Dans les options du jeu, choisis « Fenêtré » et {0}. Perkut le met en place.", "In the game's options, choose Windowed and {0}. Perkut puts it in place.", Format.Ecrire(choisi.Taille));
    }

    // Des apps attendent sur les côtés, mais le jeu couvre tout l'écran ou s'ouvrira comme ça.
    bool CouvreTout()
    {
        Rectangle ici = mode.PlaceActuelle(choisi);
        return !choisi.AltTab && choisi.Cotes[0].Count + choisi.Cotes[1].Count > 0
            && (ici.IsEmpty ? tailleur != null && tailleur.Plein : ici.Width >= Screen.PrimaryScreen.Bounds.Width);
    }

    // Une app qui ne tient pas à côté du jeu.
    string TropEtroit()
    {
        Rectangle e = Screen.PrimaryScreen.Bounds, jeu = choisi.Cadre(e);
        for (int c = 0; c < 2 && !choisi.Plein; c++)
        {
            int large = c == 0 ? jeu.Left - e.Left : e.Right - jeu.Right;
            foreach (Place place in choisi.Cotes[c])
                foreach (App a in place)
                    if (large < Math.Max(300 * echelle, 0.7 * Fenetres.LargeurMinimale(a.Nom)))
                        return c == 0 ? L.F("Il reste {0} px à gauche, c'est trop étroit pour {1}. Essaie une autre place ou un autre format.",
                                            "Only {0} px left on the left, too narrow for {1}. Try another place or format.", large, a.Titre)
                                      : L.F("Il reste {0} px à droite, c'est trop étroit pour {1}. Essaie une autre place ou un autre format.",
                                            "Only {0} px left on the right, too narrow for {1}. Try another place or format.", large, a.Titre);
                    else if (large < Fenetres.LargeurMinimale(a.Nom))
                        return L.F("{0} a besoin de {1} px, il en reste {2}. Le bord en trop passera derrière le jeu.",
                                   "{0} needs {1} px, there are {2}. The extra edge will go behind the game.", a.Titre, Fenetres.LargeurMinimale(a.Nom), large);
        }
        return null;
    }

    void Agir()
    {
        if (!AAppliquer)
        {
            List<string> faites = mode.PlacerMaintenant(choisi);
            Dire(faites.Count > 0 ? L.F("C'est placé : {0}", "In place: {0}", L.Liste(faites))
                 : choisi.Cotes[0].Count + choisi.Cotes[1].Count == 0 ? L.T("Choisis d'abord une app sur un côté.", "Choose an app on one side first.")
                 : L.T("Rien à placer : apps fermées, ou pas assez de largeur.", "Nothing to place: apps closed, or not wide enough."));
            Activate();
            return;
        }
        Profil p = choisi;
        mode.AppliquerTaille(p, texte => Plus_tard(delegate { Dire(texte); }), texte => Plus_tard(delegate
        {
            if (choisi != p)
                return;
            RelireTaille();
            Dire(texte == "" ? null : texte);
            Dessiner();
        }));
    }

    void Dire(string texte)
    {
        occupe = texte;
        SuivreJeu();
    }

    // Les touches utiles pendant qu'on joue.
    string Conseil()
    {
        Reglages rg = mode.Reglages;
        List<string> l = new List<string>();
        if (rg.Regard != 0)
            l.Add(L.F("garde « {0} » enfoncée pour voir les côtés", "hold “{0}” to see the sides", Touche.Nom(rg.Regard)));
        if (EnFenetre && choisi.Souris)
            l.Add(L.T("Alt+Tab libère la souris", "Alt+Tab frees the mouse"));
        return l.Count == 0 ? "" : L.F("En jeu : {0}.", "While playing: {0}.", L.Liste(l));
    }

    // ------------------------------------------------ Ajouter et retirer

    void Ajouter()
    {
        using (Ajout f = new Ajout(mode, (c, t) => Icone(c, t)))
        {
            if (f.ShowDialog(this) != DialogResult.OK)
                return;
            Profil p = mode.Reglages.Profils.Find(deja => deja.Est(f.Choisie.Nom));
            if (p == null)
            {
                p = Reglages.Copie(choisi, f.Choisie);
                p.Ou = f.Etirable ? Profil.Centre : Profil.Libre;
                mode.Reglages.Profils.Add(p);
                mode.Appliquer(p, true);
                Journal.Noter("Ajouté : " + p.Titre + " (" + p.Nom + ")");
            }
            choisi = p;
            Aller(pageJeu);
        }
    }

    void Retirer()
    {
        if (!Boite.Demander(L.F("Retirer {0} ?", "Remove {0}?", choisi.Titre), L.T("Ses réglages dans Perkut seront perdus. Le jeu, lui, ne change pas.",
                            "Its settings in Perkut will be lost. The game itself does not change."), L.T("Retirer", "Remove"), L.T("Annuler", "Cancel"), 0))
            return;
        Profil p = choisi;
        mode.Reglages.Profils.Remove(p);
        mode.Appliquer(p, false);
        Dessiner();
    }

    // ------------------------------------------------ Les apps à côté

    // Les apps ouvertes en ce moment, par ordre alphabétique.
    public static SortedDictionary<string, KeyValuePair<IntPtr, App>> AppsOuvertes(bool toutes)
    {
        SortedDictionary<string, KeyValuePair<IntPtr, App>> apps = new SortedDictionary<string, KeyValuePair<IntPtr, App>>(StringComparer.CurrentCultureIgnoreCase);
        foreach (KeyValuePair<IntPtr, App> o in Fenetres.Ouvertes(toutes))
        {
            o.Value.Titre = Fenetres.Titre(o.Value.Chemin);
            if (!apps.ContainsKey(o.Value.Titre))
                apps.Add(o.Value.Titre, o);
        }
        return apps;
    }

    // Un menu où l'on choisit l'app d'une place, parmi celles qui sont ouvertes.
    void ChoisirPlace(int cote, int rang)
    {
        List<Place> places = choisi.Cotes[cote];
        Place place = new Place();
        if (rang < places.Count)
            place.AddRange(places[rang]);
        List<App> apps = new List<App>(place);
        foreach (KeyValuePair<IntPtr, App> o in AppsOuvertes(false).Values)
            if (!choisi.Est(o.Value.Nom) && !place.A(o.Value.Nom))
                apps.Add(o.Value);

        List<Place>[] avant = { Copier(choisi.Cotes[0]), Copier(choisi.Cotes[1]) };
        ContextMenuStrip menu = Theme.Menu();
        menu.ShowCheckMargin = true;
        bool change = false;
        foreach (App app in apps)
        {
            App a = app;
            ToolStripMenuItem ligne = new ToolStripMenuItem(a.Titre.Replace("&", "&&"), Icone(a.Chemin, 32));
            ligne.Checked = place.A(a.Nom);
            ligne.Click += delegate
            {
                change = true;
                ligne.Checked = !ligne.Checked;
                foreach (ToolStripItem autre in menu.Items)         // une app par place
                    if (autre is ToolStripMenuItem && autre != ligne)
                        ((ToolStripMenuItem)autre).Checked = false;
                place.Clear();
                if (ligne.Checked)
                    place.Add(a);
                else
                    place.RemoveAll(x => x.Est(a.Nom));
                Ranger(avant, place, cote, rang);
            };
            menu.Items.Add(ligne);
        }
        if (menu.Items.Count > 0)
            menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("Il en manque une ? Ouvre-la d'abord.", "One is missing? Open it first.")).Enabled = false;
        menu.Closed += delegate
        {
            if (change)
                Plus_tard(delegate { occupe = null; mode.Appliquer(choisi, true); DessinerJeu(); });
        };
        Bouton b = apercu.Places[cote, rang];
        menu.Show(b, new Point(0, b.Height));
    }

    static List<Place> Copier(List<Place> places)
    {
        return places.ConvertAll(p => { Place copie = new Place(); copie.AddRange(p); return copie; });
    }

    // Remet la disposition d'avant avec une place changée. Une app n'est qu'à un endroit : elle quitte l'ancien.
    void Ranger(List<Place>[] avant, Place nouvelle, int cote, int rang)
    {
        for (int c = 0; c < 2; c++)
        {
            List<Place> places = Copier(avant[c]);
            foreach (Place p in places)
                p.RemoveAll(a => nouvelle.A(a.Nom));
            if (c == cote && rang < places.Count)
                places[rang].Clear();
            else if (c == cote)
                places.Add(new Place());
            if (c == cote)
                places[Math.Min(rang, places.Count - 1)].AddRange(nouvelle);
            places.RemoveAll(p => p.Count == 0);
            choisi.Cotes[c].Clear();
            choisi.Cotes[c].AddRange(places);
        }
        mode.Reglages.Enregistrer();
    }
}
