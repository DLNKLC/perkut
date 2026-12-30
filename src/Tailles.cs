using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Une taille proposée pour un jeu : toute la hauteur de l'écran, en moins large.
class Format
{
    static readonly string[] Noms = { "32:9", "21:9", "16:9", "16:10", "4:3", "5:4" };
    static readonly double[] Rapports = { 32 / 9.0, 64 / 27.0, 16 / 9.0, 1.6, 4 / 3.0, 1.25 };

    public string Nom;
    public Size Taille;

    // Trois formats au plus : ceux qui laissent de la place à côté sur cet écran.
    public static List<Format> Pour(Size ecran)
    {
        List<Format> l = new List<Format>();
        bool tresLarge = ecran.Width > ecran.Height * 2.8;
        for (int i = 1; i < Noms.Length && l.Count < 3; i++)
        {
            Size t = new Size(Largeur(i, ecran.Height), ecran.Height);
            if (t.Width < ecran.Width * 0.92 && !(tresLarge && Noms[i] == "16:10"))
                l.Add(new Format { Nom = Noms[i], Taille = t });
        }
        return l;
    }

    // Les 21:9 vendus ne font pas tout à fait 21 sur 9.
    static int Largeur(int i, int hauteur)
    {
        if (Noms[i] == "21:9")
            return hauteur == 1440 ? 3440 : hauteur == 1600 ? 3840 : (int)Math.Round(hauteur * Rapports[i] / 8) * 8;
        return (int)Math.Round(hauteur * Rapports[i] / 4) * 4;
    }

    // « 16:9 », ou rien si ce n'est pas un format connu.
    public static string Rapport(Size t)
    {
        for (int i = 0; i < Noms.Length && t.Height > 0; i++)
            if (Math.Abs(t.Width / (double)t.Height / Rapports[i] - 1) < 0.02)
                return Noms[i];
        return "";
    }

    public static Size Lire(string texte)
    {
        string[] v = texte.Split('x');
        int l, h;
        return v.Length == 2 && int.TryParse(v[0], out l) && int.TryParse(v[1], out h) && l >= 320 && h >= 240 ? new Size(l, h) : Size.Empty;
    }

    public static string Ecrire(Size t) { return t.Width + " x " + t.Height; }

    // L'endroit où sera le jeu sur l'écran : à gauche, à droite, sinon au milieu.
    public static Rectangle Placer(Rectangle ecran, Size taille, int ou)
    {
        int l = Math.Min(taille.Width, ecran.Width), h = Math.Min(taille.Height, ecran.Height);
        int x = ou == Profil.Gauche ? ecran.Left : ou == Profil.Droite ? ecran.Right - l : ecran.Left + (ecran.Width - l) / 2;
        return new Rectangle(x, ecran.Top + (ecran.Height - h) / 2, l, h);
    }
}

// L'écran principal : son nom et sa taille en vrai, d'après la fiche qu'il donne à Windows.
class Moniteur
{
    public string Nom = "";
    public double Largeur, Hauteur;         // en millimètres, 0 si on ne sait pas

    static Moniteur connu;
    static Size pour;

    public static Moniteur Principal
    {
        get
        {
            Size s = Screen.PrimaryScreen.Bounds.Size;
            if (connu == null || pour != s)
            {
                connu = new Moniteur();
                pour = s;
                try { connu.Decouvrir(s); }
                catch (Exception erreur) { Journal.Noter("Écran illisible : " + erreur.Message); }
                Journal.Noter("Écran : " + connu.Nom + ", " + Format.Ecrire(s) + ", " + connu.Largeur + " x " + connu.Hauteur + " mm");
            }
            return connu;
        }
    }

    void Decouvrir(Size pixels)
    {
        Win.AFFICHAGE carte = new Win.AFFICHAGE(), ecran = new Win.AFFICHAGE();
        carte.Taille = ecran.Taille = Marshal.SizeOf(typeof(Win.AFFICHAGE));
        for (uint i = 0; Win.EnumDisplayDevices(null, i, ref carte, 0); i++)
        {
            if ((carte.Etat & 4) == 0)              // pas l'écran principal
                continue;
            for (uint j = 0; Win.EnumDisplayDevices(carte.Nom, j, ref ecran, 1); j++)
            {
                string[] v = ecran.Numero.Split('#');       // \\?\DISPLAY#modèle#numéro#{...}
                if ((ecran.Etat & 1) == 0 || v.Length < 3)
                    continue;
                byte[] f = Registre.Machine(@"SYSTEM\CurrentControlSet\Enum\DISPLAY\" + v[1] + "\\" + v[2] + @"\Device Parameters", "EDID") as byte[];
                if (f != null && f.Length >= 128)
                    Lire(f, pixels);
                return;
            }
        }
    }

    // La fiche contient quatre blocs de 18 octets à partir du 54e : des modes d'affichage et le nom de l'écran.
    void Lire(byte[] f, Size pixels)
    {
        for (int b = 54; b <= 108; b += 18)
            if (f[b] == 0 && f[b + 1] == 0 && f[b + 3] == 0xFC)
                Nom = Encoding.ASCII.GetString(f, b + 5, 13).Split('\n')[0].Trim();
            else if ((f[b] != 0 || f[b + 1] != 0) && Largeur == 0)
            {
                Largeur = f[b + 12] | (f[b + 14] & 0xF0) << 4;
                Hauteur = f[b + 13] | (f[b + 14] & 0x0F) << 8;
            }
        if (!Plausible(pixels))
        {
            Largeur = f[21] * 10;                   // au centimètre près
            Hauteur = f[22] * 10;
        }
        if (!Plausible(pixels))
            Largeur = Hauteur = 0;
    }

    bool Plausible(Size pixels)
    {
        return Largeur > 150 && Hauteur > 90 && Math.Abs(Largeur / Hauteur / (pixels.Width / (double)pixels.Height) - 1) < 0.12;
    }

    public double Pouces { get { return Math.Sqrt(Largeur * Largeur + Hauteur * Hauteur) / 25.4; } }

    // La diagonale qu'aura une partie de l'écran, en pouces. 0 si on ne sait pas.
    public double PoucesDe(Size taille)
    {
        double l = Largeur * taille.Width / pour.Width, h = Hauteur * taille.Height / pour.Height;
        return Math.Sqrt(l * l + h * h) / 25.4;
    }

    // Au demi-pouce près.
    public static string EcrirePouces(double p)
    {
        double arrondi = Math.Abs(p - Math.Round(p)) < 0.25 ? Math.Round(p) : Math.Round(p * 2) / 2;
        return arrondi.ToString("0.#", L.Culture);
    }
}

// Donne sa taille à un jeu. Chacun range ses options à sa façon.
abstract class Tailleur
{
    // Ce que le jeu fera à son prochain lancement.
    public Size Taille;
    public bool Plein, SansBords;
    public int Ou = Profil.Libre;

    public static Tailleur Pour(App jeu)
    {
        return jeu.Est("cs2") ? new TailleurCS2() : jeu.Est("League of Legends") ? new TailleurLoL(jeu) : jeu.Est(TailleurValorant.Jeu) ? (Tailleur)new TailleurValorant() : null;
    }

    public abstract bool Lire();                    // faux si on ne trouve pas ses options
    public abstract string Empeche { get; }         // ce qu'il faut fermer d'abord, ou null
    public abstract string Question { get; }        // ce qu'il faut accepter, ou null
    public abstract void Ecrire(Profil p, Rectangle ecran, Action<string> dire);

    // S'ouvrira-t-il comme on l'a choisi ?
    public bool Pareil(Profil p, Rectangle ecran)
    {
        if (p.Plein)
            return Plein && SansBords == p.AltTab;
        return !Plein && Taille == p.Cadre(ecran).Size && (Ou == Profil.Libre || p.Ou == Profil.Libre || Ou == p.Ou);
    }
}

// CS2 : les options de lancement de Steam. Elles passent avant les réglages du jeu.
class TailleurCS2 : Tailleur
{
    static readonly string[] Seules = { "-sw", "-startwindowed", "-window", "-windowed", "-full", "-fullscreen", "-noborder" };
    static readonly string[] AvecNombre = { "-w", "-width", "-h", "-height", "-x", "-y" };

    public override string Empeche
    {
        get
        {
            return Steam.Ouverts("cs2") ? L.T("Ferme d'abord CS2.", "Close CS2 first.")
                 : Steam.Ouvert && Steam.EnJeu ? L.T("Ferme d'abord le jeu lancé avec Steam.", "Close the game running in Steam first.") : null;
        }
    }

    public override string Question
    {
        get
        {
            return !Steam.Ouvert ? null : L.T("Steam va se fermer puis se rouvrir tout seul : c'est là que se range la taille de CS2.",
                                              "Steam will close and reopen by itself: that is where the size of CS2 is stored.");
        }
    }

    public override bool Lire()
    {
        string options = Steam.Options("730");
        if (options == null)
            return false;
        Dictionary<string, int> n = new Dictionary<string, int>();
        Autres(options, n);
        Rectangle ecran = Screen.PrimaryScreen.Bounds;
        int l, h, x;
        if ((!n.TryGetValue("-w", out l) || !n.TryGetValue("-h", out h)) && !DansLeJeu(out l, out h))
        {
            Plein = n.ContainsKey("-fullscreen");       // on sait seulement ça : la taille est réglée ailleurs
            return true;
        }
        SansBords = n.ContainsKey("-noborder");
        bool enFenetre = n.ContainsKey("-sw");
        Taille = new Size(l, h);
        Plein = !enFenetre && (n.ContainsKey("-fullscreen") || pleinDansLeJeu) || l >= ecran.Width;
        Ou = !n.TryGetValue("-x", out x) ? Profil.Libre : x <= ecran.Left ? Profil.Gauche : x + l >= ecran.Right ? Profil.Droite : Profil.Centre;
        return true;
    }

    bool pleinDansLeJeu;

    // Sans option de lancement, c'est la taille choisie dans le jeu qui compte.
    bool DansLeJeu(out int l, out int h)
    {
        l = h = 0;
        string f = Path.Combine(Steam.Compte(), "730", "local", "cfg", "cs2_video.txt");
        if (!File.Exists(f))
            return false;
        Vdf v = Vdf.Lire(File.ReadAllText(f));
        foreach (Vdf e in v.Enfants)
            if (e.Valeur == null)
                v = e;
        pleinDansLeJeu = v.Trouver("setting.fullscreen") == "1";
        return int.TryParse(v.Trouver("setting.defaultres"), out l) && int.TryParse(v.Trouver("setting.defaultresheight"), out h);
    }

    // Les options qui ne concernent pas l'affichage, à garder. Les autres vont dans « affichage », sous un seul nom.
    static List<string> Autres(string options, Dictionary<string, int> affichage)
    {
        List<string> gardees = new List<string>();
        string[] mots = options.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < mots.Length; i++)
        {
            string m = mots[i].ToLowerInvariant();
            int n;
            if (Array.IndexOf(AvecNombre, m) >= 0 && i + 1 < mots.Length && int.TryParse(mots[i + 1], out n))
            {
                affichage[m == "-width" ? "-w" : m == "-height" ? "-h" : m] = n;
                i++;
            }
            else if (Array.IndexOf(Seules, m) >= 0)
                affichage[m == "-noborder" ? m : m.StartsWith("-full") ? "-fullscreen" : "-sw"] = 1;
            else
                gardees.Add(mots[i]);
        }
        return gardees;
    }

    public static string Composer(string options, Profil p, Rectangle ecran)
    {
        List<string> l = Autres(options, new Dictionary<string, int>());
        Rectangle c = p.Cadre(ecran);
        l.Add((p.Plein && !p.AltTab ? "-fullscreen" : p.Plein ? "-sw -noborder" : "-sw") + " -w " + c.Width + " -h " + c.Height
              + (p.Plein && !p.AltTab ? "" : " -x " + c.X + " -y " + c.Y));
        return string.Join(" ", l.ToArray());
    }

    public override void Ecrire(Profil p, Rectangle ecran, Action<string> dire)
    {
        Steam.EcrireOptions("730", Composer(Steam.Options("730") ?? "", p, ecran), dire);
    }
}

// LoL : game.cfg, son fichier d'options.
class TailleurLoL : Tailleur
{
    readonly string fichier;

    public TailleurLoL(App jeu) { fichier = Fichier(jeu); }

    public static string Fichier(App jeu)
    {
        try { return Path.GetFullPath(Path.Combine(Path.GetDirectoryName(jeu.Chemin), "..", "Config", "game.cfg")); }
        catch (Exception) { return ""; }
    }

    public static bool Ouvert { get { return Steam.Ouverts("League of Legends"); } }

    public override string Empeche
    {
        get
        {
            return !Steam.Ouverts("League of Legends", "LeagueClientUx") ? null
                 : L.T("Ferme d'abord League of Legends, le client aussi : il remettrait l'ancienne taille.",
                       "Close League of Legends first, including the client: it would put the old size back.");
        }
    }

    public override string Question { get { return null; } }

    public override bool Lire()
    {
        int l, h;
        string mode = LireCfg(fichier, "WindowMode");
        if (mode == null || !int.TryParse(LireCfg(fichier, "Width"), out l) || !int.TryParse(LireCfg(fichier, "Height"), out h))
            return false;
        Taille = new Size(l, h);
        Plein = mode != "1";
        SansBords = mode == "2";
        return true;
    }

    public override void Ecrire(Profil p, Rectangle ecran, Action<string> dire)
    {
        Size t = p.Cadre(ecran).Size;
        EcrireCfg(fichier, "[General]", "Width", t.Width.ToString(), "Height", t.Height.ToString(), "WindowMode", !p.Plein ? "1" : p.AltTab ? "2" : "0");
        Journal.Noter("LoL : " + Format.Ecrire(t) + ", mode " + LireCfg(fichier, "WindowMode"));
    }

    public static string LireCfg(string fichier, string cle)
    {
        if (!File.Exists(fichier))
            return null;
        string ligne = Array.Find(File.ReadAllLines(fichier), l => l.StartsWith(cle + "="));
        return ligne == null ? null : ligne.Substring(cle.Length + 1).Trim();
    }

    // Des clés et leur valeur, à la suite. Une clé absente s'ajoute au début de la section.
    public static void EcrireCfg(string fichier, string section, params string[] paires)
    {
        List<string> lignes = new List<string>(File.ReadAllLines(fichier));
        for (int i = 0; i < paires.Length; i += 2)
        {
            int n = lignes.FindIndex(l => l.StartsWith(paires[i] + "="));
            if (n >= 0)
                lignes[n] = paires[i] + "=" + paires[i + 1];
            else
                lignes.Insert(lignes.FindIndex(l => l.Trim() == section) + 1, paires[i] + "=" + paires[i + 1]);
        }
        FileAttributes a = File.GetAttributes(fichier);
        if ((a & FileAttributes.ReadOnly) != 0)         // certains protègent ce fichier : il le reste ensuite
            File.SetAttributes(fichier, a & ~FileAttributes.ReadOnly);
        File.WriteAllLines(fichier, lignes.ToArray());
        if ((a & FileAttributes.ReadOnly) != 0)
            File.SetAttributes(fichier, a);
    }
}

// Valorant : GameUserSettings.ini, là où le menu du jeu range son affichage. Il y en a un pour le PC et un par compte.
class TailleurValorant : Tailleur
{
    public const string Jeu = "VALORANT-Win64-Shipping";
    const string Section = "[/Script/ShooterGame.ShooterGameUserSettings]", Fiche = "GameUserSettings.ini", Copie = ".avant Perkut";

    // Celui du dernier compte connecté d'abord : c'est lui que le jeu suit.
    static List<string> Fichiers()
    {
        List<string> l = new List<string>();
        string dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VALORANT", "Saved", "Config");
        string compte = TailleurLoL.LireCfg(Path.Combine(dossier, "WindowsClient", "RiotLocalMachine.ini"), "LastKnownUser") ?? "";
        if (Regex.IsMatch(compte, "^[0-9A-Fa-f-]{8,}$"))
            foreach (string d in Directory.GetDirectories(dossier, compte + "-*"))
                l.Add(Path.Combine(d, "WindowsClient", Fiche));
        l.Add(Path.Combine(dossier, "WindowsClient", Fiche));
        l.RemoveAll(f => !File.Exists(f));
        return l;
    }

    public override string Empeche
    {
        get
        {
            return !Steam.Ouverts(Jeu) ? null
                 : L.T("Ferme d'abord Valorant : il remettrait l'ancienne taille. Le client Riot peut rester ouvert.", "Close Valorant first: it would put the old size back. The Riot client can stay open.");
        }
    }

    public override string Question { get { return null; } }

    public override bool Lire()
    {
        List<string> fichiers = Fichiers();
        int l, h;
        if (fichiers.Count == 0 || !int.TryParse(TailleurLoL.LireCfg(fichiers[0], "ResolutionSizeX"), out l) || !int.TryParse(TailleurLoL.LireCfg(fichiers[0], "ResolutionSizeY"), out h))
            return false;
        string mode = TailleurLoL.LireCfg(fichiers[0], "FullscreenMode") ?? TailleurLoL.LireCfg(fichiers[0], "LastConfirmedFullscreenMode");    // 0 : plein écran, 1 : sans bordures, 2 : fenêtre
        Taille = new Size(l, h);
        Plein = mode != "2";
        SansBords = mode == "1";
        return true;
    }

    public override void Ecrire(Profil p, Rectangle ecran, Action<string> dire)
    {
        Rectangle c = p.Cadre(ecran);
        string mode = !p.Plein ? "2" : p.AltTab ? "1" : "0", l = c.Width.ToString(), h = c.Height.ToString();
        foreach (string f in Fichiers())
        {
            if (!File.Exists(f + Copie))
                File.Copy(f, f + Copie);
            TailleurLoL.EcrireCfg(f, Section, "FullscreenMode", mode, "LastConfirmedFullscreenMode", mode, "ResolutionSizeX", l, "ResolutionSizeY", h,
                                  "LastUserConfirmedResolutionSizeX", l, "LastUserConfirmedResolutionSizeY", h, "WindowPosX", c.X.ToString(), "WindowPosY", c.Y.ToString());
        }
        Journal.Noter("Valorant : " + Format.Ecrire(c.Size) + ", mode " + mode);
    }
}
