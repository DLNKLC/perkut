using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;

// Garde la souris dans un jeu en fenêtre pendant qu'on joue.
//
// Un jeu en fenêtre retient mal la souris : sur un geste rapide, elle passe sur l'app d'à côté, et le tir suivant fait quitter
// le jeu. Ici, on demande à Windows de la limiter à l'image du jeu, et on vérifie toutes les 4 ms que ça tient toujours, parce
// que le jeu et Windows la libèrent parfois. Rien n'est envoyé au jeu.
//
// Un jeu cache le curseur pendant qu'on joue, ou le ramène sans cesse au milieu de son image. Dans ses menus, il le montre et le
// laisse aller : la souris reste libre.
class Souris
{
    const int Marge = 4;            // ni sur les bords de la fenêtre, ni sur le bas de l'écran, qui ferait sortir la barre des tâches

    readonly object verrou = new object();
    readonly Stopwatch visible = new Stopwatch(), pose = new Stopwatch(), demiSeconde = new Stopwatch();     // depuis quand le curseur se voit ; depuis quand on l'a retenu
    readonly string titre;
    Thread garde;
    volatile bool finie;
    IntPtr fenetre;
    Rectangle jeu;                  // l'image du jeu à l'écran, vide quand il n'y a rien à garder
    Rectangle enclos;               // là où on retient la souris, vide si elle est libre
    Point avant;
    bool devant, joue, partie, dehors;
    int bouge, notees, retours;     // retours : combien de fois le jeu a ramené le curseur au milieu depuis une demi-seconde
    bool ramene;
    long releves, tenus, caches;
    int sorties, reprises, clics;

    public Souris(string titre) { this.titre = titre; }

    // Le jeu cache le curseur : on est en pleine partie.
    public bool EnJeu { get { lock (verrou) return devant && joue && partie; } }

    public bool Gardee { get { lock (verrou) return tenus > 0; } }

    public string Bilan
    {
        get
        {
            lock (verrou)
                return "souris gardée " + (releves == 0 ? 0 : 100 * tenus / releves) + " % du temps, " + sorties + " sorties rattrapées, " + reprises + " fois libérée par le jeu ou Windows, "
                     + clics + " clics arrêtés à côté, curseur caché " + (releves == 0 ? 0 : 100 * caches / releves) + " % du temps";
        }
    }

    // « image » : là où est le jeu en ce moment. À appeler souvent, il peut bouger.
    public void Garder(IntPtr f, Rectangle image)
    {
        lock (verrou)
        {
            fenetre = f;
            jeu = image;
        }
        if (garde != null)
            return;
        garde = new Thread(Veiller) { IsBackground = true, Priority = ThreadPriority.Highest };
        garde.Start();
    }

    public void Lacher()
    {
        lock (verrou)
        {
            jeu = Rectangle.Empty;
            devant = false;
            Rendre();
        }
    }

    public void Finir()
    {
        finie = true;
        Lacher();
    }

    // Elle est arrivée sur un côté : on la ramène sans attendre.
    public void Rentrer(bool clic)
    {
        lock (verrou)
        {
            if (clic)
                clics++;
            if (devant && joue && !jeu.IsEmpty)
                Retenir();
        }
    }

    void Veiller()
    {
        bool vite = false;
        try
        {
            while (!finie)
            {
                bool actif;
                lock (verrou)
                    actif = Relever();
                if (actif != vite)          // sans ça, Windows ne réveille un programme que toutes les 15 ms
                {
                    if (actif)
                        Win.timeBeginPeriod(1);
                    else
                        Win.timeEndPeriod(1);
                    vite = actif;
                }
                Thread.Sleep(actif ? 4 : 30);
            }
        }
        catch (Exception erreur) { Journal.Noter("Souris : " + erreur.Message); }
        if (vite)
            Win.timeEndPeriod(1);
    }

    // Vrai si le jeu est devant.
    bool Relever()
    {
        if (jeu.IsEmpty || Win.GetForegroundWindow() != fenetre)
        {
            if (devant)
                Rendre();
            devant = false;
            return false;
        }
        if (!devant)                        // il vient de passer devant : la souris entre avec lui, et il dira vite si c'est un menu
        {
            devant = joue = dehors = true;
            partie = false;
            bouge = 0;
        }
        Win.CURSEUR c = new Win.CURSEUR { Taille = Marshal.SizeOf(typeof(Win.CURSEUR)) };
        Win.RECT r;
        if (!Win.GetCursorInfo(ref c) || !Win.GetClipCursor(out r))
            return true;
        Point ici = new Point(c.Place.X, c.Place.Y);
        Rectangle tenue = Rectangle.FromLTRB(r.Gauche, r.Haut, r.Droite, r.Bas);
        bool dedans = jeu.Contains(ici), parLeJeu = enclos.IsEmpty && jeu.Contains(tenue), cachee = (c.Etat & 1) == 0 || c.Dessin == IntPtr.Zero;
        if (cachee)
            caches++;
        if (!demiSeconde.IsRunning || demiSeconde.ElapsedMilliseconds > 500)
        {
            ramene = retours >= 5;          // à la main, personne ne repasse cinq fois par le milieu en une demi-seconde
            retours = 0;
            demiSeconde.Restart();
        }
        if (ici != avant && Math.Abs(ici.X - jeu.Left - jeu.Width / 2) < 2 && Math.Abs(ici.Y - jeu.Top - jeu.Height / 2) < 2)
            retours++;
        cachee |= ramene;
        if (cachee || parLeJeu)
        {
            joue = true;
            partie |= cachee;
            bouge = 0;
        }
        else if (!dedans)
            bouge = 0;
        else if (ici != avant)              // il se voit et il bouge dans le jeu : un menu
        {
            if (++bouge == 1)
                visible.Restart();
            if (bouge >= 5 && visible.ElapsedMilliseconds >= 120)
                joue = partie = false;
        }
        if (joue && !dedans && !dehors)
        {
            sorties++;
            if (notees++ < 5)
                Journal.Noter(titre + " : souris rattrapée en " + ici.X + "," + ici.Y + (jeu.Contains(tenue) ? ", encore retenue" : ", libérée") + (cachee ? ", curseur caché" : ", curseur visible"));
        }
        dehors = !dedans;
        avant = ici;
        releves++;
        if (!joue)
        {
            Rendre();
            return true;
        }
        tenus++;
        // Si le jeu la retient lui-même et y revient sans cesse, on le laisse faire.
        if (!Voulu.Contains(tenue) && !(jeu.Contains(tenue) && pose.IsRunning && pose.ElapsedMilliseconds < 500))
        {
            if (!enclos.IsEmpty)
                reprises++;
            Retenir();
        }
        return true;
    }

    Rectangle Voulu { get { return Rectangle.Inflate(jeu, -Marge, -Marge); } }

    void Retenir()
    {
        Rectangle v = Voulu;
        Win.RECT r = new Win.RECT { Gauche = v.Left, Haut = v.Top, Droite = v.Right, Bas = v.Bottom };
        if (Win.ClipCursor(ref r))
            enclos = v;
        pose.Restart();
    }

    // La rend, sauf si quelqu'un d'autre la retient depuis.
    void Rendre()
    {
        Win.RECT r;
        if (!enclos.IsEmpty && Win.GetClipCursor(out r) && Rectangle.FromLTRB(r.Gauche, r.Haut, r.Droite, r.Bas) == enclos)
            Win.ClipCursor(IntPtr.Zero);
        enclos = Rectangle.Empty;
    }
}
