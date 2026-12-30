using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

// Les réglages de Windows que Perkut lit, un par classe.

static class Affichage
{
    public static bool Windows11 { get { int n; return int.TryParse(Registre.Machine(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber") as string, out n) && n >= 22621; } }

    // La fréquence de l'écran principal, et la plus haute qu'il accepte à cette résolution.
    public static bool Frequences(out int actuelle, out int maximum)
    {
        Win.MODE m = Vide(), x = Vide();
        actuelle = maximum = 0;
        if (!Win.EnumDisplaySettings(null, -1, ref m))
            return false;
        actuelle = maximum = (int)m.Frequence;
        for (int i = 0; Win.EnumDisplaySettings(null, i, ref x); i++)
            if (x.Largeur == m.Largeur && x.Hauteur == m.Hauteur && x.Couleurs == m.Couleurs && (x.Options & 2) == 0)
                maximum = Math.Max(maximum, (int)x.Frequence);
        return actuelle > 1;
    }

    // Une mise à jour attend un redémarrage.
    public static bool RedemarrageAttendu
    {
        get
        {
            foreach (string cle in new string[] { @"WindowsUpdate\Auto Update\RebootRequired", @"Component Based Servicing\RebootPending" })
                try
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\" + cle))
                        if (k != null)
                            return true;
                }
                catch (System.Security.SecurityException) { return true; }          // elle existe, mais Windows la garde pour lui
            return false;
        }
    }

    static Win.MODE Vide()
    {
        Win.MODE m = new Win.MODE();
        m.Taille = (ushort)Marshal.SizeOf(typeof(Win.MODE));
        return m;
    }

    // « SwapEffectUpgradeEnable=1;VRROptimizeEnable=0; » : une liste de réglages graphiques.
    public static bool Option(string liste) { return ((liste ?? "") + ";").Contains("SwapEffectUpgradeEnable=1;"); }
}

// La barre des tâches : se masque-t-elle toute seule, et sans clignoter ?
static class Barre
{
    const string Cle = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

    static Win.BARRE Fiche()
    {
        Win.BARRE b = new Win.BARRE();
        b.Taille = Marshal.SizeOf(typeof(Win.BARRE));
        return b;
    }

    public static bool Masquee { get { Win.BARRE b = Fiche(); return (Win.SHAppBarMessage(4, ref b).ToInt64() & 1) != 0; } }

    public static string Lire()
    {
        return (Masquee ? "oui" : "non") + ", " + (Registre.Egal(Registre.Moi(Cle, "TaskbarFlashing"), 0) ? "oui" : "non");
    }

    // Pas pendant que CS2 est ouvert : sa fenêtre se décalerait.
    public static string Regler(bool masquee, bool clignote)
    {
        if (Steam.Ouverts("cs2"))
            return L.T("Ferme d'abord CS2 : sa fenêtre se décalerait.", "Close CS2 first: its window would shift.");
        Win.BARRE b = Fiche();
        b.Fenetre = Win.FindWindow("Shell_TrayWnd", null);
        b.Option = new IntPtr(masquee ? 1 : 0);
        Win.SHAppBarMessage(10, ref b);
        Registre.Ecrire(Cle, "TaskbarFlashing", clignote ? 1 : 0);
        IntPtr inutile;
        Win.SendMessageTimeout(new IntPtr(0xFFFF), 0x1A, IntPtr.Zero, "TraySettings", 2, 1000, out inutile);
        return null;
    }
}

static class Energie
{
    const string Cle = @"SYSTEM\CurrentControlSet\Control\Power\User\PowerSchemes";

    // « performances », ou le mode suivi des numéros que Windows lui donne, pour pouvoir le remettre.
    public static string Lire()
    {
        string mode = Registre.Machine(Cle, "ActivePowerScheme") as string, plus = Registre.Machine(Cle, "ActiveOverlayAcPowerScheme") as string ?? "";
        if (mode == null)
            return null;
        mode = mode.ToLowerInvariant();
        plus = plus.ToLowerInvariant();
        return mode.StartsWith("8c5e7fda") || mode.StartsWith("e9a42b02") || plus.StartsWith("ded574b5") ? "performances"
             : (mode.StartsWith("a1841308") || plus.StartsWith("961cc777") ? "économie " : "équilibré ") + mode + "/" + plus;
    }

    // La limite du processeur sur secteur, en %. -1 si on ne sait pas. Rien d'écrit : 100.
    public static int Maximum()
    {
        string mode = Registre.Machine(Cle, "ActivePowerScheme") as string;
        if (mode == null)
            return -1;
        object n = Registre.Machine(Cle + "\\" + mode + @"\54533251-82be-4824-96c1-47b60b740d00\bc5038f7-23e0-4960-96da-33abaf5935ec", "ACSettingIndex");
        return n is int && (int)n > 0 && (int)n <= 100 ? (int)n : 100;
    }
}

// Les cartes graphiques, et la date de leur pilote.
static class CarteGraphique
{
    // Celle qui affiche l'écran principal.
    public static string Principale()
    {
        Win.AFFICHAGE carte = new Win.AFFICHAGE();
        carte.Taille = Marshal.SizeOf(typeof(Win.AFFICHAGE));
        for (uint i = 0; Win.EnumDisplayDevices(null, i, ref carte, 0); i++)
            if ((carte.Etat & 4) != 0)
                return carte.Description;
        return "";
    }

    // Celle qui compte pour jouer : la vraie carte s'il y en a une, sinon la puce du processeur.
    public static string Meilleure()
    {
        try
        {
            CarteVideo c = Materiel.Cartes().Find(x => x.Dediee);
            return c == null ? Principale() : c.Nom;
        }
        catch (Exception) { return Principale(); }
    }

    // La fiche du pilote d'une carte, dans le registre.
    static string Fiche(string nom)
    {
        for (int i = 0; i < 20 && nom != ""; i++)
        {
            string cle = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}\" + i.ToString("0000");
            if (Registre.Machine(cle, "DriverDesc") as string == nom)
                return cle;
        }
        return null;
    }

    public static DateTime? DateDuPilote(string nom)
    {
        DateTime date;
        string cle = Fiche(nom);
        return cle != null && DateTime.TryParseExact(Registre.Machine(cle, "DriverDate") as string, "M-d-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out date) ? date : (DateTime?)null;
    }

    // Le pilote que Windows met en attendant le vrai. Son nom change avec la langue de Windows, pas son fichier.
    public static bool DeSecours(string nom)
    {
        string cle = Fiche(nom);
        return nom.Contains("Basic") || (cle != null && "display.inf".Equals(Registre.Machine(cle, "InfPath") as string, StringComparison.OrdinalIgnoreCase));
    }

    public static string Page
    {
        get
        {
            string nom = Meilleure();
            return nom.Contains("NVIDIA") ? "https://www.nvidia.com/drivers" : nom.Contains("AMD") || nom.Contains("Radeon") ? "https://www.amd.com/support"
                 : "https://www.intel.com/content/www/us/en/support/detect.html";
        }
    }
}

// Cinq appuis sur Maj : le raccourci des touches rémanentes.
static class Clavier
{
    static Win.REMANENTES Fiche() { return new Win.REMANENTES { Taille = Marshal.SizeOf(typeof(Win.REMANENTES)) }; }

    // 1 : quelqu'un s'en sert. 4 : le raccourci est actif. -1 si Windows ne répond pas.
    public static int Remanentes()
    {
        Win.REMANENTES r = Fiche();
        return Win.SystemParametersInfo(0x3A, (uint)r.Taille, ref r, 0) ? r.Options : -1;
    }
}

// Les conseils et les publicités de Windows. Ils sont actifs tant que rien n'est écrit.
static partial class Suggestions
{
    const string Version = @"Software\Microsoft\Windows\CurrentVersion\";

    // L'endroit, le nom, et ce que c'est.
    static readonly string[,] Table =
    {
        { "ContentDeliveryManager", "SubscribedContent-310093Enabled", "page de bienvenue", "welcome page" },
        { "ContentDeliveryManager", "SubscribedContent-338389Enabled", "conseils", "tips" },
        { "ContentDeliveryManager", "SubscribedContent-338393Enabled", "contenu suggéré dans Paramètres", "suggested content in Settings" },
        { "ContentDeliveryManager", "SubscribedContent-353694Enabled", "contenu suggéré dans Paramètres", "suggested content in Settings" },
        { "ContentDeliveryManager", "SubscribedContent-353696Enabled", "contenu suggéré dans Paramètres", "suggested content in Settings" },
        { "SystemSettings\\AccountNotifications", "EnableAccountNotifications", "messages dans Paramètres", "messages in Settings" },
        { "UserProfileEngagement", "ScoobeSystemSettingEnabled", "écran de configuration", "setup screen" },
        { "AdvertisingInfo", "Enabled", "publicité ciblée", "targeted ads" }
    };

    public static List<string> Actives()
    {
        List<string> l = new List<string>();
        for (int i = 0; i < Table.GetLength(0); i++)
        {
            string nom = L.T(Table[i, 2], Table[i, 3]);
            if (!Registre.Egal(Registre.Moi(Version + Table[i, 0], Table[i, 1]), 0) && !l.Contains(nom))
                l.Add(nom);
        }
        return l;
    }
}
