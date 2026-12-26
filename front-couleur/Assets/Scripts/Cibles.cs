using UnityEngine;

namespace FrontCouleur
{
    public enum Genre { Rouleur, Eclaireur, Rempart }

    /// <summary>Robot d'entraînement monté sur une roue. Il se déplace au sol, vise, prévient, puis tire.</summary>
    public sealed class Robot : MonoBehaviour, ITouchable
    {
        public Genre Type; public int Pv, PvMax; public bool Vivant = true; public System.Action<Robot, bool> Touche;   // vrai : éliminé
        Transform corps, roue, bras, plaque; Renderer[] rendus; Transform ombre; LineRenderer trait; Vector3 but, vit; float prochainBut, etat, eclat, chute, dur, taille, ne; int salve; float prochaineBille; MaterialPropertyBlock bloc; Vector3 vise;
        static readonly float[] Tailles = { 1, .72f, 1.22f }, Vitesses = { .75f, 1.35f, .4f }; static readonly int[] Vies = { 100, 60, 260 };
        public static Robot Cree(Genre g, Vector3 p, float difficulte)
        {
            var o = new GameObject("Robot " + g) { layer = MondeAR.Cibles }; o.transform.position = p; var r = o.AddComponent<Robot>(); r.Type = g; r.taille = Tailles[(int)g]; r.PvMax = r.Pv = Vies[(int)g]; r.dur = difficulte; r.Monte(); return r;
        }
        void Monte()
        {
            bloc = new MaterialPropertyBlock(); int L = MondeAR.Cibles, blanc = 0xe9e6dc, noir = 0x1d2023, acc = Type == Genre.Rouleur ? 0x2f6f8f : Type == Genre.Eclaireur ? 0xd9a21b : 0x8e2f2a; transform.localScale = Vector3.one * taille; but = transform.position; ne = Time.time;
            corps = new GameObject("Corps") { layer = L }.transform; corps.SetParent(transform, false); corps.localPosition = Vector3.up * .17f;
            var f = new Forme(); f.Couleur(noir, .3f).Place(-.105f, .06f, 0).Bloc(.022f, .24f, .06f, .008f); f.Place(.105f, .06f, 0).Bloc(.022f, .24f, .06f, .008f); f.Place(0, .2f, 0).Bloc(.24f, .05f, .14f, .015f);
            f.Couleur(0x6b7278, .6f).Place(0, .22f, 0, -90).Tour(16, 0, .05f, .1f, .035f, .16f, .035f); f.Couleur(blanc, .45f).Place(0, .52f, 0).Bloc(.34f, .34f, .22f, .05f, .84f); f.Couleur(acc, .5f).Place(0, .56f, .095f).Bloc(.2f, .12f, .05f, .018f); f.Couleur(noir, .3f).Place(0, .4f, .1f).Bloc(.16f, .035f, .03f, .008f);
            f.Couleur(noir, .4f).Place(-.2f, .6f, 0, 0, 90).Tour(16, -.03f, 0, -.03f, .055f, .04f, .055f, .04f, 0); f.Place(.16f, .6f, 0, 0, 90).Tour(16, -.03f, 0, -.03f, .055f, .04f, .055f, .04f, 0); f.Couleur(0x6b7278, .5f).Place(0, .72f, 0, -90).Tour(14, -.03f, .04f, .05f, .032f);
            f.Couleur(blanc, .5f).Place(0, .83f, 0).Boule(.12f, .82f, 20); f.Couleur(noir, .95f).Place(0, .83f, .055f).Bloc(.17f, .06f, .12f, .025f); f.Couleur(0xff5a1f, 1).Place(.03f, .83f, .117f).Bloc(.04f, .02f, .012f, .004f); f.Couleur(acc, .6f).Place(-.085f, .87f, -.03f, -90).Tour(8, 0, .005f, .19f, .004f, .19f, .011f, .21f, .011f, .22f, 0); f.Couleur(acc, .4f).Place(0, .56f, -.14f).Bloc(.2f, .24f, .08f, .025f);
            f.Objet("Buste", corps, L);
            var w = new Forme(); w.Couleur(noir, .15f).Place(0, 0, 0, 0, 90).Tour(26, -.05f, .12f, -.045f, .155f, 0, .17f, .045f, .155f, .05f, .12f, .05f, .06f, .062f, .045f, .062f, 0); w.Place(0, 0, 0, 0, -90).Tour(26, .05f, .12f, .05f, .06f, .062f, .045f, .062f, 0); w.Couleur(acc, .5f); for (int i = 0; i < 6; i++) { float a = i * 1.047f; w.Place(0, Mathf.Cos(a) * .162f, Mathf.Sin(a) * .162f, i * 60).Bloc(.06f, .014f, .03f, .004f); }
            roue = w.Objet("Roue", transform, L).transform; roue.localPosition = Vector3.up * .17f;
            bras = new GameObject("Bras") { layer = L }.transform; bras.SetParent(corps, false); bras.localPosition = new Vector3(.24f, .6f, 0); var b = new Forme(); b.Couleur(blanc, .45f).Place(0, 0, .09f).Bloc(.07f, .075f, .22f, .02f); b.Couleur(noir, .5f).Place(0, 0, .2f).Tour(18, 0, .03f, .02f, .03f, .02f, .02f, .17f, .02f, .17f, .027f, .2f, .027f, .2f, .013f, .13f, 0); b.Couleur(acc, .8f).Place(0, .07f, .1f).Boule(.045f, .8f, 14); b.Objet("Lanceur", bras, L);
            if (Type == Genre.Rempart) { plaque = new Forme().Couleur(0x4b5157, .5f).Place(0, 0, 0).Bloc(.56f, .52f, .03f, .012f).Couleur(0xd9a21b, .4f).Place(0, .19f, .017f).Bloc(.5f, .04f, .01f, .003f).Objet("Plaque", corps, L).transform; plaque.localPosition = new Vector3(0, .32f, .24f); plaque.gameObject.AddComponent<BoxCollider>(); }
            Boite(corps, new Vector3(0, .52f, 0), new Vector3(.36f, .36f, .26f)); Boite(corps, new Vector3(0, .17f, 0), new Vector3(.24f, .26f, .14f)); Boite(roue, Vector3.zero, new Vector3(.11f, .3f, .3f)); var t = new GameObject("Tête") { layer = L }; t.transform.SetParent(corps, false); t.transform.localPosition = Vector3.up * .83f; t.AddComponent<SphereCollider>().radius = .125f; var bb = bras.gameObject.AddComponent<BoxCollider>(); bb.center = new Vector3(0, .02f, .16f); bb.size = new Vector3(.09f, .13f, .38f);
            rendus = GetComponentsInChildren<Renderer>(); ombre = Disque(transform, .75f);
            var l = new GameObject("Trait"); l.transform.SetParent(transform, false); trait = l.AddComponent<LineRenderer>(); trait.sharedMaterial = Matieres.Voile(Texture2D.whiteTexture); trait.positionCount = 2; trait.startWidth = .012f; trait.endWidth = .004f; trait.useWorldSpace = true; trait.startColor = new Color(1, .2f, .1f, .9f); trait.endColor = new Color(1, .2f, .1f, .15f); trait.enabled = false; Matieres.Sobre(trait);
            etat = Time.time + Random.Range(1.8f, 3.4f);
        }
        static void Boite(Transform t, Vector3 c, Vector3 s) { var b = t.gameObject.AddComponent<BoxCollider>(); b.center = c; b.size = s; }
        static Material mOmbre;
        public static Transform Disque(Transform p, float d)
        {
            if (mOmbre == null) mOmbre = Matieres.Voile(Matieres.Ombre); var g = new GameObject("Ombre"); g.transform.SetParent(p, false); g.transform.localPosition = Vector3.up * .006f; g.transform.localRotation = Quaternion.Euler(90, 0, 0); g.transform.localScale = Vector3.one * d;
            var m = new Mesh { vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mOmbre; Matieres.Sobre(r); return g.transform;
        }
        public bool Recoit(int arme, Vector3 p, Vector3 dir)
        {
            if (!Vivant) return false;
            if (plaque != null && Vector3.Dot(dir, corps.forward) < -.35f && Mathf.Abs(corps.InverseTransformPoint(p).z - .24f) < .05f) { Sons.I.Ici(Sons.I.Pare, p, .6f); return false; }   // le blindage arrête tout de face
            bool tete = p.y > corps.TransformPoint(Vector3.up * .73f).y; Pv -= Armes.Toutes[arme].Degats * (tete ? 2 : 1); eclat = 1; vit += Vector3.ProjectOnPlane(dir, Vector3.up) * .25f;
            if (Pv <= 0) { Vivant = false; chute = Time.time; trait.enabled = false; Sons.I.Ici(Sons.I.RobotChute, transform.position); Tirs.I.Gicle(corps.TransformPoint(Vector3.up * .5f), Vector3.up, Progression.Peintures[Progression.PeintureChoisie].C, 45); foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false; }
            Touche?.Invoke(this, !Vivant); return true;
        }
        void Update()
        {
            float dt = Time.deltaTime, t = Time.time; if (dt <= 0) return; eclat = Mathf.Max(0, eclat - dt * 7); bloc.Clear(); bloc.SetFloat(Matieres.Blanc, eclat * .6f); foreach (var r in rendus) r.SetPropertyBlock(bloc);
            var m = MondeAR.I; Vector3 cam = m.Cam.transform.position, p = transform.position; p.y = Mathf.Lerp(p.y, m.HauteurSol, dt * 5);
            if (!Vivant) { float k = Mathf.Clamp01((t - chute) / .5f); corps.localRotation = Quaternion.Euler(-88 * k * k, 0, 9 * k); transform.position = p; if (t - chute > 2.2f) { transform.localScale = Vector3.one * taille * Mathf.Clamp01(1 - (t - chute - 2.2f) * 3); if (t - chute > 2.6f) Destroy(gameObject); } return; }
            transform.localScale = Vector3.one * taille * Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - ne) * 2.5f));
            Vector3 vers = cam - p; vers.y = 0; float dist = vers.magnitude; vers = dist > .01f ? vers / dist : Vector3.forward; bool arrete = trait.enabled || salve > 0;
            if (t > prochainBut) { prochainBut = t + Random.Range(1.6f, 3.6f); but = Autour(cam, p, Type == Genre.Rempart ? 1.6f : 2f, 4f); }
            Vector3 d = but - p; d.y = 0; Vector3 voulu = arrete || d.magnitude < .12f ? Vector3.zero : d.normalized * Vitesses[(int)Type] * (1 + dur * .05f); if (dist < 1.1f) voulu = -vers * .8f; vit = Vector3.Lerp(vit, voulu, dt * 4);
            if (vit.sqrMagnitude > .0004f && Physics.SphereCast(p + Vector3.up * .45f, .16f * taille, vit.normalized, out var h, .3f, 1 << MondeAR.Decor) && h.normal.y < .5f) { vit = Vector3.ProjectOnPlane(vit, h.normal) * .5f; prochainBut = 0; }
            p += vit * dt; transform.position = p; var local = transform.InverseTransformDirection(vit); roue.Rotate(local.z * dt / (.17f * taille) * Mathf.Rad2Deg, 0, 0, Space.Self);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(vers), dt * 5); corps.localRotation = Quaternion.Slerp(corps.localRotation, Quaternion.Euler(local.z * 14, 0, -local.x * 14), dt * 6); corps.localPosition = Vector3.up * (.17f + Mathf.Sin(t * 3 + ne) * .006f);
            Vector3 bouche = bras.position + bras.forward * .42f * taille; bras.rotation = Quaternion.Slerp(bras.rotation, Quaternion.LookRotation(cam - Vector3.up * .1f - bras.position), dt * 7);
            if (salve > 0) { if (t > prochaineBille) { salve--; prochaineBille = t + (Type == Genre.Eclaireur ? .16f : .28f); float v = 7.5f + Mathf.Min(4, dur * .35f), e = Mathf.Max(.05f, .24f - dur * .012f); Vector3 dir = Balistique.Vise(bouche, vise + Random.insideUnitSphere * e, v); Tirs.I.Tire(bouche, dir * v, 0, new Color32(214, 34, 34, 255), Tirs.Robot); Sons.I.Ici(Sons.I.RobotTir, bouche, .8f); if (salve == 0) etat = t + Random.Range(1.7f, 3.4f) / (1 + dur * .05f); } }
            else if (trait.enabled) { if (t < etat - .22f) vise = cam - Vector3.up * .15f; trait.SetPosition(0, bouche); trait.SetPosition(1, vise); if (t > etat) { trait.enabled = false; salve = Type == Genre.Rempart ? 5 : Type == Genre.Eclaireur ? 2 : 3; prochaineBille = t; } }
            else if (t > etat) { if (Physics.Linecast(bouche, cam, 1 << MondeAR.Decor)) etat = t + .4f; else { trait.enabled = true; trait.SetPosition(0, bouche); trait.SetPosition(1, cam); etat = t + Mathf.Max(.5f, .95f - dur * .03f); vise = cam; } }
        }
        static Vector3 Autour(Vector3 cam, Vector3 p, float min, float max)
        {
            Vector3 r = p; for (int i = 0; i < 12; i++) { float a = Mathf.Atan2(p.x - cam.x, p.z - cam.z) + Random.Range(-.8f, .8f); r = new Vector3(cam.x + Mathf.Sin(a) * Random.Range(min, max), p.y, cam.z + Mathf.Cos(a) * Random.Range(min, max)); if (MondeAR.I.SurSol(r)) break; } return r;
        }
    }

    /// <summary>Cible sur pied : fixe ou mobile, elle tombe quand on la touche.</summary>
    public sealed class Cible : MonoBehaviour, ITouchable
    {
        public System.Action<Cible, int> Touche; public bool Mobile, Reste; Transform pivot; float chute = -1, ne, phase; Vector3 depart, axe;
        public static Cible Cree(Vector3 p, bool mobile, bool reste)
        {
            var g = new GameObject("Cible") { layer = MondeAR.Cibles }; g.transform.position = p; Vector3 d = MondeAR.I.Cam.transform.position - p; d.y = 0; if (d.sqrMagnitude > .001f) g.transform.rotation = Quaternion.LookRotation(d); var c = g.AddComponent<Cible>(); c.Mobile = mobile; c.Reste = reste; c.ne = Time.time; c.depart = p; c.axe = g.transform.right; c.phase = Random.Range(0, 6.28f);
            float h = Random.Range(.55f, 1.05f); new Forme().Couleur(0x1d2023, .3f).Place(0, .02f, 0).Bloc(.3f, .035f, .22f, .01f).Couleur(0x6b7278, .5f).Place(0, h / 2, 0).Bloc(.03f, h, .03f, .005f).Objet("Pied", g.transform, MondeAR.Cibles); c.pivot = new GameObject("Pivot") { layer = MondeAR.Cibles }.transform; c.pivot.SetParent(g.transform, false); c.pivot.localPosition = Vector3.up * h;
            var f = new Forme(); f.Couleur(0xe9e6dc, .3f).Place(0, .17f, 0).Tour(30, -.015f, 0, -.015f, .17f, .012f, .17f, .012f, .125f); f.Couleur(0x2f6f8f, .3f).Tour(30, .0121f, .125f, .0121f, .08f).Couleur(0xe9e6dc, .3f).Tour(30, .0122f, .08f, .0122f, .04f).Couleur(0xff5a1f, .4f).Tour(24, .0123f, .04f, .0123f, 0); f.Objet("Disque", c.pivot, MondeAR.Cibles); var b = c.pivot.gameObject.AddComponent<BoxCollider>(); b.center = new Vector3(0, .17f, 0); b.size = new Vector3(.32f, .32f, .03f); Robot.Disque(g.transform, .5f); return c;
        }
        public bool Recoit(int arme, Vector3 p, Vector3 d)
        {
            if (chute > 0) return false; float r = Vector3.Distance(p, pivot.TransformPoint(Vector3.up * .17f)); int pts = r < .05f ? 50 : r < .09f ? 30 : r < .13f ? 20 : 10; chute = Time.time; pivot.GetComponent<Collider>().enabled = false; Touche?.Invoke(this, pts); return true;
        }
        void Update()
        {
            float t = Time.time; if (Mobile) { var p = depart + axe * Mathf.Sin((t - ne) * 1.1f + phase) * .55f; p.y = MondeAR.I.HauteurSol; transform.position = p; }
            transform.localScale = Vector3.one * Mathf.Clamp01((t - ne) * 4); if (chute < 0) return; float k = Mathf.Clamp01((t - chute) * 6); pivot.localRotation = Quaternion.Euler(-95 * k, 0, 0);
            if (t - chute < 1.6f) return; if (Reste) { chute = -1; pivot.localRotation = Quaternion.identity; pivot.GetComponent<Collider>().enabled = true; } else Destroy(gameObject);
        }
    }

    /// <summary>Abri gonflable : il arrête les billes des deux camps et garde la peinture.</summary>
    public static class Abri
    {
        public static GameObject Cree(Vector3 p, int type)
        {
            var g = new GameObject("Abri") { layer = MondeAR.Decor }; g.transform.position = p; Vector3 d = MondeAR.I.Cam.transform.position - p; d.y = 0; if (d.sqrMagnitude > .001f) g.transform.rotation = Quaternion.LookRotation(d); var f = new Forme(); GameObject o;
            if (type == 0) { f.Couleur(0x2f6f8f, .55f).Place(0, .16f, 0).Bloc(.95f, .32f, .3f, .1f).Couleur(0xe9e6dc, .5f).Place(0, .42f, 0).Bloc(.8f, .26f, .25f, .09f).Couleur(0x1d2023, .3f).Place(0, .3f, 0).Bloc(.7f, .03f, .28f, .01f); o = f.Objet("Muret", g.transform, MondeAR.Decor); var b = o.AddComponent<BoxCollider>(); b.center = new Vector3(0, .275f, 0); b.size = new Vector3(.93f, .55f, .29f); }
            else { f.Couleur(0xd9a21b, .55f).Place(0, 0, 0, -90).Tour(28, 0, .2f, .04f, .25f, .42f, .24f, .46f, .2f).Couleur(0xe9e6dc, .5f).Place(0, .44f, 0, -90).Tour(28, 0, .2f, .04f, .23f, .4f, .2f, .5f, .12f, .52f, 0); o = f.Objet("Tour", g.transform, MondeAR.Decor); var c = o.AddComponent<CapsuleCollider>(); c.center = Vector3.up * .47f; c.radius = .225f; c.height = .98f; }
            Robot.Disque(g.transform, type == 0 ? 1.25f : .8f); return g;
        }
    }
}
