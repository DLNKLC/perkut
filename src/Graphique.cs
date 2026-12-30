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

// Les 7 derniers jours : une colonne par jour, une couleur par app, le total au-dessus.
class Graphique : Control
{
    // Bleu, orange, vert d'eau, jaune, puis gris pour les suivantes : lisibles aussi par un daltonien.
    static readonly Color[] Couleurs = { Color.FromArgb(0x33, 0x8c, 0xed), Color.FromArgb(0xe7, 0x66, 0x24),
                                         Color.FromArgb(0x00, 0xa8, 0x88), Color.FromArgb(0xd2, 0x8e, 0x05) };
    public static Color Couleur(int rang) { return rang < Couleurs.Length ? Couleurs[rang] : Color.FromArgb(0x87, 0x87, 0x87); }

    readonly Temps temps;
    readonly float e;
    readonly ToolTip bulle = new ToolTip();
    int survol = -1;

    public Graphique(Temps temps, float echelle)
    {
        this.temps = temps;
        e = echelle;
        Font = new Font("Segoe UI", 9f);
        bulle.InitialDelay = 100;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    static DateTime Jour(int i) { return DateTime.Today.AddDays(i - 6); }

    static string Nom(int i) { return i == 6 ? L.T("Aujourd'hui", "Today") : i == 5 ? L.T("Hier", "Yesterday") : Jour(i).ToString("ddd d", L.Culture); }

    protected override void OnPaint(PaintEventArgs a)
    {
        Graphics g = a.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath fond = Theme.Arrondi(new RectangleF(0, 0, Width - 1, Height - 1), 10 * e))
        using (Brush b = new SolidBrush(Theme.Creux))
            g.FillPath(b, fond);
        List<App> apps = temps.Apps();
        double maximum = 3600;          // au moins une heure de haut, pour ne pas grossir quelques minutes
        for (int i = 0; i < 7; i++)
            maximum = Math.Max(maximum, temps.Entre(null, Jour(i), Jour(i)));

        float bas = Height - 40 * e, hauteur = bas - 40 * e, pas = (Width - 32 * e) / 7, large = 24 * e;
        using (Pen ligne = new Pen(Theme.Survol))
            g.DrawLine(ligne, 16 * e, bas, Width - 16 * e, bas);
        for (int i = 0; i < 7; i++)
        {
            float x = 16 * e + pas * i + (pas - large) / 2, y = bas;
            double total = temps.Entre(null, Jour(i), Jour(i));
            for (int k = 0; k < apps.Count; k++)
            {
                double duree = temps.Entre(apps[k].Nom, Jour(i), Jour(i));
                float h = (float)(duree / maximum * hauteur);
                if (h < 1)
                    continue;
                bool dernier = true;
                for (int m = k + 1; m < apps.Count; m++)
                    dernier &= temps.Entre(apps[m].Nom, Jour(i), Jour(i)) / maximum * hauteur < 1;
                using (Brush b = new SolidBrush(Couleur(k)))
                {
                    float filet = dernier ? 0 : Math.Min(2 * e, h - 1);
                    Colonne(g, b, x, y - h + filet, large, h - filet, dernier ? Math.Min(4 * e, h / 2) : 0);
                }
                y -= h;
            }
            Rectangle legende = new Rectangle((int)(16 * e + pas * i), (int)(bas + 8 * e), (int)pas, (int)(22 * e));
            Theme.Ecrire(g, Nom(i), Font, legende, i == 6 ? Theme.Texte : Theme.Discret, TextFormatFlags.HorizontalCenter);
            if (total >= 60)
                Theme.Ecrire(g, Temps.Ecrire(total), Font, new Rectangle(legende.X, (int)(y - 24 * e), legende.Width, (int)(20 * e)),
                                      Theme.Texte, TextFormatFlags.HorizontalCenter);
        }
    }

    // Arrondie en haut, carrée en bas. Deux couleurs empilées sont séparées par un filet du fond.
    static void Colonne(Graphics g, Brush b, float x, float y, float l, float h, float r)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            if (r > 0.5f)
            {
                p.AddArc(x, y, 2 * r, 2 * r, 180, 90);
                p.AddArc(x + l - 2 * r, y, 2 * r, 2 * r, 270, 90);
            }
            else
                p.AddLine(x, y, x + l, y);
            p.AddLine(x + l, y + h, x, y + h);
            p.CloseFigure();
            g.FillPath(b, p);
        }
    }

    // Au survol d'un jour : le détail par app.
    protected override void OnMouseMove(MouseEventArgs a)
    {
        base.OnMouseMove(a);
        int i = (int)((a.X - 16 * e) / ((Width - 32 * e) / 7));
        if (i == survol || i < 0 || i > 6)
            return;
        survol = i;
        List<string> l = new List<string>();
        foreach (App app in temps.Apps())
            if (temps.Entre(app.Nom, Jour(i), Jour(i)) >= 60)
                l.Add(app.Titre + " : " + Temps.Ecrire(temps.Entre(app.Nom, Jour(i), Jour(i))));
        bulle.SetToolTip(this, l.Count == 0 ? "" : Nom(i) + Environment.NewLine + string.Join(Environment.NewLine, l.ToArray()));
    }
}
