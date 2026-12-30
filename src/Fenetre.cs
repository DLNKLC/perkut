using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

// La fenêtre du programme : le scan et la liste des jeux à gauche, une page à droite.
partial class Fenetre : Form, IMessageFilter
{
    readonly Moteur mode;
    readonly Panel barre = new Panel(), liste = new Panel();
    readonly Panel pageJeu = new Panel(), pageVide = new Panel(), pageScan = new Panel(), pageTemps = new Panel(), pageGenerale = new Panel();
    readonly Panel pagePro = new Panel();
    readonly Bouton versScan, majBouton;
    readonly List<KeyValuePair<Bouton, Panel>> liens = new List<KeyValuePair<Bouton, Panel>>();
    readonly List<Action> relire = new List<Action>();              // remet chaque réglage à jour à l'écran
    readonly Dictionary<string, Image> icones = new Dictionary<string, Image>();
    readonly float echelle = Theme.Echelle;
    Panel visible;
    Profil choisi;

    public Fenetre(Moteur mode)
    {
        this.mode = mode;
        Text = Produit.Nom + " " + Produit.Edition;
        Icon = mode.Image;
        Font = new Font("Segoe UI", 9.75f);
        BackColor = Theme.Fond;
        ForeColor = Theme.Texte;
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(P(1000), P(712));

        barre.BackColor = Theme.Creux;
        barre.SetBounds(0, 0, P(270), P(712));
        Controls.Add(barre);
        barre.Controls.Add(new Marque { Bounds = new Rectangle(P(20), P(20), P(88), P(17)) });
        Ecrire(barre, Produit.Beta ? L.F("{0} bêta", "{0} beta", Produit.Edition) : Produit.Edition, 114, 17, 120, 22, Theme.Discret);
        versScan = Lien("", 54, pageScan);
        versScan.Height = P(44);
        Ecrire(barre, L.T("Mes jeux et apps", "My games and apps"), 20, 116, 230, 26, Theme.Texte).Font = new Font("Segoe UI Semibold", 11.5f);
        liste.SetBounds(P(10), P(148), P(250), P(336));
        liste.AutoScroll = true;
        barre.Controls.Add(liste);
        barre.Paint += PeindreDecor;
        liste.Paint += PeindreDecor;
        majBouton = Creer(barre, "", 10, 490, 250, 38);
        majBouton.Genre = Bouton.Fort;
        majBouton.Click += delegate { Maj.Installer(); AfficherEtat(); };
        Lien(L.T("Temps de jeu", "Playtime"), 580, pageTemps);
        Lien("Perkut Pro", 622, pagePro);
        CreerPro();
        Lien(L.T("Réglages", "Settings"), 664, pageGenerale);

        CreerJeu();
        CreerScan();
        CreerTemps();
        CreerReglages();

        Application.AddMessageFilter(this);
        Disposed += delegate { Application.RemoveMessageFilter(this); };
        RetrouverLesApps();
        Aller(mode.Scan.Date == DateTime.MinValue || mode.Reglages.Profils.Count == 0 ? pageScan : pageJeu);
        AfficherEtat();
    }

    // ------------------------------------------------ Petites briques

    int P(double pixels) { return (int)Math.Round(pixels * echelle); }

    void Page(Panel p, string titre, string sous)
    {
        p.SetBounds(P(270), 0, P(730), P(712));
        p.Visible = false;
        Controls.Add(p);
        if (titre != null)
            Ecrire(p, titre, 28, 18, 560, 32, Theme.Texte).Font = new Font("Segoe UI Semibold", 15f);
        if (sous != null)
            Ecrire(p, sous, 28, 52, 660, 22, Theme.Discret);
    }

    Label Ecrire(Control parent, string texte, int x, int y, int l, int h, Color couleur)
    {
        Label e = new Etiquette { Text = texte, ForeColor = couleur, Bounds = new Rectangle(P(x), P(y), P(l), P(h)) };
        parent.Controls.Add(e);
        return e;
    }

    // Une ligne de réglage : son nom, et une phrase en dessous si besoin.
    Label Intitule(Control parent, string texte, string aide, int y)
    {
        Label l = Ecrire(parent, texte, 28, y, 510, aide == null ? 34 : 20, Theme.Texte);
        l.TextAlign = ContentAlignment.MiddleLeft;
        if (aide != null)
            Petit(Ecrire(parent, aide, 28, y + 20, 520, 18, Theme.Discret));
        return l;
    }

    static Label Petit(Label l)
    {
        l.Font = new Font("Segoe UI", 9f);
        l.AutoEllipsis = true;
        return l;
    }

    Bouton Creer(Control parent, string texte, int x, int y, int l, int h)
    {
        Bouton b = new Bouton { Text = texte, Bounds = new Rectangle(P(x), P(y), P(l), P(h)) };
        parent.Controls.Add(b);
        b.BringToFront();
        return b;
    }

    Bouton Lien(string texte, int y, Panel vers)
    {
        Bouton b = Creer(barre, texte, 10, y, 250, 38);
        b.TextAlign = ContentAlignment.MiddleLeft;
        b.Padding = new Padding(P(6), 0, 0, 0);
        b.Click += delegate { Aller(vers); };
        liens.Add(new KeyValuePair<Bouton, Panel>(b, vers));
        return b;
    }

    Interrupteur Basculer(Control parent, int x, int y, string nom, Action<bool> changer)
    {
        Interrupteur i = new Interrupteur { AccessibleName = nom, Bounds = new Rectangle(P(x), P(y), P(58), P(26)) };
        i.Bascule += delegate
        {
            try { changer(i.Actif); }
            catch (Exception erreur) { Journal.Noter("Réglage impossible : " + erreur.Message); }
            AfficherEtat();
        };
        parent.Controls.Add(i);
        i.BringToFront();
        return i;
    }

    // Une rangée de boutons, dont un seul est choisi. Alignée à droite.
    Bouton[] Choix(Control parent, int y, int droite, int largeur, string[] noms, Func<int> lire, Action<int> changer)
    {
        Bouton[] boutons = new Bouton[noms.Length];
        Action colorer = delegate
        {
            for (int j = 0; j < boutons.Length; j++)
                boutons[j].Genre = j == lire() ? Bouton.Choisi : Bouton.Normal;
        };
        for (int i = 0; i < noms.Length; i++)
        {
            int numero = i;
            boutons[i] = Creer(parent, noms[i], droite - (noms.Length - i) * (largeur + 4) + 4, y, largeur, 34);
            boutons[i].Click += delegate { changer(numero); colorer(); };
        }
        relire.Add(colorer);
        return boutons;
    }

    static void Mettre(Label l, string texte)
    {
        if (l.Text != texte)
            l.Text = texte;
    }

    static void Vider(Control c)
    {
        while (c.Controls.Count > 0)
            c.Controls[0].Dispose();
    }

    // Après le clic en cours, car le bouton cliqué va être recréé.
    void Plus_tard(MethodInvoker action)
    {
        if (IsHandleCreated && !IsDisposed)
            BeginInvoke(action);
    }

    // ------------------------------------------------ Aller d'une page à l'autre

    void Aller(Panel vers)
    {
        visible = vers;
        foreach (KeyValuePair<Bouton, Panel> lien in liens)
        {
            bool ici = lien.Value == vers;
            lien.Value.Visible = ici;
            lien.Key.Genre = ici ? Bouton.Normal : Bouton.Plat;
            lien.Key.ForeColor = ici || lien.Key == versScan ? Theme.Texte : Theme.Discret;
        }
        Dessiner();
    }

    public void MontrerReglages() { Aller(pageGenerale); }

    public void Dessiner()
    {
        List<Profil> profils = mode.Reglages.Profils;
        if (!profils.Contains(choisi))
            choisi = profils.Count > 0 ? profils[0] : null;
        DessinerListe();
        foreach (Action a in relire)
            a();
        DessinerTemps();
        DessinerScan();
        pageJeu.Visible = visible == pageJeu && choisi != null;
        pageVide.Visible = visible == pageJeu && choisi == null;
        if (choisi != null)
            DessinerJeu();
    }

    // Le décor du thème, dans la place qui reste entre les jeux et les liens du bas. Il est à cheval sur la barre et sur la liste.
    void PeindreDecor(object envoyeur, PaintEventArgs e)
    {
        int bas = P(578);
        Control c = (Control)envoyeur;
        int haut = liste.Top + basDesJeux + P(20);
        Bitmap decor = liste.VerticalScroll.Visible ? null : Themes.Decor(barre.Width, bas - haut);
        if (decor != null)
            e.Graphics.DrawImage(decor, c == liste ? -liste.Left : 0, bas - decor.Height - (c == liste ? liste.Top : 0), decor.Width, decor.Height);
    }

    int basDesJeux;                 // où finit la liste

    void DessinerListe()
    {
        liste.SuspendLayout();
        Vider(liste);
        int y = 0, l = mode.Reglages.Profils.Count > 5 ? 232 : 250;      // place pour la barre de défilement
        foreach (Profil profil in mode.Reglages.Profils)
        {
            Profil p = profil;
            bool ici = p == choisi && visible == pageJeu;
            Bouton nom = Creer(liste, p.Titre, 0, y, l, 46);
            nom.Genre = ici ? Bouton.Normal : Bouton.Plat;
            nom.Image = Icone(p.Chemin, 24);
            nom.TextAlign = ContentAlignment.MiddleLeft;
            nom.Padding = new Padding(P(4), 0, P(66), 0);
            nom.ForeColor = p.Actif ? Theme.Texte : Theme.Discret;
            nom.Click += delegate { Plus_tard(delegate { choisi = p; Aller(pageJeu); }); };
            Interrupteur bouton = Basculer(nom, l - 68, 10, p.Titre, delegate(bool oui)
            {
                p.Actif = oui;
                nom.ForeColor = oui ? Theme.Texte : Theme.Discret;
                mode.Appliquer(p, true);
            });
            bouton.Actif = p.Actif;
            y += 50;
        }
        Bouton ajouter = Creer(liste, L.T("+ Ajouter un jeu ou une app", "+ Add a game or app"), 0, y, l, 40);
        ajouter.Genre = Bouton.Plat;
        ajouter.TextAlign = ContentAlignment.MiddleLeft;
        ajouter.Padding = new Padding(P(6), 0, 0, 0);
        ajouter.ForeColor = Theme.Accent;
        ajouter.Click += delegate { Plus_tard(Ajouter); };
        liste.ResumeLayout();
        if (basDesJeux != ajouter.Bottom)
        {
            basDesJeux = ajouter.Bottom;
            barre.Invalidate();
            liste.Invalidate();
        }
    }

    // Appelé chaque seconde.
    public void AfficherEtat()
    {
        bool maj = Maj.Prete;
        if (majBouton.Visible != maj)
            majBouton.Visible = maj;
        if (maj && majBouton.Text != Maj.Etat)
            majBouton.Text = Maj.Etat;
        suivreMaj();
        if (choisi != null && visible == pageJeu)
            SuivreJeu();
    }

    // ------------------------------------------------ Icônes

    // Une mise à jour peut avoir déplacé une app : on relit son chemin si elle est ouverte.
    void RetrouverLesApps()
    {
        foreach (KeyValuePair<IntPtr, App> o in Fenetres.Ouvertes(false))
            foreach (Profil p in mode.Reglages.Profils)
            {
                if (p.Est(o.Value.Nom))
                    p.Chemin = o.Value.Chemin;
                foreach (List<Place> cote in p.Cotes)
                    foreach (Place place in cote)
                        foreach (App a in place)
                            if (a.Est(o.Value.Nom))
                                a.Chemin = o.Value.Chemin;
            }
    }

    Image Icone(string chemin, int taille)
    {
        Image image;
        string cle = taille + chemin;
        if (icones.TryGetValue(cle, out image))
            return image;
        try
        {
            using (Icon i = Icon.ExtractAssociatedIcon(chemin))
            using (Bitmap grande = i.ToBitmap())
                image = new Bitmap(grande, new Size(P(taille), P(taille)));
        }
        catch (Exception) { }           // pas d'icône : le nom suffit
        icones[cle] = image;
        return image;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Assombrir(this, liste, lignes);
    }
}
