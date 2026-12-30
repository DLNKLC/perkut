using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

// Les couleurs d'un thème, et le décor du bas de la colonne de gauche.
class Palette
{
    public string Nom;                          // dans les réglages
    public Func<string> Titre;                  // à l'écran, dans la langue du moment
    public Color Fond, Creux, Carte, Survol, Filet, Eteint, Texte, Discret, Accent, SurAccent, Bien, Attention, Seconde;
    public Action<Graphics, Palette> Decor;     // dessine dans 270 x 240, le bas étant posé sur les liens du bas. Nul : pas de décor

    // Dans l'ordre : fond, creux, carte, survol, filet, éteint, texte, discret, accent, texte sur l'accent, bien, attention, et une deuxième couleur vive.
    public Palette(string nom, Func<string> titre, string couleurs, Action<Graphics, Palette> decor)
    {
        Nom = nom;
        Titre = titre;
        Decor = decor;
        Color[] c = Array.ConvertAll(couleurs.Split(' '), x => ColorTranslator.FromHtml("#" + x));
        Fond = c[0]; Creux = c[1]; Carte = c[2]; Survol = c[3]; Filet = c[4]; Eteint = c[5]; Texte = c[6];
        Discret = c[7]; Accent = c[8]; SurAccent = c[9]; Bien = c[10]; Attention = c[11]; Seconde = c[12];
    }
}

static class Themes
{
    public const string Perso = "image";

    // La zone allumée est jaune, le reste est éteint : comme à l'écran.
    public static readonly Palette Perkut = new Palette("perkut", () => "Perkut", "16232B 0E181E 22343F 2F4654 263843 49616F EDF3F5 9EB3BD FFC12E 121D24 5EC99A FF8D69 FFC12E", null);

    static Palette mienne;                      // celle de l'image choisie
    static Bitmap photo;

    public static Palette Actuel = Perkut;

    // Ceux qu'on propose, le dernier étant l'image choisie par la personne. Nul s'il n'y en a pas encore.
    public static List<Palette> Tous()
    {
        List<Palette> l = new List<Palette> { Perkut };
        l.Add(Mienne());
        return l;
    }

    // Un nom inconnu, ou un thème de Pro vu depuis Lite : celui de Perkut.
    public static void Choisir(string nom)
    {
        Actuel = Tous().Find(p => p != null && p.Nom == nom) ?? Perkut;
        Theme.Poser(Actuel);
    }

    // ------------------------------------------------ Ton image

    static string Fichier { get { return Produit.Fichier("theme.jpg"); } }

    static Palette Mienne()
    {
        if (mienne != null || !File.Exists(Fichier))
            return mienne;
        try
        {
            using (MemoryStream m = new MemoryStream(File.ReadAllBytes(Fichier)))       // sans garder le fichier ouvert
            using (Image i = Image.FromStream(m))
                photo = new Bitmap(i);
            mienne = Accorder(photo);
        }
        catch (Exception erreur) { Journal.Noter("Image du thème illisible : " + erreur.Message); }
        return mienne;
    }

    // Copie l'image, en plus petit, à côté des réglages : l'originale peut ensuite bouger.
    public static void Prendre(string chemin)
    {
        using (Image i = Image.FromFile(chemin))
        {
            double k = Math.Min(1, Math.Max(810.0 / i.Width, 720.0 / i.Height));         // trois fois la place à remplir, pour les écrans fins
            using (Bitmap b = new Bitmap(Math.Max(1, (int)(i.Width * k)), Math.Max(1, (int)(i.Height * k)), PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.Clear(Perkut.Creux);              // sous une image transparente
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(i, new Rectangle(0, 0, b.Width, b.Height));
                }
                b.Save(Fichier, ImageFormat.Jpeg);
            }
        }
        mienne = null;
    }

    // L'image remplit la place, ce qui dépasse est coupé, et le haut se fond dans la colonne.
    static void Photo(Graphics g, Palette p)
    {
        Remplir(g, new RectangleF(0, 0, 270, 240));
        using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, -1, 270, 92), p.Creux, Color.FromArgb(0, p.Creux), 90f))
            g.FillRectangle(b, 0, 0, 270, 90);
    }

    public static void Remplir(Graphics g, RectangleF zone)
    {
        if (photo == null)
            return;
        float k = Math.Max(zone.Width / photo.Width, zone.Height / photo.Height), l = zone.Width / k, h = zone.Height / k;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(photo, zone, new RectangleF((photo.Width - l) / 2, (photo.Height - h) / 2, l, h), GraphicsUnit.Pixel);
    }

    // Des couleurs accordées à une image : sa teinte la plus présente pour les fonds, sa plus vive pour ce qui est allumé.
    public static Palette Accorder(Bitmap image)
    {
        const int Cases = 24;
        double[] present = new double[Cases], vif = new double[Cases];
        double saturation = 0;
        using (Bitmap petite = new Bitmap(image, 48, 48))
            for (int y = 0; y < 48; y++)
                for (int x = 0; x < 48; x++)
                {
                    Color c = petite.GetPixel(x, y);
                    double s = c.GetSaturation(), l = c.GetBrightness(), franche = s * (1 - Math.Abs(2 * l - 1));       // presque blanc ou presque noir : la teinte ne se voit pas
                    int n = (int)(c.GetHue() / 360 * Cases) % Cases;
                    present[n] += franche * (1 - l) * (1 - l);          // les fonds viennent de ses parties sombres
                    vif[n] += franche * franche * l;                    // et ce qui est allumé, de ses parties claires
                    saturation += franche;
                }
        saturation /= 48 * 48;
        bool grise = saturation < 0.03;         // une photo en noir et blanc : des fonds neutres, et le jaune de Perkut
        int fond = Array.IndexOf(present, Plus(present, -1)), accent = Array.IndexOf(vif, Plus(vif, -1));
        double autre = Plus(vif, fond);         // une autre teinte que les fonds, si elle compte vraiment
        if (autre > Plus(vif, -1) * 0.12)
            accent = Array.IndexOf(vif, autre);
        double t = grise ? 200 : (fond + 0.5) * 360 / Cases, v = (accent + 0.5) * 360 / Cases, f = grise ? 0.05 : Math.Min(0.42, 0.18 + saturation);
        Palette p = new Palette(Perso, () => L.T("Ton image...", "Your image..."), "000000 000000 000000 000000 000000 000000 FFFFFF FFFFFF FFFFFF 000000 5EC99A FF8D69 FFFFFF", Photo);
        p.Texte = De(t, 0.25, 0.96);
        p.Fond = De(t, f, 0.135);
        p.Creux = De(t, f, 0.09);
        p.Carte = De(t, f * 0.9, 0.21);
        p.Survol = De(t, f * 0.9, 0.29);
        p.Filet = De(t, f * 0.9, 0.235);
        double eteint = 0.44;
        while (eteint > 0.2 && Contraste(p.Texte, De(t, f * 0.6, eteint)) < 4.7)        // un texte se pose dessus
            eteint -= 0.01;
        p.Eteint = De(t, f * 0.6, eteint);
        p.Discret = De(t, f * 0.7, 0.75);
        p.Accent = p.Seconde = grise ? Perkut.Accent : Lisible(v, 0.9, p.Carte, 4.6);
        p.SurAccent = De(v, 0.5, 0.08);
        return p;
    }

    // La plus grande valeur, sans regarder une teinte et ses voisines.
    static double Plus(double[] valeurs, int sauf)
    {
        double plus = 0;
        for (int i = 0; i < valeurs.Length; i++)
        {
            int ecart = Math.Abs(i - sauf);
            if ((sauf < 0 || Math.Min(ecart, valeurs.Length - ecart) > 2) && valeurs[i] > plus)
                plus = valeurs[i];
        }
        return plus;
    }

    // Une teinte, assez claire pour se lire sur ce fond.
    static Color Lisible(double teinte, double saturation, Color fond, double contraste)
    {
        double l = 0.58;
        while (l < 0.92 && Contraste(De(teinte, saturation, l), fond) < contraste)
            l += 0.01;
        return De(teinte, saturation, l);
    }

    // Teinte de 0 à 360, saturation et clarté de 0 à 1.
    public static Color De(double t, double s, double l)
    {
        double a = s * Math.Min(l, 1 - l);
        Func<double, int> f = n =>
        {
            double k = (n + t / 30) % 12;
            return (int)Math.Round(255 * (l - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1))));
        };
        return Color.FromArgb(f(0), f(8), f(4));
    }

    // De 1, invisible, à 21, noir sur blanc. Un texte normal demande 4,5.
    public static double Contraste(Color a, Color b)
    {
        double x = Clarte(a) + 0.05, y = Clarte(b) + 0.05;
        return Math.Max(x, y) / Math.Min(x, y);
    }

    static double Clarte(Color c)
    {
        Func<int, double> f = v => v <= 10 ? v / 255.0 / 12.92 : Math.Pow((v / 255.0 + 0.055) / 1.055, 2.4);
        return 0.2126 * f(c.R) + 0.7152 * f(c.G) + 0.0722 * f(c.B);
    }

    // ------------------------------------------------ Le décor de la colonne

    static Bitmap decor;
    static string decorDe = "";

    // Le bas d'une colonne, déjà dessiné. Nul s'il n'y a rien à montrer ou pas assez de place.
    public static Bitmap Decor(int largeur, int hauteur)
    {
        float e = largeur / 270f;
        if (Actuel.Decor == null || hauteur < 110 * e)
            return null;
        int h = Math.Min(hauteur, (int)(240 * e));
        string cle = Actuel.Nom + Actuel.GetHashCode() + " " + largeur + " " + h;
        if (cle == decorDe)
            return decor;
        Bitmap b = new Bitmap(largeur, h);
        using (Graphics g = Graphics.FromImage(b))
        {
            g.Clear(Actuel.Creux);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(0, h - 240 * e);
            g.ScaleTransform(e, e);
            Actuel.Decor(g, Actuel);
            g.ResetTransform();
            if (h < 240 * e)                    // il manque de la place : le haut du dessin s'efface au lieu d'être coupé net
                using (LinearGradientBrush f = new LinearGradientBrush(new RectangleF(0, -1, largeur, 34 * e + 1), Actuel.Creux, Color.FromArgb(0, Actuel.Creux), 90f))
                    g.FillRectangle(f, 0, 0, largeur, 34 * e);
        }
        decorDe = cle;
        return decor = b;
    }
}
