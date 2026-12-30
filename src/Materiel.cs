using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

class CarteVideo { public string Nom, Appareil; public bool Dediee; }       // l'appareil : son numéro pour Windows

class Barrette { public long Octets; public int Vendue, Reglee; public string Canal; }      // en MT/s ; canal vide si on ne sait pas

class Liaison
{
    public bool Cable;
    public long Debit;                          // en bits par seconde
    public int Envois, Perdus;                  // des messages envoyés à la box
    public double Moyenne, Maximum;             // sa réponse, en millisecondes
}

// Les pièces du PC, telles que Windows les décrit. Tout est lu sans droits d'administrateur et rien ne sort du PC.
// Une pièce que Windows décrit mal reste inconnue : le scan ne dit alors rien d'elle.
static class Materiel
{
    public static string Processeur
    {
        get
        {
            string nom = Registre.Machine(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0", "ProcessorNameString") as string ?? "";
            nom = Regex.Replace(nom, @"\((R|TM|C)\)|\bCPU\b|\bProcessor\b|@.*$|\bw(ith|/) .*$|\d+-Core|\d+th Gen", "", RegexOptions.IgnoreCase);
            return Regex.Replace(Regex.Replace(nom, @"^\s*(Intel|AMD)\s+(?=\S)", ""), @"\s+", " ").Trim();
        }
    }

    public static bool Portable
    {
        get
        {
            Win.COURANT c;
            return Win.GetSystemPowerStatus(out c) && (c.Batterie & 128) == 0;
        }
    }

    public static bool SurSecteur
    {
        get
        {
            Win.COURANT c;
            return !Win.GetSystemPowerStatus(out c) || c.Secteur != 0;
        }
    }

    public static long Memoire
    {
        get
        {
            Win.MEMOIRE m = new Win.MEMOIRE();
            m.Taille = 64;
            return Win.GlobalMemoryStatusEx(ref m) ? (long)m.Totale : 0;
        }
    }

    public static long MemoireLibre
    {
        get
        {
            Win.MEMOIRE m = new Win.MEMOIRE();
            m.Taille = 64;
            return Win.GlobalMemoryStatusEx(ref m) ? (long)m.Libre : 0;
        }
    }

    public static TimeSpan Allume { get { return TimeSpan.FromMilliseconds(Win.GetTickCount64()); } }

    // ------------------------------------------------ Les questions posées à Windows

    static List<Dictionary<string, object>> Demander(string ou, string question)
    {
        List<Dictionary<string, object>> l = new List<Dictionary<string, object>>();
        using (ManagementObjectSearcher chercheur = new ManagementObjectSearcher(ou, question))
        using (ManagementObjectCollection reponses = chercheur.Get())
            foreach (ManagementBaseObject o in reponses)
                using (o)
                {
                    Dictionary<string, object> d = new Dictionary<string, object>();
                    foreach (PropertyData p in o.Properties)
                        d[p.Name] = p.Value;
                    l.Add(d);
                }
        return l;
    }

    static long Nombre(Dictionary<string, object> d, string nom) { return d.ContainsKey(nom) && d[nom] != null ? Convert.ToInt64(d[nom], CultureInfo.InvariantCulture) : 0; }
    static string Texte(Dictionary<string, object> d, string nom) { return d.ContainsKey(nom) ? (d[nom] as string ?? "").Trim() : ""; }

    // ------------------------------------------------ Cartes graphiques

    static List<CarteVideo> cartes;             // Windows met un moment à répondre : on garde la réponse une minute
    static DateTime lues;

    public static List<CarteVideo> Cartes()
    {
        if (cartes != null && DateTime.UtcNow - lues < TimeSpan.FromMinutes(1))
            return cartes;
        List<CarteVideo> l = new List<CarteVideo>();
        foreach (Dictionary<string, object> d in Demander(@"root\CIMV2", "SELECT Name, PNPDeviceID FROM Win32_VideoController"))
            if (Texte(d, "PNPDeviceID").StartsWith("PCI", StringComparison.OrdinalIgnoreCase) && !l.Exists(c => c.Nom == Texte(d, "Name")))
                l.Add(new CarteVideo { Nom = Texte(d, "Name"), Appareil = Texte(d, "PNPDeviceID"), Dediee = Dediee(Texte(d, "Name")) });
        lues = DateTime.UtcNow;
        return cartes = l;
    }

    // Une vraie carte, ou la puce graphique du processeur ?
    public static bool Dediee(string nom)
    {
        return Regex.IsMatch(nom, @"NVIDIA|GeForce|Quadro|Radeon\s*(\(TM\))?\s*(RX|R9|VII|Pro W|HD \d{4}|R[57] [23M]\d\d|Vega (56|64))|Arc.*\b[AB]\d{3}\b", RegexOptions.IgnoreCase);
    }

    // « Intel(R) UHD Graphics 730 » devient « Intel UHD Graphics 730 ».
    public static string Court(string nom) { return Regex.Replace(Regex.Replace(nom, @"\((R|TM|C)\)|^NVIDIA |^AMD (?=Radeon)", "", RegexOptions.IgnoreCase), @"\s+", " ").Trim(); }

    // ------------------------------------------------ Mémoire

    public static List<Barrette> Barrettes()
    {
        List<Barrette> l = new List<Barrette>();
        foreach (Dictionary<string, object> d in Demander(@"root\CIMV2", "SELECT Capacity, Speed, ConfiguredClockSpeed, DeviceLocator, BankLabel, PartNumber FROM Win32_PhysicalMemory"))
        {
            int vendue = Math.Max((int)Nombre(d, "Speed"), VitesseDe(Texte(d, "PartNumber"))), reglee = (int)Nombre(d, "ConfiguredClockSpeed");
            if (reglee > 0 && reglee < 2000 && vendue > 2000)       // certains BIOS comptent en mégahertz : la moitié
                reglee *= 2;
            l.Add(new Barrette { Octets = Nombre(d, "Capacity"), Vendue = vendue, Reglee = reglee, Canal = Canal(Texte(d, "DeviceLocator"), Texte(d, "BankLabel")) });
        }
        return l;
    }

    // Ce qui est dans le PC, en Go : la somme des barrettes, sinon ce que Windows voit, arrondi au-dessus.
    public static int Installee()
    {
        double somme = 0;
        try
        {
            foreach (Barrette b in Barrettes())
                somme += b.Octets / 1073741824.0;
        }
        catch (ManagementException) { }
        return somme >= 1 ? (int)Math.Round(somme) : (int)Math.Ceiling(Memoire / 1073741824.0 / 2) * 2;
    }

    // « CMK16GX4M2B3200C16 », « F4-3600C16D-16GVKC », « KF432C16BB/8 », « BL8G32C16U4B » : la vitesse est dans la référence.
    // Windows, lui, ne donne souvent que la vitesse de base, celle d'avant le profil XMP.
    public static int VitesseDe(string reference)
    {
        Match courte = Regex.Match(reference, @"^(?:KF|HX)[45](\d\d)|^(?:BLM?|C[PT])(?:\dK)?\d+G(\d\d)C\d\d|^BLS\w*?D(\d\d)|^PV\w*?G(\d\d)\dC\d", RegexOptions.IgnoreCase);
        string cherchee = courte.Groups[1].Value + courte.Groups[2].Value + courte.Groups[3].Value + courte.Groups[4].Value;
        foreach (int v in new int[] { 8000, 7600, 7200, 6800, 6600, 6400, 6200, 6000, 5600, 5200, 4800, 4400, 4266, 4133, 4000, 3866, 3733, 3600, 3466, 3400, 3333, 3200, 3000, 2933, 2800, 2666, 2400, 2133 })
            if (courte.Success ? v.ToString().StartsWith(cherchee) : Regex.IsMatch(reference, @"(?<!\d)" + v + @"(?=\d{0,2}(\D|$))"))
                return v;
        return 0;
    }

    // « ChannelA-DIMM0 », « Controller1-ChannelA-DIMM0 », « DIMM_B2 » ou « P0 CHANNEL A » : l'endroit sans le numéro de la barrette.
    public static string Canal(string place, string banc)
    {
        if (Regex.IsMatch(banc, @"CHANNEL\s*[A-H]", RegexOptions.IgnoreCase))
            return banc.ToUpperInvariant();
        Match m = Regex.Match(place, @"^(.*CHANNEL\s*[A-H])|^(.*DIMM[_ ]?[A-H])\d*$", RegexOptions.IgnoreCase);
        return m.Success ? (m.Groups[1].Value + m.Groups[2].Value).ToUpperInvariant() : "";
    }

    // ------------------------------------------------ Disques

    // Vrai pour un disque dur, faux pour un SSD, nul si on ne sait pas.
    public static bool? DisqueDur(string chemin)
    {
        string racine = Path.GetPathRoot(chemin).TrimEnd('\\');
        IntPtr disque = Win.CreateFile(@"\\.\" + racine, 0, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
        if (disque == new IntPtr(-1))
            return null;
        try
        {
            Win.QUESTION q = new Win.QUESTION { Propriete = 7 };        // « perd-il du temps à déplacer une tête de lecture ? »
            Win.REPONSE r;
            int lus;
            return Win.DeviceIoControl(disque, 0x2D1400, ref q, Marshal.SizeOf(typeof(Win.QUESTION)), out r, Marshal.SizeOf(typeof(Win.REPONSE)), out lus, IntPtr.Zero) && lus >= 9
                 ? (bool?)(r.Oui != 0) : null;
        }
        finally { Win.CloseHandle(disque); }
    }

    // Les disques que Windows trouve en mauvais état, ou nul s'il ne le dit pas.
    public static List<string> DisquesMalades()
    {
        List<Dictionary<string, object>> disques = Demander(@"root\Microsoft\Windows\Storage", "SELECT FriendlyName, HealthStatus FROM MSFT_PhysicalDisk");
        List<string> l = new List<string>();
        foreach (Dictionary<string, object> d in disques)
            if (Nombre(d, "HealthStatus") == 1 || Nombre(d, "HealthStatus") == 2)
                l.Add(Texte(d, "FriendlyName"));
        return disques.Count == 0 ? null : l;
    }

    // ------------------------------------------------ Processeur

    // Combien d'heures différentes, en 7 jours, où la carte mère a ralenti le processeur (chaleur ou alimentation).
    public static int Ralentissements()
    {
        List<string> heures = new List<string>();
        EventLogQuery question = new EventLogQuery("System", PathType.LogName,
            "*[System[Provider[@Name='Microsoft-Windows-Kernel-Processor-Power'] and EventID=37 and TimeCreated[timediff(@SystemTime) <= 604800000]]]");
        using (EventLogReader lecteur = new EventLogReader(question))
            for (EventRecord e = lecteur.ReadEvent(); e != null; e = lecteur.ReadEvent())
                using (e)
                {
                    string heure = e.TimeCreated == null ? "" : e.TimeCreated.Value.ToString("yyyy-MM-dd HH");
                    if (!heures.Contains(heure))
                        heures.Add(heure);
                }
        return heures.Count;
    }

    // ------------------------------------------------ Réseau

    // La liaison qui mène à Internet, et la réponse de la box. Les messages ne vont pas plus loin qu'elle.
    public static Liaison Reseau()
    {
        uint numero;
        if (Win.GetBestInterface(0x08080808, out numero) != 0)
            return null;
        foreach (NetworkInterface r in NetworkInterface.GetAllNetworkInterfaces())
        {
            IPv4InterfaceProperties v4 = r.Supports(NetworkInterfaceComponent.IPv4) ? r.GetIPProperties().GetIPv4Properties() : null;
            if (v4 == null || v4.Index != numero)
                continue;
            bool wifi = r.NetworkInterfaceType == NetworkInterfaceType.Wireless80211;
            if (!wifi && r.NetworkInterfaceType != NetworkInterfaceType.Ethernet && r.NetworkInterfaceType != NetworkInterfaceType.GigabitEthernet
                || Regex.IsMatch(r.Description, "Virtual|VPN|TAP|WireGuard|Hyper-V|VMware", RegexOptions.IgnoreCase))
                return null;                    // un réseau privé virtuel : on ne voit pas le vrai
            Liaison l = new Liaison { Cable = !wifi, Debit = r.Speed };
            IPAddress box = BoxDe(r);
            if (box != null)
                Interroger(l, box);
            return l;
        }
        return null;
    }

    static IPAddress BoxDe(NetworkInterface r)
    {
        foreach (GatewayIPAddressInformation box in r.GetIPProperties().GatewayAddresses)
            if (box.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && !box.Address.Equals(IPAddress.Any))
                return box.Address;
        return null;
    }

    static void Interroger(Liaison l, IPAddress box)
    {
        double somme = 0;
        using (Ping ping = new Ping())
            for (l.Envois = 0; l.Envois < 20 && l.Perdus < 5; l.Envois++)
            {
                PingReply r = ping.Send(box, 400);
                if (r.Status != IPStatus.Success)
                {
                    l.Perdus++;
                    continue;
                }
                somme += r.RoundtripTime;
                l.Maximum = Math.Max(l.Maximum, r.RoundtripTime);
                System.Threading.Thread.Sleep(50);
            }
        l.Moyenne = l.Envois == l.Perdus ? 0 : somme / (l.Envois - l.Perdus);
    }
}
