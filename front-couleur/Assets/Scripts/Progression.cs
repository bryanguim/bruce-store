using UnityEngine;

namespace FrontCouleur
{
    public enum Mode { Entrainement, Robots, Chrono, Survie, Libre, Multi }

    /// <summary>Scores, niveaux, récompenses et réglages, gardés dans le téléphone.</summary>
    public static class Progression
    {
        public struct Peinture { public string Nom; public int Niveau; public Color32 C; }
        public static readonly Peinture[] Peintures =
        {
            new Peinture { Nom = "Orange", Niveau = 1, C = new Color32(255, 106, 19, 255) }, new Peinture { Nom = "Cyan", Niveau = 1, C = new Color32(0, 174, 214, 255) },
            new Peinture { Nom = "Magenta", Niveau = 2, C = new Color32(226, 28, 116, 255) }, new Peinture { Nom = "Jaune", Niveau = 3, C = new Color32(250, 204, 21, 255) },
            new Peinture { Nom = "Vert", Niveau = 5, C = new Color32(74, 176, 62, 255) }, new Peinture { Nom = "Violet", Niveau = 7, C = new Color32(124, 72, 214, 255) },
            new Peinture { Nom = "Rouge", Niveau = 9, C = new Color32(214, 34, 34, 255) }, new Peinture { Nom = "Blanc", Niveau = 12, C = new Color32(240, 240, 234, 255) },
        };
        static int I(string k, int d) => PlayerPrefs.GetInt("fc." + k, d);
        static void M(string k, int v) { PlayerPrefs.SetInt("fc." + k, v); PlayerPrefs.Save(); }
        public static int Xp { get => I("xp", 0); private set => M("xp", value); }
        public static int Seuil(int niveau) => 150 * (niveau - 1) * niveau;    // xp totale pour atteindre ce niveau
        public static int Niveau { get { int n = 1; while (Xp >= Seuil(n + 1)) n++; return n; } }
        public static int PeintureChoisie { get { int p = Mathf.Clamp(I("peinture", 0), 0, Peintures.Length - 1); return Peintures[p].Niveau <= Niveau ? p : 0; } set => M("peinture", value); }
        public static int Arme { get => Mathf.Clamp(I("arme", 1), 0, Armes.Toutes.Length - 1); set => M("arme", value); }
        public static int Meilleur(Mode m) => I("record." + m, 0);
        public static bool Son { get => I("son", 1) == 1; set => M("son", value ? 1 : 0); }
        public static bool Vibration { get => I("vib", 1) == 1; set => M("vib", value ? 1 : 0); }
        public static bool Gaucher { get => I("gauche", 0) == 1; set => M("gauche", value ? 1 : 0); }
        public static bool Eco { get => I("eco", 0) == 1; set => M("eco", value ? 1 : 0); }
        public static bool Grille { get => I("grille", 0) == 1; set => M("grille", value ? 1 : 0); }
        public static bool TutoVu { get => I("tuto", 0) == 1; set => M("tuto", value ? 1 : 0); }
        public static string Nom { get => PlayerPrefs.GetString("fc.nom", ""); set { PlayerPrefs.SetString("fc.nom", Arbitre.Propre(value)); PlayerPrefs.Save(); } }

        public struct Bilan { public bool Record; public int Gain, Avant, Apres; public string Deblocage; }
        public static Bilan Termine(Mode m, int score, bool victoire)
        {
            var b = new Bilan { Avant = Niveau, Gain = Mathf.Max(0, score / 4) + (victoire ? 60 : 15), Record = score > Meilleur(m) && score > 0 };
            if (b.Record) M("record." + m, score);
            Xp += b.Gain; b.Apres = Niveau;
            foreach (var p in Peintures) if (p.Niveau > b.Avant && p.Niveau <= b.Apres) b.Deblocage = (b.Deblocage == null ? "" : b.Deblocage + ", ") + p.Nom;
            return b;
        }
    }
}
