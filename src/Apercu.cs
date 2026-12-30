using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

// L'écran dessiné à l'échelle : le jeu là où il sera, les apps à côté, et la largeur de chaque partie.
// On peut tirer les bords du jeu pour changer sa taille, ou le glisser pour changer sa place.
class Apercu : Control
{
    readonly float e = Theme.Echelle;
    readonly Timer minuteur = new Timer { Interval = 15 };
    readonly ToolTip bulle = new ToolTip();
    public readonly Bouton[,] Places = new Bouton[2, 2];        // [côté, rang]
    public Func<string, Image> Icone;                           // l'icône d'une app, d'après son chemin
    public event Action Change, Fini;                           // pendant qu'on tire ; quand on lâche
    public bool Couvre;                                         // sans taille choisie, le jeu s'ouvrira sur tout l'écran

    Profil profil;
    Rectangle ecran, actuelle;                                  // en pixels de l'écran ; actuelle : la place du jeu ouvert
    RectangleF jeu;                                             // celle qu'on dessine en ce moment
    int tire;                                                   // 0 : rien, -1 ou 1 : un bord, 2 : le jeu entier
    float decalage;

    public Apercu()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        Font = new Font("Segoe UI", 9f);
        bulle.InitialDelay = 200;
        minuteur.Tick += delegate { Avancer(); };
        for (int c = 0; c < 2; c++)
            for (int r = 0; r < 2; r++)
            {
                Bouton b = new Bouton { TextImageRelation = TextImageRelation.ImageAboveText, Font = Font };
                Places[c, r] = b;
                Controls.Add(b);
            }
    }

    protected override void Dispose(bool tout)
    {
        minuteur.Dispose();
        bulle.Dispose();
        base.Dispose(tout);
    }

    // ------------------------------------------------ Où dessiner

    float K { get { return Math.Min((Width - 12 * e) / ecran.Width, (Height - 44 * e) / ecran.Height); } }
    float X(float x) { return (Width - ecran.Width * K) / 2 + (x - ecran.Left) * K; }
    float Y(float y) { return 6 * e + (y - ecran.Top) * K; }
    RectangleF Zone(RectangleF r) { return RectangleF.FromLTRB(X(r.Left), Y(r.Top), X(r.Right), Y(r.Bottom)); }

    bool ParDessus { get { return profil.Plein && profil.AltTab; } }

    // Là où il sera, ou là où il est si on n'a rien choisi.
    Rectangle Cible { get { Rectangle c = profil.Cadre(ecran); return !c.IsEmpty ? c : !actuelle.IsEmpty ? actuelle : Fenetres.Milieu(ecran); } }

    // La partie du jeu que les apps laissent voir.
    public RectangleF Libre { get { return ParDessus && tire == 0 ? (RectangleF)Moteur.SousLesApps(ecran) : jeu; } }

    public void Montrer(Profil p, Rectangle nouvelEcran, Rectangle place, bool toutDeSuite)
    {
        bool autre = profil != p || ecran != nouvelEcran;
        profil = p;
        ecran = nouvelEcran;
        actuelle = place;
        if (autre || toutDeSuite || !Visible)
            jeu = Cible;
        else if (tire == 0)
            minuteur.Start();
        Disposer();
        Invalidate();
    }

    void Avancer()
    {
        RectangleF c = Cible;
        float reste = Math.Abs(c.X - jeu.X) + Math.Abs(c.Right - jeu.Right) + Math.Abs(c.Y - jeu.Y);
        if (reste < 6)
        {
            jeu = c;
            minuteur.Stop();
        }
        else
            jeu = RectangleF.FromLTRB(jeu.Left + (c.Left - jeu.Left) * 0.28f, jeu.Top + (c.Top - jeu.Top) * 0.28f,
                                      jeu.Right + (c.Right - jeu.Right) * 0.28f, jeu.Bottom + (c.Bottom - jeu.Bottom) * 0.28f);
        Disposer();
        Invalidate();
    }

    // Chaque côté est dessiné comme il sera à l'écran : une app prend toute la hauteur, deux se la partagent.
    void Disposer()
    {
        RectangleF libre = Libre;
        for (int c = 0; c < 2; c++)
        {
            List<Place> cote = profil.Cotes[c];
            RectangleF z = Zone(c == 0 ? RectangleF.FromLTRB(ecran.Left, ecran.Top, libre.Left, ecran.Bottom) : RectangleF.FromLTRB(libre.Right, ecran.Top, ecran.Right, ecran.Bottom));
            bool place = (c == 0 ? libre.Left - ecran.Left : ecran.Right - libre.Right) >= 300 * e && (!profil.Plein || profil.AltTab);
            float g = z.Left + 5 * e, d = z.Right - 5 * e, h = z.Top + 5 * e, b = z.Bottom - 5 * e;
            float milieu = cote.Count == 0 ? b : cote.Count == 1 ? h + (b - h) * 0.74f : (h + b) / 2;
            bool etroit = d - g < 92 * e;
            for (int r = 0; r < 2; r++)
            {
                Bouton x = Places[c, r];
                bool pleine = r < cote.Count, voir = place && (r == 0 || cote.Count > 0);
                RectangleF ici = r == 0 ? RectangleF.FromLTRB(g, h, d, milieu - (cote.Count > 0 ? 2 * e : 0)) : RectangleF.FromLTRB(g, milieu + 2 * e, d, b);
                if (voir)
                    x.Bounds = Rectangle.Round(ici);
                x.Visible = voir;
                x.Pointille = !pleine;
                x.Genre = pleine ? Bouton.Normal : Bouton.Plat;
                x.ForeColor = pleine ? Theme.Texte : Theme.Discret;
                string texte = pleine ? cote[r].ToString() : r == 0 ? L.T("+ Choisir une app", "+ Choose an app") : L.T("+ En dessous", "+ Below");
                Image image = pleine ? Icone(cote[r][0].Chemin) : null;
                x.Image = image;
                x.Text = !etroit ? texte : pleine && image != null ? "" : pleine ? cote[r][0].Titre : "+";
                x.AccessibleName = texte.Replace(Environment.NewLine, ", ");
                if (bulle.GetToolTip(x) != (etroit ? x.AccessibleName : ""))
                    bulle.SetToolTip(x, etroit ? x.AccessibleName : "");
            }
        }
    }

    // ------------------------------------------------ Le dessin

    protected override void OnPaint(PaintEventArgs a)
    {
        Graphics g = a.Graphics;
        g.Clear(Parent.BackColor);
        if (profil == null)
            return;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF dalle = Zone(ecran), z = Zone(jeu), cadre = dalle;
        cadre.Inflate(5 * e, 5 * e);
        using (GraphicsPath p = Theme.Arrondi(cadre, 7 * e))
        using (Brush b = new SolidBrush(Color.Black))
        using (Pen trait = new Pen(Theme.Survol, 1.5f * e))
        {
            g.FillPath(b, p);
            g.DrawPath(trait, p);
        }
        bool sansPlace = ParDessus && tire == 0;
        RectangleF texte = Zone(Libre);
        z.Inflate(-1, -1);
        using (GraphicsPath p = Theme.Arrondi(z, 3 * e))
        using (Brush b = new SolidBrush(Theme.Carte))
        using (Pen trait = new Pen(Theme.Accent, 2 * e))
        {
            g.FillPath(b, p);
            g.DrawPath(trait, p);
        }
        if (!profil.Plein || tire != 0 || !sansPlace)
            foreach (int cote in new int[] { -1, 1 })
                if (Tirable(cote))
                    using (GraphicsPath p = Theme.Arrondi(new RectangleF((cote < 0 ? z.Left : z.Right) - 2.5f * e, z.Top + z.Height / 2 - 14 * e, 5 * e, 28 * e), 2.5f * e))
                    using (Brush b = new SolidBrush(Theme.Accent))
                        g.FillPath(b, p);
        Ecrire(g, texte);

        // Les largeurs, sous l'écran
        float y = dalle.Bottom + 21 * e;
        if (sansPlace || !profil.Plein)
        {
            Cote(g, ecran.Left, Libre.Left, y, Theme.Discret);
            Cote(g, Libre.Right, ecran.Right, y, Theme.Discret);
        }
        if (!sansPlace)
            Cote(g, jeu.Left, jeu.Right, y, Theme.Accent);
    }

    void Ecrire(Graphics g, RectangleF z)
    {
        Size taille = Size.Round(jeu.Size);
        double pouces = Moniteur.Principal.PoucesDe(taille);
        string rapport = Format.Rapport(taille);
        bool connu = profil.Regle || !actuelle.IsEmpty || tire != 0;
        string sous = !connu ? Couvre ? L.T("en plein écran pour l'instant", "full screen for now") : L.T("garde sa taille", "keeps its size") : Format.Ecrire(taille) + (rapport == "" || z.Width < 170 * e ? "" : " (" + rapport + ")");
        string enPlus = !connu ? "" : ParDessus && tire == 0 ? L.T("tes apps passent par-dessus", "your apps appear on top")
                      : pouces == 0 ? "" : z.Width < 190 * e ? L.F("{0} pouces", "{0}-inch size", Moniteur.EcrirePouces(pouces)) : L.F("comme un écran de {0} pouces", "like a {0}-inch screen", Moniteur.EcrirePouces(pouces));
        using (Font gras = new Font("Segoe UI Semibold", 11.5f))
        {
            TextFormatFlags f = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine;
            int h1 = (int)(24 * e), h2 = (int)(20 * e), haut = (int)(z.Top + (z.Height - h1 - h2 * (enPlus == "" ? 1 : 2)) / 2);
            Rectangle l = new Rectangle((int)(z.Left + 8 * e), haut, (int)(z.Width - 16 * e), h1);
            Theme.Ecrire(g, profil.Titre, gras, l, Theme.Texte, f);
            Theme.Ecrire(g, sous, Font, new Rectangle(l.X, l.Bottom, l.Width, h2), Theme.Accent, f);
            Rectangle dessous = new Rectangle(l.X, l.Bottom + h2, l.Width, h2);
            if (enPlus != "" && Theme.Tient(g, enPlus, Font, dessous, f))
                Theme.Ecrire(g, enPlus, Font, dessous, Theme.Discret, f);
        }
    }

    // Une cote, comme sur un plan.
    void Cote(Graphics g, float debut, float fin, float y, Color couleur)
    {
        float x1 = X(debut) + 1, x2 = X(fin) - 1;
        if (x2 - x1 < 14 * e)
            return;
        string texte = (int)Math.Round(fin - debut) + (x2 - x1 > 74 * e ? " px" : "");
        int l = TextRenderer.MeasureText(g, texte, Font).Width;
        float milieu = (x1 + x2) / 2;
        using (Pen trait = new Pen(Color.FromArgb(150, couleur), e))
        {
            g.DrawLine(trait, x1, y - 5 * e, x1, y + 5 * e);
            g.DrawLine(trait, x2, y - 5 * e, x2, y + 5 * e);
            if (x2 - x1 > l + 16 * e)
            {
                g.DrawLine(trait, x1, y, milieu - l / 2f - 2 * e, y);
                g.DrawLine(trait, milieu + l / 2f + 2 * e, y, x2, y);
            }
        }
        if (x2 - x1 > l)
            TextRenderer.DrawText(g, texte, Font, new Rectangle((int)(milieu - l / 2f), (int)(y - 10 * e), l + 2, (int)(20 * e)), couleur,
                                  TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
    }

    // ------------------------------------------------ Tirer et glisser

    bool Tirable(int cote) { return profil != null && !(cote < 0 && profil.Ou == Profil.Gauche && !profil.Plein) && !(cote > 0 && profil.Ou == Profil.Droite && !profil.Plein); }

    int Sous(Point p)
    {
        RectangleF z = Zone(jeu);
        if (profil == null || p.Y < z.Top - 4 * e || p.Y > z.Bottom + 4 * e)
            return 0;
        return Math.Abs(p.X - z.Left) < 8 * e && Tirable(-1) ? -1 : Math.Abs(p.X - z.Right) < 8 * e && Tirable(1) ? 1 : z.Contains(p) && !profil.Plein ? 2 : 0;
    }

    protected override void OnMouseMove(MouseEventArgs m)
    {
        base.OnMouseMove(m);
        if (tire == 0)
        {
            int sous = Sous(m.Location);
            Cursor = sous == 0 ? Cursors.Default : sous == 2 ? Cursors.SizeAll : Cursors.SizeWE;
            return;
        }
        float x = ecran.Left + (m.X - X(ecran.Left)) / K;
        if (tire == 2)
            jeu.X = Math.Max(ecran.Left, Math.Min(ecran.Right - jeu.Width, x - decalage));
        else
            Etirer(x);
        Disposer();
        Invalidate();
        if (Change != null)
            Change();
    }

    protected override void OnMouseDown(MouseEventArgs m)
    {
        base.OnMouseDown(m);
        if (m.Button != MouseButtons.Left || (tire = Sous(m.Location)) == 0)
            return;
        minuteur.Stop();
        jeu = Cible;
        decalage = ecran.Left + (m.X - X(ecran.Left)) / K - jeu.X;
    }

    protected override void OnMouseUp(MouseEventArgs m)
    {
        base.OnMouseUp(m);
        if (tire == 0)
            return;
        if (tire == 2)
        {
            float centre = jeu.X + jeu.Width / 2 - ecran.Left, marge = (ecran.Width - jeu.Width) / 2;
            float ecart = centre - ecran.Width / 2f;        // du milieu de l'écran
            profil.Ou = ecart < -marge / 2 ? Profil.Gauche : ecart > marge / 2 ? Profil.Droite : Profil.Centre;
            if (profil.Taille.IsEmpty)
                profil.Taille = Size.Round(jeu.Size);
        }
        tire = 0;
        minuteur.Start();
        if (Fini != null)
            Fini();
    }

    // La largeur suit la souris, et s'arrête sur les formats connus.
    void Etirer(float x)
    {
        if (profil.Ou == Profil.Libre)
            profil.Ou = Profil.Centre;
        float l = profil.Ou == Profil.Gauche ? x - ecran.Left : profil.Ou == Profil.Droite ? ecran.Right - x : 2 * Math.Abs(x - ecran.Left - ecran.Width / 2f);
        int hauteur = profil.Plein || profil.Taille.IsEmpty ? ecran.Height : profil.Taille.Height;
        l = Math.Max(640, Math.Min(ecran.Width, l));
        int largeur = (int)Math.Round(l / 8) * 8;
        foreach (Format f in Format.Pour(new Size(ecran.Width, hauteur)))
            if (Math.Abs(f.Taille.Width - l) < ecran.Width * 0.012)
                largeur = f.Taille.Width;
        profil.Plein = largeur > ecran.Width * 0.975 && hauteur == ecran.Height;
        profil.Taille = profil.Plein ? Size.Empty : new Size(largeur, hauteur);
        jeu = Cible;
    }
}
