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

static class Win
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Gauche, Haut, Droite, Bas; }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT { public int X, Y; }

    public delegate bool PourChaque(IntPtr fenetre, IntPtr inutile);

    // Un écran ou une carte graphique
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct AFFICHAGE
    {
        public int Taille;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Nom;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public int Etat;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Numero;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Cle;
    }

    // Un mode d'affichage
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Nom;
        public ushort Version, Pilote, Taille, Extra;
        public uint Champs;
        public int X, Y;
        public uint Orientation, Sortie;
        public short Couleur, Duplex, ResolutionY, Police, Assemblage;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Formulaire;
        public ushort Pouce;
        public uint Couleurs, Largeur, Hauteur, Options, Frequence, a, b, c, d, e, f, g, h;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct COURANT { public byte Secteur, Batterie, Charge, Economie; public int Reste, Pleine; }

    // La structure n'est alignée que sur 4 octets en 32 bits ; l'app tourne en 64 bits.
    [StructLayout(LayoutKind.Sequential)]
    public struct CORBEILLE { public int Taille; public long Octets, Nombre; }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplayDevices(string carte, uint numero, ref AFFICHAGE a, uint options);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettings(string carte, int numero, ref MODE m);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int ChangeDisplaySettingsEx(string carte, ref MODE m, IntPtr f, uint options, IntPtr inutile);
    [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out COURANT c);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHQueryRecycleBin(string disque, ref CORBEILLE c);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern int SHEmptyRecycleBin(IntPtr f, string disque, uint options);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int numero);
    [StructLayout(LayoutKind.Sequential)]
    public struct ENTREE { public uint Taille, Moment; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MODERATION { public uint Version, Reglage, Etat; }

    [StructLayout(LayoutKind.Sequential)]
    public struct BARRE { public int Taille; public IntPtr Fenetre; public uint Message, Bord; public RECT Zone; public IntPtr Option; }

    [StructLayout(LayoutKind.Sequential)]
    public struct CHALEUR { public int Version, Capteur, Degres; }

    [StructLayout(LayoutKind.Sequential)]
    public struct MEMOIRE { public uint Taille, Remplissage; public ulong Totale, Libre, c, d, e, f, g; }

    // Une question sur un disque, et sa réponse.
    [StructLayout(LayoutKind.Sequential)]
    public struct QUESTION { public int Propriete, Genre, Suite; }

    [StructLayout(LayoutKind.Sequential)]
    public struct REPONSE { public int Version, Taille; public byte Oui; }

    [StructLayout(LayoutKind.Sequential)]
    public struct REMANENTES { public int Taille, Options; }

    // Le curseur de la souris : sa place, et s'il se voit.
    [StructLayout(LayoutKind.Sequential)]
    public struct CURSEUR { public int Taille, Etat; public IntPtr Dessin; public POINT Place; }

    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int touche);
    [DllImport("user32.dll")] public static extern bool GetCursorInfo(ref CURSEUR c);
    [DllImport("user32.dll")] public static extern bool GetClipCursor(out RECT r);
    [DllImport("user32.dll")] public static extern bool ClipCursor(ref RECT r);
    [DllImport("user32.dll")] public static extern bool ClipCursor(IntPtr rien);
    [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint ms);
    [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint ms);
    [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint touche, uint genre);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetKeyNameText(int code, StringBuilder nom, int longueur);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string classe, string titre);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessageTimeout(IntPtr f, uint message, IntPtr w, string l, uint options, uint attente, out IntPtr resultat);
    [DllImport("shell32.dll")] public static extern IntPtr SHAppBarMessage(uint message, ref BARRE b);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr f);
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref ENTREE e);
    [DllImport("user32.dll")] public static extern bool RegisterShellHookWindow(IntPtr f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string nom);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr f, out uint numero);
    [DllImport("user32.dll")] public static extern bool EnumWindows(PourChaque action, IntPtr inutile);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr f);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr f);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr f);
    [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr f);
    [DllImport("user32.dll")] public static extern bool IsHungAppWindow(IntPtr f);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr f, uint lequel);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr f, uint relation);
    [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr f, int index);
    [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr f);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr f, StringBuilder texte, int longueur);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr f, StringBuilder classe, int longueur);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr f, out RECT r);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr f, out RECT r);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr f, ref POINT p);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr f, int mode);
    [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr f, uint couleur, byte noirceur, uint options);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr f, IntPtr devant, int x, int y, int l, int h, uint options);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr f, int attribut, out RECT valeur, int taille);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr f, int attribut, out int valeur, int taille);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr f, int attribut, ref int valeur, int taille);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr f, string theme, string classes);
    [DllImport("ntdll.dll")] public static extern int NtQuerySystemInformation(int genre, IntPtr tampon, int taille, out int longueur);
    [DllImport("kernel32.dll")] public static extern bool GlobalMemoryStatusEx(ref MEMOIRE m);
    [DllImport("kernel32.dll")] public static extern uint SetErrorMode(uint mode);
    [DllImport("kernel32.dll")] public static extern ulong GetTickCount64();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr CreateFile(string nom, uint droits, uint partage, IntPtr a, uint ouverture, uint options, IntPtr b);
    [DllImport("kernel32.dll")] public static extern bool DeviceIoControl(IntPtr disque, uint code, ref QUESTION q, int tailleQ, out REPONSE r, int tailleR, out int lus, IntPtr a);
    [DllImport("iphlpapi.dll")] public static extern int GetBestInterface(uint adresse, out uint numero);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfo(uint action, uint valeur, ref REMANENTES r, uint options);
    [DllImport("nvml.dll")] public static extern int nvmlInit_v2();
    [DllImport("nvml.dll")] public static extern int nvmlDeviceGetHandleByIndex_v2(uint numero, out IntPtr carte);
    [DllImport("nvml.dll")] public static extern int nvmlDeviceGetTemperature(IntPtr carte, int capteur, out uint degres);
    [DllImport("nvml.dll")] public static extern int nvmlDeviceGetTemperatureV(IntPtr carte, ref CHALEUR c);
    [DllImport("nvml.dll")] public static extern int nvmlDeviceGetCurrentClocksThrottleReasons(IntPtr carte, out ulong raisons);
    [DllImport("nvapi64.dll")] public static extern IntPtr nvapi_QueryInterface(uint numero);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint droits, bool heriter, uint numero);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] public static extern uint GetPriorityClass(IntPtr p);
    [DllImport("kernel32.dll")] public static extern bool SetPriorityClass(IntPtr p, uint priorite);
    [DllImport("kernel32.dll")] public static extern bool SetProcessInformation(IntPtr p, int genre, ref MODERATION m, int taille);
    [DllImport("powrprof.dll")] public static extern int CallNtPowerInformation(int genre, IntPtr entree, int tailleEntree, out uint etat, int tailleEtat);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr p, uint options, StringBuilder texte, ref int longueur);
}
