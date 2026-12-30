using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

// Une langue de l'app. « Jour » : comment elle écrit « 5 novembre ».
class Langue
{
    public readonly string Code, Nom, Pays, Jour;

    public Langue(string code, string nom, string pays, string jour)
    {
        Code = code;
        Nom = nom;
        Pays = pays;
        Jour = jour;
    }
}

// Tous les textes passent par ici. Le français et l'anglais sont côte à côte dans le code.
// Les autres langues sont dans langues/, un fichier par langue : le texte anglais, puis sa traduction.
static class L
{
    // Dans l'ordre du menu : l'alphabet, puis le russe.
    public static readonly Langue[] Toutes =
    {
        new Langue("de", "Deutsch", "de-DE", "d. MMMM"),
        new Langue("en", "English", "en-US", "d MMMM"),
        new Langue("es", "Español", "es-ES", "d 'de' MMMM"),
        new Langue("fr", "Français", "fr-FR", "d MMMM"),
        new Langue("it", "Italiano", "it-IT", "d MMMM"),
        new Langue("lb", "Lëtzebuergesch", "lb-LU", "d. MMMM"),
        new Langue("pt", "Português", "pt-PT", "d 'de' MMMM"),
        new Langue("tr", "Türkçe", "tr-TR", "d MMMM"),
        new Langue("ru", "Русский", "ru-RU", "d MMMM")
    };

    public static Langue Actuelle = Trouver("en");
    public static CultureInfo Culture = CultureInfo.InvariantCulture;
    static Dictionary<string, string> traduits = new Dictionary<string, string>();

    static Langue Trouver(string code) { return Array.Find(Toutes, l => l.Code == code); }

    // Vide : la langue de Windows, ou l'anglais si l'app ne la parle pas.
    public static void Choisir(string langue)
    {
        Actuelle = Trouver(langue) ?? Trouver(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName) ?? Trouver("en");
        try { Culture = CultureInfo.GetCultureInfo(Actuelle.Pays); }
        catch (CultureNotFoundException) { Culture = CultureInfo.GetCultureInfo("de-DE"); }        // un Windows sans le luxembourgeois
        traduits = Lire(Actuelle.Code);
    }

    // Le texte, dans la langue choisie. Un texte pas encore traduit s'affiche en anglais.
    public static string T(string francais, string anglais)
    {
        string t;
        return Actuelle.Code == "fr" ? francais
             : traduits.TryGetValue(anglais + " [" + francais + "]", out t) || traduits.TryGetValue(anglais, out t) ? t : anglais;
    }

    // Une phrase à trous : {0}, {1}... prennent la place des noms et des nombres.
    public static string F(string francais, string anglais, params object[] valeurs) { return string.Format(Culture, T(francais, anglais), valeurs); }

    // Le fichier d'une langue : une ligne pour l'anglais, une ligne pour la traduction, une ligne vide.
    // Quand un même mot anglais a plusieurs traductions, le mot français suit entre crochets : « on [actives] ».
    static Dictionary<string, string> Lire(string code)
    {
        Dictionary<string, string> d = new Dictionary<string, string>();
        using (Stream f = Assembly.GetExecutingAssembly().GetManifestResourceStream(code + ".txt"))
        {
            if (f == null)
                return d;
            string anglais = null, ligne;
            using (StreamReader r = new StreamReader(f, Encoding.UTF8))
                while ((ligne = r.ReadLine()) != null)
                    if (ligne == "" || ligne.StartsWith("#"))
                        anglais = null;
                    else if (anglais == null)
                        anglais = ligne;
                    else
                        d[anglais] = ligne;
        }
        return d;
    }

    // ------------------------------------------------ Tailles, listes et dates

    public static string Octets(long n)
    {
        double go = n / 1073741824.0;
        return go >= 0.95 ? F("{0} Go", "{0} GB", go.ToString(go < 100 ? "0.0" : "0", Culture)) : F("{0} Mo", "{0} MB", Math.Round(n / 1048576.0));
    }

    public static string Liste(IEnumerable<string> mots) { return string.Join(", ", new List<string>(mots).ToArray()); }

    // Les premiers d'une liste, et combien il en reste.
    public static string Debut(string liste, int combien)
    {
        string[] v = liste.Split(new string[] { ", " }, StringSplitOptions.None);
        return v.Length <= combien + 1 ? liste : F("{0} et {1} autres", "{0} and {1} more", string.Join(", ", v, 0, combien), v.Length - combien);
    }

    public static string Jour(DateTime d) { return Ecrire(d, Actuelle.Jour); }
    public static string JourCourt(DateTime d) { return d.ToString("ddd " + Actuelle.Jour.Replace("'de' ", "").Replace("MMMM", "MMM"), Culture); }     // « jeu. 24 déc. »
    public static string Date(DateTime d) { return Ecrire(d, Actuelle.Jour + (Actuelle.Jour.Contains("'") ? " 'de' yyyy" : " yyyy")); }

    static string Ecrire(DateTime d, string forme)
    {
        string t = d.ToString(forme, Culture);
        return d.Day != 1 ? t : Actuelle.Code == "fr" ? "1er" + t.Substring(1) : Actuelle.Code == "it" ? "1º" + t.Substring(1) : t;
    }
}
