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

// temps.txt : une ligne par jour et par app, avec les secondes passées au premier plan.
class Temps
{
    class Ligne { public DateTime Jour; public string Nom, Titre; public double Secondes; }

    readonly string fichier = Produit.Fichier("temps.txt");
    readonly List<Ligne> lignes = new List<Ligne>();
    bool change;

    public Temps()
    {
        if (!File.Exists(fichier))
            return;
        foreach (string texte in File.ReadAllLines(fichier))
        {
            string[] v = texte.Split('|');
            DateTime jour;
            int secondes;
            if (v.Length >= 4 && DateTime.TryParse(v[0], out jour) && int.TryParse(v[2], out secondes))
                lignes.Add(new Ligne { Jour = jour.Date, Nom = v[1], Secondes = secondes, Titre = v[3] });
        }
    }

    public void Ajouter(App app, double secondes)
    {
        DateTime jour = DateTime.Today;
        Ligne l = lignes.Find(x => x.Jour == jour && app.Est(x.Nom));
        if (l == null)
            lignes.Add(l = new Ligne { Jour = jour, Nom = app.Nom });
        l.Titre = app.Titre;
        l.Secondes += secondes;
        change = true;
    }

    public void Enregistrer()
    {
        if (!change)
            return;
        change = false;
        try
        {
            File.WriteAllLines(fichier, lignes.ConvertAll(l => l.Jour.ToString("yyyy-MM-dd") + "|" + l.Nom + "|" + (int)l.Secondes + "|" + l.Titre).ToArray(), Encoding.UTF8);
        }
        catch (Exception erreur) { Journal.Noter("Temps de jeu non enregistré : " + erreur.Message); }
    }

    // Les apps comptées, dans l'ordre où elles sont apparues : chacune garde ainsi sa couleur.
    public List<App> Apps()
    {
        List<App> apps = new List<App>();
        foreach (Ligne l in lignes)
        {
            App deja = apps.Find(a => a.Est(l.Nom));
            if (deja == null)
                apps.Add(new App(l.Nom, l.Titre, ""));
            else
                deja.Titre = l.Titre;
        }
        return apps;
    }

    // Les secondes passées sur une app entre deux jours compris. Sur toutes les apps si le nom est nul.
    public double Entre(string nom, DateTime debut, DateTime fin)
    {
        double total = 0;
        foreach (Ligne l in lignes)
            if (l.Jour >= debut && l.Jour <= fin && (nom == null || l.Nom.Equals(nom, StringComparison.OrdinalIgnoreCase)))
                total += l.Secondes;
        return total;
    }

    public static DateTime Lundi()
    {
        return DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
    }

    public static string Ecrire(double secondes)
    {
        int minutes = (int)(secondes / 60);
        return minutes < 60 ? L.F("{0} min", "{0} min", minutes) : L.F("{0} h {1}", "{0} h {1}", minutes / 60, (minutes % 60).ToString("00"));
    }
}
