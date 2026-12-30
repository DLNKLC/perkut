using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

// Choisir un jeu ou une app : ce qui est ouvert, puis les jeux installés, de tous les magasins.
// La liste se tient à jour : on lance le jeu, il passe en haut.
class Ajout : Form
{
    readonly Moteur mode;
    readonly Func<string, int, Image> icone;
    readonly Panel liste = new Panel();
    readonly Timer minuteur = new Timer { Interval = 1000 };
    readonly TextBox cherche = new TextBox();
    readonly List<App> installes = new List<App>();         // remplie à part, un jeu à la fois
    bool fini;                      // tous les magasins sont lus
    string affichees = "?";
    public App Choisie;
    public bool Etirable;           // une fenêtre dont on peut changer la taille : une app plutôt qu'un jeu

    class Ligne { public App App; public string Detail; public bool Etirable; public int Rang; }

    public Ajout(Moteur mode, Func<string, int, Image> icone)
    {
        this.mode = mode;
        this.icone = icone;
        Text = L.T("Ajouter un jeu ou une app", "Add a game or app");
        Font = new Font("Segoe UI", 9.75f);
        BackColor = Theme.Fond;
        ForeColor = Theme.Texte;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(P(520), P(560));

        Ecrire(this, Text, 24, 18, 472, 30, new Font("Segoe UI Semibold", 13f), Theme.Texte);
        Ecrire(this, L.T("Lance ton jeu, puis reviens ici avec Alt+Tab : il est en haut de la liste.", "Start your game, then come back here with Alt+Tab: it is at the top of the list."),
               24, 50, 472, 22, Font, Theme.Discret);
        Carte c = new Carte { BackColor = Theme.Creux, Bounds = new Rectangle(P(24), P(82), P(472), P(34)) };
        cherche.BorderStyle = BorderStyle.None;
        cherche.BackColor = Theme.Creux;
        cherche.ForeColor = Theme.Texte;
        cherche.AccessibleName = L.T("Chercher", "Search");
        cherche.SetBounds(P(12), P(8), P(448), P(20));
        cherche.TextChanged += delegate { Remplir(); };
        cherche.HandleCreated += delegate { IntPtr rien; Win.SendMessageTimeout(cherche.Handle, 0x1501, new IntPtr(1), L.T("Chercher un jeu", "Search for a game"), 2, 200, out rien); };
        c.Click += delegate { cherche.Focus(); };
        c.Controls.Add(cherche);
        Controls.Add(c);
        liste.SetBounds(P(16), P(126), P(488), P(370));
        liste.AutoScroll = true;
        Controls.Add(liste);
        Fond.Faire(Chercher);
        Bouton parcourir = new Bouton { Text = L.T("Chercher un programme...", "Browse for a program..."), Bounds = new Rectangle(P(24), P(508), P(210), P(36)) };
        Bouton annuler = new Bouton { Text = L.T("Annuler", "Cancel"), DialogResult = DialogResult.Cancel, Bounds = new Rectangle(P(386), P(508), P(110), P(36)) };
        parcourir.Click += delegate { Parcourir(); };
        Controls.AddRange(new Control[] { parcourir, annuler });
        CancelButton = annuler;
        minuteur.Tick += delegate { Remplir(); };
        Shown += delegate { minuteur.Start(); };
        Disposed += delegate { minuteur.Dispose(); };
        Remplir();
    }

    static int P(int pixels) { return (int)Math.Round(pixels * Theme.Echelle); }

    static Label Ecrire(Control parent, string texte, int x, int y, int l, int h, Font police, Color couleur)
    {
        Label e = new Etiquette { Text = texte, AutoEllipsis = true, Font = police, ForeColor = couleur, Bounds = new Rectangle(P(x), P(y), P(l), P(h)) };
        parent.Controls.Add(e);
        return e;
    }

    // Trouver le programme d'un jeu demande parfois de fouiller son dossier : la liste se remplit au fur et à mesure.
    void Chercher()
    {
        try
        {
            foreach (Jeu j in Jeux.Tous())
            {
                if (IsDisposed)
                    return;
                App a = Jeux.EnApp(j);
                lock (installes)
                    installes.Add(a);
            }
        }
        finally { fini = true; }
    }

    // Les jeux d'abord : ceux d'un magasin, une fenêtre qu'on ne peut pas étirer, ou qui prend tout l'écran.
    List<Ligne> Lignes()
    {
        List<Ligne> l = new List<Ligne>();
        List<App> jeux;
        lock (installes)
            jeux = new List<App>(installes);
        Predicate<string> deja = nom => l.Exists(x => x.App.Est(nom)) || mode.Reglages.Profils.Exists(p => p.Est(nom));
        foreach (KeyValuePair<IntPtr, App> o in Fenetres.Ouvertes(true))
        {
            if (deja(o.Value.Nom))
                continue;
            Rectangle ecran, place;
            bool etirable = Fenetres.EstEtirable(o.Key), grande = Fenetres.Place(o.Key, out ecran, out place) && place.Height > ecran.Height * 0.6;
            bool plein = place == ecran && !Win.IsZoomed(o.Key);
            App jeu = jeux.Find(a => Jeux.Dans(o.Value.Chemin, a.Dossier));
            if (jeu != null && !Jeux.EstUnOutil(o.Value.Nom))       // celui-là, on le connaît
            {
                jeux.Remove(jeu);
                o.Value.Dossier = jeu.Dossier;
            }
            else
                jeu = null;
            o.Value.Titre = jeu != null ? jeu.Titre : Fenetres.Titre(o.Value.Chemin);
            bool premier = jeu != null || (!etirable && grande) || plein;
            l.Add(new Ligne { App = o.Value, Etirable = jeu == null && etirable && !plein, Rang = premier ? 0 : 1,
                              Detail = jeu != null ? L.T("Ouvert en ce moment", "Open right now") : premier ? L.T("Ouvert, sans doute un jeu", "Open, probably a game") : L.T("Ouvert en ce moment", "Open right now") });
        }
        foreach (App a in jeux)
            if (!deja(a.Nom) && !mode.Reglages.Profils.Exists(p => p.Dossier != "" && p.Dossier == a.Dossier))
                l.Add(new Ligne { App = a, Rang = 2, Detail = L.T("Installé sur ce PC", "Installed on this PC") });
        string texte = cherche.Text.Trim();
        l.RemoveAll(x => texte != "" && x.App.Titre.IndexOf(texte, StringComparison.CurrentCultureIgnoreCase) < 0);
        l.Sort((a, b) => a.Rang != b.Rang ? a.Rang - b.Rang : string.Compare(a.App.Titre, b.App.Titre, StringComparison.CurrentCultureIgnoreCase));
        return l;
    }

    void Remplir()
    {
        List<Ligne> l = Lignes();
        string cle = string.Join("|", l.ConvertAll(x => x.App.Nom + x.Rang).ToArray()) + fini;
        if (cle == affichees)
            return;
        affichees = cle;
        int haut = liste.AutoScrollPosition.Y;
        liste.SuspendLayout();
        while (liste.Controls.Count > 0)
            liste.Controls[0].Dispose();
        int y = 0;
        foreach (Ligne x in l)
        {
            Ligne ligne = x;
            Bouton b = new Bouton { Genre = Bouton.Plat, TextAlign = ContentAlignment.MiddleLeft, Image = icone(ligne.App.Chemin, 32), Padding = new Padding(P(6), 0, P(6), 0) };
            b.Text = ligne.App.Titre;
            b.Detail = ligne.Detail;
            b.AccessibleName = ligne.App.Titre + ", " + ligne.Detail;
            b.ForeColor = ligne.Rang == 0 ? Theme.Accent : Theme.Texte;
            b.SetBounds(0, P(y), P(l.Count > 6 ? 468 : 488), P(54));
            b.Click += delegate { Choisir(ligne.App, ligne.Etirable); };
            liste.Controls.Add(b);
            y += 57;
        }
        if (!fini || l.Count == 0)
            Ecrire(liste, !fini ? L.T("Je cherche les jeux installés...", "Looking for installed games...") : cherche.Text.Trim() != "" ? L.T("Rien à ce nom. Lance ton jeu, il apparaîtra ici.", "Nothing by that name. Start your game, it will show up here.")
                          : L.T("Rien d'ouvert pour l'instant. Lance ton jeu.", "Nothing open yet. Start your game."), 8, y + 8, 460, 24, Font, Theme.Discret);
        liste.ResumeLayout();
        liste.AutoScrollPosition = new Point(0, -haut);
    }

    void Parcourir()
    {
        using (OpenFileDialog f = new OpenFileDialog { Title = Text, Filter = L.T("Programmes", "Programs") + " (*.exe)|*.exe" })
            if (f.ShowDialog(this) == DialogResult.OK)
                Choisir(new App(Path.GetFileNameWithoutExtension(f.FileName), Fenetres.Titre(f.FileName), f.FileName), false);
    }

    void Choisir(App app, bool etirable)
    {
        Choisie = app;
        Etirable = etirable;
        DialogResult = DialogResult.OK;
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.Assombrir(this, liste); }
}
