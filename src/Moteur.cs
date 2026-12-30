using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

// Une app de la liste, ouverte en ce moment.
class Seance
{
    public Profil Profil;
    public uint Numero;                 // numéro de processus
    public IntPtr Fenetre;
    public bool Centree;                // mise à la place choisie
    public int Remises;                 // combien de fois on l'y a remise
    public bool AMontrer;               // elle est devant : les apps des côtés s'afficheront quand on la quittera
    public Rectangle DernierePlace;
    public Stopwatch Stable = Stopwatch.StartNew();     // depuis quand sa fenêtre ne bouge plus
    public Stopwatch Disparue;                          // depuis quand sa fenêtre a disparu
    public readonly Dictionary<string, IntPtr> Placees = new Dictionary<string, IntPtr>();      // apps déjà placées et leur fenêtre
    public readonly string[,] Affichees = new string[2, 2];     // l'app qu'on voit à chaque place : [côté, rang]
    public Souris Souris;

    public bool Montre(string nom)
    {
        foreach (string n in Affichees)
            if (n != null && n.Equals(nom, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    public void Retirer(string nom)     // sa fenêtre a été fermée
    {
        Placees.Remove(nom);
        for (int c = 0; c < 2; c++)
            for (int rang = 0; rang < 2; rang++)
                if (Affichees[c, rang] == nom)
                    Affichees[c, rang] = null;
    }

    public void Oublier()               // tout sera replacé
    {
        Placees.Clear();
        Array.Clear(Affichees, 0, 4);
    }
}

// Le programme : il regarde quelle fenêtre est devant, et règle le reste autour.
class Moteur : ApplicationContext
{
    const string CleDemarrage = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public readonly Reglages Reglages = new Reglages();
    public readonly Temps Temps = new Temps();
    public readonly Scan Scan;
    public readonly Icon Image = Icone(32);

    readonly EventWaitHandle appel, fin;
    readonly NotifyIcon icone = new NotifyIcon();
    readonly System.Windows.Forms.Timer minuteur = new System.Windows.Forms.Timer();
    readonly Stopwatch chrono = Stopwatch.StartNew();
    readonly Stopwatch suivi = Stopwatch.StartNew();
    readonly Voile[] voiles = { new Voile(), new Voile(), new Voile(), new Voile() };   // gauche, droite, haut, bas
    readonly List<Seance> seances = new List<Seance>();     // de la plus ancienne à la plus récente

    Fenetre fenetrePrincipale;
    IntPtr devant;                  // dernière fenêtre vue au premier plan
    Seance active;                  // l'app de la liste au premier plan, s'il y en a une
    Rectangle placeVoile;
    DateTime finMouvement, finApercu;
    Profil profilApercu;
    readonly double[] niveaux = new double[4];      // noirceur de chaque voile en ce moment, de 0 à 255
    bool fondEnPause;
    bool hesite;                    // la fenêtre devant est à un jeu de la liste, mais elle est encore petite

    readonly System.Windows.Forms.Timer touches = new System.Windows.Forms.Timer();     // ne tourne que pendant qu'on joue
    bool regard;                                    // la touche du coup d'œil est gardée enfoncée
    int tenue;                                      // depuis combien de passages elle l'est
    readonly Seance[] devoilees = new Seance[2];    // le jeu en plein écran sur lequel les apps de ce côté sont affichées
    readonly Voile[] boucliers = { new Voile(false), new Voile(false) };

    readonly Protection protection = new Protection();
    volatile bool absent, retour;   // la session est verrouillée ; elle vient d'être rouverte, ou le PC sort de veille
    readonly Oreille oreille;       // entend les fenêtres qui clignotent
    Banniere banniere;
    DateTime silence;               // pas de nouvelle alerte avant ce moment
    DateTime prochaineSauvegarde;
    double daffilee;                // secondes de jeu sans vraie pause
    int pausesProposees;
    bool pauseAProposer;
    DateTime dernierJeu;
    string majAnnoncee;

    public Moteur(EventWaitHandle appel, EventWaitHandle fin, bool montrer)
    {
        this.appel = appel;
        this.fin = fin;
        Journal.Noter(Produit.Nom + " " + Produit.Edition + " " + Produit.Version + ", " + Environment.OSVersion.Version + ", échelle " + Theme.Echelle);
        Scan = new Scan(Reglages);
        if (Reglages.Nouveau)
            Journal.Noter("Premier lancement : " + L.Liste(Reglages.Profils.ConvertAll(p => p.Titre)));

        ContextMenuStrip menu = Theme.Menu();
        menu.Opening += delegate { RemplirMenu(menu); };
        RemplirMenu(menu);
        icone.Text = Produit.Nom;
        icone.Icon = Icone(SystemInformation.SmallIconSize.Width);
        icone.ContextMenuStrip = menu;
        icone.MouseClick += (envoyeur, e) => { if (e.Button == MouseButtons.Left) AfficherReglages(); };
        icone.BalloonTipClicked += delegate { if (Maj.Prete) Maj.Installer(); };
        icone.Visible = true;
        oreille = new Oreille(Clignotement);

        minuteur.Tick += delegate
        {
            try { Verifier(); }
            catch (Exception erreur) { Journal.Noter("Erreur : " + erreur.Message); }
        };
        minuteur.Interval = 200;
        minuteur.Start();
        touches.Tick += delegate
        {
            try
            {
                LireTouches();
                TenirSouris();
            }
            catch (Exception erreur) { Journal.Noter("Erreur : " + erreur.Message); }
        };
        touches.Interval = 30;
        foreach (Voile b in boucliers)
            b.Touche += Rattraper;
        SystemEvents.SessionSwitch += SessionChangee;
        SystemEvents.PowerModeChanged += VeilleChangee;
        if (montrer)
            AfficherReglages();
    }

    void SessionChangee(object sender, SessionSwitchEventArgs e) { Session(e.Reason); }

    void VeilleChangee(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume)
            retour = true;
    }

    void Session(SessionSwitchReason raison)
    {
        absent = raison == SessionSwitchReason.SessionLock || raison == SessionSwitchReason.ConsoleDisconnect || raison == SessionSwitchReason.RemoteDisconnect;
        retour = !absent;
    }

    // Le clic droit sur l'icône : chaque app se met sur ON ou OFF d'un clic.
    void RemplirMenu(ContextMenuStrip menu)
    {
        menu.Items.Clear();
        foreach (Profil profil in Reglages.Profils)
        {
            Profil p = profil;
            ToolStripMenuItem ligne = new ToolStripMenuItem(p.Titre + (p.Actif ? "   ON" : "   OFF"));
            ligne.Checked = p.Actif;
            ligne.Click += delegate
            {
                p.Actif = !p.Actif;
                Appliquer(p, true);
                if (Ouverte)
                    fenetrePrincipale.Dessiner();
            };
            menu.Items.Add(ligne);
        }
        if (menu.Items.Count > 0)
            menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(L.T("Ouvrir", "Open"), null, delegate { AfficherReglages(); });
        if (Produit.Depot != "")
            menu.Items.Add(L.T("Signaler un problème", "Report a problem"), null, delegate { AfficherReglages(); Signaler(); });
        menu.Items.Add(L.T("Quitter", "Quit"), null, delegate { ExitThread(); });
    }

    bool Ouverte { get { return fenetrePrincipale != null && !fenetrePrincipale.IsDisposed; } }

    public void AfficherReglages()
    {
        if (!Ouverte)
            fenetrePrincipale = new Fenetre(this);
        fenetrePrincipale.Show();
        fenetrePrincipale.WindowState = FormWindowState.Normal;
        fenetrePrincipale.Activate();
    }

    public void Signaler()
    {
        using (Signalement s = new Signalement(this))
            s.ShowDialog(fenetrePrincipale);
    }

    // La langue ou le thème a changé : tout est redessiné, au même endroit de l'écran.
    public void Recommencer()
    {
        L.Choisir(Reglages.Langue);
        Themes.Choisir(Reglages.Apparence);
        Scan.Traduire();
        Point ici = fenetrePrincipale.Location;
        fenetrePrincipale.Close();
        fenetrePrincipale = new Fenetre(this) { StartPosition = FormStartPosition.Manual, Location = ici };
        fenetrePrincipale.MontrerReglages();
        AfficherReglages();
    }

    // Toutes les 200 ms, ou toutes les 15 ms quand quelque chose bouge.
    void Verifier()
    {
        double ecoule = Math.Min(chrono.Elapsed.TotalMilliseconds, 50);
        chrono.Restart();
        if (fin.WaitOne(0))
        {
            ExitThread();
            return;
        }
        if (appel.WaitOne(0))
            AfficherReglages();

        IntPtr fenetre = Win.GetForegroundWindow();
        if (fenetre != devant)
        {
            devant = fenetre;
            if (active != null)
                active.Souris.Lacher();
            active = SeanceDe(fenetre);
            Proteger(false);
            regard = false;
            tenue = 0;
            touches.Enabled = active != null;
            if (Fenetres.EstUneApp(fenetre))
                foreach (Seance s in seances)
                    if (s.AMontrer && s != active)
                        Montrer(s, fenetre);
            if (active != null)
                active.AMontrer = active.Profil.AltTab;
        }

        double cible = 0;
        Rectangle ecran, place;
        bool apercu = DateTime.UtcNow < finApercu;
        if (apercu && PlaceDe(profilApercu, out ecran, out place))
        {
            Entourer(ecran, place);
            cible = profilApercu.Voile * 2.55;
        }
        else if (!apercu && active != null && Fenetres.Place(active.Fenetre, out ecran, out place))
        {
            Entourer(ecran, place);
            if (place.Contains(Cursor.Position) || active.Souris.EnJeu)
                cible = active.Profil.Voile * 2.55;
        }
        bool fondu = false;
        for (int i = 0; i < 4; i++)
        {
            double but = !apercu && (i < 2 ? Regarde(i) : regard) ? 0 : cible;
            niveaux[i] = niveaux[i] < but ? Math.Min(but, niveaux[i] + 255 * ecoule / 600)
                                          : Math.Max(but, niveaux[i] - 255 * ecoule / (regard ? 120 : 250));
            voiles[i].Afficher((byte)Math.Round(niveaux[i]), apercu && Ouverte ? fenetrePrincipale.Handle : IntPtr.Zero);
            fondu |= niveaux[i] != but;
        }
        for (int c = 0; c < 2; c++)
            Devoiler(c, active != null && Regarde(c));
        if (absent || retour)                   // pas de voile sous l'écran de verrouillage, ni au retour
            protection.Reveiller();
        if (retour)
            Journal.Noter("Retour sur le PC : écran rallumé");
        retour = false;
        fondu |= protection.Verifier(Reglages.Ecran, active != null || apercu, devant, seances, ecoule);
        minuteur.Interval = !fondu && DateTime.UtcNow > finMouvement ? 200 : 15;

        if (suivi.ElapsedMilliseconds >= 1000)
        {
            double duree = Math.Min(suivi.Elapsed.TotalSeconds, 2);
            suivi.Restart();
            if (hesite)
                devant = IntPtr.Zero;           // on regarde de nouveau ce qui est devant
            Suivre();
            Compter(duree);
            if (Scan.EnCours && !Ouverte)
                Scan.Avancer(100);              // la fenêtre s'est fermée pendant le scan
            AnnoncerMaj();
        }
    }

    // ------------------------------------------------ Coup d'œil

    static bool Tenue(int touche) { return touche != 0 && (Win.GetAsyncKeyState(touche) & 0x8000) != 0; }

    // Montre-t-on ce côté, à gauche (0) ou à droite (1) ?
    bool Regarde(int c)
    {
        return regard;
    }

    // Toutes les 30 ms pendant qu'on joue. Windows dit seulement si une touche est enfoncée : le jeu la reçoit comme d'habitude.
    void LireTouches()
    {
        if (active == null)
            return;
        bool avant = regard;
        tenue = Tenue(Reglages.Regard) ? tenue + 1 : 0;
        regard = tenue >= 4;                    // un appui bref, en écrivant dans le tchat, ne compte pas
        if (regard != avant)
            Verifier();
    }

    // Dans un jeu en fenêtre, la souris reste dedans pendant qu'on joue. Dès qu'une autre fenêtre passe devant, elle est libre.
    void TenirSouris()
    {
        Seance s = active;
        Rectangle image;
        if (s == null)
            return;
        if (s.Profil.Souris && s.Profil.Regle && !s.Profil.Plein && Win.GetForegroundWindow() == devant && Fenetres.Image(s.Fenetre, out image))
            s.Souris.Garder(devant, image);
        else
            s.Souris.Lacher();
        Proteger(s.Souris.EnJeu);
        if (DateTime.UtcNow > prochaineNote && s.Souris.Gardee)
        {
            Journal.Noter(s.Profil.Titre + " : " + s.Souris.Bilan);
            prochaineNote = DateTime.UtcNow.AddMinutes(5);
        }
    }

    DateTime prochaineNote = DateTime.UtcNow.AddMinutes(2);

    // En pleine partie, les côtés arrêtent la souris et les clics : un tir trop à côté ne fait plus quitter le jeu.
    void Proteger(bool oui)
    {
        Rectangle ecran = Rectangle.Empty, place = Rectangle.Empty;
        oui = oui && active != null && Fenetres.Place(active.Fenetre, out ecran, out place);
        for (int c = 0; c < 2; c++)
        {
            if (devoilees[c] != null)           // il sert déjà pour un jeu en plein écran
                continue;
            if (oui)
                boucliers[c].Zone = c == 0 ? Rectangle.FromLTRB(ecran.Left, ecran.Top, place.Left, ecran.Bottom) : Rectangle.FromLTRB(place.Right, ecran.Top, ecran.Right, ecran.Bottom);
            boucliers[c].Afficher((byte)(oui ? 1 : 0));
        }
    }

    void Rattraper(bool clic)
    {
        if (active != null)
            active.Souris.Rentrer(clic);
    }

    // Sur un jeu en plein écran : les apps d'un côté passent devant lui tant qu'on regarde, puis repartent derrière.
    // Un bouclier invisible reçoit les clics, pour ne pas quitter le jeu en cliquant dessus sans le vouloir.
    void Devoiler(int c, bool oui)
    {
        Seance s = oui ? active : devoilees[c];
        if (oui == (devoilees[c] != null))
            return;
        if (!oui)
        {
            devoilees[c] = null;
            boucliers[c].Afficher(0);
            if (active == s)                    // sinon on vient de le quitter : elles restent devant
                Rentrer(s, c);
            return;
        }
        Rectangle ecran, jeu;
        bool dessus;
        if (!Milieu(s, out ecran, out jeu, out dessus) || !dessus)
            return;
        for (int rang = 0; rang < s.Profil.Cotes[c].Count; rang++)
        {
            IntPtr f = FenetreDe(s, s.Affichees[c, rang]);
            Rectangle ici = Emplacement(s.Profil, c, rang, jeu, Screen.FromHandle(s.Fenetre).WorkingArea);
            if (f == IntPtr.Zero || ici.IsEmpty)
                continue;
            devoilees[c] = s;
            Fenetres.Montrer(f, ici);
        }
        if (devoilees[c] == null)
            return;
        boucliers[c].Zone = c == 0 ? Rectangle.FromLTRB(ecran.Left, ecran.Top, jeu.Left, ecran.Bottom)
                                   : Rectangle.FromLTRB(jeu.Right, ecran.Top, ecran.Right, ecran.Bottom);
        boucliers[c].Afficher(1);
    }

    static void Rentrer(Seance s, int c)
    {
        IntPtr f;
        foreach (Place place in s.Profil.Cotes[c])
            foreach (App a in place)
                if (s.Placees.TryGetValue(a.Nom, out f))
                    Fenetres.Rentrer(f, s.Fenetre);
    }

    // La fenêtre d'une app de côté : celle qu'on a placée, ou la plus récente si l'app a été relancée depuis.
    static IntPtr FenetreDe(Seance s, string nom)
    {
        IntPtr f;
        if (nom == null || (s.Placees.TryGetValue(nom, out f) && Win.IsWindowVisible(f)))
            return nom == null ? IntPtr.Zero : s.Placees[nom];
        foreach (KeyValuePair<IntPtr, App> o in Fenetres.PourLesCotes())
            if (o.Value.Est(nom))
                return s.Placees[nom] = o.Key;
        return IntPtr.Zero;
    }

    // ------------------------------------------------ Temps de jeu et pauses

    void Compter(double duree)
    {
        Win.ENTREE entree = new Win.ENTREE();
        entree.Taille = 8;
        Win.GetLastInputInfo(ref entree);
        bool absent = unchecked((uint)Environment.TickCount - entree.Moment) > 5 * 60 * 1000;
        if (active != null && !absent)
        {
            Temps.Ajouter(active.Profil, duree);
            daffilee += duree;
            dernierJeu = DateTime.UtcNow;
        }
        else if (DateTime.UtcNow - dernierJeu > TimeSpan.FromMinutes(10))
        {
            daffilee = 0;
            pausesProposees = 0;
            pauseAProposer = false;
        }
        if (DateTime.UtcNow > prochaineSauvegarde)
        {
            prochaineSauvegarde = DateTime.UtcNow.AddSeconds(60);
            Temps.Enregistrer();
        }

        if (Reglages.Pause > 0 && daffilee >= Reglages.Pause * 3600.0 * (pausesProposees + 1))
        {
            pausesProposees++;
            pauseAProposer = true;
        }
        // Jamais par-dessus un jeu en plein écran : le message attend qu'on le quitte.
        Rectangle ecran, place;
        if (!pauseAProposer || (active != null && (!Fenetres.Place(active.Fenetre, out ecran, out place) || PleinEcran(ecran, place))))
            return;
        pauseAProposer = false;
        Annoncer(L.T("Petite pause ?", "Time for a break?"), L.F("Tu joues depuis {0} d'affilée.", "You have been playing for {0} straight.", Temps.Ecrire(daffilee)), null, null);
    }

    // ------------------------------------------------ Alertes

    // Une fenêtre clignote pour demander de l'attention. Si c'est un jeu de la liste, on l'affiche en grand.
    void Clignotement(IntPtr fenetre)
    {
        uint numero;
        string nom;
        Win.GetWindowThreadProcessId(fenetre, out numero);
        try
        {
            using (Process p = Process.GetProcessById((int)numero))
                nom = p.ProcessName;
        }
        catch (Exception) { return; }
        Journal.Noter("Clignotement : " + nom);
        if (!Reglages.Alerte || active != null || Win.GetForegroundWindow() == fenetre || DateTime.UtcNow < silence)
            return;
        Profil jeu = Reglages.Profils.Find(p => p.Actif && (p.Est(nom)
            || (p.Est("League of Legends") && nom.StartsWith("LeagueClient", StringComparison.OrdinalIgnoreCase))));
        if (jeu == null)
            return;
        silence = DateTime.UtcNow.AddSeconds(20);
        System.Media.SystemSounds.Exclamation.Play();
        Annoncer(L.F("{0} t'appelle", "{0} is calling you", jeu.Titre), L.T("Clique ici pour y aller.", "Click here to go there."), jeu, delegate
        {
            if (Win.IsIconic(fenetre))
                Win.ShowWindow(fenetre, 9);
            Win.SetForegroundWindow(fenetre);
        });
    }

    // Affiche un message là où on regarde : au-dessus de la fenêtre active, ou à droite du jeu si on joue.
    public void Annoncer(string titre, string texte, App app, Action clic) { Annoncer(titre, texte, app, clic, null, null); }

    // Avec un bouton en plus, si son texte n'est pas nul.
    void Annoncer(string titre, string texte, App app, Action clic, string bouton, Action action)
    {
        Rectangle ecran, place;
        if (!Fenetres.Place(active != null ? active.Fenetre : devant, out ecran, out place))
            place = Fenetres.Milieu(ecran = Screen.PrimaryScreen.Bounds);
        if (active != null)
            place = Rectangle.FromLTRB(place.Right, ecran.Top, ecran.Right, ecran.Bottom);
        if (banniere != null && !banniere.IsDisposed)
            banniere.Close();
        banniere = new Banniere(titre, texte, app == null ? "" : app.Chemin, clic, bouton, action);
        banniere.Montrer(place);
    }

    // ------------------------------------------------ Mises à jour

    void AnnoncerMaj()
    {
        if (active != null)
            return;
        Maj.Verifier();
        if (!Maj.Prete || Maj.Version == majAnnoncee)
            return;
        majAnnoncee = Maj.Version;
        icone.ShowBalloonTip(8000, Produit.Nom + " " + Maj.Version, L.T("Une mise à jour est prête. Clique ici pour l'installer.", "An update is ready. Click here to install it."), ToolTipIcon.None);
    }

    void Entourer(Rectangle ecran, Rectangle place)
    {
        if (place == placeVoile)
            return;
        placeVoile = place;
        finMouvement = DateTime.UtcNow.AddMilliseconds(500);
        voiles[0].Zone = Rectangle.FromLTRB(ecran.Left, ecran.Top, place.Left, ecran.Bottom);
        voiles[1].Zone = Rectangle.FromLTRB(place.Right, ecran.Top, ecran.Right, ecran.Bottom);
        voiles[2].Zone = Rectangle.FromLTRB(place.Left, ecran.Top, place.Right, place.Top);
        voiles[3].Zone = Rectangle.FromLTRB(place.Left, place.Bottom, place.Right, ecran.Bottom);
    }

    // À quelle app de la liste appartient cette fenêtre ? Aucune si l'app est sur OFF ou absente de la liste.
    Seance SeanceDe(IntPtr fenetre)
    {
        uint numero;
        string nom;
        Win.GetWindowThreadProcessId(fenetre, out numero);
        try
        {
            using (Process processus = Process.GetProcessById((int)numero))
                nom = processus.ProcessName;
        }
        catch (Exception) { return null; }          // programme fermé entre-temps
        hesite = false;
        Profil profil = Reglages.Profils.Find(p => p.Actif && p.Est(nom)) ?? Reconnaitre(numero, nom, fenetre);
        if (profil == null || (profil.Est("javaw") && !Fenetres.Texte(fenetre).Contains("Minecraft")))        // un autre programme en Java
            return null;

        Seance s = Trouver(profil);
        if (s != null && s.Numero != numero && !Win.IsWindow(s.Fenetre))
        {
            seances.Remove(s);
            s = null;
        }
        if (s == null)
        {
            s = new Seance();
            s.Profil = profil;
            s.Souris = new Souris(profil.Titre);
            s.Numero = numero;
            seances.Add(s);
            Journal.Noter(profil.Titre + " : ouverture");
            string ici = Fenetres.Chemin(numero);           // une mise à jour a pu le changer de dossier
            if (ici != null && ici != profil.Chemin)
            {
                profil.Chemin = ici;
                Reglages.Enregistrer();
            }
        }
        IntPtr principale = Win.GetAncestor(fenetre, 3);        // pour une boîte de dialogue : la fenêtre derrière elle
        s.Fenetre = principale == IntPtr.Zero ? fenetre : principale;
        ReglerFond();
        return s;
    }

    // Un jeu choisi dans la liste des jeux installés : on connaît son dossier. Le vrai nom de son programme se découvre
    // la première fois qu'il s'ouvre en grand.
    Profil Reconnaitre(uint numero, string nom, IntPtr fenetre)
    {
        if (!Reglages.Profils.Exists(p => p.Actif && p.Dossier != "") || Jeux.EstUnOutil(nom))
            return null;
        string chemin = Fenetres.Chemin(numero);
        Profil jeu = chemin == null ? null : Reglages.Profils.Find(p => p.Actif && Jeux.Dans(chemin, p.Dossier));
        Rectangle ecran, place;
        hesite = jeu != null && (!Fenetres.Place(fenetre, out ecran, out place) || place.Height < ecran.Height * 0.6);
        if (jeu == null || hesite)              // peut-être une petite fenêtre de démarrage : on y revient
            return null;
        Journal.Noter(jeu.Titre + " : son programme est " + nom);
        jeu.Nom = nom;
        jeu.Chemin = chemin;
        Reglages.Enregistrer();
        return jeu;
    }

    Seance Trouver(Profil profil)
    {
        return seances.Find(s => s.Profil == profil);
    }

    // Une fois par seconde.
    void Suivre()
    {
        for (int i = seances.Count - 1; i >= 0; i--)
        {
            Seance s = seances[i];
            if (Win.IsWindow(s.Fenetre) && Win.IsWindowVisible(s.Fenetre))
            {
                s.Disparue = null;
                Ranger(s);
            }
            else if (s.Disparue == null)
                s.Disparue = Stopwatch.StartNew();
            else if (s.Disparue.ElapsedMilliseconds > 3000)
            {
                seances.RemoveAt(i);
                Journal.Noter(s.Profil.Titre + " : fermeture");
                s.Souris.Finir();
                if (s.Souris.Gardee)
                    Journal.Noter(s.Profil.Titre + " : " + s.Souris.Bilan);
                Temps.Enregistrer();
                ReglerFond();
            }
        }
        if (Ouverte)
            fenetrePrincipale.AfficherEtat();
    }

    // Met le jeu à sa place puis les autres apps autour, une seule fois par ouverture.
    void Ranger(Seance s)
    {
        Profil p = s.Profil;
        if (p.AltTab && active == s)            // pendant qu'on joue, aucune app des côtés ne reste devant
            for (int c = 0; c < 2; c++)
                if (devoilees[c] == null)
                    Rentrer(s, c);
        foreach (string nom in new List<string>(s.Placees.Keys))
            if (!Win.IsWindow(s.Placees[nom]))
                s.Retirer(nom);
        // On ne touche pas à la fenêtre d'un jeu de Riot pendant une partie : seulement à l'ouverture et dans les menus.
        bool permis = !(active == s && s.Souris.EnJeu && Intouchables.Est(p.Nom));
        // Valorant reprend parfois sa fenêtre après la connexion : on la remet en place, trois fois au plus.
        if (permis && s.Centree && s.Remises < 3 && p.Regle && !p.Plein && p.Ou != Profil.Libre && Fenetres.EstAilleurs(s.Fenetre, p))
        {
            s.Centree = false;
            s.Remises++;
        }
        bool installer = permis && p.Ou != Profil.Libre && !p.Plein && !s.Centree;
        if (!installer && !Array.Exists(p.Cotes, c => c.Exists(x => !s.Placees.ContainsKey(x[0].Nom))))
            return;
        // Une app rangée sur le côté d'une autre, ouverte avant elle, reste à sa place.
        int autour = seances.FindIndex(autre => autre.Profil.ASurUnCote(p.Nom));
        if (autour >= 0 && autour < seances.IndexOf(s))
            return;

        Rectangle ecran, place;
        if (!Fenetres.Place(s.Fenetre, out ecran, out place))
            return;
        if (place != s.DernierePlace)           // elle s'installe encore
        {
            s.DernierePlace = place;
            s.Stable.Restart();
        }
        else if (s.Stable.ElapsedMilliseconds >= (Fenetres.EstEtirable(s.Fenetre) ? 900 : 1900))     // un jeu met plus de temps
        {
            if (installer)
            {
                s.Centree = true;
                Journal.Noter(p.Titre + " : " + (Fenetres.Installer(s.Fenetre, p) ? "" : "fenêtre laissée où le jeu l'a ouverte, ") + Fenetres.Position(s.Fenetre));
                if (!Fenetres.Place(s.Fenetre, out ecran, out place))
                    return;
            }
            Placer(s);
        }
    }

    static bool PleinEcran(Rectangle ecran, Rectangle place) { return place.Width > ecran.Width - 600; }

    // La partie de l'écran laissée au jeu. S'il est en plein écran, les côtés se prennent sur lui (« dessus »).
    static bool Milieu(Seance s, out Rectangle ecran, out Rectangle jeu, out bool dessus)
    {
        dessus = false;
        if (!Fenetres.Place(s.Fenetre, out ecran, out jeu))
            return false;
        dessus = s.Profil.AltTab && PleinEcran(ecran, jeu);
        if (dessus)
            jeu = SousLesApps(ecran);
        return true;
    }

    // Ce qu'on voit encore d'un jeu en plein écran quand les apps des côtés sont devant : un 16:9 sur un écran très large,
    // et au moins un tiers de l'écran sur les autres.
    public static Rectangle SousLesApps(Rectangle ecran)
    {
        int cote = Math.Max((ecran.Width - ecran.Height * 16 / 9) / 2, Math.Min((int)(940 * Theme.Echelle), ecran.Width / 3));
        return Rectangle.FromLTRB(ecran.Left + cote, ecran.Top, ecran.Right - cote, ecran.Bottom);
    }

    // Une place à côté du jeu, ou rien s'il n'y a pas assez de largeur.
    public static Rectangle Emplacement(Profil p, int c, int rang, Rectangle jeu, Rectangle zone)
    {
        int gauche = c == 0 ? zone.Left : jeu.Right, droite = c == 0 ? jeu.Left : zone.Right, n = Math.Max(1, p.Cotes[c].Count);
        return droite - gauche < 300 * Theme.Echelle ? Rectangle.Empty
             : Rectangle.FromLTRB(gauche, zone.Top + zone.Height * rang / n, droite, zone.Top + zone.Height * (rang + 1) / n);
    }

    // Une app qui refuse d'être aussi étroite dépasse derrière le jeu, jamais devant.
    static bool PoserACote(Seance s, int c, KeyValuePair<IntPtr, App> app, Rectangle ici, IntPtr derriereSiLarge)
    {
        int minimum = Fenetres.LargeurMinimale(app.Value.Nom);
        if (minimum <= ici.Width)
            return Fenetres.Poser(app.Key, ici, IntPtr.Zero) && Fenetres.Mesurer(app, ici.Width);
        return Fenetres.Poser(app.Key, new Rectangle(c == 0 ? ici.X : ici.Right - minimum, ici.Y, minimum, ici.Height), derriereSiLarge);
    }

    // On vient de quitter un jeu en plein écran pour une autre fenêtre, avec Alt+Tab par exemple :
    // les apps des côtés passent devant lui, juste derrière la fenêtre choisie, et le centre reste visible.
    void Montrer(Seance s, IntPtr choisie)
    {
        s.AMontrer = false;
        Rectangle ecran, place;
        if (!Fenetres.Place(s.Fenetre, out ecran, out place) || !PleinEcran(ecran, place))
            return;
        Placer(s);
        foreach (string nom in s.Affichees)
        {
            IntPtr f = FenetreDe(s, nom);
            if (f != IntPtr.Zero && f != choisie)
                Fenetres.Avancer(f, choisie);
        }
        Journal.Noter("Alt+Tab depuis " + s.Profil.Titre + " : apps affichées");
    }

    // Place les apps choisies et pas encore placées, chacune à sa place, seulement si elles sont ouvertes.
    // Quand plusieurs apps partagent une place, la première ouverte s'y met et les autres attendent la touche.
    // Pendant qu'on joue en plein écran, elles attendent juste derrière le jeu.
    List<string> Placer(Seance s)
    {
        Rectangle ecran, jeu;
        bool dessus;
        if (!Milieu(s, out ecran, out jeu, out dessus))
            return new List<string>();
        return Placer(s, jeu, Screen.FromHandle(s.Fenetre).WorkingArea, dessus && active == s ? s.Fenetre : IntPtr.Zero);
    }

    static List<string> Placer(Seance s, Rectangle jeu, Rectangle zone, IntPtr derriere)
    {
        List<string> faites = new List<string>();
        List<KeyValuePair<IntPtr, App>> ouvertes = null;
        for (int c = 1; c >= 0; c--)            // la première app de gauche en dernier : elle sera la première d'Alt+Tab
            for (int rang = s.Profil.Cotes[c].Count - 1; rang >= 0; rang--)
            {
                Rectangle ici = Emplacement(s.Profil, c, rang, jeu, zone);
                if (ici.IsEmpty)
                    continue;
                foreach (App app in s.Profil.Cotes[c][rang])
                {
                    App a = app;
                    if (s.Placees.ContainsKey(a.Nom))
                    {
                        s.Affichees[c, rang] = s.Affichees[c, rang] ?? a.Nom;
                        break;
                    }
                    if (ouvertes == null)
                        ouvertes = Fenetres.PourLesCotes();
                    int o = ouvertes.FindIndex(x => x.Value.Est(a.Nom));      // sa fenêtre la plus récente
                    if (o < 0)
                        continue;
                    if (derriere != IntPtr.Zero ? Fenetres.Poser(ouvertes[o].Key, ici, derriere) : PoserACote(s, c, ouvertes[o], ici, s.Fenetre))
                    {
                        s.Placees.Add(a.Nom, ouvertes[o].Key);
                        s.Affichees[c, rang] = a.Nom;
                        faites.Insert(0, a.Titre);
                        Journal.Noter(a.Titre + " : " + Fenetres.Position(ouvertes[o].Key));
                    }
                    break;
                }
            }
        return faites;
    }

    public List<string> PlacerMaintenant(Profil p)
    {
        Seance s = Trouver(p);
        if (s == null)                  // fermé : on range comme s'il était là où il s'ouvrira
        {
            Rectangle ecran = Screen.PrimaryScreen.Bounds, cadre = p.Cadre(ecran);
            return Placer(new Seance { Profil = p }, p.Plein ? SousLesApps(ecran) : cadre.IsEmpty ? Fenetres.Milieu(ecran) : cadre,
                          Screen.PrimaryScreen.WorkingArea, IntPtr.Zero);
        }
        if (p.Ou != Profil.Libre && !p.Plein)
            Fenetres.Installer(s.Fenetre, p);
        s.Oublier();
        return Placer(s);
    }

    // Donne au jeu la taille choisie. « dire » affiche ce qui se passe, « fini » reçoit le dernier mot.
    public void AppliquerTaille(Profil p, Action<string> dire, Action<string> fini)
    {
        Tailleur t = Tailleur.Pour(p);
        Rectangle ecran = Screen.PrimaryScreen.Bounds;
        string empeche = t.Empeche, question = t.Question ?? "";
        if (empeche != null)
        {
            fini(empeche);
            return;
        }
        bool barre = !p.Plein && p.Taille.Height >= ecran.Height && !Barre.Masquee;
        if (barre)
            question += (question == "" ? "" : Environment.NewLine + Environment.NewLine)
                      + L.T("La barre des tâches se cachera toute seule, sinon elle couvrirait le bas du jeu. Elle revient quand tu descends la souris.",
                            "The taskbar will hide by itself, otherwise it would cover the bottom of the game. It comes back when you move the mouse down.");
        if (question != "" && !Boite.Demander(L.F("Changer la taille de {0}", "Change the size of {0}", p.Titre), question, L.T("D'accord", "OK"), L.T("Annuler", "Cancel"), 0))
        {
            fini("");
            return;
        }
        if (barre)
            Barre.Regler(true, false);
        dire(L.T("Un instant...", "One moment..."));
        Fond.Faire(delegate
        {
            string dit;
            try
            {
                t.Ecrire(p, ecran, dire);
                dit = L.F("C'est fait. À son prochain lancement, {0} prendra cette taille.", "Done. Next time it starts, {0} will use this size.", p.Titre);
            }
            catch (Exception erreur)
            {
                Journal.Noter("Taille de " + p.Titre + " : " + erreur.Message);
                dit = L.F("Impossible : {0}", "Not possible: {0}", erreur.Message);
            }
            fini(dit);
        });
    }

    // À appeler quand un réglage change, pour l'appliquer tout de suite si l'app est ouverte.
    public void Appliquer(Profil p, bool replacer)
    {
        Reglages.Enregistrer();
        Seance s = Trouver(p);
        if (s != null && (!p.Actif || !Reglages.Profils.Contains(p)))
        {
            seances.Remove(s);
            if (active == s)
                active = null;
        }
        else if (s != null && replacer)
        {
            s.Oublier();
            s.Centree = false;
        }
        devant = IntPtr.Zero;           // la fenêtre active est peut-être concernée
        ReglerFond();
    }

    public void MontrerVoile(Profil p)
    {
        profilApercu = p;
        finApercu = DateTime.UtcNow.AddMilliseconds(1800);
    }

    // Où est l'app ? Si elle est fermée : l'emplacement qu'elle prendra.
    bool PlaceDe(Profil p, out Rectangle ecran, out Rectangle place)
    {
        Seance s = Trouver(p);
        if (s != null && Fenetres.Place(s.Fenetre, out ecran, out place))
            return true;
        ecran = Screen.PrimaryScreen.Bounds;
        place = p.Plein || !p.Regle ? Fenetres.Milieu(ecran) : p.Cadre(ecran);
        return true;
    }

    public string Etat(Profil p)
    {
        Rectangle ecran, place;
        Seance s = Trouver(p);
        if (!p.Actif)
            return L.T("Sur OFF : rien ne se passe pour lui.", "Off: nothing happens for it.");
        if (s == null)
            return L.T("Fermé. Tout s'applique dès qu'il passe au premier plan.", "Closed. Everything applies as soon as it comes to the front.");
        if (Win.IsIconic(s.Fenetre))
            return p.AltTab ? L.T("Réduit. Pour garder le jeu visible avec Alt+Tab, choisis « Sans bordures » dans ses options.", "Minimised. To keep the game visible with Alt+Tab, choose Borderless in its options.")
                            : L.T("Ouvert, mais réduit.", "Open, but minimised.");
        if (!Fenetres.Place(s.Fenetre, out ecran, out place))
            return L.T("Ouvert en ce moment.", "Open right now.");
        if (PleinEcran(ecran, place) && !p.AltTab)
            return L.T("Ouvert en plein écran, sans place à côté.", "Open in full screen, with no room beside it.");
        return L.F("Ouvert en ce moment, en {0}.", "Open right now, at {0}.", Format.Ecrire(place.Size));
    }

    // La place qu'il occupe en ce moment, ou vide s'il est fermé.
    public Rectangle PlaceActuelle(Profil p)
    {
        Rectangle ecran, place;
        Seance s = Trouver(p);
        return s != null && Fenetres.Place(s.Fenetre, out ecran, out place) ? place : Rectangle.Empty;
    }

    public bool EstOuvert(Profil p) { return Trouver(p) != null; }

    void ReglerFond()
    {
        bool pause = seances.Exists(s => s.Profil.PauseFond);
        if (pause == fondEnPause)
            return;
        fondEnPause = pause;
        foreach (string nom in new string[] { "wallpaper32", "wallpaper64" })
            foreach (Process p in Process.GetProcessesByName(nom))
                using (p)
                {
                    string chemin = Fenetres.Chemin((uint)p.Id);
                    if (chemin == null)
                        continue;
                    ProcessStartInfo commande = new ProcessStartInfo(chemin, "-control " + (pause ? "pause" : "play"));
                    commande.UseShellExecute = false;
                    using (Process.Start(commande)) { }
                    Journal.Noter("Wallpaper Engine : " + (pause ? "pause" : "reprise"));
                    return;
                }
    }

    public static bool LancerAvecWindows
    {
        get
        {
            using (RegistryKey cle = Registry.CurrentUser.OpenSubKey(CleDemarrage))
                return cle != null && cle.GetValue(Produit.Nom) != null;
        }
        set
        {
            using (RegistryKey cle = Registry.CurrentUser.CreateSubKey(CleDemarrage))
                if (value)
                    cle.SetValue(Produit.Nom, "\"" + Application.ExecutablePath + "\" /demarrage");
                else
                    cle.DeleteValue(Produit.Nom, false);
        }
    }

    public static Icon Icone(int taille)
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("fenetre.ico"))
            return new Icon(s, taille, taille);
    }

    protected override void ExitThreadCore()
    {
        SystemEvents.SessionSwitch -= SessionChangee;
        SystemEvents.PowerModeChanged -= VeilleChangee;
        minuteur.Stop();
        touches.Stop();
        foreach (Seance s in seances)
            s.Souris.Finir();
        seances.Clear();
        ReglerFond();
        Temps.Enregistrer();
        GC.KeepAlive(oreille);
        icone.Visible = false;
        base.ExitThreadCore();
    }
}
