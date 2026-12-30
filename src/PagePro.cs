using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

// Ce que la version Pro ajoute.
partial class Fenetre
{
    void CreerPro()
    {
        Page(pagePro, "Perkut Pro", L.T("En cours de travail : elle n'est pas encore à télécharger. Voici ce qu'elle ajoutera.", "In the works: not available to download yet. Here is what it will add."));
        string[,] promesses =
        {
            { "Les réglages du scan en un clic", "The scan's settings in one click", "Tout se règle d'un coup, et tout s'annule d'un coup.", "Everything is set in one go, and undone in one go." },
            { "D'où vient chaque accroc", "Where each hiccup comes from", "Le PC, ta box ou Internet : le bilan de la partie le dit, avec l'heure.", "The PC, your router or the Internet: the session report tells you, with the time." },
            { "Un tableau de bord à côté du jeu", "A dashboard beside the game", "Images par seconde, température, mémoire et réseau. Jamais par-dessus le jeu.", "Frames per second, temperature, memory and network. Never on top of the game." },
            { "Un PC qui reste réglé", "A PC that stays set up", "Perkut te prévient quand une mise à jour change un réglage, et fait de la place sur le disque.", "Perkut tells you when an update changes a setting, and frees up space on the drive." },
            { "Plusieurs apps par côté", "Several apps per side", "Une touche change l'app affichée à côté du jeu, sans en sortir.", "One key switches the app shown beside the game, without leaving it." }
        };
        int y = 104;
        for (int i = 0; i < promesses.GetLength(0); i++)
        {
            Ecrire(pagePro, "+", 30, y - 4, 28, 30, Theme.Accent).Font = new Font("Segoe UI Semibold", 15f);
            Ecrire(pagePro, L.T(promesses[i, 0], promesses[i, 1]), 66, y, 600, 24, Theme.Texte).Font = new Font("Segoe UI Semibold", 11.5f);
            Ecrire(pagePro, L.T(promesses[i, 2], promesses[i, 3]), 66, y + 27, 600, 22, Theme.Discret);
            y += 74;
        }
        Ecrire(pagePro, L.T("Elle gardera tes jeux et tes réglages. Lite reste gratuite.", "It will keep your games and settings. Lite stays free."), 28, y + 10, 660, 24, Theme.Texte);
        if (Produit.Depot == "")
            return;
        Bouton suivre = Creer(pagePro, L.T("Suivre le projet", "Follow the project"), 28, y + 48, 170, 38);
        suivre.Genre = Bouton.Fort;
        suivre.Click += delegate { using (Process.Start(new ProcessStartInfo("https://github.com/" + Produit.Depot) { UseShellExecute = true })) { } };
    }
}
