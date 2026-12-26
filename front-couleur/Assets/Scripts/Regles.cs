using System;
using System.Collections.Generic;

namespace FrontCouleur
{
    /// <summary>Caractéristiques d'une arme. Tout l'équilibrage se règle ici.</summary>
    public sealed class ArmeDef
    {
        public string Nom, Type;
        public float Cadence;      // secondes entre deux billes
        public float Dispersion;   // cône de tir en degrés
        public float Vitesse;      // m/s : fixe la portée utile
        public int Chargeur, Degats;
        public float Recharge, Recul;
        public bool Auto;
    }

    public static class Armes
    {
        public static readonly ArmeDef[] Toutes =
        {
            new ArmeDef { Nom = "Moineau P7", Type = "Pistolet", Cadence = .20f, Dispersion = .7f, Vitesse = 26, Chargeur = 12, Degats = 34, Recharge = 1.1f, Recul = 1f, Auto = false },
            new ArmeDef { Nom = "Busard R30", Type = "Fusil", Cadence = .55f, Dispersion = .15f, Vitesse = 46, Chargeur = 8, Degats = 70, Recharge = 1.8f, Recul = 1.7f, Auto = false },
            new ArmeDef { Nom = "Frelon L60", Type = "Lanceur automatique", Cadence = .085f, Dispersion = 2.4f, Vitesse = 30, Chargeur = 60, Degats = 12, Recharge = 2.6f, Recul = .45f, Auto = true },
        };
        /// <summary>Distance (m) où une bille tirée à l'horizontale est tombée de 50 cm.</summary>
        public static float Portee(ArmeDef a) => a.Vitesse * (float)Math.Sqrt(2 * .5 / 9.81);
    }

    public enum Phase : byte { Salon, Compte, Jeu, Fin }
    public enum Effet : byte { Touche, Chute, Pare }

    public sealed class Joueur
    {
        public byte Id; public string Nom = ""; public int Couleur;
        public bool Aligne, EnLigne = true, Vivant = true;
        public int Pv = 100, Touches, Chutes;
        public double Retour, Protege, Vu;
        public readonly double[] DernierTir = new double[Armes.Toutes.Length];
    }

    /// <summary>Arbitre d'un match entre téléphones. Il ne tourne que sur le téléphone de l'hôte.</summary>
    public sealed class Arbitre
    {
        public const int Max = 8, Objectif = 10;
        public const double Delai = 5, Protection = 2, Duree = 300, Absence = 8, Oubli = 40;
        public readonly Dictionary<byte, Joueur> Joueurs = new Dictionary<byte, Joueur>();
        public Phase Phase = Phase.Salon;
        public double Depart, Fin;
        public Action<Effet, byte, byte> Signal;
        byte suivant;

        public Joueur Ajoute(string nom, double t)
        {
            if (Joueurs.Count >= Max || suivant == byte.MaxValue) return null;
            var j = new Joueur { Id = ++suivant, Nom = Propre(nom), Vu = t, Protege = t + Protection };
            for (int c = 0; c < Max; c++) { bool pris = false; foreach (var a in Joueurs.Values) pris |= a.Couleur == c; if (!pris) { j.Couleur = c; break; } }
            if (j.Nom.Length == 0) j.Nom = "Joueur " + j.Id;
            Joueurs[j.Id] = j; return j;
        }
        public static string Propre(string s)
        {
            var b = new System.Text.StringBuilder();
            foreach (char c in s ?? "") if (!char.IsControl(c) && c != '<' && c != '>' && b.Length < 12) b.Append(c);
            return b.ToString().Trim();
        }
        public bool Pret()
        {
            int n = 0; foreach (var j in Joueurs.Values) { if (!j.EnLigne) continue; if (!j.Aligne) return false; n++; }
            return n >= 2;
        }
        public bool Lance(double t)
        {
            if (Phase == Phase.Compte || Phase == Phase.Jeu || !Pret()) return false;
            foreach (var j in Joueurs.Values) { j.Pv = 100; j.Vivant = true; j.Touches = j.Chutes = 0; j.Retour = 0; j.Protege = 0; Array.Clear(j.DernierTir, 0, j.DernierTir.Length); }
            Phase = Phase.Compte; Depart = t + 5; Fin = Depart + Duree; return true;
        }
        public void Touche(byte de, byte vers, int arme, double t)
        {
            if (Phase != Phase.Jeu || de == vers || arme < 0 || arme >= Armes.Toutes.Length) return;
            if (!Joueurs.TryGetValue(de, out var a) || !Joueurs.TryGetValue(vers, out var b) || !b.Vivant || !b.EnLigne) return;
            var w = Armes.Toutes[arme];
            if (t - a.DernierTir[arme] < w.Cadence * .5) return;   // plus vite que l'arme : refusé
            a.DernierTir[arme] = t;
            if (b.Protege > t) { Signal?.Invoke(Effet.Pare, de, vers); return; }
            b.Pv = Math.Max(0, b.Pv - w.Degats);
            Signal?.Invoke(Effet.Touche, de, vers);
            if (b.Pv > 0) return;
            b.Vivant = false; b.Chutes++; b.Retour = t + Delai; a.Touches++;
            Signal?.Invoke(Effet.Chute, de, vers);
            if (a.Touches >= Objectif) Phase = Phase.Fin;
        }
        public void Tic(double t, byte hote)
        {
            if (Phase == Phase.Compte && t >= Depart) Phase = Phase.Jeu;
            List<byte> partis = null; int n = 0;
            foreach (var j in Joueurs.Values)
            {
                if (j.Id != hote && t - j.Vu > Absence) j.EnLigne = false;
                if (j.Id != hote && t - j.Vu > Oubli) (partis ??= new List<byte>()).Add(j.Id);
                if (Phase == Phase.Jeu && !j.Vivant && t >= j.Retour) { j.Vivant = true; j.Pv = 100; j.Protege = t + Protection; }
                if (j.EnLigne) n++;
            }
            if (partis != null) foreach (var id in partis) Joueurs.Remove(id);
            if (Phase == Phase.Jeu && (t >= Fin || n < 2)) Phase = Phase.Fin;
        }
        public static int Classe(Joueur a, Joueur b) => a.Touches != b.Touches ? b.Touches.CompareTo(a.Touches) : a.Chutes.CompareTo(b.Chutes);
    }

    /// <summary>Code de partie : l'adresse de l'hôte et une clé de 13 bits, en 9 caractères. Aucun serveur.</summary>
    public static class CodePartie
    {
        const string Abc = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        public static string Ecrit(uint ip, int cle)
        {
            ulong v = ((ulong)ip << 13) | (uint)(cle & 0x1FFF); var c = new char[9];
            for (int i = 8; i >= 0; i--) { c[i] = Abc[(int)(v & 31)]; v >>= 5; }
            return new string(c, 0, 5) + "-" + new string(c, 5, 4);
        }
        public static bool Lit(string s, out uint ip, out int cle)
        {
            ulong v = 0; int n = 0; ip = 0; cle = 0;
            foreach (char k in (s ?? "").ToUpperInvariant())
            {
                if (k == '-' || k == ' ') continue;
                int i = Abc.IndexOf(k); if (i < 0) return false;
                v = (v << 5) | (uint)i; n++;
            }
            if (n != 9) return false;
            ip = (uint)(v >> 13); cle = (int)(v & 0x1FFF); return true;
        }
    }
}
