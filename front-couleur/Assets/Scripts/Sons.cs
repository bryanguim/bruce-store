using UnityEngine;

namespace FrontCouleur
{
    /// <summary>Tous les sons sont calculés au démarrage : aucun fichier audio à fournir.</summary>
    public sealed class Sons : MonoBehaviour
    {
        const int F = 32000; public static Sons I; AudioSource plat; readonly AudioSource[] place = new AudioSource[10]; int k; static readonly System.Random al = new System.Random(5);
        public AudioClip[] Tirs; public AudioClip Splash, SplashDur, Clic, Vide, Recharge1, Recharge2, TouchePlus, Ko, Aie, Bip, Depart, Victoire, Defaite, RobotTir, RobotChute, Pare;
        static float B() => (float)al.NextDouble() * 2 - 1;
        static AudioClip Fait(string n, float s, System.Func<float, float> f)
        {
            var d = new float[(int)(s * F)]; float max = .01f; for (int i = 0; i < d.Length; i++) { d[i] = f(i / (float)F); max = Mathf.Max(max, Mathf.Abs(d[i])); }
            for (int i = 0; i < d.Length; i++) d[i] *= .9f / max * Mathf.Min(1, (d.Length - i) / 300f);
            var c = AudioClip.Create(n, d.Length, 1, F, false); c.SetData(d, 0); return c;
        }
        /// <summary>Bruit adouci par un filtre passe-bas.</summary>
        static System.Func<float, float> Souffle(float debut, float fin, float chute) { float y = 0; return t => { float a = Mathf.Lerp(fin, debut, Mathf.Exp(-t * chute)); y += (B() - y) * a; return y; }; }
        static float Ton(float t, float f0, float f1, float vit) { float ph = f1 * t + (f0 - f1) * (1 - Mathf.Exp(-t * vit)) / vit; return Mathf.Sin(ph * 6.2832f); }
        static AudioClip Air(string n, float duree, float grave, float clair, float claque)
        {
            var s = Souffle(clair, .06f, 28 / duree * .1f + 12); return Fait(n, duree, t => s(t) * Mathf.Exp(-t * 9 / duree * .8f) * 1.6f + Ton(t, grave * 2.6f, grave, 55) * Mathf.Exp(-t * 26) * 1.1f + B() * Mathf.Exp(-t * 480) * claque);
        }
        void Awake()
        {
            I = this; plat = gameObject.AddComponent<AudioSource>(); plat.playOnAwake = false;
            for (int i = 0; i < place.Length; i++) { var a = new GameObject("Son").AddComponent<AudioSource>(); a.transform.SetParent(transform); a.playOnAwake = false; a.spatialBlend = 1; a.minDistance = .8f; a.maxDistance = 18; a.rolloffMode = AudioRolloffMode.Linear; place[i] = a; }
            Tirs = new[] { Air("pistolet", .22f, 130, .7f, .8f), Air("fusil", .42f, 78, .85f, 1.2f), Air("lanceur", .13f, 165, .55f, .6f) };
            var s1 = Souffle(.6f, .1f, 22); Splash = Fait("splash", .2f, t => s1(t) * Mathf.Exp(-t * 24) * 1.5f + Ton(t, 420, 120, 40) * Mathf.Exp(-t * 45) * .7f);
            var s2 = Souffle(.9f, .2f, 40); SplashDur = Fait("splash dur", .14f, t => s2(t) * Mathf.Exp(-t * 34) + Ton(t, 900, 300, 60) * Mathf.Exp(-t * 60) * .5f);
            Clic = Fait("clic", .04f, t => Ton(t, 1700, 900, 90) * Mathf.Exp(-t * 130)); Vide = Fait("vide", .06f, t => (B() * .5f + Ton(t, 700, 500, 50)) * Mathf.Exp(-t * 130));
            Recharge1 = Fait("retrait", .16f, t => B() * (Mathf.Exp(-t * 180) + .8f * (t > .08f ? Mathf.Exp(-(t - .08f) * 160) : 0)) + Ton(t, 500, 300, 20) * Mathf.Exp(-t * 60) * .4f);
            Recharge2 = Fait("verrouillage", .2f, t => (t > .05f ? (B() + Ton(t - .05f, 1100, 380, 60)) * Mathf.Exp(-(t - .05f) * 90) : B() * .2f * t * 20));
            TouchePlus = Fait("touché", .08f, t => Ton(t, 1500, 1350, 30) * Mathf.Exp(-t * 55)); Ko = Fait("élimination", .3f, t => Ton(t, 980, 980, 1) * Mathf.Exp(-t * 26) + (t > .09f ? Ton(t - .09f, 1470, 1470, 1) * Mathf.Exp(-(t - .09f) * 16) : 0));
            var s3 = Souffle(.35f, .05f, 14); Aie = Fait("reçu", .35f, t => s3(t) * Mathf.Exp(-t * 11) * 1.8f + Ton(t, 190, 55, 24) * Mathf.Exp(-t * 12));
            Bip = Fait("bip", .12f, t => Ton(t, 660, 660, 1) * Mathf.Exp(-t * 18)); Depart = Fait("départ", .7f, t => (Ton(t, 392, 392, 1) + Ton(t, 587, 587, 1) * .8f + Ton(t, 1174, 1174, 1) * .25f) * Mathf.Exp(-t * 5));
            Victoire = Fait("victoire", 1.3f, t => Suite(t, .13f, 392, 494, 587, 784, 988)); Defaite = Fait("défaite", 1.2f, t => Suite(t, .2f, 392, 349, 311, 233));
            RobotTir = Air("tir robot", .2f, 210, .4f, .3f); RobotChute = Fait("chute robot", .8f, t => Mathf.Sign(Ton(t, 320, 38, 4)) * Mathf.Exp(-t * 4) * .3f + B() * Mathf.Exp(-Mathf.Abs(t - .45f) * 34) * .8f); Pare = Fait("paré", .3f, t => (Ton(t, 1900, 1850, 5) + Ton(t, 2870, 2850, 5) * .5f) * Mathf.Exp(-t * 14));
        }
        static float Suite(float t, float pas, params float[] f) { float r = 0; for (int i = 0; i < f.Length; i++) { float u = t - i * pas; if (u > 0) r += (Mathf.Sin(u * f[i] * 6.2832f) + .3f * Mathf.Sin(u * f[i] * 12.566f)) * Mathf.Exp(-u * 5) * Mathf.Min(1, u * 200); } return r; }
        public void Joue(AudioClip c, float vol = 1) { if (Progression.Son) plat.PlayOneShot(c, vol); }
        public void Ici(AudioClip c, Vector3 p, float vol = 1)
        {
            if (!Progression.Son) return; var a = place[k = (k + 1) % place.Length]; a.transform.position = p; a.clip = c; a.volume = vol; a.pitch = Random.Range(.92f, 1.08f); a.Play();
        }
        public static void Vibre() { if (!Progression.Vibration) return;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
