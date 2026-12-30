using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// Le scan : ce que le PC donne, ce qu'il pourrait donner, et quoi faire.
partial class Fenetre
{
    readonly Panel lignes = new Panel();            // ce qui défile sous le titre
    readonly Timer rythme = new Timer { Interval = 45 };
    readonly Label[] releves = new Label[8];        // ce qu'on sait de chaque pièce, pendant le scan
    Label resume, messageScan, enTete;
    Bouton scanner, partager, principal;
    Bande bande;
    bool dessinePourScan;                           // la page montre le scan en train de se faire

    void CreerScan()
    {
        Page(pageScan, L.T("Scan du PC", "PC scan"), null);
        resume = Ecrire(pageScan, "", 28, 60, 660, 22, Theme.Discret);
        resume.AutoEllipsis = true;
        scanner = Creer(pageScan, "", 542, 24, 160, 34);
        scanner.Click += delegate { Scanner(); };
        partager = Creer(pageScan, L.T("Copier en image", "Copy as image"), 366, 24, 170, 34);
        partager.Genre = Bouton.Plat;
        partager.ForeColor = Theme.Discret;
        partager.Click += delegate { Partager(); };
        int haut = 94;
        lignes.SetBounds(P(20), P(haut), P(706), P(658 - haut));
        lignes.AutoScroll = true;
        pageScan.Controls.Add(lignes);
        messageScan = Ecrire(pageScan, "", 28, 666, 456, 38, Theme.Texte);
        messageScan.TextAlign = ContentAlignment.MiddleLeft;
        principal = Creer(pageScan, "", 492, 668, 210, 36);
        principal.Genre = Bouton.Fort;
        principal.Click += delegate { Plus_tard(ActionPrincipale); };
        rythme.Tick += delegate { Avancer(); };
        rythme.Start();
        Disposed += delegate { rythme.Dispose(); };
    }

    // Le résultat en image, dans le presse-papiers.
    void Partager()
    {
        try
        {
            using (Bitmap image = Affiche.Dessiner(mode.Scan))
                Clipboard.SetImage(image);
            messageScan.Text = L.T("L'image de ton scan est copiée. Colle-la où tu veux.", "The image of your scan is copied. Paste it wherever you like.");
        }
        catch (Exception erreur) { messageScan.Text = L.F("Impossible de copier : {0}", "Cannot copy: {0}", erreur.Message); }
    }

    void Scanner()
    {
        messageScan.Text = "";
        mode.Scan.Lancer();
        DessinerScan();
    }

    // Pendant le scan, un résultat à la fois : on voit chaque pièce passer.
    void Avancer()
    {
        Scan s = mode.Scan;
        if (!s.EnCours)
            return;
        bool fini = s.Avancer(s.Complet && visible == pageScan ? 1 : 100);
        if (fini)
            DessinerScan();
        else if (s.Complet && dessinePourScan)
            SuivreScan();
    }

    void SuivreScan()
    {
        Scan s = mode.Scan;
        bande.Suivre();
        Mettre(enTete, Scan.Domaine(s.Etape) + "...");
        for (int d = 0; d < 8; d++)
        {
            List<Constat> lus = s.Points.FindAll(p => p.Domaine == d && p.Lu && p.Compte);
            bool passe = d < s.Etape;
            int bas = lus.FindAll(p => p.Ameliorable).Count;
            Mettre(releves[d], d > s.Etape ? "" : d == s.Etape ? "..." : bas == 0 ? L.T("au maximum", "at its best") : bas == 1 ? L.T("1 point à améliorer", "1 point to improve") : L.F("{0} points à améliorer", "{0} points to improve", bas));
            releves[d].ForeColor = passe && bas == 0 ? Theme.Bien : passe ? Theme.Attention : Theme.Discret;
        }
    }

    void DessinerScan()
    {
        Scan s = mode.Scan;
        int n = s.AAmeliorer;
        versScan.Text = L.T("Scan du PC", "PC scan") + (n == 0 || s.Complet ? "" : "  (" + n + ")");
        if (visible != pageScan)
            return;
        resume.Text = s.Pc != "" ? s.Pc : L.T("Écran, carte graphique, mémoire, disques, réseau et Windows", "Screen, graphics card, memory, drives, network and Windows");
        scanner.Text = s.Complet ? L.T("Scan en cours...", "Scanning...") : L.T("Refaire le scan", "Scan again");
        scanner.Visible = s.Complet || s.Date != DateTime.MinValue;
        scanner.Enabled = !s.Complet;
        partager.Visible = !s.Complet && s.Date != DateTime.MinValue;
        principal.Visible = false;
        int haut = lignes.AutoScrollPosition.Y;
        lignes.SuspendLayout();
        Vider(lignes);
        dessinePourScan = false;
        if (s.Complet || s.Date == DateTime.MinValue)
            Attente();
        else
            Resultats();
        lignes.ResumeLayout();
        lignes.AutoScrollPosition = new Point(0, s.Complet ? 0 : -haut);
    }

    // ------------------------------------------------ Avant et pendant

    static readonly string[,] Regardes =
    {
        { "fréquence, branchement, G-SYNC", "refresh rate, connection, G-SYNC" }, { "pilote, port, puissance en jeu", "driver, slot, power in games" }, { "vitesse, alimentation, chaleur", "speed, power, heat" },
        { "quantité, vitesse, double canal", "amount, speed, dual channel" }, { "SSD, place libre, santé", "SSD, free space, health" }, { "câble ou Wi-Fi, réponse de la box", "cable or Wi-Fi, router response" },
        { "Mode Jeu, enregistrement, redémarrage", "Game Mode, recording, restart" }, { "ce qui occupe le processeur et la mémoire", "what is using the processor and memory" }
    };

    void Attente()
    {
        bool enCours = mode.Scan.Complet;
        lignes.Controls.Add(bande = new Bande(mode.Scan) { Bounds = new Rectangle(P(8), 0, P(676), P(56)) });
        enTete = Ecrire(lignes, enCours ? "" : L.T("Ton PC donne-t-il tout ce qu'il a ?", "Is your PC giving all it has?"), 8, 76, 660, 30, Theme.Texte);
        enTete.Font = new Font("Segoe UI Semibold", 14f);
        int y = 116;
        if (!enCours)
        {
            Ecrire(lignes, L.T("Le scan compare chaque pièce à ce qu'elle sait faire, puis te dit quoi changer et ce que tu y gagnes. Il dure une dizaine de secondes. Il ne modifie rien et n'envoie rien.",
                               "The scan compares each part to what it can do, then tells you what to change and what you gain. It takes about ten seconds. It changes nothing and sends nothing."), 8, y, 640, 44, Theme.Discret);
            Bouton b = Creer(lignes, L.T("Scanner mon PC", "Scan my PC"), 8, y + 56, 190, 40);
            b.Genre = Bouton.Fort;
            b.Click += delegate { Plus_tard(Scanner); };
            y += 122;
        }
        for (int d = 0; d < 8; d++)
        {
            Ecrire(lignes, Scan.Domaine(d), 8, y, 200, 26, Theme.Texte);
            releves[d] = Ecrire(lignes, enCours ? "" : L.T(Regardes[d, 0], Regardes[d, 1]), 212, y, 470, 26, Theme.Discret);
            y += 28;
        }
        if (enCours)
        {
            dessinePourScan = true;
            SuivreScan();
        }
    }

    // ------------------------------------------------ Après

    void Resultats()
    {
        Scan s = mode.Scan;
        lignes.Controls.Add(bande = new Bande(s) { Bounds = new Rectangle(P(8), 0, P(676), P(56)) });
        bande.Suivre();
        Label t = Ecrire(lignes, s.Bons == s.Total ? L.T("Tout est au maximum", "Everything is at its best") : L.F("{0} points sur {1} au maximum", "{0} points out of {1} at their best", s.Bons, s.Total), 8, 70, 420, 28, Theme.Texte);
        t.Font = new Font("Segoe UI Semibold", 13f);
        int jours = (DateTime.Today - s.Date.Date).Days;
        Ecrire(lignes, jours == 0 ? L.F("Fait aujourd'hui à {0}", "Scanned today at {0}", s.Date.ToString("HH:mm")) : jours == 1 ? L.F("Fait hier à {0}", "Scanned yesterday at {0}", s.Date.ToString("HH:mm"))
                : L.F("Fait le {0} à {1}", "Scanned on {0} at {1}", L.Jour(s.Date), s.Date.ToString("HH:mm")),
               434, 74, 250, 24, Theme.Discret).TextAlign = ContentAlignment.TopRight;
        int y = 112;
        string[] effets = { L.T("Confort, sans effet sur les images par seconde", "Comfort, no effect on frame rate"), L.T("Petit effet", "Small effect"), L.T("Effet moyen", "Medium effect"), L.T("Effet fort", "Strong effect") };
        for (int e = 3; e >= 0; e--)
        {
            y = Rubrique(effets[e], s.Points.FindAll(p => p.Ameliorable && p.Effet == e && !p.Payant && !EstChange(p)), y, AAmeliorer);
            if (e == 1)
                y = Rubrique(L.T("Demande une pièce ou un câble", "Needs a part or a cable"), Trier(s.Points.FindAll(p => p.Ameliorable && p.Payant)), y, AAmeliorer);
        }
        y = Rubrique(L.T("Au maximum", "At its best"), s.Points.FindAll(p => p.Bon && p.Montre), y, Bien);
        y = Rubrique(L.T("Bon à savoir", "Good to know"), s.Points.FindAll(p => p.Info && p.Actuel != null), y, ASavoir);
        Rubrique(L.T("Laissé comme tu veux", "Left as you like it"), s.Points.FindAll(p => p.Ignore && !p.Bon && p.Actuel != null && p.Montre), y, Laisse);
        principal.Visible = s.AAmeliorer > 0;
        principal.Text = L.T("En savoir plus", "Learn more");
        principal.Genre = Bouton.Normal;
        messageScan.ForeColor = Theme.Discret;
        messageScan.Text = s.AAmeliorer > 0 ? L.T("Perkut Pro, en cours de travail, fera une partie de ces réglages en un clic.", "Perkut Pro, in the works, will change some of these in one click.") : "";
    }

    // Ce qui rapporte le plus d'abord.
    static List<Constat> Trier(List<Constat> l)
    {
        List<Constat> triee = new List<Constat>();
        for (int e = 3; e > 0; e--)
            triee.AddRange(l.FindAll(p => p.Effet == e));
        return triee;
    }

    bool EstChange(Constat p)
    {
        return false;
    }

    int Rubrique(string titre, List<Constat> points, int y, Func<Constat, int, int> ecrire)
    {
        if (points.Count == 0)
            return y;
        y = Titre(titre, y);
        foreach (Constat p in points)
            y = ecrire(p, y);
        return y + 14;
    }

    int Titre(string texte, int y)
    {
        Label l = Ecrire(lignes, texte, 8, y, 660, 24, Theme.Texte);
        l.Font = new Font("Segoe UI Semibold", 11f);
        return y + 32;
    }

    // Un texte sur autant de lignes qu'il en faut. Renvoie où continuer.
    int Paragraphe(string texte, int x, int y, int l, Color couleur)
    {
        if (texte == "")
            return y;
        Label e = Ecrire(lignes, texte, x, y, l, 20, couleur);
        e.Font = new Font("Segoe UI", 9f);
        int h = (int)Math.Ceiling(TextRenderer.MeasureText(texte, e.Font, new Size(P(l), 1000), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height / echelle);
        e.Height = P(h + 2);
        return y + h + 2;
    }

    Label Mesure(string texte, int droite, int y, Color couleur)
    {
        Label v = Ecrire(lignes, texte, droite - 240, y, 240, 21, couleur);
        v.TextAlign = ContentAlignment.TopRight;
        v.AutoEllipsis = true;
        return v;
    }

    // Ce qui peut faire mieux : le constat, puis la marche à suivre.
    int AAmeliorer(Constat p, int y)
    {
        lignes.Controls.Add(new Force { Niveau = p.Effet, Bounds = new Rectangle(P(10), P(y), P(20), P(18)) });
        Ecrire(lignes, p.Titre, 44, y, 290, 21, Theme.Texte).AutoEllipsis = true;
        Mesure(p.Valeur(p.Actuel), 548, y, Theme.Attention);
        int bas = Paragraphe(p.Expliquer(p.Actuel), 44, y + 22, 504, Theme.Discret);
        Action action = null;
        string bouton = null;
        if (bouton == null)
        {
            bas = Paragraphe(p.Faire(p.Actuel), 44, bas + 2, 504, Theme.Texte);
            bouton = p.Page == null ? null : p.Page == "pilote" ? L.T("Télécharger", "Download") : L.T("Ouvrir", "Open");
            action = delegate { Ouvrir(p.Page); };
        }
        if (bouton != null)
            ADroite(bouton, 568, y - 2, 116, Bouton.Normal, action);
        Bouton laisser = ADroite(L.T("Ignorer", "Skip"), 568, bouton == null ? y - 4 : y + 31, 116, Bouton.Plat, delegate { mode.Scan.Ignorer(p, true); DessinerScan(); });
        laisser.Height = P(26);
        laisser.Font = new Font("Segoe UI", 9f);
        return Math.Max(bas, y + (bouton == null ? 40 : 60)) + 14;
    }

    int Bien(Constat p, int y)
    {
        int droite = 684;
        Ecrire(lignes, "✓", 10, y, 24, 22, Theme.Bien).Font = new Font("Segoe UI Semibold", 10f);
        Ecrire(lignes, p.Titre, 44, y, 330, 21, Theme.Texte).AutoEllipsis = true;
        Mesure(p.Valeur(p.Actuel), droite, y, Theme.Discret);
        return y + 29;
    }

    int ASavoir(Constat p, int y)
    {
        Ecrire(lignes, L.F("{0} : {1}", "{0}: {1}", p.Titre, p.Valeur(p.Actuel)), 44, y, 504, 21, Theme.Texte).AutoEllipsis = true;
        if (p.Page != null)
            ADroite(L.T("Ouvrir", "Open"), 568, y - 2, 116, Bouton.Normal, delegate { Ouvrir(p.Page); });
        return Paragraphe(p.Expliquer(p.Actuel), 44, y + 22, 504, Theme.Discret) + 12;
    }

    int Laisse(Constat p, int y)
    {
        Ecrire(lignes, "–", 10, y, 24, 22, Theme.Discret);
        Ecrire(lignes, p.Titre, 44, y, 300, 21, Theme.Texte).AutoEllipsis = true;
        Mesure(p.Valeur(p.Actuel), 548, y, Theme.Discret);
        ADroite(L.T("Reprendre", "Track again"), 568, y - 5, 116, Bouton.Plat, delegate { mode.Scan.Ignorer(p, false); DessinerScan(); }).Height = P(28);
        return y + 32;
    }

    Bouton ADroite(string texte, int x, int y, int l, int genre, Action action)
    {
        Bouton b = Creer(lignes, texte, x, y, l, 32);
        b.Genre = genre;
        if (genre == Bouton.Plat)
            b.ForeColor = Theme.Discret;
        b.Click += delegate { Plus_tard(new MethodInvoker(action)); };
        return b;
    }

    void Ouvrir(string page)
    {
        try { Scan.Ouvrir(page); }
        catch (Exception erreur) { messageScan.Text = L.F("Impossible d'ouvrir : {0}", "Cannot open: {0}", erreur.Message); }
    }

    void ActionPrincipale() { Aller(pagePro); }
}
