using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// Ce qui aide à comprendre un problème : les versions, les pièces du PC et la fin du journal.
static class Rapport
{
    const int Limite = 4500;                    // GitHub refuse les adresses plus longues quand il faut d'abord se connecter

    static string Page { get { return "https://github.com/" + Produit.Depot + "/issues"; } }

    // En anglais, quelle que soit la langue de l'app.
    public static string Pc(Scan scan)
    {
        const string Cle = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion";
        int n;
        int.TryParse(Registre.Machine(Cle, "CurrentBuildNumber") as string, out n);
        Rectangle e = Screen.PrimaryScreen.Bounds;
        int hz, maximum;
        bool connue = Affichage.Frequences(out hz, out maximum);
        List<string> l = new List<string>
        {
            Produit.Nom + " " + Produit.Edition + " " + Produit.Version + ", " + L.Actuelle.Code,
            ("Windows " + (n >= 22000 ? "11 " : "10 ") + Registre.Machine(Cle, "DisplayVersion")).TrimEnd() + " (" + n + ")",
            "Screen: " + (Moniteur.Principal.Nom + " ").TrimStart() + e.Width + " x " + e.Height + (connue ? ", " + hz + " Hz" : "") + ", " + Math.Round(Theme.Echelle * 100) + "%"
        };
        if (scan.Pc != "")
            l.Add("PC: " + scan.Pc);
        return string.Join(Environment.NewLine, l.ToArray());
    }

    // Les dernières lignes du journal, sans le nom de la personne ni celui du PC.
    public static string FinDuJournal(int combien)
    {
        try
        {
            string[] lignes = File.ReadAllLines(Produit.Fichier("journal.txt"));
            string t = string.Join(Environment.NewLine, lignes, Math.Max(0, lignes.Length - combien), Math.Min(combien, lignes.Length));
            t = Regex.Replace(t, Regex.Escape(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)), "%USERPROFILE%", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            foreach (string nom in new string[] { Environment.UserName, Environment.MachineName })
                if (nom.Length > 2)
                    t = Regex.Replace(t, @"\b" + Regex.Escape(nom) + @"\b", "...", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            return t;
        }
        catch (IOException) { return ""; }
    }

    // Le formulaire de GitHub, déjà rempli. Le journal prend la place qui reste : ses lignes les plus récentes.
    // Faux si le texte lui-même est trop long : il faut alors le coller à la main.
    public static bool Adresse(string quoi, string pc, string journal, out string adresse)
    {
        string titre = quoi.Trim().Split('\r', '\n')[0];
        adresse = Page + "/new?template=probleme.yml&title=" + Uri.EscapeDataString(titre.Length > 70 ? titre.Substring(0, 70).TrimEnd() + "..." : titre) + "&pc=" + Uri.EscapeDataString(pc);
        string texte = "&probleme=" + Uri.EscapeDataString(quoi.Trim());
        if (adresse.Length + texte.Length > Limite)
            return false;
        adresse += texte;
        string fin = "";
        string[] lignes = journal.Split(new string[] { Environment.NewLine }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = lignes.Length - 1; i >= 0; i--)
        {
            string plus = Uri.EscapeDataString(lignes[i] + (fin == "" ? "" : "\n")) + fin;
            if (adresse.Length + plus.Length + 9 > Limite)
                break;
            fin = plus;
        }
        adresse += fin == "" ? "" : "&journal=" + fin;
        return true;
    }

    public static void Ouvrir(string adresse)
    {
        // Windows n'ouvre pas lui-même une adresse très longue : une petite page y mène.
        if (adresse.Length > 2000)
        {
            string page = Produit.Fichier("signaler.html"), lien = adresse.Replace("&", "&amp;");
            File.WriteAllText(page, "<!DOCTYPE html><meta charset=\"utf-8\"><title>" + Produit.Nom + "</title><meta http-equiv=\"refresh\" content=\"0;url=" + lien + "\"><p><a href=\"" + lien + "\">GitHub</a></p>", Encoding.UTF8);
            adresse = page;
        }
        using (Process.Start(new ProcessStartInfo(adresse) { UseShellExecute = true })) { }
    }

    public static void OuvrirLaListe() { Ouvrir(Page + "?q=is%3Aissue"); }
}

// Signaler un problème : on écrit, on relit tout ce qui partira, et c'est sur GitHub qu'on l'envoie. Rien ne part d'ici.
class Signalement : Form
{
    readonly TextBox quoi, joint;
    readonly string pc;
    readonly Label note;

    public Signalement(Moteur mode)
    {
        pc = Rapport.Pc(mode.Scan);
        Text = L.T("Signaler un problème", "Report a problem");
        Font = new Font("Segoe UI", 9.75f);
        BackColor = Theme.Fond;
        ForeColor = Theme.Texte;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(P(600), P(596));

        Ecrire(Text, 24, 18, 552, 30, new Font("Segoe UI Semibold", 13f), Theme.Texte);
        Ecrire(L.T("Que faisais-tu, et qu'as-tu vu ? Écris dans ta langue.", "What were you doing, and what did you see? Write in your own language."), 24, 50, 552, 22, Font, Theme.Discret);
        quoi = Zone(80, 128);
        quoi.AccessibleName = Text;

        Ecrire(L.T("Ce qui part avec ton message", "What goes with your message"), 24, 226, 552, 24, new Font("Segoe UI Semibold", 10.5f), Theme.Texte);
        Ecrire(L.T("Ton PC et ce que Perkut a noté, sans ton nom. Enlève ce que tu veux.", "Your PC and what Perkut logged, without your name. Remove anything you like."), 24, 250, 552, 22, Font, Theme.Discret);
        joint = Zone(280, 176);
        joint.Font = new Font("Consolas", 8.5f);
        joint.WordWrap = false;
        joint.ScrollBars = ScrollBars.Both;
        joint.Text = pc + Environment.NewLine + Environment.NewLine + Rapport.FinDuJournal(60);
        joint.AccessibleName = L.T("Ce qui part avec ton message", "What goes with your message");

        note = Ecrire(L.T("La suite se passe sur GitHub, une page publique : rien ne part avant que tu l'envoies là-bas. Il faut un compte GitHub, gratuit.",
                          "The rest happens on GitHub, a public page: nothing is sent until you submit it there. You need a free GitHub account."), 24, 474, 552, 44, Font, Theme.Discret);
        Bouton liste = Creer(L.T("Problèmes déjà signalés", "Problems already reported"), 16, 180, Bouton.Plat), copier = Creer(L.T("Copier", "Copy"), 246, 110, Bouton.Normal), suite = Creer(L.T("Continuer sur GitHub", "Continue on GitHub"), 364, 212, Bouton.Fort);
        liste.ForeColor = Theme.Discret;
        liste.Click += delegate { Essayer(Rapport.OuvrirLaListe); };
        copier.Click += delegate
        {
            if (Copier(quoi.Text.Trim() + Environment.NewLine + Environment.NewLine + joint.Text))
                Dire(L.T("C'est copié.", "Copied."));
        };
        suite.Click += delegate { Continuer(); };
        Shown += delegate { quoi.Focus(); };
    }

    void Continuer()
    {
        if (quoi.Text.Trim() == "")
        {
            Dire(L.T("Écris d'abord ce qui s'est passé.", "Write what happened first."));
            quoi.Focus();
            return;
        }
        // Le PC d'abord, puis une ligne vide, puis le journal : on suit ce que la personne a laissé.
        string[] v = Regex.Split(joint.Text, @"(?:\r?\n){2,}", RegexOptions.None);
        string adresse;
        bool tout = Rapport.Adresse(quoi.Text, v[0], string.Join(Environment.NewLine, v, 1, v.Length - 1), out adresse);
        if (!tout && Copier(quoi.Text.Trim()))
            Dire(L.T("Ton texte est long : il est copié, colle-le dans la première case.", "Your text is long: it is copied, paste it in the first box."));
        Essayer(delegate { Rapport.Ouvrir(adresse); });
        if (tout)
            Close();
    }

    void Essayer(MethodInvoker action)
    {
        try { action(); }
        catch (Exception erreur) { Dire(L.F("Impossible d'ouvrir : {0}", "Cannot open: {0}", erreur.Message)); }
    }

    bool Copier(string texte)
    {
        try
        {
            Clipboard.SetText(texte);
            return true;
        }
        catch (Exception erreur) { Dire(L.F("Impossible de copier : {0}", "Cannot copy: {0}", erreur.Message)); }      // une autre app tient le presse-papiers
        return false;
    }

    void Dire(string texte)
    {
        note.ForeColor = Theme.Texte;
        note.Text = texte;
    }

    static int P(int pixels) { return (int)Math.Round(pixels * Theme.Echelle); }

    Label Ecrire(string texte, int x, int y, int l, int h, Font police, Color couleur)
    {
        Label e = new Etiquette { Text = texte, Font = police, ForeColor = couleur, Bounds = new Rectangle(P(x), P(y), P(l), P(h)) };
        Controls.Add(e);
        return e;
    }

    Bouton Creer(string texte, int x, int l, int genre)
    {
        Bouton b = new Bouton { Text = texte, Genre = genre, Bounds = new Rectangle(P(x), P(540), P(l), P(38)) };
        Controls.Add(b);
        return b;
    }

    TextBox Zone(int y, int h)
    {
        Carte c = new Carte { BackColor = Theme.Creux, Bounds = new Rectangle(P(24), P(y), P(552), P(h)) };
        TextBox t = new TextBox { Multiline = true, AcceptsReturn = true, BorderStyle = BorderStyle.None, BackColor = Theme.Creux, ForeColor = Theme.Texte, ScrollBars = ScrollBars.Vertical, MaxLength = 20000 };
        t.SetBounds(P(12), P(10), P(530), P(h - 20));
        c.Controls.Add(t);
        Controls.Add(c);
        return t;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.Assombrir(this, quoi, joint);
    }
}
