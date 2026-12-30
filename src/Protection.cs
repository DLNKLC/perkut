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

// Hors jeu, assombrit les parties de l'écran où il ne s'est rien passé depuis un moment, pour ménager une
// dalle OLED. Une partie sert quand la souris y bouge ou que la fenêtre active la recouvre.
// Tout se rallume quand on revient sur le PC, et rien ne s'assombrit entre deux parties qui servent :
// une bande noire au milieu de l'écran ressemble à une panne.
class Protection
{
    static readonly string[] Lecteurs = { "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "vlc", "mpc-hc64", "potplayermini64" };

    Rectangle ecran;
    Rectangle[] zones = new Rectangle[0];
    Voile[] voiles = new Voile[0];
    DateTime[] usages;
    double[] niveaux;
    uint derniereEntree;
    DateTime derniereActivite = DateTime.UtcNow;
    Point derniereSouris;
    DateTime prochaineVideo;

    // Renvoie vrai pendant un fondu.
    public bool Verifier(int minutes, bool enJeu, IntPtr devant, List<Seance> ouvertes, double ecoule)
    {
        if (Screen.PrimaryScreen.Bounds != ecran)
            Decouper(Screen.PrimaryScreen.Bounds);
        TimeSpan delai = TimeSpan.FromMinutes(minutes);
        if (minutes == 0 || enJeu)
            Utiliser(ecran);
        else
            Observer(devant, ouvertes, delai);

        DateTime maintenant = DateTime.UtcNow;
        Predicate<DateTime> sert = usage => maintenant - usage <= delai;
        int premiere = Array.FindIndex(usages, sert), derniere = Array.FindLastIndex(usages, sert);
        bool fondu = false;
        for (int i = 0; i < zones.Length; i++)
        {
            bool inutile = minutes > 0 && !enJeu && (premiere < 0 || i < premiere || i > derniere);
            double cible = inutile ? 217 : 0;           // 85 %
            if (niveaux[i] < cible)
                niveaux[i] = Math.Min(cible, niveaux[i] + 255 * ecoule / 2000);
            else
                niveaux[i] = Math.Max(cible, niveaux[i] - 255 * ecoule / 150);
            voiles[i].Zone = zones[i];
            voiles[i].Afficher((byte)Math.Round(niveaux[i]));
            fondu |= niveaux[i] != cible;
        }
        return fondu;
    }

    // Autant de parties que de demi-écrans 16:9 : quatre sur un 32:9, deux sur un écran classique.
    void Decouper(Rectangle nouveau)
    {
        ecran = nouveau;
        foreach (Voile v in voiles)
            v.Dispose();
        int n = Math.Max(1, (int)Math.Round(ecran.Width / (ecran.Height * 8 / 9.0)));
        zones = new Rectangle[n];
        voiles = new Voile[n];
        usages = new DateTime[n];
        niveaux = new double[n];
        for (int i = 0; i < n; i++)
        {
            zones[i] = Rectangle.FromLTRB(ecran.Left + ecran.Width * i / n, ecran.Top, ecran.Left + ecran.Width * (i + 1) / n, ecran.Bottom);
            voiles[i] = new Voile();
            usages[i] = DateTime.UtcNow;
        }
    }

    // On revient sur le PC : tout l'écran sert de nouveau.
    public void Reveiller() { Utiliser(ecran); }

    void Observer(IntPtr devant, List<Seance> ouvertes, TimeSpan delai)
    {
        Win.ENTREE entree = new Win.ENTREE();
        entree.Taille = 8;
        Win.GetLastInputInfo(ref entree);
        if (entree.Moment != derniereEntree)
        {
            derniereEntree = entree.Moment;
            if (DateTime.UtcNow - derniereActivite > delai)
                Reveiller();                    // premier geste après une absence
            derniereActivite = DateTime.UtcNow;
            if (Cursor.Position != derniereSouris)
            {
                derniereSouris = Cursor.Position;
                Utiliser(new Rectangle(derniereSouris, new Size(1, 1)));
            }
            Utiliser(devant);
        }
        foreach (Seance s in ouvertes)          // un jeu ouvert à côté bouge tout seul
            Utiliser(s.Fenetre);

        if (DateTime.UtcNow < prochaineVideo)
            return;
        prochaineVideo = DateTime.UtcNow.AddSeconds(5);
        uint etat;
        if (Win.CallNtPowerInformation(16, IntPtr.Zero, 0, out etat, 4) != 0 || (etat & 2) == 0)
            return;
        Utiliser(devant);                       // une vidéo empêche l'écran de s'éteindre : on ne la cache pas
        foreach (KeyValuePair<IntPtr, App> o in Fenetres.Ouvertes(false))
            if (Array.IndexOf(Lecteurs, o.Value.Nom.ToLowerInvariant()) >= 0)
                Utiliser(o.Key);
    }

    void Utiliser(IntPtr fenetre)
    {
        Rectangle e, place;
        if (Fenetres.EstUneApp(fenetre) && Fenetres.Place(fenetre, out e, out place))
            Utiliser(place);
    }

    void Utiliser(Rectangle place)
    {
        for (int i = 0; i < zones.Length; i++)
            if (zones[i].IntersectsWith(place))
                usages[i] = DateTime.UtcNow;
    }
}
