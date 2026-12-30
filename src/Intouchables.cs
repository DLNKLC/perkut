using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

// Les programmes que Perkut n'ouvre jamais : les jeux de Riot, leur client et les anti-triche.
//
// Ouvrir un programme, même pour demander où il est installé, c'est déjà le toucher. Pour ceux-là, on se contente de la liste
// que Windows donne de tous les programmes à la fois, et des fiches d'installation de Riot.
static class Intouchables
{
    static readonly Regex Noms = new Regex("^(valorant|league of legends|leagueclient|leaguecrash|riot|lor$|2xko|lion-win64|vgc$|vgtray|vgk|vgm$|vanguard|easyanticheat|eac|beservice|battleye|faceit)", RegexOptions.IgnoreCase);

    static readonly object verrou = new object();
    static readonly Dictionary<uint, string> connus = new Dictionary<uint, string>();       // tous les programmes ouverts ; un nom vide : il n'en fait pas partie
    static readonly Dictionary<string, string> chemins = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    static Stopwatch age;

    public static bool Est(string nom) { return Noms.IsMatch(nom); }

    // Le nom d'un programme auquel ne pas toucher, ou rien.
    public static string Nom(uint numero)
    {
        lock (verrou)
        {
            if (age == null || age.ElapsedMilliseconds > 2000 || !connus.ContainsKey(numero))
            {
                connus.Clear();
                foreach (Processus p in Processus.Tous())
                    connus[(uint)p.Numero] = Est(p.Nom) ? p.Nom : "";
                age = Stopwatch.StartNew();
            }
            string nom;
            return connus.TryGetValue(numero, out nom) && nom != "" ? nom : null;
        }
    }

    // Où il est installé, d'après les fiches de Riot. Rien si on ne le sait pas.
    public static string Chemin(string nom)
    {
        lock (verrou)
        {
            if (chemins.Count == 0)
                foreach (Jeu j in Boutiques.Riot())
                    if (!string.IsNullOrEmpty(j.Programme))
                        chemins[Path.GetFileNameWithoutExtension(j.Programme)] = j.Programme;
            string chemin;
            return chemins.TryGetValue(nom, out chemin) ? chemin : null;
        }
    }
}
