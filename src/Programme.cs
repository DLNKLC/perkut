// Perkut
// Copyright (C) 2026 Perkut. Licence GPL, version 3 ou suivante : voir le fichier LICENSE.
//
// Le scan mesure les pièces et les réglages du PC qui comptent pour jouer, et compare chacun à ce qu'il peut donner.
//
// Pour chaque jeu de la liste, tant qu'il est ouvert :
//   - il prend la taille et la place choisies à l'écran ;
//   - l'écran s'assombrit autour de lui quand on joue ;
//   - les apps choisies se placent à côté, seulement si elles sont ouvertes ;
//   - une touche gardée enfoncée montre les côtés sans quitter le jeu ;
//   - Wallpaper Engine se met en pause.
//
// Rien n'est lu, modifié ou dessiné dans les jeux : le programme regarde seulement quelle fenêtre est au
// premier plan et où elle se trouve, et demande à Windows si les touches choisies sont enfoncées.
// Il modifie les options de lancement de CS2 et les fichiers d'options de LoL et de Valorant, uniquement quand on clique.

using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: AssemblyTitle("Perkut")]
[assembly: AssemblyProduct("Perkut " + Produit.Edition)]
[assembly: AssemblyCopyright("© 2026 Perkut")]
[assembly: AssemblyVersion(Produit.Version + ".0.0")]
[assembly: AssemblyFileVersion(Produit.Version + ".0.0")]

static class Programme
{
    [STAThread]
    static void Main(string[] options)
    {
        string option = options.Length == 0 ? "" : options[0];
        if (option == "/nvidia")            // une question au pilote, dans un processus à part
        {
            Win.SetErrorMode(3);
            try { Nvidia.Repondre(options); }
            catch (Exception) { }
            return;
        }
        bool premier;
        using (EventWaitHandle appel = new EventWaitHandle(false, EventResetMode.AutoReset, Produit.Nom + " - ouvrir", out premier))
        using (EventWaitHandle fin = new EventWaitHandle(false, EventResetMode.AutoReset, Produit.Nom + " - quitter"))
        {
            if (option == "/quitter")       // demandé par l'installateur
            {
                if (!premier)
                    fin.Set();
                return;
            }
            if (!premier)                   // déjà lancé : on lui demande d'afficher sa fenêtre
            {
                Win.AllowSetForegroundWindow(-1);
                appel.Set();
                return;
            }
            Win.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (envoyeur, e) => Journal.Noter("Erreur : " + e.Exception);
            Directory.CreateDirectory(Produit.Dossier);
            Application.Run(new Moteur(appel, fin, option != "/demarrage"));
        }
    }
}
