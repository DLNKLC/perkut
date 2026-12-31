using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;

// Les mises à jour : celles publiées sur GitHub, ou celles déposées dans un dossier sur un PC d'essai.
static class Maj
{
    public static string Dossier = "";          // le dossier surveillé, vide sur les autres PC
    static volatile string adresse;             // où prendre l'installeur : un chemin ou une adresse
    static volatile string version;             // celle qui est prête
    static volatile string empreinte;           // celle du fichier publié, que GitHub calcule. Vide s'il ne la donne pas
    static DateTime vu, prochaine;              // la date du dernier installeur examiné ; la prochaine question à GitHub
    static volatile bool enCours, muet, demandee;       // GitHub n'a pas répondu ; quelqu'un a cliqué pour savoir
    static volatile string derniere = "";       // la dernière erreur notée
    static DateTime lancee;

    public static bool Prete { get { return adresse != null; } }
    public static string Version { get { return version; } }

    public static string Etat
    {
        get
        {
            return lancee == DateTime.MinValue ? L.T("Mettre à jour", "Update")
                 : DateTime.UtcNow - lancee < TimeSpan.FromSeconds(60) ? L.T("Mise à jour en cours...", "Updating...") : L.T("Échec, réessayer", "Failed, try again");
        }
    }

    // Le bouton de la page des réglages.
    public static string Recherche
    {
        get
        {
            return !demandee ? L.T("Chercher une mise à jour", "Check for updates") : enCours ? L.T("Je cherche...", "Checking...")
                 : Prete ? L.F("La version {0} est prête", "Version {0} is ready", version) : muet ? L.T("GitHub ne répond pas", "GitHub is not answering") : L.T("Perkut est à jour", "Perkut is up to date");
        }
    }

    public static void Chercher()
    {
        demandee = true;
        prochaine = DateTime.MinValue;
        Verifier();
    }

    static bool PlusRecente(string autre)
    {
        Version a, b;
        return System.Version.TryParse(Regex.Replace(autre ?? "", @"[^\d.]", ""), out a) && System.Version.TryParse(Produit.Version, out b)
               && (a.Major != b.Major ? a.Major > b.Major : a.Minor > b.Minor);
    }

    // Une fois par seconde. Ne regarde GitHub qu'une fois par jour.
    public static void Verifier()
    {
        try
        {
            string fichier = Dossier == "" ? "" : Path.Combine(Dossier, Produit.Installeur);
            if (fichier != "" && File.Exists(fichier) && File.GetLastWriteTimeUtc(fichier) != vu)
            {
                vu = File.GetLastWriteTimeUtc(fichier);
                FileVersionInfo v = FileVersionInfo.GetVersionInfo(fichier);
                if (PlusRecente(v.FileMajorPart + "." + v.FileMinorPart))
                    Annoncer(v.FileMajorPart + "." + v.FileMinorPart, fichier, "");
            }
        }
        catch (IOException) { }                 // en train d'être copié
        if (Produit.Depot == "" || enCours || DateTime.UtcNow < prochaine)
            return;
        enCours = true;
        prochaine = DateTime.UtcNow.AddDays(1);
        Fond.Faire(delegate
        {
            try
            {
                using (WebClient web = new WebClient())
                {
                    web.Headers.Add("User-Agent", Produit.Nom + "/" + Produit.Version);
                    string fiche = web.DownloadString("https://api.github.com/repos/" + Produit.Depot + "/releases/latest");
                    Match numero = Regex.Match(fiche, "\"tag_name\"\\s*:\\s*\"([^\"]+)\""), lien = Regex.Match(fiche, "\"browser_download_url\"\\s*:\\s*\"(https://github\\.com/[^\"]+/" + Regex.Escape(Produit.Installeur) + ")\"");
                    if (numero.Success && lien.Success && PlusRecente(numero.Groups[1].Value))
                        Annoncer(numero.Groups[1].Value.TrimStart('v'), lien.Groups[1].Value, Empreinte(fiche, lien.Index));
                }
                muet = false;
                derniere = "";
            }
            catch (Exception erreur)            // pas de réseau, le plus souvent : on redemande plus tôt
            {
                muet = Dossier == "";
                prochaine = DateTime.UtcNow.AddHours(2);
                if (derniere != erreur.Message)
                    Journal.Noter("Mises à jour en ligne : " + erreur.Message);
                derniere = erreur.Message;
            }
            enCours = false;
        });
    }

    // Dans la fiche, l'empreinte d'un fichier est écrite juste avant son lien.
    static string Empreinte(string fiche, int lien)
    {
        int avant = lien == 0 ? -1 : fiche.LastIndexOf("\"browser_download_url\"", lien - 1, StringComparison.Ordinal);
        MatchCollection e = Regex.Matches(fiche.Substring(avant + 1, lien - avant - 1), "\"digest\"\\s*:\\s*\"sha256:([0-9a-f]{64})\"");
        return e.Count == 0 ? "" : e[e.Count - 1].Groups[1].Value;
    }

    static bool Conforme(string fichier, string attendue)
    {
        using (SHA256 calcul = SHA256.Create())
        using (Stream s = File.OpenRead(fichier))
            return attendue == "" || BitConverter.ToString(calcul.ComputeHash(s)).Replace("-", "").Equals(attendue, StringComparison.OrdinalIgnoreCase);
    }

    static void Annoncer(string numero, string ou, string attendue)
    {
        version = numero;
        empreinte = attendue;
        adresse = ou;
        Journal.Noter("Mise à jour prête : " + numero);
    }

    // L'installeur ferme l'app, la remplace et la rouvre. S'il échoue, rien ne change.
    public static void Installer()
    {
        lancee = DateTime.UtcNow;
        Journal.Noter("Mise à jour lancée : " + version);
        string ou = adresse, copie = Path.Combine(Path.GetTempPath(), Produit.Installeur);
        Fond.Faire(delegate
        {
            try
            {
                if (ou.StartsWith("https://"))
                    using (WebClient web = new WebClient())
                        web.DownloadFile(ou, copie);
                else
                    File.Copy(ou, copie, true);
                if (!Conforme(copie, empreinte))
                {
                    File.Delete(copie);
                    throw new InvalidDataException("le fichier reçu n'est pas celui qui a été publié");
                }
                using (Process.Start(new ProcessStartInfo(copie, "/S") { UseShellExecute = false })) { }
            }
            catch (Exception erreur)
            {
                lancee = DateTime.UtcNow.AddMinutes(-2);
                prochaine = DateTime.MinValue;          // la page a pu changer entre-temps : on la relit avant l'essai suivant
                Journal.Noter("Mise à jour impossible : " + erreur.Message);
            }
        });
    }
}
