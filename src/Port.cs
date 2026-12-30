using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

// Ce que Windows sait de la carte graphique une fois branchée : la largeur de son port, la mémoire qu'elle ouvre
// au processeur, et qui organise son travail. Les mêmes lectures que le Gestionnaire de périphériques, sans rien changer.
static class Port
{
    [StructLayout(LayoutKind.Sequential)]
    struct CLE { public Guid Famille; public uint Numero; }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Locate_DevNodeW(out uint appareil, string numero, uint options);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Parent(out uint parent, uint appareil, uint options);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_Device_IDW(uint appareil, StringBuilder numero, int longueur, uint options);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)] static extern int CM_Get_DevNode_PropertyW(uint appareil, ref CLE cle, out uint genre, out uint valeur, ref int taille, uint options);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_First_Log_Conf(out IntPtr conf, uint appareil, uint options);
    [DllImport("cfgmgr32.dll")] static extern int CM_Free_Log_Conf_Handle(IntPtr conf);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Next_Res_Des(out IntPtr suivante, IntPtr ici, uint cherchee, out uint genre, uint options);
    [DllImport("cfgmgr32.dll")] static extern int CM_Free_Res_Des_Handle(IntPtr ressource);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Res_Des_Data_Size(out int taille, IntPtr ressource, uint options);
    [DllImport("cfgmgr32.dll")] static extern int CM_Get_Res_Des_Data(IntPtr ressource, byte[] donnees, int taille, uint options);

    // ------------------------------------------------ La largeur du port

    // Combien de voies sont utilisées, et combien la carte en a : « 4/16 ». Nul si Windows ne le dit pas.
    public static string Voies(string appareil)
    {
        uint ici, parent;
        if (CM_Locate_DevNodeW(out ici, appareil, 0) != 0)
            return null;
        // Les Radeon ont un petit aiguillage entre le port et la puce : c'est lui qui est branché sur la carte mère.
        if (appareil.StartsWith("PCI\\VEN_1002", StringComparison.OrdinalIgnoreCase))
            for (int i = 0; i < 3 && CM_Get_Parent(out parent, ici, 0) == 0 && Numero(parent).StartsWith("PCI\\VEN_1002", StringComparison.OrdinalIgnoreCase); i++)
                ici = parent;
        uint utilisees = Lire(ici, 10), possibles = Lire(ici, 12);
        return utilisees == 0 || possibles == 0 || utilisees > 32 || possibles > 32 ? null : utilisees + "/" + possibles;
    }

    static string Numero(uint appareil)
    {
        StringBuilder t = new StringBuilder(256);
        return CM_Get_Device_IDW(appareil, t, t.Capacity, 0) == 0 ? t.ToString() : "";
    }

    static uint Lire(uint appareil, uint numero)
    {
        CLE cle = new CLE { Famille = new Guid("3AB22E31-8264-4B4E-9AF5-A8D2D8E33E62"), Numero = numero };
        uint genre, valeur;
        int taille = 4;
        return CM_Get_DevNode_PropertyW(appareil, ref cle, out genre, out valeur, ref taille, 0) == 0 && taille == 4 ? valeur : 0;
    }

    // ------------------------------------------------ Resizable BAR

    // La plus grande fenêtre sur sa mémoire que la carte ouvre au processeur, en octets. 256 Mo d'habitude,
    // presque toute sa mémoire avec Resizable BAR. 0 si Windows ne le dit pas.
    public static long Fenetre(string appareil)
    {
        uint ici, genre;
        IntPtr conf, ressource, suivante;
        long plusGrande = 0;
        if (CM_Locate_DevNodeW(out ici, appareil, 0) != 0 || CM_Get_First_Log_Conf(out conf, ici, 2) != 0)
            return 0;
        for (int r = CM_Get_Next_Res_Des(out ressource, conf, 0, out genre, 0); r == 0; ressource = suivante)
        {
            int taille;
            if ((genre == 1 || genre == 7) && CM_Get_Res_Des_Data_Size(out taille, ressource, 0) == 0 && taille >= 24)     // une zone de mémoire, petite ou grande
            {
                byte[] d = new byte[taille];
                if (CM_Get_Res_Des_Data(ressource, d, taille, 0) == 0)
                    plusGrande = Math.Max(plusGrande, BitConverter.ToInt64(d, 16) - BitConverter.ToInt64(d, 8) + 1);
            }
            r = CM_Get_Next_Res_Des(out suivante, ressource, 0, out genre, 0);
            CM_Free_Res_Des_Handle(ressource);
        }
        CM_Free_Log_Conf_Handle(conf);
        return plusGrande;
    }

    // Les cartes qui savent s'en servir : GeForce RTX 30 et suivantes, Radeon RX 6000 et suivantes, Intel Arc.
    public static bool Extensible(string carte)
    {
        return Regex.IsMatch(carte, @"RTX\s*(PRO\s*)?[3-9]0\d0|RX\s*[6-9]\d{3}|Arc.*\b[AB]\d{3}\b", RegexOptions.IgnoreCase);
    }

    // ------------------------------------------------ Ce que dit le pilote d'affichage

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct OUVERTURE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Ecran;
        public uint Carte;
        public uint NumeroBas, NumeroHaut, Source;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct QUESTION { public uint Carte, Genre; public IntPtr Reponse; public int Taille; }

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] static extern int D3DKMTOpenAdapterFromGdiDisplayName(ref OUVERTURE o);
    [DllImport("gdi32.dll")] static extern int D3DKMTQueryAdapterInfo(ref QUESTION q);
    [DllImport("gdi32.dll")] static extern int D3DKMTCloseAdapter(ref uint carte);

    // Pose une question au pilote de la carte qui affiche l'écran principal. Faux s'il ne sait pas répondre.
    static bool Demander(uint genre, byte[] reponse)
    {
        OUVERTURE o = new OUVERTURE { Ecran = EcranPrincipal() };
        if (o.Ecran == "" || D3DKMTOpenAdapterFromGdiDisplayName(ref o) != 0)
            return false;
        IntPtr p = Marshal.AllocHGlobal(reponse.Length);
        try
        {
            Marshal.Copy(reponse, 0, p, reponse.Length);
            QUESTION q = new QUESTION { Carte = o.Carte, Genre = genre, Reponse = p, Taille = reponse.Length };
            if (D3DKMTQueryAdapterInfo(ref q) != 0)
                return false;
            Marshal.Copy(p, reponse, 0, reponse.Length);
            return true;
        }
        finally
        {
            Marshal.FreeHGlobal(p);
            D3DKMTCloseAdapter(ref o.Carte);
        }
    }

    static string EcranPrincipal()
    {
        Win.AFFICHAGE carte = new Win.AFFICHAGE();
        carte.Taille = Marshal.SizeOf(typeof(Win.AFFICHAGE));
        for (uint i = 0; Win.EnumDisplayDevices(null, i, ref carte, 0); i++)
            if ((carte.Etat & 4) != 0)
                return carte.Nom;
        return "";
    }

    // La planification matérielle de la carte graphique : vrai, faux, ou nul si elle ne sait pas la faire.
    public static bool? Planifiee
    {
        get
        {
            byte[] r = new byte[4];
            return !Demander(70, r) || (r[0] & 1) == 0 ? null : (bool?)((r[0] & 2) != 0);
        }
    }

    // Sa température en °C, pour les cartes qui ne sont pas des NVIDIA. 0 si le pilote ne la donne pas.
    public static int Chaleur
    {
        get
        {
            byte[] r = new byte[64];
            int dixiemes = Demander(62, r) ? BitConverter.ToInt32(r, 56) : 0;
            return dixiemes > 0 && dixiemes < 1500 ? dixiemes / 10 : 0;
        }
    }
}
