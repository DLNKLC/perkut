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

// Une bande noire transparente, toujours devant et qui ne devient jamais active. Les clics la traversent, sauf si c'est un bouclier.
class Voile : Form
{
    public Rectangle Zone;
    readonly bool traversable;
    Rectangle affichee;
    IntPtr sous;                // la fenêtre qui reste devant le voile, ou rien pour qu'il soit devant tout
    byte noirceur;

    public event Action<bool> Touche;       // la souris est arrivée dessus ; vrai si c'est un clic. Seulement pour un bouclier

    public Voile() : this(true) { }

    public Voile(bool traversable)
    {
        this.traversable = traversable;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        BackColor = Color.Black;
        Text = Produit.Nom + ", voile";
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams p = base.CreateParams;
            p.ExStyle |= 0x8            // toujours devant
                       | (traversable ? 0x20 : 0)       // les clics passent à travers
                       | 0x80           // absent d'Alt+Tab
                       | 0x80000        // transparence
                       | 0x8000000;     // ne prend jamais la main
            return p;
        }
    }

    // Sur un bouclier, le curseur ne se voit pas.
    static readonly Cursor Aucun = new Cursor(new Bitmap(16, 16).GetHicon());

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (!traversable)
            Cursor = Aucun;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (Touche != null)
            Touche(false);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (Touche != null)
            Touche(true);
    }

    public void Afficher(byte valeur) { Afficher(valeur, IntPtr.Zero); }

    public void Afficher(byte valeur, IntPtr sous)
    {
        if (Zone.Width <= 0 || Zone.Height <= 0)
            valeur = 0;
        if (valeur == noirceur && Zone == affichee && sous == this.sous)
            return;
        if (valeur != noirceur)
            Win.SetLayeredWindowAttributes(Handle, 0, valeur, 2);
        if (valeur == 0)
            Win.ShowWindow(Handle, 0);
        else if (noirceur == 0 || Zone != affichee || sous != this.sous)
            Win.SetWindowPos(Handle, sous == IntPtr.Zero ? new IntPtr(-1) : sous, Zone.X, Zone.Y, Zone.Width, Zone.Height, 0x10 | 0x40);
        noirceur = valeur;
        this.sous = sous;
        affichee = Zone;
    }
}
