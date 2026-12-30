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

// Un programme que Windows lance au démarrage.
class Lancement
{
    public string Cle;          // l'endroit et le nom, pour le reconnaître
    public string Nom, Titre, Chemin = "";
    public string Etat;         // la clé où Windows note s'il est désactivé
    public bool PourTous;       // pour tous les comptes : il faut l'accord de l'administrateur
    public bool Store, Actif = true;

    // Lancé plus tard, quand on en a besoin, il marche aussi bien.
    public bool PeutAttendre
    {
        get
        {
            string n = (Nom + " " + Titre).ToLowerInvariant();
            return Array.Exists(Demarrage.PeuventAttendre, x => n.Contains(x));
        }
    }
}

static class Demarrage
{
    const string Version = @"Software\Microsoft\Windows\CurrentVersion\";
    const string DuStore = @"Software\Classes\Local Settings\" + Version + @"AppModel\SystemAppData";
    public const string Approuves = Version + @"Explorer\StartupApproved\";

    public static readonly string[] PeuventAttendre = { "steam", "epicgames", "epic games", "eadm", "ea desktop", "ubisoft", "gog galaxy", "galaxyclient", "battle.net",
        "riot client", "riotclient", "spotify", "teams", "skype", "zoom", "ccleaner", "adobe", "acrobat", "download assistant", "edgeautolaunch", "microsoft edge", "opera", "brave",
        "chromeautolaunch", "itunes", "quicktime", "utorrent", "bittorrent", "whatsapp", "telegram", "slack", "cortana", "phone link", "yourphone", "copilot", "java update", "update" };

    // Tous, comme dans le Gestionnaire des tâches.
    public static List<Lancement> Tous()
    {
        List<Lancement> l = new List<Lancement>();
        Cles(l, false, Version + "Run", "Run");
        Cles(l, true, Version + "Run", "Run");
        Cles(l, true, @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32");
        Dossier(l, false, Environment.SpecialFolder.Startup);
        Dossier(l, true, Environment.SpecialFolder.CommonStartup);
        foreach (Lancement x in l)
        {
            byte[] etat = Registre.Lire(x.PourTous ? Registry.LocalMachine : Registry.CurrentUser, Approuves + x.Etat, x.Nom) as byte[];
            x.Actif = etat == null || etat.Length == 0 || (etat[0] & 1) == 0;       // impair : désactivé
        }
        DuMagasin(l);
        l.Sort((a, b) => a.Actif != b.Actif ? a.Actif ? -1 : 1 : string.Compare(a.Titre, b.Titre, StringComparison.CurrentCultureIgnoreCase));
        return l;
    }

    // Les applis du Store ont leur propre rangement.
    static void DuMagasin(List<Lancement> l)
    {
        using (RegistryKey racine = Registry.CurrentUser.OpenSubKey(DuStore))
            foreach (string paquet in racine == null ? new string[0] : racine.GetSubKeyNames())
                try
                {
                    using (RegistryKey p = racine.OpenSubKey(paquet))
                        foreach (string tache in p.GetSubKeyNames())
                            using (RegistryKey t = p.OpenSubKey(tache))
                            {
                                object etat = t.GetValue("State");
                                if (etat is int && (int)etat <= 2)          // 2 : activée, 0 ou 1 : désactivée
                                    l.Add(new Lancement { Actif = (int)etat == 2, Cle = "store " + paquet + "\\" + tache, Nom = tache, Store = true,
                                                          Etat = DuStore + "\\" + paquet + "\\" + tache, Titre = Court(paquet) });
                            }
                }
                catch (Exception) { }           // clé protégée
    }

    // « SpotifyAB.SpotifyMusic_zpdnekdrzrea0 » devient « SpotifyMusic ».
    static string Court(string paquet)
    {
        string nom = paquet.Split('_')[0];
        return nom.Substring(nom.LastIndexOf('.') + 1);
    }

    static void Cles(List<Lancement> l, bool pourTous, string cle, string etat)
    {
        using (RegistryKey k = (pourTous ? Registry.LocalMachine : Registry.CurrentUser).OpenSubKey(cle))
            if (k != null)
                foreach (string nom in k.GetValueNames())
                    if (nom != "" && nom != Produit.Nom && nom != "SecurityHealth" && nom.IndexOf("Vanguard", StringComparison.OrdinalIgnoreCase) < 0)     // les jeux de Riot en ont besoin
                        l.Add(new Lancement { Chemin = Programme(k.GetValue(nom) as string), Cle = (pourTous ? "tous " : "moi ") + etat + "\\" + nom, Nom = nom, PourTous = pourTous,
                                              Etat = etat, Titre = Titre(nom, k.GetValue(nom) as string) });
    }

    static void Dossier(List<Lancement> l, bool pourTous, Environment.SpecialFolder ou)
    {
        string dossier = Environment.GetFolderPath(ou);
        if (dossier != "" && Directory.Exists(dossier))
            foreach (string f in Directory.GetFiles(dossier))
                if (!Path.GetFileName(f).Equals("desktop.ini", StringComparison.OrdinalIgnoreCase))
                    l.Add(new Lancement { Cle = (pourTous ? "tous " : "moi ") + "dossier\\" + Path.GetFileName(f), Nom = Path.GetFileName(f), PourTous = pourTous,
                                          Etat = "StartupFolder", Chemin = f, Titre = Path.GetFileNameWithoutExtension(f) });
    }

    // Le programme d'une ligne de commande, ou rien.
    static string Programme(string commande)
    {
        if (string.IsNullOrEmpty(commande))
            return "";
        commande = Environment.ExpandEnvironmentVariables(commande).Trim();
        int fin = commande.StartsWith("\"") ? commande.IndexOf('"', 1) : commande.IndexOf(".exe", StringComparison.OrdinalIgnoreCase) + 4;
        string chemin = fin < 4 ? "" : commande.Substring(0, fin).Trim('"');
        return chemin.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !File.Exists(chemin) ? "" : chemin;
    }

    // Son vrai nom, sauf s'il passe par un lanceur.
    static string Titre(string nom, string commande)
    {
        string chemin = Programme(commande);
        if (nom.StartsWith("com.squirrel."))        // « com.squirrel.Teams.Teams » : l'installeur de beaucoup d'apps
            nom = nom.Substring(nom.LastIndexOf('.') + 1);
        return chemin == "" || Array.IndexOf(new string[] { "update", "rundll32", "cmd", "powershell", "wscript", "explorer" },
                                             Path.GetFileNameWithoutExtension(chemin).ToLowerInvariant()) >= 0 ? nom : Fenetres.Titre(chemin);
    }
}
