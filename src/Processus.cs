using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

// Ce que font les programmes ouverts, comme dans le Gestionnaire des tâches. Windows donne tout
// d'un seul coup : aucun programme n'est ouvert pour ça, et surtout pas un jeu.
class Processus
{
    public long Numero, Lance, Travail, Memoire;        // travail en dix-millionièmes de seconde, mémoire en octets
    public string Nom;

    static readonly string[,] DeWindows =
    {
        { "MsMpEng", "L'antivirus de Windows", "Windows antivirus" }, { "SearchIndexer", "La recherche de Windows", "Windows Search" },
        { "TiWorker", "Windows Update", "Windows Update" }, { "TrustedInstaller", "Windows Update", "Windows Update" }, { "MoUsoCoreWorker", "Windows Update", "Windows Update" },
        { "svchost", "Un service de Windows", "A Windows service" }, { "WmiPrvSE", "Un service de Windows", "A Windows service" },
        { "explorer", "L'Explorateur Windows", "File Explorer" }, { "vmmem", "Une machine virtuelle", "A virtual machine" },
        { "MemCompression", "Windows", "Windows" }, { "dwm", "L'affichage de Windows", "Windows display" }, { "System", "Windows", "Windows" }
    };

    // Un tableau où chaque fiche donne la distance de la suivante.
    public static List<Processus> Tous()
    {
        List<Processus> l = new List<Processus>();
        int taille = 1 << 20, longueur, resultat;
        IntPtr tampon = Marshal.AllocHGlobal(taille);
        try
        {
            while ((resultat = Win.NtQuerySystemInformation(5, tampon, taille, out longueur)) == unchecked((int)0xC0000004) && taille < 1 << 26)
            {
                Marshal.FreeHGlobal(tampon);
                tampon = IntPtr.Zero;
                tampon = Marshal.AllocHGlobal(taille = Math.Max(taille * 2, longueur + 65536));
            }
            int p = IntPtr.Size, suite = resultat == 0 ? 1 : 0;
            for (long x = tampon.ToInt64(); suite != 0; x += suite)
            {
                IntPtr fiche = new IntPtr(x);
                suite = Marshal.ReadInt32(fiche, 0);
                int lettres = (ushort)Marshal.ReadInt16(fiche, 0x38) / 2;
                IntPtr texte = Marshal.ReadIntPtr(fiche, 0x38 + p);
                string nom = lettres == 0 || texte == IntPtr.Zero ? "" : Marshal.PtrToStringUni(texte, lettres);
                l.Add(new Processus
                {
                    Numero = Marshal.ReadIntPtr(fiche, p == 8 ? 0x50 : 0x44).ToInt64(), Lance = Marshal.ReadInt64(fiche, 0x20),
                    Travail = Marshal.ReadInt64(fiche, 0x28) + Marshal.ReadInt64(fiche, 0x30), Memoire = Marshal.ReadInt64(fiche, 8),
                    Nom = nom.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? nom.Substring(0, nom.Length - 4) : nom
                });
            }
        }
        finally { Marshal.FreeHGlobal(tampon); }
        return l;
    }

    // Son nom pour les gens. Le numéro est celui d'un de ses processus.
    public static string Titre(string nom, long numero)
    {
        for (int i = 0; i < DeWindows.GetLength(0); i++)
            if (nom.StartsWith(DeWindows[i, 0], StringComparison.OrdinalIgnoreCase))
                return L.T(DeWindows[i, 1], DeWindows[i, 2]);
        string chemin = numero == 0 ? null : Fenetres.Chemin((uint)numero);
        return chemin == null ? nom : Fenetres.Titre(chemin);
    }
}
