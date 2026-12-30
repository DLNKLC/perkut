using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

// Les réglages généraux.
partial class Fenetre
{
    Action<int> attente;            // on est en train de choisir une touche
    Bouton enAttente;               // sur ce bouton
    Action suivreMaj = delegate { };        // où en est la recherche d'une mise à jour

    void CreerReglages()
    {
        Reglages rg = mode.Reglages;
        Page(pageGenerale, L.T("Réglages", "Settings"), null);
        const int Pas = 55;
        int y = 66;
        ChoixLangue(y);
        ChoixTheme(y += 48);

        string nom = L.T("Lancer Perkut avec Windows", "Start Perkut with Windows");
        Intitule(pageGenerale, nom, null, y += 48);
        Interrupteur demarrage = Basculer(pageGenerale, 644, y + 4, nom, delegate(bool oui) { Moteur.LancerAvecWindows = oui; });
        relire.Add(delegate { demarrage.Actif = Moteur.LancerAvecWindows; });

        Intitule(pageGenerale, L.T("Coup d'œil : la touche à garder enfoncée", "Glance: the key to hold"), L.T("Montre les côtés sans quitter le jeu. Clique pour changer la touche, Suppr pour aucune.", "Shows the sides without leaving the game. Click to change the key, Delete for none."), y += 48);
        ChoixTouche(pageGenerale, "{0}", 582, y, () => rg.Regard, t => rg.Regard = t);

        nom = L.T("Me prévenir quand un jeu m'appelle", "Tell me when a game needs me");
        Intitule(pageGenerale, nom, L.T("Quand un jeu de la liste clignote, par exemple pour une partie trouvée. À l'essai.", "When a game from the list flashes, for example when a match is found. Experimental."), y += Pas);
        Creer(pageGenerale, L.T("Essayer", "Try"), 550, y, 84, 34).Click += delegate
        {
            App jeu = choisi ?? new App("", L.T("Un jeu", "A game"), "");
            mode.Annoncer(L.F("{0} t'appelle", "{0} is calling you", jeu.Titre), L.T("Clique ici pour y aller.", "Click here to go there."), jeu, null);
        };
        Interrupteur alerte = Basculer(pageGenerale, 644, y + 4, nom, delegate(bool oui) { rg.Alerte = oui; rg.Enregistrer(); });
        relire.Add(delegate { alerte.Actif = rg.Alerte; });
        y += Pas;

        int[] minutes = { 0, 5, 10, 20 }, heures = { 0, 1, 2, 3 };
        Intitule(pageGenerale, L.T("Protéger l'écran : assombrir ce qui ne sert pas", "Protect the screen: dim what is not in use"),
                 L.T("Hors jeu, à partir des bords, jamais pendant une vidéo. Utile aux écrans OLED.", "Outside games, from the edges, never during a video. Good for OLED."), y);
        Choix(pageGenerale, y, 702, 62, new string[] { "OFF", L.F("{0} min", "{0} min", 5), L.F("{0} min", "{0} min", 10), L.F("{0} min", "{0} min", 20) }, () => Array.IndexOf(minutes, rg.Ecran), delegate(int i) { rg.Ecran = minutes[i]; rg.Enregistrer(); });
        Intitule(pageGenerale, L.T("Me proposer une pause après", "Suggest a break after"), L.T("Le message attend que tu quittes un jeu en plein écran.", "The message waits until you leave a full screen game."), y += Pas);
        Choix(pageGenerale, y, 702, 62, new string[] { "OFF", L.F("{0} h", "{0} h", 1), L.F("{0} h", "{0} h", 2), L.F("{0} h", "{0} h", 3) }, () => Array.IndexOf(heures, rg.Pause), delegate(int i) { rg.Pause = heures[i]; rg.Enregistrer(); });
        if (Produit.Depot != "")
        {
            Intitule(pageGenerale, L.T("Un problème ?", "Something wrong?"), L.T("Perkut prépare le message. Tu le relis, puis tu l'envoies sur GitHub.", "Perkut prepares the message. You read it, then send it on GitHub."), y += Pas);
            Creer(pageGenerale, L.T("Signaler", "Report"), 592, y, 110, 34).Click += delegate { Plus_tard(mode.Signaler); };
        }

        Petit(Ecrire(pageGenerale, Produit.Nom + " " + Produit.Edition + " " + Produit.Version, 28, 684, 110, 20, Theme.Discret));
        if (Produit.Depot != "")
        {
            Bouton cherche = Lien(Maj.Recherche, 140, 200, delegate { Maj.Chercher(); AfficherEtat(); });
            suivreMaj = delegate { if (cherche.Text != Maj.Recherche) cherche.Text = Maj.Recherche; };
            Lien("GitHub", 344, 90, delegate { Lancer("https://github.com/" + Produit.Depot); });
        }
        Lien(L.T("Ouvrir le dossier des réglages", "Open the settings folder"), 482, 220, delegate { Lancer(Produit.Dossier); });
    }

    // Les petits liens du bas de la page.
    Bouton Lien(string texte, int x, int l, MethodInvoker action)
    {
        Bouton b = Creer(pageGenerale, texte, x, 676, l, 32);
        b.Genre = Bouton.Plat;
        b.ForeColor = Theme.Discret;
        b.Click += delegate { action(); };
        return b;
    }

    static void Lancer(string quoi) { using (Process.Start(new ProcessStartInfo(quoi) { UseShellExecute = true })) { } }

    // ------------------------------------------------ La langue et le thème

    // Chaque langue porte son propre nom : on retrouve la sienne même quand l'app en parle une autre.
    void ChoixLangue(int y)
    {
        Reglages rg = mode.Reglages;
        Intitule(pageGenerale, L.T("Langue", "Language"), null, y);
        Bouton b = Creer(pageGenerale, (rg.Langue == "" ? L.F("Comme Windows : {0}", "Same as Windows: {0}", L.Actuelle.Nom) : L.Actuelle.Nom) + "  \u25BE", 456, y, 246, 34);
        b.AccessibleName = L.T("Langue", "Language");
        b.Click += delegate
        {
            ContextMenuStrip menu = Theme.Menu();
            menu.ShowCheckMargin = true;
            Parler(menu, L.T("Comme Windows", "Same as Windows"), "");
            menu.Items.Add(new ToolStripSeparator());
            foreach (Langue l in L.Toutes)
                Parler(menu, l.Nom, l.Code);
            menu.Show(b, new Point(0, b.Height + P(2)));
        };
    }

    void Parler(ContextMenuStrip menu, string nom, string code)
    {
        Reglages rg = mode.Reglages;
        ToolStripMenuItem ligne = new ToolStripMenuItem(nom) { Checked = rg.Langue == code };
        ligne.Click += delegate
        {
            if (rg.Langue == code)
                return;
            rg.Langue = code;
            rg.Enregistrer();
            Plus_tard(mode.Recommencer);
        };
        menu.Items.Add(ligne);
    }

    // Une petite plaque par thème, à ses couleurs. La dernière ouvre une image du PC.
    void ChoixTheme(int y)
    {
        Intitule(pageGenerale, L.T("Thème", "Theme"), null, y);
        List<Palette> tous = Themes.Tous();
        const int Large = 74, Derniere = 100;
        for (int i = 0; i < tous.Count; i++)
        {
            Palette p = tous[i];
            bool image = i == tous.Count - 1;
            Pastille b = new Pastille(p) { Text = p == null ? L.T("Ton image...", "Your image...") : p.Titre(), Font = new Font("Segoe UI", 9f) };
            b.AccessibleName = L.F("Thème {0}", "{0} theme", b.Text);
            int droite = 702 - (image ? 0 : Derniere + 4 + (tous.Count - 2 - i) * (Large + 4));
            b.SetBounds(P(droite - (image ? Derniere : Large)), P(y), P(image ? Derniere : Large), P(34));
            b.Choisie = p == Themes.Actuel;
            b.Click += delegate
            {
                if (image && (p == null || p == Themes.Actuel))         // déjà la sienne : on en choisit une autre
                    Plus_tard(ChoisirImage);
                else if (p != Themes.Actuel)
                    Changer(p.Nom);
            };
            pageGenerale.Controls.Add(b);
            b.BringToFront();
        }
    }

    void Changer(string theme)
    {
        mode.Reglages.Apparence = theme;
        mode.Reglages.Enregistrer();
        Plus_tard(mode.Recommencer);
    }

    void ChoisirImage()
    {
        using (OpenFileDialog f = new OpenFileDialog { Title = L.T("Choisis une image", "Choose an image"), Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff" })
        {
            if (f.ShowDialog(this) != DialogResult.OK)
                return;
            try { Themes.Prendre(f.FileName); }
            catch (Exception erreur)            // abîmée, ou d'un genre que Windows ne lit pas ici
            {
                Journal.Noter("Image du thème : " + erreur.Message);
                Boite.Dire(L.T("Cette image ne s'ouvre pas", "This image does not open"), L.T("Essaie avec une image PNG ou JPG.", "Try a PNG or JPG image."));
                return;
            }
        }
        Changer(Themes.Perso);
    }

    // ------------------------------------------------ Choisir une touche

    // Un bouton qui attend une touche du clavier ou un bouton de la souris.
    void ChoixTouche(Control parent, string avant, int x, int y, Func<int> lire, Action<int> changer)
    {
        Bouton b = Creer(parent, "", x, y, 120, 34);
        relire.Add(delegate
        {
            b.Text = b == enAttente ? L.T("Appuie...", "Press...") : string.Format(avant, Touche.Nom(lire()));
            b.Genre = b == enAttente ? Bouton.Fort : Bouton.Normal;
        });
        b.Click += delegate
        {
            enAttente = b;
            Dessiner();
            attente = delegate(int touche)
            {
                Reglages rg = mode.Reglages;
                if (touche > 0 && rg.Regard == touche)          // une touche ne sert qu'à une chose
                    rg.Regard = 0;
                changer(touche);
                rg.Enregistrer();
            };
        };
    }

    // -1 : on ne change rien. 0 : aucune touche.
    void Choisie(int touche)
    {
        Action<int> suite = attente;
        attente = null;
        enAttente = null;
        if (touche >= 0)
            suite(touche);
        Plus_tard(Dessiner);
    }

    protected override bool ProcessCmdKey(ref Message m, Keys touche)
    {
        if (attente == null)
            return base.ProcessCmdKey(ref m, touche);
        Keys code = touche & Keys.KeyCode;
        Choisie(code == Keys.Escape ? -1 : code == Keys.Delete || code == Keys.Back ? 0 : (int)code);
        return true;
    }

    bool IMessageFilter.PreFilterMessage(ref Message m)
    {
        if (attente == null || m.Msg < 0x201 || m.Msg > 0x20B)
            return false;
        if (m.Msg == 0x207 || m.Msg == 0x20B)               // clic de la molette, ou bouton sur le côté
        {
            Choisie(m.Msg == 0x207 ? 4 : 4 + (int)(m.WParam.ToInt64() >> 16 & 3));
            return true;
        }
        if (m.Msg == 0x201)                                 // un clic ailleurs annule
            Choisie(-1);
        return false;
    }
}
