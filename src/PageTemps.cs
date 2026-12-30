using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

// Le temps de jeu.
partial class Fenetre
{
    readonly Panel tableau = new Panel();
    Graphique graphique;

    void CreerTemps()
    {
        Page(pageTemps, L.T("Temps de jeu", "Playtime"), L.T("Le temps passé au premier plan, ces 7 derniers jours.", "Time spent in the foreground over the last 7 days."));
        graphique = new Graphique(mode.Temps, echelle);
        graphique.SetBounds(P(28), P(86), P(674), P(250));
        pageTemps.Controls.Add(graphique);
        tableau.SetBounds(P(28), P(354), P(674), P(260));
        pageTemps.Controls.Add(tableau);
    }

    // Le tableau sert aussi de légende au graphique.
    void DessinerTemps()
    {
        if (visible != pageTemps)
            return;
        graphique.Invalidate();
        Vider(tableau);
        List<App> apps = mode.Temps.Apps();
        if (apps.Count == 0)
        {
            Ecrire(tableau, L.T("Rien pour l'instant. Le temps se compte dès que tu ouvres un jeu de ta liste.", "Nothing yet. Time counts as soon as you open a game from your list."), 0, 4, 674, 24, Theme.Discret);
            return;
        }
        DateTime jour = DateTime.Today;
        string[] titres = { L.T("Aujourd'hui", "Today"), L.T("Cette semaine", "This week"), L.T("Au total", "In total") };
        for (int c = 0; c < 3; c++)
            Ecrire(tableau, titres[c], 344 + c * 110, 0, 110, 24, Theme.Discret).TextAlign = ContentAlignment.MiddleRight;
        List<App> classees = new List<App>(apps);
        classees.Sort((a, b) => mode.Temps.Entre(b.Nom, Temps.Lundi(), jour).CompareTo(mode.Temps.Entre(a.Nom, Temps.Lundi(), jour)));
        for (int i = 0; i < classees.Count && i < 7; i++)
        {
            int y = 30 + i * 32;
            App a = classees[i];
            Ecrire(tableau, "", 0, y + 10, 12, 12, Theme.Texte).BackColor = Graphique.Couleur(apps.FindIndex(x => x.Est(a.Nom)));
            Label nom = Ecrire(tableau, a.Titre, 24, y, 310, 32, Theme.Texte);
            nom.TextAlign = ContentAlignment.MiddleLeft;
            nom.AutoEllipsis = true;
            double[] durees = { mode.Temps.Entre(a.Nom, jour, jour), mode.Temps.Entre(a.Nom, Temps.Lundi(), jour), mode.Temps.Entre(a.Nom, DateTime.MinValue, jour) };
            for (int c = 0; c < 3; c++)
                Ecrire(tableau, Temps.Ecrire(durees[c]), 344 + c * 110, y, 110, 32, Theme.Texte).TextAlign = ContentAlignment.MiddleRight;
        }
    }
}
