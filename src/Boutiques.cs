using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using Microsoft.Win32;

// Un jeu installé, quel que soit le magasin d'où il vient.
class Jeu
{
    public string Magasin = "Steam", Numero = "", Titre, Dossier;
    public string Indice;           // le programme que le magasin lance : le jeu, ou un lanceur qui l'ouvre
    public string Programme;        // celui du jeu. Nul tant qu'on ne l'a pas cherché, vide si on ne l'a pas trouvé
    public long Octets;             // 0 si le magasin ne le dit pas
    public DateTime Lance;          // la dernière fois, ou le minimum si le magasin ne le dit pas
}

// Les jeux des autres magasins que Steam. Chacun range sa liste à sa façon ; on la lit, sans rien demander à Internet.
static class Boutiques
{
    public static List<Jeu> Tous()
    {
        List<Jeu> l = new List<Jeu>();
        Lire(l, "Riot", Riot);
        Lire(l, "Epic", Epic);
        Lire(l, "GOG", Gog);
        Lire(l, "Xbox", Xbox);
        Lire(l, "Roblox", Roblox);
        Lire(l, "Minecraft", Minecraft);
        Lire(l, "Windows", Desinstallables);
        return l;
    }

    // Un magasin illisible n'empêche pas de lire les autres.
    static void Lire(List<Jeu> tous, string magasin, Func<IEnumerable<Jeu>> lire)
    {
        try
        {
            foreach (Jeu j in lire())
                if (!string.IsNullOrEmpty(j.Titre) && !string.IsNullOrEmpty(j.Dossier) && Directory.Exists(j.Dossier))
                {
                    j.Dossier = j.Dossier.TrimEnd(Path.DirectorySeparatorChar);
                    if (tous.Exists(x => Jeux.Dans(j.Dossier, x.Dossier)))
                        continue;                   // déjà trouvé ailleurs
                    j.Titre = j.Titre.Replace('|', ' ').Replace("™", "").Replace("®", "").Trim();
                    tous.Add(j);
                }
        }
        catch (Exception erreur) { Journal.Noter("Jeux de " + magasin + " illisibles : " + erreur.Message); }
    }

    // ------------------------------------------------ Riot

    public static IEnumerable<Jeu> Riot()
    {
        string lol = Jeux.Riot("league_of_legends", @"C:\Riot Games\League of Legends"), valorant = Jeux.Riot("valorant", @"C:\Riot Games\VALORANT\live");
        yield return new Jeu { Magasin = "Riot", Titre = "League of Legends", Dossier = lol, Programme = Existe(Path.Combine(lol, "Game", "League of Legends.exe")) };
        yield return new Jeu { Magasin = "Riot", Titre = "VALORANT", Dossier = valorant, Programme = Existe(Path.Combine(valorant, "ShooterGame", "Binaries", "Win64", "VALORANT-Win64-Shipping.exe")) };
    }

    static string Existe(string chemin) { return File.Exists(chemin) ? chemin : null; }

    // ------------------------------------------------ Epic : une fiche par jeu

    static IEnumerable<Jeu> Epic()
    {
        string fiches = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "EpicGamesLauncher", "Data", "Manifests");
        foreach (string f in Directory.Exists(fiches) ? Directory.GetFiles(fiches, "*.item") : new string[0])
        {
            string t = File.ReadAllText(f), nom = Champ(t, "AppName"), principal = Champ(t, "MainGameAppName"), programme = Champ(t, "LaunchExecutable");
            if ((principal != "" && principal != nom) || programme == "" || Regex.IsMatch(t, "\"bIsIncompleteInstall\"\\s*:\\s*true"))
                continue;                           // un contenu en plus, ou une installation en cours
            Jeu j = new Jeu { Magasin = "Epic", Numero = nom, Titre = Champ(t, "DisplayName"), Dossier = Champ(t, "InstallLocation").Replace('/', Path.DirectorySeparatorChar) };
            Match taille = Regex.Match(t, "\"InstallSize\"\\s*:\\s*(\\d+)");
            if (taille.Success)
                long.TryParse(taille.Groups[1].Value, out j.Octets);
            j.Indice = Path.Combine(j.Dossier, programme.Replace('/', Path.DirectorySeparatorChar));
            yield return j;
        }
    }

    // La valeur d'un champ de texte dans une fiche JSON simple.
    static string Champ(string json, string cle)
    {
        Match m = Regex.Match(json, "\"" + cle + "\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
        return Regex.Replace(m.Groups[1].Value, @"\\(u([0-9a-fA-F]{4})|.)", x => x.Groups[2].Success ? ((char)int.Parse(x.Groups[2].Value, NumberStyles.HexNumber)).ToString() : x.Groups[1].Value);
    }

    // ------------------------------------------------ GOG : dans le registre

    static IEnumerable<Jeu> Gog()
    {
        const string cle = @"SOFTWARE\WOW6432Node\GOG.com\Games";
        foreach (string numero in SousCles(Registry.LocalMachine, cle))
        {
            string ici = cle + "\\" + numero, programme = Registre.Machine(ici, "exe") as string ?? "";
            if ((Registre.Machine(ici, "dependsOn") as string ?? "") == "")
                yield return new Jeu { Magasin = "GOG", Numero = numero, Titre = Registre.Machine(ici, "gameName") as string, Dossier = Registre.Machine(ici, "path") as string, Indice = programme };
        }
    }

    static string[] SousCles(RegistryKey racine, string cle)
    {
        using (RegistryKey k = racine.OpenSubKey(cle))
            return k == null ? new string[0] : k.GetSubKeyNames();
    }

    // ------------------------------------------------ Xbox et le Microsoft Store : un dossier par disque

    static IEnumerable<Jeu> Xbox()
    {
        foreach (DriveInfo d in DriveInfo.GetDrives())
        {
            if (d.DriveType != DriveType.Fixed || !d.IsReady)
                continue;
            foreach (string dossier in DossiersXbox(d.RootDirectory.FullName))
                foreach (string jeu in Directory.Exists(dossier) ? Directory.GetDirectories(dossier) : new string[0])
                {
                    string contenu = Path.Combine(jeu, "Content"), fiche = Path.Combine(contenu, "MicrosoftGame.config");
                    if (!File.Exists(fiche))
                        continue;
                    string titre = Path.GetFileName(jeu), programme = null;
                    try
                    {
                        XmlDocument x = new XmlDocument();
                        x.Load(fiche);
                        XmlElement visuel = x.SelectSingleNode("//*[local-name()='ShellVisuals']") as XmlElement, executable = x.SelectSingleNode("//*[local-name()='Executable']") as XmlElement;
                        string nom = visuel == null ? "" : visuel.GetAttribute("DefaultDisplayName");
                        titre = nom == "" || nom.StartsWith("ms-resource") ? titre : nom;
                        programme = executable == null ? null : Path.Combine(contenu, executable.GetAttribute("Name"));
                    }
                    catch (XmlException) { }        // le nom du dossier suffit
                    yield return new Jeu { Magasin = "Xbox", Titre = titre, Dossier = contenu, Indice = programme };
                }
        }
    }

    // « .GamingRoot » donne le dossier choisi sur ce disque : « RGBX », un nombre, puis le nom.
    static List<string> DossiersXbox(string racine)
    {
        List<string> l = new List<string> { Path.Combine(racine, "XboxGames") };
        string f = Path.Combine(racine, ".GamingRoot");
        try
        {
            byte[] b = File.Exists(f) ? File.ReadAllBytes(f) : new byte[0];
            if (b.Length > 8 && Encoding.ASCII.GetString(b, 0, 4) == "RGBX")
                foreach (string nom in Encoding.Unicode.GetString(b, 8, (b.Length - 8) / 2 * 2).Split('\0'))
                    if (nom != "" && nom.IndexOfAny(Path.GetInvalidPathChars()) < 0 && !l.Exists(x => x.Equals(Path.Combine(racine, nom), StringComparison.OrdinalIgnoreCase)))
                        l.Add(Path.Combine(racine, nom));
        }
        catch (Exception) { }                       // le dossier habituel suffit
        return l;
    }

    // ------------------------------------------------ Roblox et Minecraft

    // Roblox change de dossier à chaque mise à jour : on prend le plus récent.
    static IEnumerable<Jeu> Roblox()
    {
        string choisi = null;
        foreach (Environment.SpecialFolder d in new Environment.SpecialFolder[] { Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolder.ProgramFilesX86 })
        {
            string versions = Path.Combine(Environment.GetFolderPath(d), "Roblox", "Versions");
            foreach (string v in Directory.Exists(versions) ? Directory.GetDirectories(versions) : new string[0])
            {
                string f = Path.Combine(v, "RobloxPlayerBeta.exe");
                if (File.Exists(f) && (choisi == null || File.GetLastWriteTimeUtc(f) > File.GetLastWriteTimeUtc(choisi)))
                    choisi = f;
            }
        }
        if (choisi != null)
            yield return new Jeu { Magasin = "Roblox", Titre = "Roblox", Dossier = Path.GetDirectoryName(choisi), Programme = choisi };
    }

    // L'édition Java tourne avec le Java de son lanceur. L'édition Windows est avec les jeux Xbox.
    static IEnumerable<Jeu> Minecraft()
    {
        string roaming = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
        string local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Packages", "Microsoft.4297127D64EC6_8wekyb3d8bbwe", "LocalCache", "Local", "runtime");
        if (!Directory.Exists(Path.Combine(roaming, "versions")))
            yield break;
        string java = null;
        foreach (string runtime in new string[] { local, Path.Combine(roaming, "runtime") })
            foreach (string f in Directory.Exists(runtime) ? Directory.GetFiles(runtime, "javaw.exe", SearchOption.AllDirectories) : new string[0])
                if (java == null || File.GetLastWriteTimeUtc(f) > File.GetLastWriteTimeUtc(java))
                    java = f;
        if (java != null)
            yield return new Jeu { Magasin = "Minecraft", Titre = "Minecraft", Dossier = roaming, Programme = java };
    }

    // ------------------------------------------------ Les autres : la liste des programmes à désinstaller

    // Ceux qui font des jeux sans les ranger ailleurs, et les programmes qui n'en sont pas.
    const string Editeurs = "^(Blizzard|Activision|Electronic Arts|Ubisoft|Rockstar Games|Bethesda|Square Enix|HoYoverse|COGNOSPHERE|miHoYo|Wargaming|Gaijin|Grinding Gear|Jagex|NCSOFT|Nexon|Kakao|Plarium)";
    const string Lanceurs = "Battle\\.net|Connect|Launcher|EA app|EA Desktop|Origin|Uplay|Game Center|Social Club|HoYoPlay|Agent|Redistributable|Runtime|SDK|Benchmark";

    static IEnumerable<Jeu> Desinstallables()
    {
        foreach (RegistryKey racine in new RegistryKey[] { Registry.LocalMachine, Registry.CurrentUser })
            foreach (string cle in new string[] { @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall" })
                foreach (string nom in SousCles(racine, cle))
                {
                    string ici = cle + "\\" + nom, titre = Registre.Lire(racine, ici, "DisplayName") as string ?? "", dossier = Registre.Lire(racine, ici, "InstallLocation") as string ?? "";
                    if (dossier.Trim('"', ' ') == "" || nom.StartsWith("Steam App") || !Regex.IsMatch(Registre.Lire(racine, ici, "Publisher") as string ?? "", Editeurs, RegexOptions.IgnoreCase)
                        || Regex.IsMatch(titre, Lanceurs, RegexOptions.IgnoreCase))
                        continue;
                    object ko = Registre.Lire(racine, ici, "EstimatedSize");
                    yield return new Jeu { Magasin = "Windows", Titre = titre, Dossier = dossier.Trim('"', ' ').Replace('/', Path.DirectorySeparatorChar).TrimEnd(Path.DirectorySeparatorChar), Octets = ko is int ? (long)(uint)(int)ko * 1024 : 0 };
                }
    }
}
