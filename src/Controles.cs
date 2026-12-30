using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

static class Theme
{
    // Themes.cs les choisit. Une fenêtre déjà ouverte garde les siennes : on la rouvre pour en changer.
    public static Color Fond, Creux, Carte, Survol, Filet, Eteint, Texte, Discret, Accent, SurAccent, Bien, Attention;

    static Theme() { Poser(Themes.Perkut); }

    public static void Poser(Palette p)
    {
        Fond = p.Fond;
        Creux = p.Creux;
        Carte = p.Carte;
        Survol = p.Survol;
        Filet = p.Filet;
        Eteint = p.Eteint;
        Texte = p.Texte;
        Discret = p.Discret;
        Accent = p.Accent;
        SurAccent = p.SurAccent;
        Bien = p.Bien;
        Attention = p.Attention;
    }

    // 1 à 100 %, 1,5 à 150 %...
    public static readonly float Echelle = Mesurer();

    static float Mesurer()
    {
        using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
            return g.DpiX / 96f;
    }

    public static GraphicsPath Arrondi(RectangleF r, float rayon)
    {
        GraphicsPath p = new GraphicsPath();
        float d = Math.Min(2 * rayon, Math.Min(r.Width, r.Height));
        if (d < 1)
        {
            p.AddRectangle(r);
            return p;
        }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    static readonly Dictionary<string, Font> polices = new Dictionary<string, Font>();

    // La même phrase est plus longue dans une langue que dans une autre. Si elle dépasse sa place, elle s'écrit un peu plus petit.
    public static Font Tenir(Graphics g, string texte, Font police, Size place, TextFormatFlags style)
    {
        const float Mini = 0.78f;
        Font f = police;
        for (float part = 1; part >= Mini; part -= 0.02f)
        {
            string cle = police.Name + "|" + police.Style + "|" + police.Size * part;
            if (part < 1 && !polices.TryGetValue(cle, out f))
                polices[cle] = f = new Font(police.FontFamily, police.Size * part, police.Style, police.Unit);
            Size t = TextRenderer.MeasureText(g, texte, f, new Size(place.Width, 9999), style & ~TextFormatFlags.EndEllipsis);
            if (t.Width <= place.Width && t.Height <= place.Height)
                return f;
        }
        return (style & TextFormatFlags.EndEllipsis) != 0 && (style & TextFormatFlags.WordBreak) == 0 ? police : f;       // même petit, il ne tient pas : autant le lire bien, avec « … »
    }

    public static void Ecrire(Graphics g, string texte, Font police, Rectangle zone, Color couleur, TextFormatFlags style)
    {
        TextRenderer.DrawText(g, texte, Tenir(g, texte, police, zone.Size, style), zone, couleur, style);
    }

    // Une précision dont on peut se passer : elle s'écrit seulement si elle tient.
    public static bool Tient(Graphics g, string texte, Font police, Rectangle zone, TextFormatFlags style)
    {
        return TextRenderer.MeasureText(g, texte, Tenir(g, texte, police, zone.Size, style), new Size(9999, 9999), style & ~TextFormatFlags.EndEllipsis).Width <= zone.Width;
    }

    // Barre de titre et barres de défilement sombres.
    public static void Assombrir(Form f, params Control[] defilants)
    {
        int oui = 1, titre = ColorTranslator.ToWin32(Creux), encre = ColorTranslator.ToWin32(Texte);
        try
        {
            Win.DwmSetWindowAttribute(f.Handle, 20, ref oui, 4);
            Win.DwmSetWindowAttribute(f.Handle, 35, ref titre, 4);          // sa couleur, depuis Windows 11
            Win.DwmSetWindowAttribute(f.Handle, 36, ref encre, 4);
            foreach (Control c in defilants)
                Win.SetWindowTheme(c.Handle, "DarkMode_Explorer", null);
        }
        catch (Exception) { }
    }

    public static ContextMenuStrip Menu()
    {
        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Renderer = new Rendu();
        menu.Font = new Font("Segoe UI", 9.75f);
        menu.ForeColor = Texte;
        menu.ImageScalingSize = new Size((int)(20 * Echelle), (int)(20 * Echelle));
        return menu;
    }

    class Rendu : ToolStripProfessionalRenderer
    {
        public Rendu() : base(new Couleurs()) { RoundedEdges = false; }
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }     // pas de bande claire à gauche
    }

    class Couleurs : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Carte; } }
        public override Color MenuBorder { get { return Survol; } }
        public override Color MenuItemBorder { get { return Survol; } }
        public override Color MenuItemSelected { get { return Survol; } }
        public override Color MenuItemSelectedGradientBegin { get { return Survol; } }
        public override Color MenuItemSelectedGradientEnd { get { return Survol; } }
        public override Color SeparatorDark { get { return Survol; } }
        public override Color SeparatorLight { get { return Survol; } }
        public override Color CheckBackground { get { return Accent; } }
        public override Color CheckSelectedBackground { get { return Accent; } }
        public override Color ButtonSelectedBorder { get { return Accent; } }
    }
}

// Un texte posé sur une page.
class Etiquette : Label
{
    public Etiquette() { UseMnemonic = false; }

    protected override void OnPaint(PaintEventArgs a)
    {
        const TextFormatFlags Style = TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis;
        Font f = Text == "" ? Font : Theme.Tenir(a.Graphics, Text, Font, ClientSize, Style);
        if (f == Font)
        {
            base.OnPaint(a);
            return;
        }
        Size t = TextRenderer.MeasureText(a.Graphics, Text, f, new Size(Width, 9999), Style & ~TextFormatFlags.EndEllipsis);
        int y = TextAlign == ContentAlignment.TopLeft ? 0 : Math.Max(0, (Height - t.Height) / 2);
        TextRenderer.DrawText(a.Graphics, Text, f, new Rectangle(0, y, Width, Height - y), ForeColor, Style | (TextAlign == ContentAlignment.MiddleRight ? TextFormatFlags.Right : TextFormatFlags.Left));
    }
}

// Un bouton arrondi. Garde tout le comportement d'un bouton de Windows, clavier compris.
class Bouton : Button
{
    public const int Normal = 0, Fort = 1, Plat = 2, Choisi = 3;

    int genre;
    bool survol, appuye;
    public bool Pointille;              // une place vide, à remplir
    public string Detail;               // une deuxième ligne, plus discrète

    public int Genre { get { return genre; } set { if (genre != value) { genre = value; Invalidate(); } } }

    public Bouton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        UseMnemonic = false;
        Cursor = Cursors.Hand;
        ForeColor = Color.Empty;
    }

    // La couleur sous un interrupteur posé sur ce bouton.
    public Color Fond { get { return survol && genre != Fort && genre != Choisi ? Theme.Survol : genre == Plat ? Parent.BackColor : genre == Choisi ? Theme.Eteint : Theme.Carte; } }

    void Survoler(bool oui)
    {
        survol = oui;
        appuye &= oui;
        Invalidate(true);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); Survoler(true); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); Survoler(false); }
    protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); appuye = true; Invalidate(); }
    protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); appuye = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs a)
    {
        Graphics g = a.Graphics;
        float e = Theme.Echelle;
        Color derriere = Parent == null ? BackColor : Parent.BackColor;
        Color fond = genre == Fort ? Theme.Accent : genre == Choisi ? Theme.Eteint : genre == Plat ? derriere : Theme.Carte;
        Color encre = genre == Fort ? Theme.SurAccent : ForeColor == Color.Empty || ForeColor == DefaultForeColor ? Theme.Texte : ForeColor;
        if (!Enabled)
            encre = Theme.Eteint;
        else if (survol)
            fond = genre == Fort ? ControlPaint.Light(fond, 0.25f) : genre == Choisi ? fond : Theme.Survol;
        if (appuye && genre != Choisi)
            fond = ControlPaint.Dark(fond, 0.02f);
        g.Clear(derriere);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        RectangleF bords = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
        using (GraphicsPath p = Theme.Arrondi(bords, 6 * e))
        {
            if (genre != Plat || survol)
                using (Brush b = new SolidBrush(fond))
                    g.FillPath(b, p);
            if (Pointille && !survol)
                using (Pen trait = new Pen(Theme.Eteint) { DashStyle = DashStyle.Dash })
                    g.DrawPath(trait, p);
            if (Focused && ShowFocusCues)
                using (Pen trait = new Pen(genre == Fort ? Theme.Texte : Theme.Accent, 1.5f * e))
                    g.DrawPath(trait, p);
        }

        bool gauche = TextAlign == ContentAlignment.MiddleLeft;
        Rectangle zone = Rectangle.FromLTRB(Padding.Left + (int)(6 * e), 0, Width - Padding.Right - (int)(6 * e), Height);
        TextFormatFlags style = TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | (gauche ? TextFormatFlags.Left : TextFormatFlags.HorizontalCenter);
        if (Image != null && TextImageRelation == TextImageRelation.ImageAboveText)
        {
            Size t = Text == "" ? Size.Empty : TextRenderer.MeasureText(g, Text, Font, new Size(zone.Width, 200), style | TextFormatFlags.WordBreak);
            int ecart = Text == "" ? 0 : (int)(6 * e), haut = (Height - Image.Height - ecart - t.Height) / 2;
            g.DrawImage(Image, (Width - Image.Width) / 2, haut, Image.Width, Image.Height);
            if (Text != "")
                TextRenderer.DrawText(g, Text, Font, new Rectangle(zone.X, haut + Image.Height + ecart, zone.Width, t.Height + 2), encre, style | TextFormatFlags.WordBreak);
            return;
        }
        if (Image != null)
        {
            g.DrawImage(Image, zone.X, (Height - Image.Height) / 2, Image.Width, Image.Height);
            zone = Rectangle.FromLTRB(zone.X + Image.Width + (int)(8 * e), 0, zone.Right, Height);
        }
        if (Detail != null)
        {
            int milieu = Height / 2;
            TextRenderer.DrawText(g, Text, Font, new Rectangle(zone.X, milieu - (int)(20 * e), zone.Width, (int)(20 * e)), encre, style | TextFormatFlags.SingleLine);
            using (Font petite = new Font("Segoe UI", 9f))
                TextRenderer.DrawText(g, Detail, petite, new Rectangle(zone.X, milieu, zone.Width, (int)(18 * e)), Theme.Discret, style | TextFormatFlags.SingleLine);
            return;
        }
        bool plusieurs = Text.Contains("\n") || TextRenderer.MeasureText(g, Text, Font).Width > zone.Width && Height > 44 * e;
        if (plusieurs)
        {
            Size t = TextRenderer.MeasureText(g, Text, Font, new Size(zone.Width, 200), style | TextFormatFlags.WordBreak);
            zone = new Rectangle(zone.X, (Height - t.Height) / 2, zone.Width, t.Height + 2);
        }
        Theme.Ecrire(g, Text, Font, zone, encre, style | (plusieurs ? TextFormatFlags.WordBreak : TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine));
    }
}

// Un thème à choisir : ses couleurs en petit.
class Pastille : Bouton
{
    readonly Palette palette;           // nul : l'image qu'on n'a pas encore choisie
    bool choisie, dessus;

    public Pastille(Palette palette) { this.palette = palette; }

    public bool Choisie { get { return choisie; } set { if (choisie != value) { choisie = value; Invalidate(); } } }

    protected override void OnMouseEnter(EventArgs e) { dessus = true; base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { dessus = false; base.OnMouseLeave(e); }

    protected override void OnPaint(PaintEventArgs a)
    {
        Graphics g = a.Graphics;
        float e = Theme.Echelle;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool photo = palette != null && palette.Nom == Themes.Perso;
        using (GraphicsPath p = Theme.Arrondi(new RectangleF(e, e, Width - 2 * e - 1, Height - 2 * e - 1), 6 * e))
        {
            if (palette != null)
                using (Brush b = new SolidBrush(palette.Creux))
                    g.FillPath(b, p);
            if (photo)
            {
                GraphicsState avant = g.Save();
                g.SetClip(p, CombineMode.Intersect);
                Themes.Remplir(g, new RectangleF(0, 0, Width, Height));
                using (Brush b = new SolidBrush(Color.FromArgb(150, palette.Creux)))        // pour que le nom se lise
                    g.FillRectangle(b, 0, 0, Width, Height);
                g.Restore(avant);
            }
            Color bord = choisie ? Theme.Texte : Focused && ShowFocusCues ? Theme.Accent : dessus ? Theme.Discret : Theme.Eteint;
            using (Pen trait = new Pen(bord, (choisie ? 2 : 1) * e))
            {
                if (palette == null)
                    trait.DashStyle = DashStyle.Dash;
                g.DrawPath(trait, p);
            }
        }
        int x = (int)(10 * e);
        if (palette != null && !photo)
        {
            float r = 9 * e;
            using (Brush b = new SolidBrush(palette.Accent))
                g.FillEllipse(b, x, (Height - r) / 2, r, r);
            x += (int)(15 * e);
        }
        Theme.Ecrire(g, Text, Font, new Rectangle(x, 0, Width - x - (int)(4 * e), Height), palette == null ? Theme.Discret : palette.Texte,
                              TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
    }
}

// Un fond arrondi.
class Carte : Panel
{
    public Carte()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Creux;
    }

    protected override void OnPaintBackground(PaintEventArgs a)
    {
        a.Graphics.Clear(Parent.BackColor);
        a.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = Theme.Arrondi(new RectangleF(0, 0, Width - 1, Height - 1), 10 * Theme.Echelle))
        using (Brush b = new SolidBrush(BackColor))
            a.Graphics.FillPath(b, p);
    }
}

// Une barre qui se remplit : la place prise sur le disque, ou l'avancée d'une tâche.
class Jauge : Control
{
    double part;
    public Color Couleur = Theme.Accent;
    public double Part { get { return part; } set { part = Math.Max(0, Math.Min(1, value)); Invalidate(); } }

    public Jauge() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }

    protected override void OnPaint(PaintEventArgs a)
    {
        Graphics g = a.Graphics;
        g.Clear(Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath p = Theme.Arrondi(new RectangleF(0, 0, Width - 1, Height - 1), Height / 2f))
        using (Brush b = new SolidBrush(Theme.Carte))
            g.FillPath(b, p);
        if (part * Width < Height)
            return;
        using (GraphicsPath p = Theme.Arrondi(new RectangleF(0, 0, (float)(part * (Width - 1)), Height - 1), Height / 2f))
        using (Brush b = new SolidBrush(Couleur))
            g.FillPath(b, p);
    }
}

// Le bouton ON/OFF.
class Interrupteur : Control
{
    bool actif;
    public event EventHandler Bascule;

    public Interrupteur()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        SetStyle(ControlStyles.StandardDoubleClick, false);
        Font = new Font("Segoe UI Semibold", 8f);
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleRole = AccessibleRole.CheckButton;
    }

    public bool Actif
    {
        get { return actif; }
        set
        {
            bool change = actif != value;
            actif = value;
            Invalidate();
            if (change)
                AccessibilityNotifyClients(AccessibleEvents.StateChange, -1);
        }
    }

    // Pour les lecteurs d'écran : une case cochée ou non.
    protected override AccessibleObject CreateAccessibilityInstance() { return new Etat(this); }

    class Etat : ControlAccessibleObject
    {
        readonly Interrupteur bouton;

        public Etat(Interrupteur bouton) : base(bouton) { this.bouton = bouton; }

        public override AccessibleStates State { get { return base.State | (bouton.actif ? AccessibleStates.Checked : AccessibleStates.None); } }

        public override void DoDefaultAction() { bouton.OnClick(EventArgs.Empty); }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Focus();
        Actif = !Actif;
        if (Bascule != null)
            Bascule(this, e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            OnClick(e);
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.Clear(Parent is Bouton ? ((Bouton)Parent).Fond : Parent.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int h = Height - 1, l = Width - 1, bord = Math.Max(3, h / 7), rond = h - 2 * bord;
        using (GraphicsPath piste = Theme.Arrondi(new RectangleF(0, 0, l, h), h / 2f))
        using (Brush couleur = new SolidBrush(actif ? Theme.Accent : Theme.Eteint))
        using (Pen contour = new Pen(Theme.Texte, 1.5f * Theme.Echelle))
        {
            g.FillPath(couleur, piste);
            if (Focused && ShowFocusCues)
                g.DrawPath(contour, piste);
        }
        using (Brush bille = new SolidBrush(actif ? Theme.SurAccent : Color.White))
            g.FillEllipse(bille, actif ? l - h + bord : bord, bord, rond, rond);
        TextRenderer.DrawText(g, actif ? "ON" : "OFF", Font, new Rectangle(actif ? bord : h - bord, 0, l - h, Height), actif ? Theme.SurAccent : Color.White,
                              TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}

// Une question, avec deux réponses. Avec un délai, l'absence de réponse vaut non.
class Boite : Form
{
    public static bool Demander(string titre, string texte, string oui, string non, int secondes)
    {
        using (Boite b = new Boite(titre, texte, oui, non, secondes))
            return b.ShowDialog(ActiveForm) == DialogResult.OK;
    }

    // Un message, sans question.
    public static void Dire(string titre, string texte) { Demander(titre, texte, "OK", null, 0); }

    Boite(string titre, string texte, string oui, string non, int secondes)
    {
        float e = Theme.Echelle;
        Text = Produit.Nom;
        Font = new Font("Segoe UI", 9.75f);
        BackColor = Theme.Fond;
        ForeColor = Theme.Texte;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = ActiveForm == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
        int marge = (int)(24 * e), large = (int)(480 * e);
        int haut;
        using (Graphics g = CreateGraphics())
            haut = TextRenderer.MeasureText(g, texte, Font, new Size(large - 2 * marge, 1000), TextFormatFlags.WordBreak).Height + (int)(8 * e);
        ClientSize = new Size(large, (int)(140 * e) + haut);
        Label t = new Etiquette { Text = titre, Font = new Font("Segoe UI Semibold", 13f), Bounds = new Rectangle(marge, (int)(20 * e), large - 2 * marge, (int)(30 * e)) };
        Label d = new Etiquette { Text = texte, ForeColor = Theme.Discret, Bounds = new Rectangle(marge, (int)(56 * e), large - 2 * marge, haut) };
        Bouton o = new Bouton { Text = oui, Genre = Bouton.Fort, DialogResult = DialogResult.OK }, n = new Bouton { Text = non, DialogResult = DialogResult.Cancel };
        o.SetBounds(large - marge - (int)(130 * e), ClientSize.Height - (int)(56 * e), (int)(130 * e), (int)(36 * e));
        n.SetBounds(o.Left - (int)(140 * e), o.Top, o.Width, o.Height);
        Controls.AddRange(new Control[] { t, d, o, n });
        AcceptButton = o;
        CancelButton = non == null ? o : n;
        n.Visible = non != null;
        if (secondes == 0)
            return;
        Timer minuteur = new Timer { Interval = 1000 };
        minuteur.Tick += delegate
        {
            n.Text = non + " (" + --secondes + ")";
            if (secondes <= 0)
                DialogResult = DialogResult.Cancel;
        };
        n.Text = non + " (" + secondes + ")";
        Shown += delegate { minuteur.Start(); };
        Disposed += delegate { minuteur.Dispose(); };
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Theme.Assombrir(this); }
}

// Le nom d'une touche, comme il est écrit sur le clavier.
static class Touche
{
    public static string Nom(int code)
    {
        if (code == 0)
            return L.T("aucune", "none");
        if (code == 4 || code == 5 || code == 6)
            return code == 4 ? L.T("molette", "wheel") : L.F("souris {0}", "mouse {0}", code - 1);
        uint place = Win.MapVirtualKey((uint)code, 4);
        StringBuilder nom = new StringBuilder(64);
        int l = Win.GetKeyNameText((int)((place & 0xFF) << 16 | ((place & 0xFF00) == 0 ? 0u : 1u << 24)), nom, nom.Capacity);
        return l > 0 ? nom.ToString() : ((Keys)code).ToString();
    }

    // Les claviers à l'américaine n'ont pas la touche « < » à côté de la touche Maj de gauche. Beaucoup de claviers russes non plus.
    public static bool SansChevrons
    {
        get
        {
            string c = InputLanguage.DefaultInputLanguage.Culture.Name;
            return Array.Exists(new string[] { "en-US", "ru", "zh", "ko", "ja", "th", "hi", "he", "ar" }, x => c.StartsWith(x, StringComparison.OrdinalIgnoreCase));
        }
    }
}
