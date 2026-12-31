using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

static class Produit
{
    public const string Nom = "Perkut";
    public const string Version = "1.8";
    public const string Edition = "Lite", Installeur = "Perkut-Setup.exe";
    public static readonly bool Beta = false;

    // « pseudo/depot » sur GitHub, écrit dans depot.txt au moment de fabriquer le programme.
    // Vide : l'app ne cherche pas de mise à jour en ligne.
    public static readonly string Depot = Ressource("depot.txt").Trim();

    static string Ressource(string nom)
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(nom))
            return s == null ? "" : new StreamReader(s).ReadToEnd();
    }

    // Les réglages et le journal. À côté du programme si un fichier « portable.txt » s'y trouve.
    public static readonly string Dossier = File.Exists(ACote("portable.txt")) ? AppDomain.CurrentDomain.BaseDirectory
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Nom);

    public static string ACote(string fichier) { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fichier); }
    public static string Fichier(string nom) { return Path.Combine(Dossier, nom); }
}

// journal.txt : ce qui s'est passé depuis le lancement.
static class Journal
{
    static readonly object verrou = new object();
    static string dernier;

    public static void Noter(string texte)
    {
        lock (verrou)
        {
            if (texte == dernier)
                return;
            string ligne = DateTime.Now.ToString("dd/MM HH:mm:ss") + "  " + texte + Environment.NewLine;
            Ecrire(Produit.Fichier("journal.txt"), ligne);
            if (Maj.Dossier != "")          // PC d'essai : le journal se lit aussi là d'où viennent les mises à jour
                Ecrire(Path.Combine(Maj.Dossier, "journal.txt"), ligne);
            dernier = texte;
        }
    }

    static void Ecrire(string fichier, string ligne)
    {
        try
        {
            if (dernier == null && File.Exists(fichier))        // au lancement, on garde la fin du journal d'avant
            {
                List<string> avant = new List<string>(File.ReadAllLines(fichier));
                avant.RemoveRange(0, Math.Max(0, avant.Count - 300));
                avant.Add("");
                File.WriteAllText(fichier, string.Join(Environment.NewLine, avant.ToArray()) + Environment.NewLine + ligne, Encoding.UTF8);
            }
            else
                File.AppendAllText(fichier, ligne, Encoding.UTF8);
        }
        catch (Exception) { }
    }
}

// Un travail fait à part, pour ne pas figer la fenêtre. S'il échoue, le programme continue.
static class Fond
{
    public static void Faire(MethodInvoker travail)
    {
        ThreadPool.QueueUserWorkItem(delegate
        {
            try { travail(); }
            catch (Exception erreur) { Journal.Noter("Erreur : " + erreur); }
        });
    }
}

// Un petit fichier « clé=valeur » par ligne. Une clé peut revenir plusieurs fois.
class Fiche
{
    readonly string fichier;
    readonly List<KeyValuePair<string, string>> lignes = new List<KeyValuePair<string, string>>();
    public readonly bool Existe;

    public Fiche(string nom)
    {
        fichier = Produit.Fichier(nom);
        try
        {
            Existe = File.Exists(fichier);
            foreach (string ligne in Existe ? File.ReadAllLines(fichier) : new string[0])
            {
                int egal = ligne.IndexOf('=');
                if (egal > 0)
                    lignes.Add(new KeyValuePair<string, string>(ligne.Substring(0, egal), ligne.Substring(egal + 1)));
            }
        }
        catch (Exception erreur) { Journal.Noter(nom + " illisible : " + erreur.Message); }
    }

    public string Lire(string cle)
    {
        int i = lignes.FindIndex(l => l.Key == cle);
        return i < 0 ? null : lignes[i].Value;
    }

    public List<string> Toutes(string cle) { return lignes.FindAll(l => l.Key == cle).ConvertAll(l => l.Value); }

    public void Mettre(string cle, params string[] valeurs)
    {
        lignes.RemoveAll(l => l.Key == cle);
        foreach (string v in valeurs)
            if (v != null)
                lignes.Add(new KeyValuePair<string, string>(cle, v));
    }

    public void Enregistrer()
    {
        try { File.WriteAllLines(fichier, lignes.ConvertAll(l => l.Key + "=" + l.Value).ToArray(), Encoding.UTF8); }
        catch (Exception erreur) { Journal.Noter(Path.GetFileName(fichier) + " non enregistré : " + erreur.Message); }
    }
}

static class Registre
{
    public static object Lire(RegistryKey racine, string cle, string nom)
    {
        using (RegistryKey k = racine.OpenSubKey(cle))
            return k == null ? null : k.GetValue(nom);
    }

    public static object Moi(string cle, string nom) { return Lire(Registry.CurrentUser, cle, nom); }
    public static object Machine(string cle, string nom) { return Lire(Registry.LocalMachine, cle, nom); }
    public static bool Egal(object valeur, int n) { return valeur is int && (int)valeur == n; }

    // Nul : la valeur est retirée.
    public static void Ecrire(string cle, string nom, object valeur)
    {
        using (RegistryKey k = Registry.CurrentUser.CreateSubKey(cle))
            if (valeur == null)
                k.DeleteValue(nom, false);
            else
                k.SetValue(nom, valeur);
    }
}
