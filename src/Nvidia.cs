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

// Ce que le pilote NVIDIA applique : le mode d'alimentation de chaque jeu, et G-SYNC sur l'écran principal.
// Lecture seule, dans un processus à part : si le pilote répond mal, Perkut continue.
static class Nvidia
{
    const uint Alimentation = 0x1057EB71;       // PREFERRED_PSTATE : 1 = performances maximales

    delegate int Simple();
    delegate int Session(out IntPtr session);
    delegate int Charger(IntPtr session);
    delegate int Chercher(IntPtr session, IntPtr programme, out IntPtr profil, IntPtr fiche);
    delegate int LireReglage(IntPtr session, IntPtr profil, uint reglage, IntPtr fiche);
    delegate int Principal(out uint ecran);
    delegate int Synchroniser(uint ecran, IntPtr fiche);

    static T Fonction<T>(uint numero) where T : class
    {
        return Marshal.GetDelegateForFunctionPointer(Win.nvapi_QueryInterface(numero), typeof(T)) as T;
    }

    // Lancé avec « /nvidia » et des noms de programmes : écrit un mode par programme, « - » s'il n'est pas choisi
    // et « ? » si le pilote ne connaît pas ce jeu.
    public static void Repondre(string[] options)
    {
        IntPtr session, profil, nom = Marshal.AllocHGlobal(4096), app = Marshal.AllocHGlobal(12296), fiche = Marshal.AllocHGlobal(12320);
        Verifier(Fonction<Simple>(0x0150E828)());
        if (options[1] == "/synchro")
        {
            uint ecran;
            for (int i = 0; i < 24; i += 4)
                Marshal.WriteInt32(fiche, i, 0);
            Marshal.WriteInt32(fiche, 24 | 1 << 16);
            Verifier(Fonction<Principal>(0x1E9D8A31)(out ecran));
            Verifier(Fonction<Synchroniser>(0xDF8FDA57)(ecran, fiche));
            Console.Out.Write(Marshal.ReadInt32(fiche, 4) & 31);
            return;
        }
        Verifier(Fonction<Session>(0x0694D52E)(out session));
        Verifier(Fonction<Charger>(0x375DBD6B)(session));
        List<string> modes = new List<string>();
        for (int j = 1; j < options.Length; j++)
        {
            string jeu = options[j].ToLowerInvariant() + ".exe";
            for (int i = 0; i < 2048; i++)
                Marshal.WriteInt16(nom, 2 * i, i < jeu.Length ? (short)jeu[i] : (short)0);
            for (int i = 0; i < 12296; i += 4)
                Marshal.WriteInt32(app, i, 0);
            for (int i = 0; i < 12320; i += 4)
                Marshal.WriteInt32(fiche, i, 0);
            Marshal.WriteInt32(app, 12296 | 1 << 16);           // taille et version de chaque fiche
            Marshal.WriteInt32(fiche, 12320 | 1 << 16);
            if (Fonction<Chercher>(0xEEE566B2)(session, nom, out profil, app) != 0)
            {
                modes.Add("?");
                continue;
            }
            int resultat = Fonction<LireReglage>(0x73BF8338)(session, profil, Alimentation, fiche);
            modes.Add(resultat == 0 ? Marshal.ReadInt32(fiche, 8220).ToString() : "-");
        }
        Console.Out.Write(string.Join(", ", modes.ToArray()));
    }

    static void Verifier(int resultat)
    {
        if (resultat != 0)
            throw new InvalidOperationException("NVIDIA " + resultat);
    }

    // Les jeux de la liste qui ne sont pas en performances maximales. Null sans carte NVIDIA.
    public static string Demander(List<Profil> profils)
    {
        List<Profil> jeux = profils.FindAll(p => p.Actif && !p.Nom.Contains("\""));
        if (jeux.Count == 0)
            return null;
        string[] modes = Questionner(string.Join(" ", jeux.ConvertAll(p => "\"" + p.Nom + "\"").ToArray())).Split(new string[] { ", " }, StringSplitOptions.RemoveEmptyEntries);
        if (modes.Length != jeux.Count || Array.TrueForAll(modes, m => m == "?"))
            return null;
        return L.Liste(jeux.FindAll(j => modes[jeux.IndexOf(j)] != "1" && modes[jeux.IndexOf(j)] != "?").ConvertAll(j => j.Titre));
    }

    // G-SYNC sur l'écran principal, FreeSync compris. Nul sans carte NVIDIA, ou si l'écran ne sait pas le faire.
    public static bool? Synchro()
    {
        int etat;                               // 1 : en cours, 2 : possible, 4 : demandé, 16 : l'écran s'y prépare
        if (!int.TryParse(Questionner("/synchro"), out etat))
            return null;
        Journal.Noter("G-SYNC : " + etat);
        return (etat & 2) == 0 ? null : (bool?)((etat & 21) != 0);
    }

    static string Questionner(string question)
    {
        ProcessStartInfo c = new ProcessStartInfo(Application.ExecutablePath, "/nvidia " + question);
        c.UseShellExecute = false;
        c.CreateNoWindow = true;
        c.RedirectStandardOutput = true;
        using (Process p = Process.Start(c))
        {
            if (p.WaitForExit(10000))
                return p.StandardOutput.ReadToEnd().Trim();
            p.Kill();
            return "";
        }
    }
}
