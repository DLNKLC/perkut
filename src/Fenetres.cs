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

static class Fenetres
{
    // Les fenêtres d'apps ouvertes, de la plus récente à la plus ancienne.
    // Avec « toutes » : aussi celles qu'on ne peut pas étirer, comme les jeux.
    public static List<KeyValuePair<IntPtr, App>> Ouvertes(bool toutes)
    {
        List<KeyValuePair<IntPtr, App>> liste = new List<KeyValuePair<IntPtr, App>>();
        uint moi = (uint)Process.GetCurrentProcess().Id;
        Win.EnumWindows(delegate(IntPtr f, IntPtr inutile)
        {
            uint numero;
            Win.GetWindowThreadProcessId(f, out numero);
            if (numero == moi || !EstUneApp(f) || !(toutes || EstEtirable(f)))
                return true;
            string chemin = Chemin(numero);
            if (chemin == null)
                return true;
            string nom = Path.GetFileNameWithoutExtension(chemin);
            if (nom != "ApplicationFrameHost")
                liste.Add(new KeyValuePair<IntPtr, App>(f, new App(nom, nom, chemin)));
            return true;
        }, IntPtr.Zero);
        return liste;
    }

    // Celles qui peuvent se ranger à côté d'un jeu.
    public static List<KeyValuePair<IntPtr, App>> PourLesCotes()
    {
        List<KeyValuePair<IntPtr, App>> liste = Ouvertes(false);
        return liste;
    }

    // Une vraie fenêtre d'app : visible, avec un titre, et pas une surcouche ou une petite bulle.
    public static bool EstUneApp(IntPtr f)
    {
        if (!Win.IsWindowVisible(f) || Win.GetWindow(f, 4) != IntPtr.Zero || Win.GetWindowTextLength(f) == 0
            || (Win.GetWindowLong(f, -20) & 0x80000A0) != 0)
            return false;
        Win.RECT r;
        if (!Win.IsIconic(f) && Win.GetWindowRect(f, out r) && (r.Droite - r.Gauche < 200 || r.Bas - r.Haut < 100))
            return false;
        StringBuilder classe = new StringBuilder(64);
        Win.GetClassName(f, classe, classe.Capacity);
        if (Array.IndexOf(DeWindows, classe.ToString()) >= 0)
            return false;
        int cachee;
        return Win.DwmGetWindowAttribute(f, 14, out cachee, 4) != 0 || cachee == 0;
    }

    // Le sélecteur d'Alt+Tab, le menu Démarrer, la barre des tâches et le bureau.
    static readonly string[] DeWindows = { "XamlExplorerHostIslandWindow", "MultitaskingViewFrame", "ForegroundStaging",
                                           "Windows.UI.Core.CoreWindow", "Shell_TrayWnd", "Progman", "WorkerW" };

    public static bool EstEtirable(IntPtr f)
    {
        return (Win.GetWindowLong(f, -16) & 0x40000) != 0;
    }

    public static string Chemin(uint numero)
    {
        string intouchable = Intouchables.Nom(numero);
        if (intouchable != null)
            return Intouchables.Chemin(intouchable);
        IntPtr p = Win.OpenProcess(0x1000, false, numero);
        if (p == IntPtr.Zero)
            return null;
        StringBuilder texte = new StringBuilder(1024);
        int longueur = texte.Capacity;
        bool trouve = Win.QueryFullProcessImageName(p, 0, texte, ref longueur);
        Win.CloseHandle(p);
        return trouve ? texte.ToString() : null;
    }

    // Ce qui est écrit dans sa barre de titre.
    public static string Texte(IntPtr f)
    {
        StringBuilder texte = new StringBuilder(256);
        Win.GetWindowText(f, texte, texte.Capacity);
        return texte.ToString();
    }

    public static string Titre(string chemin)
    {
        try
        {
            string titre = FileVersionInfo.GetVersionInfo(chemin).FileDescription;
            if (!string.IsNullOrEmpty(titre) && titre.Trim() != "")
                return titre.Replace('|', ' ').Trim();
        }
        catch (Exception) { }
        return Path.GetFileNameWithoutExtension(chemin);
    }

    // L'écran et la place qu'y occupe une fenêtre. Pour un jeu : son image, sans la barre de titre.
    public static bool Place(IntPtr f, out Rectangle ecran, out Rectangle place)
    {
        ecran = place = Rectangle.Empty;
        if (Win.IsIconic(f))
            return false;
        Win.RECT r;
        Win.POINT coin = new Win.POINT();
        ecran = Screen.FromHandle(f).Bounds;
        if (Win.IsZoomed(f))
            place = ecran;
        else if (EstEtirable(f))
        {
            if (Win.DwmGetWindowAttribute(f, 9, out r, 16) != 0 && !Win.GetWindowRect(f, out r))
                return false;
            place = Rectangle.FromLTRB(r.Gauche, r.Haut, r.Droite, r.Bas);
        }
        else if (Win.GetClientRect(f, out r) && Win.ClientToScreen(f, ref coin))
            place = new Rectangle(coin.X, coin.Y, r.Droite, r.Bas);
        place.Intersect(ecran);
        return place.Width > 0 && place.Height > 0;
    }

    // Le plus grand rectangle en 16:9 au milieu d'une zone.
    public static Rectangle Milieu(Rectangle zone)
    {
        int largeur = Math.Min(zone.Width, zone.Height * 16 / 9);
        return new Rectangle(zone.Left + (zone.Width - largeur) / 2, zone.Top, largeur, zone.Height);
    }

    // L'image d'un jeu à l'écran, sans la barre de titre ni les bords de sa fenêtre.
    public static bool Image(IntPtr f, out Rectangle ici)
    {
        Win.RECT image;
        Win.POINT coin = new Win.POINT();
        ici = Win.GetClientRect(f, out image) && Win.ClientToScreen(f, ref coin) ? new Rectangle(coin.X, coin.Y, image.Droite, image.Bas) : Rectangle.Empty;
        return ici.Width > 0 && ici.Height > 0;
    }

    // Un jeu dont la fenêtre s'étire, comme Valorant, a repris une autre taille ou une autre place que celle choisie.
    public static bool EstAilleurs(IntPtr f, Profil p)
    {
        Rectangle ici;
        return EstEtirable(f) && Tailleur.Pour(p) != null && !Win.IsIconic(f) && !Win.IsZoomed(f) && Image(f, out ici) && ici != p.Cadre(Screen.FromHandle(f).Bounds);
    }

    // Met un jeu ou une app à la place choisie. La fenêtre d'un jeu est déplacée sans changer de taille : c'est lui qui la règle.
    public static bool Installer(IntPtr f, Profil p)
    {
        Screen e = Screen.FromHandle(f);
        if (EstEtirable(f) && Tailleur.Pour(p) == null)
        {
            Rectangle cadre = Format.Placer(e.Bounds, p.Taille.IsEmpty ? Milieu(e.WorkingArea).Size : p.Taille, p.Ou);
            cadre.Intersect(e.WorkingArea);
            return Poser(f, cadre, IntPtr.Zero);
        }
        Win.RECT r, image;
        Win.POINT coin = new Win.POINT();
        if (Win.IsHungAppWindow(f) || !Win.GetWindowRect(f, out r) || !Win.GetClientRect(f, out image) || !Win.ClientToScreen(f, ref coin))
            return false;
        // Valorant : sa fenêtre s'étire. Son image prend exactement la place choisie, et sa barre de titre passe au-dessus de l'écran
        // s'il est aussi haut que lui. 0x400 : sans que Windows la ramène à la hauteur de l'écran.
        Rectangle voulu = p.Cadre(e.Bounds);
        if (EstEtirable(f) && !voulu.IsEmpty)
            return EstAilleurs(f, p) && Win.SetWindowPos(f, IntPtr.Zero, r.Gauche + voulu.X - coin.X, r.Haut + voulu.Y - coin.Y,
                                                         r.Droite - r.Gauche + voulu.Width - image.Droite, r.Bas - r.Haut + voulu.Height - image.Bas, 0x414);
        Point ici = Format.Placer(e.Bounds, new Size(image.Droite, image.Bas), p.Ou).Location;
        if (image.Bas > e.Bounds.Height - 60)       // presque toute la hauteur : sa barre de titre passe au-dessus de l'écran
            ici.Y = e.Bounds.Top;
        if (image.Droite >= e.Bounds.Width || (coin.X == ici.X && coin.Y == ici.Y))
            return false;
        return Win.SetWindowPos(f, IntPtr.Zero, r.Gauche + ici.X - coin.X, r.Haut + ici.Y - coin.Y, 0, 0, 0x15);
    }

    // La largeur en dessous de laquelle une app refuse de descendre, connue ou constatée.
    static readonly Dictionary<string, int> minimums = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

    public static int LargeurMinimale(string nom)
    {
        int l;
        return minimums.TryGetValue(nom, out l) ? l : (int)((nom.Equals("Discord", StringComparison.OrdinalIgnoreCase) ? 940 : nom.Equals("Spotify", StringComparison.OrdinalIgnoreCase) ? 800 : 0) * Theme.Echelle);
    }

    // Après l'avoir posée : a-t-elle pris la largeur demandée ? Toujours vrai, pour enchaîner.
    public static bool Mesurer(KeyValuePair<IntPtr, App> app, int voulue)
    {
        Rectangle ecran, place;
        Win.RECT r;
        if (Win.DwmGetWindowAttribute(app.Key, 9, out r, 16) == 0 && r.Droite - r.Gauche > voulue + 8 && Place(app.Key, out ecran, out place))
        {
            minimums[app.Value.Nom] = r.Droite - r.Gauche;
            Journal.Noter(app.Value.Titre + " : pas moins de " + (r.Droite - r.Gauche) + " pixels de large");
        }
        return true;
    }

    // Déplace une fenêtre sans lui donner la main : l'app en cours reste active.
    // Elle passe devant les autres, ou juste derrière celle indiquée.
    public static bool Poser(IntPtr f, Rectangle zone, IntPtr derriere)
    {
        if (Win.IsHungAppWindow(f))
            return false;
        for (int i = 0; i < 2 && (Win.IsIconic(f) || Win.IsZoomed(f)); i++)
            Win.ShowWindow(f, 4);
        Win.RECT r, v;
        Win.GetWindowRect(f, out r);
        if (Win.DwmGetWindowAttribute(f, 9, out v, 16) != 0)
            v = r;
        // Windows entoure les fenêtres de bords invisibles : on les compense pour les coller entre elles.
        int g = Marge(v.Gauche - r.Gauche), h = Marge(v.Haut - r.Haut), d = Marge(r.Droite - v.Droite), b = Marge(r.Bas - v.Bas);
        bool dessus = derriere == IntPtr.Zero, toujoursDevant = ToujoursDevant(f);
        bool fait = Win.SetWindowPos(f, dessus ? new IntPtr(-1) : derriere, zone.X - g, zone.Y - h, zone.Width + g + d, zone.Height + h + b,
                                     toujoursDevant ? 0x14u : 0x10u);
        if (dessus && !toujoursDevant)
            Win.SetWindowPos(f, new IntPtr(-2), 0, 0, 0, 0, 0x13);
        return fait;
    }

    // Met une fenêtre juste derrière la fenêtre active, donc devant toutes les autres, sans la déplacer.
    public static void Avancer(IntPtr f, IntPtr active)
    {
        if (Win.IsHungAppWindow(f))
            return;
        if (Win.IsIconic(f))
            Win.ShowWindow(f, 4);
        if (ToujoursDevant(f))
            return;
        if (!ToujoursDevant(active))
            Win.SetWindowPos(f, active, 0, 0, 0, 0, 0x13);
        else
        {
            Win.SetWindowPos(f, new IntPtr(-1), 0, 0, 0, 0, 0x13);
            Win.SetWindowPos(f, new IntPtr(-2), 0, 0, 0, 0, 0x13);
        }
    }

    // Met une fenêtre devant toutes les autres sans lui donner la main, à sa place si elle en est sortie.
    public static void Montrer(IntPtr f, Rectangle zone)
    {
        Rectangle ecran, ici;
        if (!Place(f, out ecran, out ici) || !zone.Contains(ici))
            Poser(f, zone, IntPtr.Zero);
        else if (!ToujoursDevant(f) && !Win.IsHungAppWindow(f))
        {
            Win.SetWindowPos(f, new IntPtr(-1), 0, 0, 0, 0, 0x13);
            Win.SetWindowPos(f, new IntPtr(-2), 0, 0, 0, 0, 0x13);
        }
    }

    // Remet une fenêtre derrière une autre si elle est restée devant, sauf si elle est épinglée au premier plan.
    public static void Rentrer(IntPtr f, IntPtr jeu)
    {
        if (!Win.IsWindow(f) || Win.IsIconic(f) || ToujoursDevant(f) || Win.IsHungAppWindow(f))
            return;
        for (IntPtr x = Win.GetWindow(jeu, 3); x != IntPtr.Zero; x = Win.GetWindow(x, 3))       // les fenêtres devant le jeu
            if (x == f)
            {
                Win.SetWindowPos(f, jeu, 0, 0, 0, 0, 0x13);
                return;
            }
    }

    static bool ToujoursDevant(IntPtr f) { return (Win.GetWindowLong(f, -20) & 8) != 0; }

    static int Marge(int m) { return m > 0 && m < 40 ? m : 0; }

    public static string Position(IntPtr f)
    {
        Rectangle ecran, p, image;
        Win.RECT r;
        return !Place(f, out ecran, out p) ? "position inconnue" : "position " + p.X + "," + p.Y + ", taille " + p.Width + " x " + p.Height
             + (EstEtirable(f) && Win.GetWindowRect(f, out r) && r.Haut < ecran.Top - 10 && Image(f, out image) ? ", image de " + image.Width + " x " + image.Height + " sans la barre de titre" : "");
    }
}
