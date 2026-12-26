using System.Collections.Generic;
using UnityEngine;

namespace FrontCouleur
{
    /// <summary>Petit atelier 3D : tous les modèles et textures du jeu sont fabriqués ici, au démarrage.</summary>
    public sealed class Forme
    {
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color32> c = new List<Color32>(); readonly List<int> t = new List<int>();
        Color32 teinte; Matrix4x4 m = Matrix4x4.identity;
        /// <summary>Couleur hexadécimale et brillance (0 mat, 1 poli).</summary>
        public Forme Couleur(int hex, float brillance = .3f) { teinte = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, (byte)(brillance * 255)); return this; }
        public Forme Place(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0) { m = Matrix4x4.TRS(new Vector3(x, y, z), Quaternion.Euler(rx, ry, rz), Vector3.one); return this; }
        void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e)
        {
            Vector3 k = Vector3.Cross(b - a, d - a); if (k.sqrMagnitude < 1e-14f) k = Vector3.Cross(d - a, e - a); k = m.MultiplyVector(k).normalized; int i = v.Count;
            foreach (var p in new[] { a, b, d, e }) { v.Add(m.MultiplyPoint3x4(p)); n.Add(k); c.Add(teinte); }
            t.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
        }
        /// <summary>Bloc aux arêtes biseautées. eff : réduction de la face avant (z+).</summary>
        public Forme Bloc(float lx, float ly, float lz, float b = .003f, float eff = 1)
        {
            float z = lz / 2; b = Mathf.Min(b, Mathf.Min(lx, Mathf.Min(ly, lz)) * .45f);
            var p = new Vector3[4][];
            for (int k = 0; k < 4; k++)
            {
                float zz = k == 0 ? -z : k == 1 ? -z + b : k == 2 ? z - b : z, r = k == 0 || k == 3 ? b : 0, s = k >= 2 ? eff : 1, hx = lx / 2 * s - r, hy = ly / 2 * s - r, q = Mathf.Min(b, Mathf.Min(hx, hy) * .8f);
                p[k] = new[] { new Vector3(-hx + q, -hy, zz), new Vector3(hx - q, -hy, zz), new Vector3(hx, -hy + q, zz), new Vector3(hx, hy - q, zz), new Vector3(hx - q, hy, zz), new Vector3(-hx + q, hy, zz), new Vector3(-hx, hy - q, zz), new Vector3(-hx, -hy + q, zz) };
            }
            for (int k = 0; k < 3; k++) for (int i = 0; i < 8; i++) { int j = (i + 1) % 8; Quad(p[k][i], p[k][j], p[k + 1][j], p[k + 1][i]); }
            for (int i = 1; i < 7; i++) { Quad(p[0][0], p[0][i + 1], p[0][i], p[0][i]); Quad(p[3][0], p[3][i], p[3][i + 1], p[3][i + 1]); }
            return this;
        }
        /// <summary>Solide tourné autour de l'axe z. profil : paires (z, rayon).</summary>
        public Forme Tour(int cotes, params float[] profil)
        {
            int l = profil.Length / 2;
            for (int k = 0; k < l - 1; k++)
            {
                float z0 = profil[k * 2], r0 = profil[k * 2 + 1], z1 = profil[k * 2 + 2], r1 = profil[k * 2 + 3]; var pente = new Vector2(z1 - z0, r0 - r1).normalized; int d = v.Count;
                for (int i = 0; i <= cotes; i++)
                {
                    float a = i * Mathf.PI * 2 / cotes, x = Mathf.Cos(a), y = Mathf.Sin(a); var nn = m.MultiplyVector(new Vector3(x * pente.x, y * pente.x, pente.y)).normalized;
                    v.Add(m.MultiplyPoint3x4(new Vector3(x * r0, y * r0, z0))); v.Add(m.MultiplyPoint3x4(new Vector3(x * r1, y * r1, z1))); n.Add(nn); n.Add(nn); c.Add(teinte); c.Add(teinte);
                    if (i < cotes) { int q = d + i * 2; t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 }); }
                }
            }
            return this;
        }
        public Forme Boule(float r, float ey = 1, int s = 14)
        {
            int d = v.Count, h = s / 2;
            for (int j = 0; j <= h; j++) for (int i = 0; i <= s; i++)
                {
                    float a = i * Mathf.PI * 2 / s, b = j * Mathf.PI / h; var q = new Vector3(Mathf.Cos(a) * Mathf.Sin(b), Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b));
                    v.Add(m.MultiplyPoint3x4(new Vector3(q.x * r, q.y * r * ey, q.z * r))); n.Add(m.MultiplyVector(new Vector3(q.x, q.y / ey, q.z)).normalized); c.Add(teinte);
                    if (j < h && i < s) { int k = d + j * (s + 1) + i; t.AddRange(new[] { k, k + 1, k + s + 1, k + 1, k + s + 2, k + s + 1 }); }
                }
            return this;
        }
        public Mesh Maillage(string nom)
        {
            var e = new Mesh { name = nom }; e.SetVertices(v); e.SetNormals(n); e.SetColors(c); e.SetTriangles(t, 0); e.RecalculateBounds(); return e;
        }
        public GameObject Objet(string nom, Transform parent, int calque = 0)
        {
            var g = new GameObject(nom) { layer = calque }; g.transform.SetParent(parent, false);
            g.AddComponent<MeshFilter>().sharedMesh = Maillage(nom); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Matieres.Solide; Matieres.Sobre(r); return g;
        }
    }

    public static class Matieres
    {
        public static Material Solide, Plan; public static Material[] Taches; public static Texture2D Rond, Ombre, Eclat; public static Sprite Cadre, Disque, Anneau, Goutte; public static Font Texte, Titre;
        public static readonly int Teinte = Shader.PropertyToID("_Teinte"), Blanc = Shader.PropertyToID("_Eclat"), Grille = Shader.PropertyToID("_FCGrille");
        static Shader Sh(string n) => Resources.Load<Shader>("Shaders/" + n);
        public static Material Voile(Texture t) => new Material(Sh("Voile")) { mainTexture = t };
        public static void Sobre(Renderer r) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; }
        public static void Prepare()
        {
            if (Solide != null) return;
            Solide = new Material(Sh("Solide")); Plan = new Material(Sh("Plan")); Texte = Resources.Load<Font>("Polices/Texte"); Titre = Resources.Load<Font>("Polices/Titre");
            Rond = Image(64, (x, y) => new Color(1, 1, 1, Mathf.Clamp01((1 - Mathf.Sqrt(x * x + y * y)) * 24)));
            Ombre = Image(64, (x, y) => { float k = Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y)); return new Color(0, 0, 0, k * k * .75f); });
            Eclat = Image(64, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); float k = Mathf.Clamp01(1 - r) * Mathf.Clamp01(1.15f - r - .5f * Mathf.Abs(Mathf.Sin(Mathf.Atan2(y, x) * 4))); return new Color(1, 1, 1, Mathf.Clamp01(k * 1.8f)); });
            Disque = Coupe(Rond, 0); Anneau = Coupe(Image(256, (x, y) => { float r = Mathf.Sqrt(x * x + y * y); return new Color(1, 1, 1, Mathf.Clamp01((1 - r) * 90) * Mathf.Clamp01((r - .9f) * 90)); }), 0);
            Cadre = Coupe(Image(64, (x, y) => { float dx = Mathf.Max(0, Mathf.Abs(x) - .5f), dy = Mathf.Max(0, Mathf.Abs(y) - .5f); return new Color(1, 1, 1, Mathf.Clamp01((.5f - Mathf.Sqrt(dx * dx + dy * dy)) * 30)); }), 24);
            Taches = new Material[5]; for (int i = 0; i < 5; i++) Taches[i] = new Material(Sh("Peinture")) { mainTexture = Tache(i, i == 4, false) };
            Goutte = Coupe(Tache(1, false, true), 0);
            Shader.SetGlobalFloat(Grille, 1); Lumiere(new Vector3(-.35f, -.85f, .4f), Color.white, 1);
        }
        public static void Lumiere(Vector3 dir, Color c, float force)
        {
            force = Mathf.Clamp(force, .35f, 1.5f);
            Shader.SetGlobalVector("_FCDir", dir.normalized); Shader.SetGlobalColor("_FCSoleil", c * (force * .78f)); Shader.SetGlobalColor("_FCCiel", c * (force * .52f)); Shader.SetGlobalColor("_FCSol", c * (force * .27f));
        }
        static Sprite Coupe(Texture2D t, float b) => Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
        static Texture2D Image(int s, System.Func<float, float, Color> f)
        {
            var p = new Color[s * s]; for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) p[y * s + x] = f((x + .5f) / s * 2 - 1, (y + .5f) / s * 2 - 1);
            var t = new Texture2D(s, s, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; t.SetPixels(p); t.Apply(true, true); return t;
        }
        /// <summary>Éclaboussure : un cœur épais, des bras et des gouttes, puis son relief.</summary>
        static Texture2D Tache(int graine, bool coulures, bool plate)
        {
            const int S = 192; var h = new float[S * S]; var al = new System.Random(77 + graine * 31); float A(float a, float b) => a + (float)al.NextDouble() * (b - a);
            void Bosse(float cx, float cy, float r, float k)
            {
                int x0 = Mathf.Max(0, (int)((cx - r) * S)), x1 = Mathf.Min(S - 1, (int)((cx + r) * S)), y0 = Mathf.Max(0, (int)((cy - r) * S)), y1 = Mathf.Min(S - 1, (int)((cy + r) * S));
                for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) { float dx = ((x + .5f) / S - cx) / r, dy = ((y + .5f) / S - cy) / r, d = 1 - dx * dx - dy * dy; if (d > 0) h[y * S + x] += d * d * k; }
            }
            float oy = coulures ? .72f : .5f; Bosse(.5f, oy, .27f, 1.5f);
            for (int i = 0; i < 9; i++) { float a = A(0, 6.28f), d = A(.08f, .15f); Bosse(.5f + Mathf.Cos(a) * d, oy + Mathf.Sin(a) * d, A(.08f, .15f), .9f); }
            for (int i = 0; i < 15; i++)
            {
                float a = i * .419f + A(-.15f, .15f), l = A(.22f, coulures ? .26f : .43f), r = A(.022f, .045f);
                for (float d = .14f; d < l; d += .012f) Bosse(.5f + Mathf.Cos(a) * d, oy + Mathf.Sin(a) * d, r * (1.5f - d / l), .5f);
                Bosse(.5f + Mathf.Cos(a) * l, oy + Mathf.Sin(a) * l, r * A(1, 1.7f), 1);
            }
            if (coulures) for (int i = 0; i < 5; i++) { float x = .5f + (i - 2) * .085f + A(-.02f, .02f), l = A(.3f, .62f), r = A(.022f, .036f); for (float d = 0; d < l; d += .01f) Bosse(x + Mathf.Sin(d * 14) * .004f, oy - d, r, .7f); Bosse(x, oy - l, r * 1.6f, 1.2f); }
            var p = new Color32[S * S];
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++)
                {
                    float H(int i, int j) => Mathf.Min(1.4f, h[Mathf.Clamp(j, 0, S - 1) * S + Mathf.Clamp(i, 0, S - 1)]);
                    float v = H(x, y), gx = Mathf.Clamp((H(x - 1, y) - H(x + 1, y)) * 2.6f, -1, 1), gy = Mathf.Clamp((H(x, y - 1) - H(x, y + 1)) * 2.6f, -1, 1), a = Mathf.Clamp01(v * 1.6f);
                    p[y * S + x] = plate ? new Color32(255, 255, 255, (byte)(Mathf.Clamp01((a - .4f) * 7) * 255)) : new Color32((byte)((gx * .5f + .5f) * 255), (byte)((gy * .5f + .5f) * 255), (byte)(Mathf.Clamp01(v / 1.4f) * 255), (byte)(a * 255));
                }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; t.SetPixels32(p); t.Apply(true, true); return t;
        }
    }
}
