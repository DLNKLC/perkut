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

// Une fenêtre cachée que Windows prévient quand une autre clignote dans la barre des tâches.
class Oreille : NativeWindow
{
    readonly int message;
    readonly Action<IntPtr> appeler;

    public Oreille(Action<IntPtr> appeler)
    {
        this.appeler = appeler;
        CreateParams cachee = new CreateParams();
        cachee.Caption = Produit.Nom + ", alertes";
        CreateHandle(cachee);
        message = Win.RegisterWindowMessage("SHELLHOOK");
        Win.RegisterShellHookWindow(Handle);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == message && m.WParam.ToInt64() == 0x8006)
        {
            try { appeler(m.LParam); }
            catch (Exception erreur) { Journal.Noter("Erreur : " + erreur.Message); }
        }
        base.WndProc(ref m);
    }
}

// Un message en grand, qui s'efface tout seul et ne prend jamais la main.
class Banniere : Form
{
    public Banniere(string titre, string texte, string chemin, Action clic, string bouton, Action action)
    {
        float e = Theme.Echelle;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        BackColor = Theme.Carte;
        int hautTexte = 26 * texte.Split('\n').Length, haut = 78 + hautTexte + (bouton == null ? 0 : 48);
        Size = new Size((int)(480 * e), (int)(haut * e));
        Text = titre;

        Panel trait = new Panel();
        trait.BackColor = Theme.Accent;
        trait.SetBounds(0, 0, (int)(5 * e), Height);
        Controls.Add(trait);
        int x = (int)(26 * e);
        try
        {
            PictureBox image = new PictureBox();
            using (Icon i = Icon.ExtractAssociatedIcon(chemin))
                image.Image = i.ToBitmap();
            image.SizeMode = PictureBoxSizeMode.Zoom;
            image.SetBounds(x, (int)(30 * e), (int)(44 * e), (int)(44 * e));
            Controls.Add(image);
            x += (int)(62 * e);
        }
        catch (Exception) { }           // pas d'icône : le texte suffit
        Ecrire(titre, x, (int)(20 * e), (int)(30 * e), 14f, "Segoe UI Semibold", Theme.Texte);
        Ecrire(texte, x, (int)(54 * e), (int)(hautTexte * e), 10.5f, "Segoe UI", Theme.Discret);
        foreach (Control c in Controls)
            c.Click += delegate { OnClick(EventArgs.Empty); };
        if (bouton != null)
        {
            Bouton b = new Bouton();
            b.Text = bouton;
            b.Genre = Bouton.Fort;
            b.BackColor = BackColor;
            b.Font = new Font("Segoe UI", 9.75f);
            b.SetBounds(x, (int)((62 + hautTexte) * e), (int)(230 * e), (int)(34 * e));
            b.Click += delegate { Close(); action(); };
            Controls.Add(b);
        }
        Click += delegate
        {
            Close();
            if (clic != null)
                clic();
        };

        System.Windows.Forms.Timer minuteur = new System.Windows.Forms.Timer();
        minuteur.Interval = bouton == null ? 12000 : 20000;
        minuteur.Tick += delegate { Close(); };
        minuteur.Start();
        Disposed += delegate { minuteur.Dispose(); };
    }

    void Ecrire(string texte, int x, int y, int h, float taille, string police, Color couleur)
    {
        Label l = new Etiquette();
        l.Text = texte;
        l.AutoEllipsis = true;
        l.Font = new Font(police, taille);
        l.ForeColor = couleur;
        l.SetBounds(x, y, Width - x - 16, h);
        Controls.Add(l);
    }

    public void Montrer(Rectangle zone)
    {
        Location = new Point(zone.Left + (zone.Width - Width) / 2, zone.Top + zone.Height / 5);
        int arrondi = 2;
        try { Win.DwmSetWindowAttribute(Handle, 33, ref arrondi, 4); }
        catch (Exception) { }
        Show();
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ExStyle |= 0x8 | 0x80 | 0x8000000;        // toujours devant, absente d'Alt+Tab, ne prend pas la main
            return p;
        }
    }
}
