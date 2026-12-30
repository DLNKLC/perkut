using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Windows.Forms;

// Le nom de l'app, dessiné. Le K prend la place, les autres lettres se serrent.
class Marque : Control
{
    const string Trace = "M2 100H28V74H43Q60 74 61 62Q63 50 63 37Q63 24 61 12Q60 0 43 0H2ZM28 55V19H33Q36 19 36 22Q37 26 37 37Q37 48 36 52Q36 55 33 55Z "
        + "M78 100H123V81H105V59H122V40H105V19H123V0H78Z "
        + "M139 100H165V58H180Q197 58 198 49Q200 40 200 30Q200 21 199 10Q197 0 181 0H139ZM175 100H201L192 52L167 54ZM165 42V19H171Q173 19 173 22Q174 25 174 30Q174 36 173 39Q173 42 171 42Z "
        + "M225 100H264V59L316 100H362L300 50L362 0H315L264 41V0H225Z "
        + "M410 100Q426 100 434 95Q441 90 441 77V0H414V74Q414 78 414 80Q412 82 410 82Q407 82 406 80Q405 78 405 74V0H379V77Q379 90 386 95Q393 100 410 100Z "
        + "M471 100H497V19H510V0H457V19H471Z";

    public Marque() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }

    protected override void OnPaint(PaintEventArgs a)
    {
        a.Graphics.Clear(Parent.BackColor);
        a.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Dessiner(a.Graphics, 0, 0, Height, Theme.Texte);
    }

    public static void Dessiner(Graphics g, float x, float y, float hauteur, Color couleur)
    {
        using (GraphicsPath p = Lire(Trace, hauteur / 101f))
        using (Matrix m = new Matrix(1, 0, 0, 1, x, y))
        using (Brush b = new SolidBrush(couleur))
        {
            p.Transform(m);
            g.FillPath(b, p);
        }
    }

    // Des lettres et des nombres : M aller à, H et V et L tracer, Q courber, Z fermer.
    static GraphicsPath Lire(string trace, float k)
    {
        GraphicsPath p = new GraphicsPath(FillMode.Alternate);
        PointF ici = PointF.Empty;
        for (int i = 0; i < trace.Length;)
        {
            char ordre = trace[i++];
            int fin = i;
            while (fin < trace.Length && !char.IsLetter(trace[fin]))
                fin++;
            float[] n = Array.ConvertAll(trace.Substring(i, fin - i).Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), x => float.Parse(x, CultureInfo.InvariantCulture) * k);
            i = fin;
            if (ordre == 'Z')
            {
                p.CloseFigure();
                continue;
            }
            PointF la = ordre == 'H' ? new PointF(n[0], ici.Y) : ordre == 'V' ? new PointF(ici.X, n[0]) : new PointF(n[n.Length - 2], n[n.Length - 1]);
            if (ordre == 'M')
                p.StartFigure();
            else if (ordre == 'Q')
                p.AddBezier(ici, new PointF(ici.X + (n[0] - ici.X) * 2 / 3, ici.Y + (n[1] - ici.Y) * 2 / 3), new PointF(la.X + (n[0] - la.X) * 2 / 3, la.Y + (n[1] - la.Y) * 2 / 3), la);
            else
                p.AddLine(ici, la);
            ici = la;
        }
        return p;
    }
}

// Tout le scan d'un coup d'œil : une barre par point, large selon ce qu'on y gagne, haute selon ce que la pièce donne
// par rapport à ce qu'elle pourrait donner. Un PC au maximum fait un bloc plein.
class Bande : Control
{
    readonly Scan scan;
    readonly Timer minuteur = new Timer { Interval = 15 };
    readonly ToolTip bulle = new ToolTip();
    readonly Dictionary<string, double> hauteurs = new Dictionary<string, double>();        // celles qu'on dessine en ce moment
    string survol;

    public Bande(Scan scan)
    {
        this.scan = scan;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        AccessibleRole = AccessibleRole.Chart;
        bulle.InitialDelay = 80;
        minuteur.Tick += delegate { Bouger(); };
        foreach (Constat p in Barres())
            hauteurs[p.Cle] = Cible(p);
    }

    protected override void Dispose(bool tout)
    {
        minuteur.Dispose();
        bulle.Dispose();
        base.Dispose(tout);
    }

    bool Attend(Constat p) { return scan.Complet ? !p.Lu : scan.Date == DateTime.MinValue; }

    // Pendant le scan, les points pas encore lus gardent leur place, vide.
    List<Constat> Barres() { return scan.Points.FindAll(p => p.Compte || (p.Montre && p.Poids > 0 && Attend(p))); }

    double Cible(Constat p) { return Attend(p) ? 0 : p.Hauteur; }

    public void Suivre()
    {
        AccessibleName = L.F("{0} points sur {1} au maximum", "{0} points out of {1} at their best", scan.Bons, scan.Total);
        minuteur.Start();
        Invalidate();
    }

    void Bouger()
    {
        bool fini = true;
        foreach (Constat p in Barres())
        {
            double ici, but = Cible(p);
            hauteurs.TryGetValue(p.Cle, out ici);
            ici = Math.Abs(but - ici) < 0.01 ? but : ici + (but - ici) * 0.22;
            fini &= ici == but;
            hauteurs[p.Cle] = ici;
        }
        if (fini)
            minuteur.Stop();
        Invalidate();
    }

    List<RectangleF> Colonnes(List<Constat> barres)
    {
        float ecart = 3 * Theme.Echelle, poids = 0, x = 0;
        foreach (Constat p in barres)
            poids += p.Poids;
        float unite = (Width - ecart * (barres.Count - 1)) / Math.Max(1, poids);
        return barres.ConvertAll(p => { RectangleF r = new RectangleF(x, 0, p.Poids * unite, Height); x += r.Width + ecart; return r; });
    }

    protected override void OnPaint(PaintEventArgs a)
    {
        a.Graphics.Clear(Parent.BackColor);
        a.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        List<Constat> barres = Barres();
        List<RectangleF> colonnes = Colonnes(barres);
        for (int i = 0; i < barres.Count; i++)
        {
            double part;
            hauteurs.TryGetValue(barres[i].Cle, out part);
            RectangleF r = colonnes[i];
            Remplir(a.Graphics, r, Theme.Carte);
            if (part > 0.01)
                Remplir(a.Graphics, new RectangleF(r.X, (float)(r.Height * (1 - part)), r.Width, (float)(r.Height * part)), barres[i].Bon ? Theme.Accent : barres[i].Ignore ? Theme.Eteint : Theme.Attention);
        }
    }

    static void Remplir(Graphics g, RectangleF r, Color couleur)
    {
        using (GraphicsPath p = Theme.Arrondi(r, 2 * Theme.Echelle))
        using (Brush b = new SolidBrush(couleur))
            g.FillPath(b, p);
    }

    protected override void OnMouseMove(MouseEventArgs a)
    {
        base.OnMouseMove(a);
        List<Constat> barres = Barres();
        int i = Colonnes(barres).FindIndex(r => a.X >= r.Left - 2 && a.X <= r.Right + 2);
        string texte = i < 0 ? "" : Attend(barres[i]) ? barres[i].Titre : L.F("{0} : {1}", "{0}: {1}", barres[i].Titre, barres[i].Valeur(barres[i].Actuel));
        if (texte == survol)
            return;
        survol = texte;
        bulle.SetToolTip(this, texte);
    }
}

// L'image d'un scan, à coller où on veut : le résultat et les pièces du PC, rien d'autre.
static class Affiche
{
    public static Bitmap Dessiner(Scan s)
    {
        const int Large = 1200, Haut = 630, Marge = 64;
        Bitmap image = new Bitmap(Large, Haut);
        using (Graphics g = Graphics.FromImage(image))
        using (Font grand = new Font("Segoe UI Semibold", 50f, GraphicsUnit.Pixel), moyen = new Font("Segoe UI", 28f, GraphicsUnit.Pixel))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            g.Clear(Theme.Fond);
            Marque.Dessiner(g, Marge, 58, 34, Theme.Texte);
            Ecrire(g, s.Bons == s.Total ? L.T("Mon PC est au maximum", "My PC is at its best") : L.F("Mon PC est à {0} points sur {1}", "My PC is at {0} points out of {1}", s.Bons, s.Total), grand, Theme.Texte, Marge - 4, 128, Large - 2 * Marge);
            Ecrire(g, s.Pc, moyen, Theme.Discret, Marge - 2, 200, Large - 2 * Marge);
            List<Constat> barres = s.Points.FindAll(p => p.Compte);
            float ecart = 6, poids = 0, x = Marge, haut = 278, h = 236;
            foreach (Constat p in barres)
                poids += p.Poids;
            float unite = (Large - 2 * Marge - ecart * (barres.Count - 1)) / Math.Max(1, poids);
            foreach (Constat p in barres)
            {
                float large = p.Poids * unite, plein = (float)(h * p.Hauteur);
                Remplir(g, new RectangleF(x, haut, large, h), Theme.Carte);
                Remplir(g, new RectangleF(x, haut + h - plein, large, plein), p.Bon ? Theme.Accent : p.Ignore ? Theme.Eteint : Theme.Attention);
                x += large + ecart;
            }
            Ecrire(g, L.T("Et le tien ?", "How about yours?") + (Produit.Depot == "" ? "" : "  github.com/" + Produit.Depot), moyen, Theme.Accent, Marge - 2, 546, Large - 2 * Marge);
        }
        return image;
    }

    static void Ecrire(Graphics g, string texte, Font police, Color couleur, float x, float y, float large)
    {
        using (Brush b = new SolidBrush(couleur))
        using (StringFormat f = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter })
            g.DrawString(texte, police, b, new RectangleF(x, y, large, police.Height * 1.4f), f);
    }

    static void Remplir(Graphics g, RectangleF r, Color couleur)
    {
        using (GraphicsPath p = Theme.Arrondi(r, 4))
        using (Brush b = new SolidBrush(couleur))
            g.FillPath(b, p);
    }
}

// Ce qu'on gagne à améliorer un point : une, deux ou trois barres allumées.
class Force : Control
{
    public int Niveau;

    public Force() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }

    protected override void OnPaint(PaintEventArgs a)
    {
        a.Graphics.Clear(Parent.BackColor);
        a.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float e = Theme.Echelle;
        for (int i = 0; i < 3; i++)
        {
            float haut = (7 + 5 * i) * e;
            using (GraphicsPath p = Theme.Arrondi(new RectangleF(i * 7 * e, Height - haut - 1, 5 * e, haut), 1.5f * e))
            using (Brush b = new SolidBrush(i < Niveau ? Theme.Accent : Theme.Survol))
                a.Graphics.FillPath(b, p);
        }
    }
}
