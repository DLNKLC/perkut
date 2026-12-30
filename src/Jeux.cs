using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

// Les fichiers de Steam : des clés suivies d'une valeur, ou d'un bloc entre accolades.
class Vdf
{
    public string Nom, Valeur;                      // pas de valeur pour un bloc
    public readonly List<Vdf> Enfants = new List<Vdf>();
    int debut, fin;                                 // où se trouve la valeur dans le texte ; pour un bloc, juste après « { »

    public static Vdf Lire(string texte)
    {
        Vdf racine = new Vdf { Nom = "" };
        int i = 0;
        racine.Remplir(texte, ref i);
        return racine;
    }

    void Remplir(string t, ref int i)
    {
        string nom = null, mot;
        int depart;
        while ((mot = Mot(t, ref i, out depart)) != null)
        {
            bool bloc = mot == "{" && t[depart] == '{', fermeture = mot == "}" && t[depart] == '}';
            if (fermeture)
                return;
            if (nom == null)
            {
                nom = mot;
                continue;
            }
            Vdf enfant = new Vdf { Nom = nom, Valeur = bloc ? null : mot, debut = bloc ? i : depart, fin = i };
            Enfants.Add(enfant);
            nom = null;
            if (bloc)
                enfant.Remplir(t, ref i);
        }
    }

    // Le mot suivant, ou null à la fin. Entre guillemets, « \ » protège le caractère d'après.
    static string Mot(string t, ref int i, out int depart)
    {
        while (i < t.Length && (char.IsWhiteSpace(t[i]) || (t[i] == '/' && i + 1 < t.Length && t[i + 1] == '/')))
            if (t[i] == '/')
                while (i < t.Length && t[i] != '\n')
                    i++;
            else
                i++;
        depart = i;
        if (i >= t.Length)
            return null;
        if (t[i] == '{' || t[i] == '}')
            return t[i++].ToString();
        StringBuilder mot = new StringBuilder();
        if (t[i] != '"')
        {
            while (i < t.Length && !char.IsWhiteSpace(t[i]) && t[i] != '{' && t[i] != '}' && t[i] != '"')
                mot.Append(t[i++]);
            return mot.ToString();
        }
        for (i++; i < t.Length && t[i] != '"'; i++)
            mot.Append(t[i] == '\\' && i + 1 < t.Length ? t[++i] : t[i]);
        i++;
        return mot.ToString();
    }

    Vdf Enfant(string nom) { return Enfants.Find(e => e.Nom.Equals(nom, StringComparison.OrdinalIgnoreCase)); }

    // La valeur au bout d'un chemin comme « AppState/name », ou null.
    public string Trouver(string chemin)
    {
        Vdf v = this;
        foreach (string nom in chemin.Split('/'))
            if (v != null)
                v = v.Enfant(nom);
        return v == null ? null : v.Valeur;
    }

    // Le même texte, avec cette seule valeur changée ou ajoutée.
    public static string Ecrire(string texte, string chemin, string valeur)
    {
        string[] noms = chemin.Split('/');
        string citee = "\"" + valeur.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        Vdf v = Lire(texte), suivant;
        int n = 0;
        while (n < noms.Length && (suivant = v.Enfant(noms[n])) != null)
        {
            v = suivant;
            n++;
        }
        if (n == noms.Length)
            return texte.Substring(0, v.debut) + citee + texte.Substring(v.fin);
        if (n == 0 || v.Valeur != null)
            throw new InvalidDataException(L.T("Le fichier de Steam n'a pas la forme attendue.", "Steam's file is not in the expected form."));
        StringBuilder ajout = new StringBuilder();
        for (int i = n; i < noms.Length - 1; i++)
            ajout.Append("\n" + new string('\t', i) + "\"" + noms[i] + "\"\n" + new string('\t', i) + "{");
        ajout.Append("\n" + new string('\t', noms.Length - 1) + "\"" + noms[noms.Length - 1] + "\"\t\t" + citee);
        for (int i = noms.Length - 2; i >= n; i--)
            ajout.Append("\n" + new string('\t', i) + "}");
        return texte.Insert(v.debut, ajout.ToString());
    }
}

static class Steam
{
    const string Cle = @"Software\Valve\Steam";
    const string Reglages = "UserLocalConfigStore/Software/Valve/Steam/apps/";

    public static string Dossier
    {
        get
        {
            string d = Registre.Moi(Cle, "SteamPath") as string;
            return d == null ? "" : d.Replace('/', Path.DirectorySeparatorChar);
        }
    }

    public static bool Ouvert { get { return Ouverts("steam"); } }
    public static bool EnJeu { get { object n = Registre.Moi(Cle, "RunningAppID"); return n is int && (int)n != 0; } }

    public static bool Ouverts(params string[] noms)
    {
        foreach (string nom in noms)
        {
            Process[] p = Process.GetProcessesByName(nom);
            foreach (Process x in p)
                x.Dispose();
            if (p.Length > 0)
                return true;
        }
        return false;
    }

    // Wallpaper Engine est-il sur ce PC ?
    public static bool FondAnime
    {
        get
        {
            try { return Ouverts("wallpaper32", "wallpaper64") || Jeux().Exists(j => j.Numero == "431960"); }
            catch (Exception) { return false; }
        }
    }

    // Les jeux installés, dans tous les dossiers de Steam.
    public static List<Jeu> Jeux()
    {
        List<Jeu> jeux = new List<Jeu>();
        List<string> dossiers = new List<string>();
        if (Dossier == "")
            return jeux;
        dossiers.Add(Dossier);
        string liste = Path.Combine(Dossier, "steamapps", "libraryfolders.vdf");
        if (File.Exists(liste))
            foreach (Vdf v in Vdf.Lire(File.ReadAllText(liste)).Enfants)
                foreach (Vdf d in v.Enfants)
                {
                    string chemin = d.Trouver("path");
                    if (chemin != null && !dossiers.Exists(x => x.Equals(chemin, StringComparison.OrdinalIgnoreCase)))
                        dossiers.Add(chemin);
                }
        foreach (string d in dossiers)
        {
            string apps = Path.Combine(d, "steamapps");
            foreach (string f in Directory.Exists(apps) ? Directory.GetFiles(apps, "appmanifest_*.acf") : new string[0])
                try
                {
                    Vdf v = Vdf.Lire(File.ReadAllText(f));
                    Jeu j = new Jeu { Numero = v.Trouver("AppState/appid"), Titre = v.Trouver("AppState/name") };
                    long lance;
                    long.TryParse(v.Trouver("AppState/SizeOnDisk"), out j.Octets);
                    if (long.TryParse(v.Trouver("AppState/LastPlayed"), out lance) && lance > 0)
                        j.Lance = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(lance).ToLocalTime();
                    j.Dossier = Path.Combine(apps, "common", v.Trouver("AppState/installdir") ?? "");
                    if (j.Numero != null && j.Titre != null && !jeux.Exists(x => x.Numero == j.Numero))
                        jeux.Add(j);
                }
                catch (Exception erreur) { Journal.Noter(Path.GetFileName(f) + " : " + erreur.Message); }
        }
        return jeux;
    }

    // Le dossier du compte utilisé : celui qui est connecté, sinon le dernier qui a servi.
    public static string Compte()
    {
        string dossiers = Path.Combine(Dossier, "userdata"), choisi = null;
        object actif = Registre.Moi(Cle + "\\ActiveProcess", "ActiveUser");
        DateTime dernier = DateTime.MinValue;
        foreach (string d in Dossier != "" && Directory.Exists(dossiers) ? Directory.GetDirectories(dossiers) : new string[0])
        {
            string f = Fichier(d);
            if (!File.Exists(f))
                continue;
            if (actif is int && ((uint)(int)actif).ToString() == Path.GetFileName(d))
                return d;
            if (File.GetLastWriteTimeUtc(f) > dernier)
            {
                dernier = File.GetLastWriteTimeUtc(f);
                choisi = d;
            }
        }
        return choisi;
    }

    static string Fichier(string compte) { return Path.Combine(compte, "config", "localconfig.vdf"); }

    // Les options de lancement d'un jeu, ou null si on ne les trouve pas.
    public static string Options(string numero)
    {
        string compte = Compte();
        return compte == null ? null : Vdf.Lire(File.ReadAllText(Fichier(compte))).Trouver(Reglages + numero + "/LaunchOptions") ?? "";
    }

    // Steam garde ses réglages en mémoire et les réécrit en se fermant : il doit être fermé pendant le changement.
    public static void EcrireOptions(string numero, string options, Action<string> dire)
    {
        string compte = Compte(), programme = Path.Combine(Dossier, "steam.exe");
        if (compte == null)
            throw new InvalidOperationException(L.T("Aucun compte Steam trouvé sur ce PC.", "No Steam account found on this PC."));
        bool ouvert = Ouvert;
        if (ouvert)
        {
            dire(L.T("Fermeture de Steam...", "Closing Steam..."));
            using (Process.Start(programme, "-shutdown")) { }
            for (int i = 0; i < 80 && Ouvert; i++)
                Thread.Sleep(500);
            if (Ouvert)
                throw new InvalidOperationException(L.T("Steam ne s'est pas fermé. Ferme-le, puis réessaie.", "Steam did not close. Close it, then try again."));
            Thread.Sleep(1000);
        }
        try
        {
            string fichier = Fichier(compte), chemin = Reglages + numero + "/LaunchOptions", texte = File.ReadAllText(fichier);
            string nouveau = Vdf.Ecrire(texte, chemin, options);
            if (Vdf.Lire(nouveau).Trouver(chemin) != options)
                throw new InvalidDataException(L.T("Le fichier de Steam n'a pas la forme attendue.", "Steam's file is not in the expected form."));
            File.WriteAllText(fichier + ".nouveau", nouveau, new UTF8Encoding(false));
            File.Replace(fichier + ".nouveau", fichier, fichier + ".avant " + Produit.Nom);
            Journal.Noter("Steam, options de " + numero + " : " + options);
        }
        finally
        {
            if (ouvert)
            {
                dire(L.T("Steam se rouvre...", "Steam is reopening..."));
                using (Process.Start(new ProcessStartInfo(programme) { UseShellExecute = false, WorkingDirectory = Dossier })) { }
            }
        }
    }
}

static class Jeux
{
    // Ce qui n'est pas le jeu lui-même : installeurs, lanceurs, protections, rapports de plantage.
    static readonly Regex Autres = new Regex("unins|setup|install|redist|crash|report|launch|helper|updat|patch|config|setting|server|cheat|battleye|eac|cef|web|touchup|cleanup|activation|bench|editor|tool|dotnet|directx|prereq|7z|ffmpeg|protected|overlay|diagnos|service",
                                                  RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    static readonly Regex DossiersInutiles = new Regex(@"^_|redist|__installer|directx|dotnet|support|\.git|easyanticheat|battleye|crashreport|_data$|mods?$|dlc|movies|localization", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    // Des outils que Steam range avec les jeux.
    static readonly string[] PasDesJeux = { "228980", "431960", "250820" };     // composants communs, Wallpaper Engine, SteamVR

    static readonly object verrou = new object();
    static List<Jeu> tous;
    static DateTime lus;

    // Les jeux installés, de tous les magasins. Relus au plus une fois par minute.
    public static List<Jeu> Tous()
    {
        lock (verrou)
        {
            if (tous != null && DateTime.UtcNow - lus < TimeSpan.FromMinutes(1))
                return new List<Jeu>(tous);
            List<Jeu> l = new List<Jeu>();
            try { l = Steam.Jeux().FindAll(j => Array.IndexOf(PasDesJeux, j.Numero) < 0 && Directory.Exists(j.Dossier) && !Regex.IsMatch(j.Titre, "Soundtrack|Dedicated Server|Steam Linux|^Proton", RegexOptions.IgnoreCase)); }
            catch (Exception erreur) { Journal.Noter("Jeux Steam illisibles : " + erreur.Message); }
            foreach (Jeu j in Boutiques.Tous())
                if (!l.Exists(x => Dans(j.Dossier, x.Dossier)))
                    l.Add(j);
            foreach (Jeu j in l)                    // les programmes déjà trouvés restent connus
            {
                Jeu avant = tous == null ? null : tous.Find(x => x.Dossier.Equals(j.Dossier, StringComparison.OrdinalIgnoreCase));
                j.Programme = j.Programme ?? (avant == null ? null : avant.Programme);
            }
            lus = DateTime.UtcNow;
            tous = l;
            return new List<Jeu>(l);
        }
    }

    // Le programme d'un jeu : son nom sert à le reconnaître quand il s'ouvre. Vide si on ne le trouve pas.
    public static string Programme(Jeu j)
    {
        if (j.Programme == null)
            j.Programme = j.Numero == "730" && j.Magasin == "Steam" ? Path.Combine(j.Dossier, "game", "bin", "win64", "cs2.exe") : Chercher(j.Dossier, j.Titre, j.Indice);
        return j.Programme;
    }

    public static App EnApp(Jeu j)
    {
        string programme = Programme(j);
        return new App(programme == "" ? j.Titre : Path.GetFileNameWithoutExtension(programme), j.Titre, programme) { Dossier = j.Dossier };
    }

    public static bool EstUnOutil(string programme) { return Autres.IsMatch(programme); }

    // Ce fichier ou ce dossier est-il dans celui-là, ou est-ce le même ?
    public static bool Dans(string chemin, string dossier)
    {
        return dossier != "" && (chemin + Path.DirectorySeparatorChar).StartsWith(dossier + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }

    // Beaucoup de jeux s'ouvrent par un petit programme qui lance le vrai : on cherche le vrai dans leur dossier.
    static string Chercher(string dossier, string titre, string indice)
    {
        List<string> trouves = new List<string>();
        Queue<KeyValuePair<string, int>> aVoir = new Queue<KeyValuePair<string, int>>();
        Stopwatch montre = Stopwatch.StartNew();
        aVoir.Enqueue(new KeyValuePair<string, int>(dossier, 0));
        while (aVoir.Count > 0 && montre.ElapsedMilliseconds < 1500)
        {
            KeyValuePair<string, int> d = aVoir.Dequeue();
            try
            {
                trouves.AddRange(Directory.GetFiles(d.Key, "*.exe"));
                foreach (string sous in d.Value < 5 ? Directory.GetDirectories(d.Key) : new string[0])
                    if (!DossiersInutiles.IsMatch(Path.GetFileName(sous)))
                        aVoir.Enqueue(new KeyValuePair<string, int>(sous, d.Value + 1));
            }
            catch (UnauthorizedAccessException) { }
            catch (IOException) { }
        }
        string vrai = trouves.Find(f => Regex.IsMatch(f, @"-(Win64|WinGDK)-Shipping\.exe$", RegexOptions.IgnoreCase));        // les jeux faits avec Unreal
        if (vrai != null)
            return vrai;
        if (!string.IsNullOrEmpty(indice) && File.Exists(indice) && !EstUnOutil(Path.GetFileNameWithoutExtension(indice)))
            return indice;
        trouves.RemoveAll(f => EstUnOutil(Path.GetFileNameWithoutExtension(f)));
        vrai = trouves.Find(f => Directory.Exists(f.Substring(0, f.Length - 4) + "_Data"));         // avec Unity
        if (vrai != null)
            return vrai;
        List<KeyValuePair<long, string>> tailles = trouves.ConvertAll(f => new KeyValuePair<long, string>(new FileInfo(f).Length, f));
        tailles.Sort((a, b) => b.Key.CompareTo(a.Key));
        string cherche = Lettres(titre);
        int i = tailles.FindIndex(f => { string n = Lettres(Path.GetFileNameWithoutExtension(f.Value)); return n.Length > 2 && (cherche.Contains(n) || n.Contains(cherche)); });
        return tailles.Count == 0 ? "" : tailles[Math.Max(0, i)].Value;         // celui qui porte son nom, sinon le plus gros
    }

    static string Lettres(string texte) { return Regex.Replace(texte.ToLowerInvariant(), "[^a-z0-9]", ""); }

    // Au premier lancement : ceux que Perkut connaît bien, puis ceux de Steam ouverts ces deux derniers mois.
    // Six au plus, pour garder une liste courte : les autres s'ajoutent d'un clic.
    public static List<App> Premiers()
    {
        List<Jeu> l = Tous(), choisis = new List<Jeu>();
        foreach (string connu in new string[] { "Counter-Strike 2", "League of Legends", "VALORANT" })
            choisis.AddRange(l.FindAll(j => j.Titre == connu && File.Exists(Programme(j))));
        l.RemoveAll(j => choisis.Contains(j) || j.Lance < DateTime.Now.AddDays(-60));
        l.Sort((a, b) => b.Lance.CompareTo(a.Lance));
        foreach (Jeu j in l)
            if (choisis.Count < 6 && Programme(j) != "")
                choisis.Add(j);
        return choisis.ConvertAll(j => EnApp(j));
    }

    // Tous ceux qu'on trouve, avec ceux de la liste : pour savoir sur quel disque ils sont.
    public static List<App> Presents(List<Profil> profils)
    {
        List<App> l = new List<App>();
        foreach (Profil p in profils)
            if (File.Exists(p.Chemin))
                l.Add(p);
        foreach (Jeu j in Tous())
            if ((j.Octets == 0 || j.Octets > 1L << 30) && !l.Exists(a => a.Titre == j.Titre || Dans(a.Chemin, j.Dossier)))
                l.Add(new App(j.Titre, j.Titre, j.Dossier));
        return l;
    }

    // Là où Riot a installé un jeu.
    public static string Riot(string produit, string habituel)
    {
        try
        {
            string donnees = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string fiche = Path.Combine(donnees, "Riot Games", "Metadata", produit + ".live", produit + ".live.product_settings.yaml");
            foreach (string ligne in File.Exists(fiche) ? File.ReadAllLines(fiche) : new string[0])
                if (ligne.StartsWith("product_install_full_path:"))
                    return ligne.Substring(26).Trim().Trim('"').Replace('/', Path.DirectorySeparatorChar);
        }
        catch (Exception erreur) { Journal.Noter("Dossier de Riot illisible : " + erreur.Message); }
        return habituel;
    }
}
