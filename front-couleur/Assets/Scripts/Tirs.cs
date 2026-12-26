using System.Collections.Generic;
using UnityEngine;

namespace FrontCouleur
{
    public interface ITouchable { bool Recoit(int arme, Vector3 point, Vector3 dir); }
    /// <summary>Billes, taches et éclaboussures. Tout est recyclé : rien n'est créé pendant la partie.</summary>
    public sealed class Tirs : MonoBehaviour
    {
        struct Bille { public bool Vive; public Vector3 P, V; public float Fin; public int Arme; public Color32 C; public byte Camp; public Transform T; public float Taille; }
        public const byte Moi = 0, Robot = 1, Distant = 2;
        struct Tache { public Transform T, Support; public Vector3 Pl; public Quaternion Ql; public Renderer R; public float Ne, L; public bool Coule, Lie; }
        const int NB = 96, NT = 180; public static Tirs I; readonly Bille[] b = new Bille[NB]; readonly Tache[] ta = new Tache[NT]; int ib, it; ParticleSystem gouttes, eclair; MaterialPropertyBlock bloc;
        public System.Action<Vector3> JoueurTouche;                                   // une bille de robot m'atteint
        public System.Func<Vector3, Vector3, float> CherchePote;                      // renvoie la position (0 à 1) sur le segment, ou -1
        public System.Action<int, Vector3, Vector3> PoteTouche; public System.Action Manque;
        void Awake()
        {
            I = this; bloc = new MaterialPropertyBlock(); var boule = new Forme().Couleur(0xffffff, .9f).Boule(1, 1, 12).Maillage("bille");
            for (int i = 0; i < NB; i++) { var g = new GameObject("Bille"); g.transform.SetParent(transform); g.AddComponent<MeshFilter>().sharedMesh = boule; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = Matieres.Solide; Matieres.Sobre(r); g.SetActive(false); b[i].T = g.transform; }
            var q = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; q.RecalculateNormals(); q.RecalculateBounds();
            for (int i = 0; i < NT; i++) { var g = new GameObject("Tache"); g.transform.SetParent(transform); g.AddComponent<MeshFilter>().sharedMesh = q; var r = g.AddComponent<MeshRenderer>(); Matieres.Sobre(r); g.SetActive(false); ta[i].T = g.transform; ta[i].R = r; }
            gouttes = Particules("Gouttes", Matieres.Rond, 1.1f, 500); eclair = Particules("Souffle", Matieres.Eclat, 0, 40);
        }
        ParticleSystem Particules(string n, Texture t, float grav, int max)
        {
            var g = new GameObject(n); g.transform.SetParent(transform); var p = g.AddComponent<ParticleSystem>(); p.Stop(); var m = p.main; m.loop = false; m.playOnAwake = false; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = grav;
            var e = p.emission; e.enabled = false; var s = p.sizeOverLifetime; s.enabled = true; s.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, .1f)); var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Matieres.Voile(t); return p;
        }
        public void Vide() { for (int i = 0; i < NB; i++) { b[i].Vive = false; b[i].T.gameObject.SetActive(false); } for (int i = 0; i < NT; i++) { ta[i].Support = null; ta[i].T.gameObject.SetActive(false); } gouttes.Clear(); eclair.Clear(); }

        public void Tire(Vector3 p, Vector3 v, int arme, Color32 c, byte camp)
        {
            ref var x = ref b[ib = (ib + 1) % NB]; x.Vive = true; x.P = p; x.V = v; x.Fin = Time.time + 3; x.Arme = arme; x.C = c; x.Camp = camp; x.Taille = camp == Robot ? .022f : .013f;
            bloc.Clear(); bloc.SetColor(Matieres.Teinte, c); x.T.GetComponent<Renderer>().SetPropertyBlock(bloc); x.T.position = p; x.T.gameObject.SetActive(true);
        }
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f); if (dt <= 0) return; Vector3 tete = MondeAR.I.Cam.transform.position; const int masque = 1 << MondeAR.Decor | 1 << MondeAR.Cibles;
            for (int i = 0; i < NB; i++)
            {
                ref var x = ref b[i]; if (!x.Vive) continue; Vector3 a = x.P; Balistique.Avance(ref x.P, ref x.V, dt); Vector3 d = x.P - a; float l = d.magnitude; if (l < 1e-5f) continue; d /= l;
                bool mur = Physics.Raycast(a, d, out var h, l + x.Taille, x.Camp == Moi ? masque : 1 << MondeAR.Decor, QueryTriggerInteraction.Ignore); float km = mur ? h.distance / l : 2;
                if (x.Camp == Robot && Balistique.Segments(a, x.P, tete, tete - Vector3.up * .55f, out float k) < .19f && k < km) { Fin(ref x); JoueurTouche?.Invoke(a - tete); continue; }
                if (x.Camp == Moi && CherchePote != null) { float kp = CherchePote(a, x.P); if (kp >= 0 && kp < km) { Vector3 p = a + d * (kp * l); Fin(ref x); Gicle(p, -d, x.C, 26); PoteTouche?.Invoke(x.Arme, p, d); continue; } }
                if (mur)
                {
                    Fin(ref x); Impact(h.point, h.normal, d, h.collider.transform, x.C, x.Camp == Robot ? 1.1f : x.Arme == 1 ? 1.35f : x.Arme == 2 ? .8f : 1);
                    var cible = x.Camp == Moi ? h.collider.GetComponentInParent<ITouchable>() : null; if (cible != null) cible.Recoit(x.Arme, h.point, d); else if (x.Camp == Moi) Manque?.Invoke(); continue;
                }
                if (Time.time > x.Fin || x.P.y < MondeAR.I.HauteurSol - 4) { Fin(ref x); if (x.Camp == Moi) Manque?.Invoke(); continue; }
                x.T.position = x.P; float e = Mathf.Clamp(l * .5f / x.Taille, 1, 5); x.T.localScale = new Vector3(x.Taille, x.Taille, x.Taille * e); x.T.rotation = Quaternion.LookRotation(d);
            }
            for (int i = 0; i < NT; i++) if (ta[i].Coule) { float g = Time.time - ta[i].Ne; ta[i].T.localScale = new Vector3(ta[i].L, ta[i].L * (g < .07f ? .5f + g * 7 : 1 + .4f * (1 - Mathf.Exp(-(g - .07f) * .9f))), 1); if (g > 6) ta[i].Coule = false; }
        }
        /// <summary>Les surfaces bougent un peu quand l'AR affine sa mesure : les taches les suivent.</summary>
        void LateUpdate()
        {
            for (int i = 0; i < NT; i++) { ref var t = ref ta[i]; if (!t.Lie) continue; if (t.Support == null) { t.Lie = false; continue; } bool vu = t.Support.gameObject.activeInHierarchy; if (t.R.enabled != vu) t.R.enabled = vu; t.T.SetPositionAndRotation(t.Support.TransformPoint(t.Pl), t.Support.rotation * t.Ql); }
        }
        static void Fin(ref Bille x) { x.Vive = false; x.T.gameObject.SetActive(false); }
        public void Impact(Vector3 p, Vector3 n, Vector3 dir, Transform sur, Color32 c, float force)
        {
            if (Vector3.Dot(n, dir) > 0) n = -n; bool vertical = Mathf.Abs(n.y) < .4f, dur = sur.gameObject.layer == MondeAR.Cibles; ref var t = ref ta[it = (it + 1) % NT]; int m = vertical && !dur && Random.value < .6f ? 4 : Random.Range(0, 4);
            t.R.enabled = true; t.T.gameObject.SetActive(true); t.R.sharedMaterial = Matieres.Taches[m]; Color f = c; f *= Random.Range(.92f, 1.04f); f.a = 1; bloc.Clear(); bloc.SetColor(Matieres.Teinte, f); t.R.SetPropertyBlock(bloc);
            t.L = (dur ? .12f : .2f) * force * Random.Range(.8f, 1.25f); t.Ne = Time.time; t.Coule = m == 4; Vector3 haut = vertical ? Vector3.up : Vector3.ProjectOnPlane(dir, n); if (haut.sqrMagnitude < .001f) haut = Vector3.Cross(n, Vector3.right);
            var q = Quaternion.LookRotation(-n, haut); if (m != 4) q *= Quaternion.Euler(0, 0, Random.Range(0, 360f)); p += n * (.004f + (it % 9) * .0004f);
            t.T.localScale = new Vector3(t.L, t.L, 1); t.T.SetPositionAndRotation(p, q); t.Support = sur; t.Lie = true; t.Pl = sur.InverseTransformPoint(p); t.Ql = Quaternion.Inverse(sur.rotation) * q;
            Gicle(p, n, c, (int)(14 * force)); Sons.I.Ici(dur ? Sons.I.SplashDur : Sons.I.Splash, p, .8f);
        }
        public void Gicle(Vector3 p, Vector3 n, Color32 c, int nb)
        {
            for (int i = 0; i < nb; i++) { var e = new ParticleSystem.EmitParams { position = p, velocity = (n + Random.insideUnitSphere * .9f).normalized * Random.Range(.5f, 2.6f), startSize = Random.Range(.006f, .022f), startLifetime = Random.Range(.25f, .6f), startColor = c }; gouttes.Emit(e, 1); }
        }
        public void Souffle(Vector3 p, float t) { var e = new ParticleSystem.EmitParams { position = p, velocity = Vector3.zero, startSize = t, startLifetime = .06f, startColor = new Color32(235, 240, 245, 150) }; eclair.Emit(e, 1); }
    }
}
