using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;

namespace FrontCouleur
{
    public enum Msg : byte { Salut = 1, Bienvenue, Refus, Etat, Pose, Repere, Aligne, Tir, Touche, Effet, Adieu }

    /// <summary>Une liaison TCP. Chaque message : longueur sur 2 octets, type, contenu.</summary>
    public sealed class Lien
    {
        public const int Taille = 1024;
        public byte Joueur; public volatile bool Ouvert = true; public int Compte; public double Fenetre;
        readonly TcpClient tcp; readonly NetworkStream flux; readonly BlockingCollection<byte[]> file = new BlockingCollection<byte[]>(256);
        public Lien(TcpClient c, Action<Lien, byte[]> recu)
        {
            tcp = c; tcp.NoDelay = true; tcp.SendTimeout = 4000; flux = tcp.GetStream();
            new Thread(() => Lit(recu)) { IsBackground = true }.Start();
            new Thread(Ecrit) { IsBackground = true }.Start();
        }
        void Lit(Action<Lien, byte[]> recu)
        {
            try
            {
                var tete = new byte[2];
                while (Ouvert)
                {
                    Plein(tete, 2); int n = tete[0] | tete[1] << 8;
                    if (n < 1 || n > Taille) break;             // message anormal : on coupe
                    var b = new byte[n]; Plein(b, n); recu(this, b);
                }
            }
            catch (Exception) { }
            Ferme();
        }
        void Plein(byte[] b, int n) { int i = 0; while (i < n) { int k = flux.Read(b, i, n - i); if (k <= 0) throw new EndOfStreamException(); i += k; } }
        void Ecrit()
        {
            try { foreach (var b in file.GetConsumingEnumerable()) flux.Write(b, 0, b.Length); } catch (Exception) { }
            Ouvert = false; try { tcp.Close(); } catch (Exception) { }
        }
        public void Envoie(byte[] corps)
        {
            if (!Ouvert) return; var b = new byte[corps.Length + 2]; b[0] = (byte)corps.Length; b[1] = (byte)(corps.Length >> 8); Buffer.BlockCopy(corps, 0, b, 2, corps.Length);
            try { if (!file.TryAdd(b)) Ferme(); } catch (Exception) { }
        }
        /// <summary>Laisse partir les messages en attente, puis coupe.</summary>
        public void Ferme() { Ouvert = false; try { file.CompleteAdding(); } catch (Exception) { } }
    }

    /// <summary>Liaison directe entre téléphones du même Wi-Fi ou partage de connexion. Rien ne passe par Internet.</summary>
    public sealed class Reseau : IDisposable
    {
        public const int Port = 47620;
        public bool Hote { get; private set; }
        public string Code { get; private set; } = "";
        public string Erreur { get; private set; }
        public readonly ConcurrentQueue<(Lien, byte[])> Recus = new ConcurrentQueue<(Lien, byte[])>();
        public readonly List<Lien> Liens = new List<Lien>();
        TcpListener ecoute; volatile bool fini; int cle;

        public static Reseau Heberge(int port = Port, string adresse = null)
        {
            var r = new Reseau { Hote = true };
            try
            {
                var ip = adresse != null ? IPAddress.Parse(adresse) : AdresseLocale();
                if (ip == null) { r.Erreur = "Aucun réseau local. Active le Wi-Fi ou le partage de connexion."; return r; }
                var alea = new byte[2]; using (var g = System.Security.Cryptography.RandomNumberGenerator.Create()) g.GetBytes(alea);
                r.cle = (alea[0] | alea[1] << 8) & 0x1FFF;
                var o = ip.GetAddressBytes(); r.Code = CodePartie.Ecrit((uint)(o[0] << 24 | o[1] << 16 | o[2] << 8 | o[3]), r.cle);
                r.ecoute = new TcpListener(ip, port); r.ecoute.Start(8);
                new Thread(r.Accepte) { IsBackground = true }.Start();
            }
            catch (Exception) { r.Erreur = "Impossible d'ouvrir la partie. Ferme puis relance le jeu."; }
            return r;
        }
        void Accepte()
        {
            while (!fini)
                try
                {
                    var c = ecoute.AcceptTcpClient();
                    lock (Liens) { Liens.RemoveAll(x => !x.Ouvert); if (Liens.Count >= 12) { c.Close(); continue; } Liens.Add(new Lien(c, (l, b) => Recus.Enqueue((l, b)))); }
                }
                catch (Exception) { if (!fini) Thread.Sleep(100); }
        }
        public static Reseau Rejoint(string code, string nom, int port = Port)
        {
            var r = new Reseau();
            if (!CodePartie.Lit(code, out uint ip, out r.cle)) { r.Erreur = "Ce code n'est pas valable. Il fait 9 caractères."; return r; }
            var adr = new IPAddress(new[] { (byte)(ip >> 24), (byte)(ip >> 16), (byte)(ip >> 8), (byte)ip });
            if (!Privee(adr)) { r.Erreur = "Ce code ne mène pas à un téléphone de ton réseau."; return r; }
            new Thread(() =>
            {
                try
                {
                    var c = new TcpClient(AddressFamily.InterNetwork); var a = c.BeginConnect(adr, port, null, null);
                    if (!a.AsyncWaitHandle.WaitOne(6000)) { c.Close(); throw new TimeoutException(); }
                    c.EndConnect(a); if (r.fini) { c.Close(); return; }
                    var l = new Lien(c, (x, b) => r.Recus.Enqueue((x, b))); lock (r.Liens) r.Liens.Add(l);
                    l.Envoie(Paquet(Msg.Salut, w => { w.Write((byte)1); w.Write((ushort)r.cle); w.Write(nom ?? ""); }));
                }
                catch (Exception) { r.Erreur = "Hôte introuvable. Vérifiez que vous êtes sur le même Wi-Fi."; }
            }) { IsBackground = true }.Start();
            return r;
        }
        public bool CleBonne(int c) => c == cle;
        public static byte[] Paquet(Msg m, Action<BinaryWriter> f = null)
        {
            using (var s = new MemoryStream()) using (var w = new BinaryWriter(s)) { w.Write((byte)m); f?.Invoke(w); w.Flush(); return s.ToArray(); }
        }
        public void Envoie(byte[] p, Lien sauf = null) { lock (Liens) foreach (var l in Liens) if (l != sauf && (!Hote || l.Joueur != 0)) l.Envoie(p); }
        public bool Coupe() { lock (Liens) return Liens.Count > 0 && Liens.TrueForAll(l => !l.Ouvert); }
        public void Dispose()
        {
            if (fini) return; Envoie(Paquet(Msg.Adieu)); fini = true;
            try { ecoute?.Stop(); } catch (Exception) { }
            lock (Liens) foreach (var l in Liens) l.Ferme();
        }
        static bool Privee(IPAddress a)
        {
            var o = a.GetAddressBytes();
            return o[0] == 10 || o[0] == 127 || (o[0] == 192 && o[1] == 168) || (o[0] == 172 && o[1] >= 16 && o[1] < 32) || (o[0] == 169 && o[1] == 254) || (o[0] == 100 && o[1] >= 64 && o[1] < 128);
        }
        static IPAddress AdresseLocale()
        {
            IPAddress mieux = null; int note = -1;
            foreach (var n in NetworkInterface.GetAllNetworkInterfaces())
            {
                string nom = n.Name.ToLowerInvariant();
                int v = nom.StartsWith("wlan") || nom == "en0" || nom.StartsWith("ap") || nom.StartsWith("swlan") || nom.StartsWith("bridge") ? 3 : nom.StartsWith("rmnet") || nom.StartsWith("pdp") || nom.StartsWith("ccmni") || nom.StartsWith("tun") || nom.StartsWith("utun") || nom.StartsWith("lo") ? 0 : 1;
                foreach (var u in n.GetIPProperties().UnicastAddresses)
                    if (u.Address.AddressFamily == AddressFamily.InterNetwork && Privee(u.Address) && !IPAddress.IsLoopback(u.Address) && v > note && v > 0) { note = v; mieux = u.Address; }
            }
            return mieux;
        }
    }
}
