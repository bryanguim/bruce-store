using UnityEngine;

namespace FrontCouleur
{
    /// <summary>L'arme tenue par le joueur : modèle, recul, balancement, rechargement et tir.</summary>
    public sealed class ArmeVue : MonoBehaviour
    {
        public int Index { get; private set; } public int Munitions => mun[Index]; public bool EnRecharge => finRecharge > 0; public float Avancement => EnRecharge ? 1 - (finRecharge - Time.time) / Def.Recharge : 1; public ArmeDef Def => Armes.Toutes[Index];
        public bool Gachette, Permis; public System.Action<Vector3, Vector3> Tire; public System.Action Change; public float Ouverture { get; private set; }
        readonly GameObject[] modeles = new GameObject[3]; readonly Transform[] chargeurs = new Transform[3]; readonly Vector3[] bouches = { new Vector3(0, .032f, .215f), new Vector3(0, .03f, .47f), new Vector3(0, .02f, .36f) }; readonly Renderer[][] peints = new Renderer[3][]; readonly int[] mun = new int[3]; float finRecharge, dernier, recul, entre; Vector2 bal; Quaternion avant; bool pris, claque; MaterialPropertyBlock bloc;
        public const int Gris = 0x2b2f33, Clair = 0x555c62, Noir = 0x15171a, Sable = 0xb7a27c;
        void Awake()
        {
            bloc = new MaterialPropertyBlock();
            for (int i = 0; i < 3; i++) { modeles[i] = Construit(i, transform, MondeAR.Arme, out chargeurs[i], out peints[i]); modeles[i].SetActive(false); }
            Remplit(); gameObject.SetActive(false);
        }
        /// <summary>Trois lanceurs de billes dessinés pour ce jeu. Sert aussi à l'armurerie.</summary>
        public static GameObject Construit(int i, Transform parent, int calque, out Transform chargeur, out Renderer[] peints)
        {
            var g = new GameObject(Armes.Toutes[i].Nom) { layer = calque }; g.transform.SetParent(parent, false); var f = new Forme(); Forme p = new Forme(), c = new Forme();
            if (i == 0)
            {
                f.Couleur(Gris, .45f).Place(0, .032f, .05f).Bloc(.032f, .036f, .21f, .005f); f.Couleur(Noir, .2f).Place(0, .005f, .05f).Bloc(.027f, .022f, .17f, .004f); f.Place(0, -.05f, -.025f, 14).Bloc(.029f, .1f, .044f, .008f);
                for (int k = 0; k < 5; k++) f.Couleur(Clair, .3f).Place(0, .034f, -.045f + k * .009f).Bloc(.0335f, .026f, .004f, .001f);
                f.Couleur(Clair, .6f).Place(0, .032f, .15f).Tour(18, 0, .009f, .055f, .009f, .055f, .0065f, .02f, .0065f, .02f, 0); f.Couleur(Noir).Place(0, -.012f, .035f).Bloc(.007f, .004f, .05f, .001f); f.Place(0, -.002f, .06f).Bloc(.007f, .022f, .004f, .001f); f.Couleur(Clair).Place(0, 0, .035f, -12).Bloc(.006f, .02f, .005f, .001f);
                f.Couleur(Noir).Place(-.009f, .056f, -.045f).Bloc(.006f, .01f, .008f, .001f); f.Place(.009f, .056f, -.045f).Bloc(.006f, .01f, .008f, .001f); f.Place(0, .056f, .145f).Bloc(.004f, .01f, .006f, .001f);
                p.Couleur(0xffffff, .7f).Place(0, .055f, .05f).Bloc(.014f, .012f, .1f, .003f); p.Place(0, .062f, .145f).Boule(.0022f, 1, 8); c.Couleur(Noir, .3f).Place(0, -.062f, -.028f, 14).Bloc(.021f, .092f, .031f, .004f); c.Couleur(0xffffff, .6f).Place(0, -.108f, -.039f, 14).Bloc(.031f, .012f, .046f, .003f);
            }
            else if (i == 1)
            {
                f.Couleur(Gris, .4f).Place(0, .025f, .02f).Bloc(.044f, .058f, .24f, .007f); f.Couleur(Sable, .2f).Place(0, .014f, .2f).Bloc(.046f, .05f, .17f, .01f, .9f); f.Place(0, .003f, -.18f, -4).Bloc(.036f, .08f, .15f, .012f); f.Couleur(Noir, .15f).Place(0, .0f, -.262f, -4).Bloc(.04f, .1f, .018f, .006f); f.Couleur(Gris).Place(0, .025f, -.11f).Bloc(.028f, .034f, .06f, .005f);
                f.Couleur(Noir, .25f).Place(0, -.045f, -.055f, 18).Bloc(.03f, .095f, .04f, .009f); f.Couleur(Clair, .65f).Place(0, .03f, .27f).Tour(20, 0, .0115f, .16f, .0105f, .16f, .017f, .2f, .017f, .2f, .008f, .15f, .008f, .15f, 0);
                for (int k = 0; k < 4; k++) f.Couleur(Noir).Place(0, .03f, .438f + k * .008f).Bloc(.036f, .008f, .003f, .001f); for (int k = 0; k < 12; k++) f.Couleur(Noir, .3f).Place(0, .058f, -.075f + k * .022f).Bloc(.022f, .008f, .012f, .002f);
                f.Couleur(Noir, .5f).Place(0, .096f, -.02f).Tour(20, -.075f, .0f, -.075f, .017f, -.045f, .017f, -.03f, .0125f, .05f, .0125f, .075f, .021f, .11f, .021f, .11f, .018f, .1f, 0); f.Place(0, .073f, -.035f).Bloc(.016f, .022f, .016f, .002f); f.Place(0, .073f, .02f).Bloc(.016f, .022f, .016f, .002f); f.Place(0, -.012f, -.01f).Bloc(.008f, .004f, .055f, .001f);
                p.Couleur(0xffffff, .7f).Place(0, .096f, .089f).Tour(20, 0, .0222f, .008f, .0222f, .008f, .017f); p.Place(.0225f, .03f, .02f).Bloc(.002f, .012f, .17f, .0008f); p.Place(-.0225f, .03f, .02f).Bloc(.002f, .012f, .17f, .0008f); c.Couleur(Noir, .35f).Place(0, -.045f, .06f, -8).Bloc(.026f, .1f, .056f, .006f); c.Couleur(0xffffff, .6f).Place(0, -.094f, .068f, -8).Bloc(.031f, .014f, .062f, .004f);
            }
            else
            {
                f.Couleur(0x3a4036, .3f).Place(0, .02f, .02f).Bloc(.07f, .075f, .25f, .014f); f.Couleur(Noir, .25f).Place(0, -.05f, -.05f, 14).Bloc(.032f, .1f, .044f, .009f); f.Place(0, -.05f, .13f).Bloc(.026f, .085f, .03f, .008f); f.Couleur(Clair, .6f).Place(0, .02f, .14f).Tour(24, 0, .032f, .02f, .032f, .02f, .024f, .2f, .024f, .2f, .03f, .225f, .03f, .225f, .013f, .15f, .013f, .15f, 0);
                for (int k = 0; k < 7; k++) f.Couleur(Noir, .4f).Place(0, .02f, .175f + k * .022f).Tour(20, 0, .0275f, .009f, .0275f, .009f, .024f); f.Couleur(0xb9bec2, .85f).Place(0, -.02f, -.13f, 0, 180).Tour(22, -.02f, .012f, 0, .022f, .1f, .022f, .125f, .012f, .125f, 0); f.Couleur(Noir).Place(0, -.012f, 0).Bloc(.008f, .004f, .06f, .001f); f.Couleur(Noir).Place(0, .062f, -.07f).Bloc(.03f, .014f, .012f, .003f);
                p.Couleur(0xffffff, .7f).Place(0, .021f, .02f).Bloc(.074f, .016f, .16f, .004f); c.Couleur(0x26292c, .7f).Place(0, .1f, .03f).Boule(.055f, .72f, 18); c.Couleur(Noir).Place(0, .066f, .03f, -90).Tour(16, -.015f, .02f, .02f, .024f); c.Couleur(0xffffff, .6f).Place(0, .132f, .03f, -90).Tour(18, 0, .034f, .008f, .028f, .008f, 0);
            }
            var o = f.Objet("Corps", g.transform, calque); var q = p.Objet("Peinture", g.transform, calque); var u = c.Objet("Chargeur", g.transform, calque); chargeur = u.transform; peints = new[] { q.GetComponent<Renderer>() }; return g;
        }
        public void Remplit() { for (int i = 0; i < 3; i++) mun[i] = Armes.Toutes[i].Chargeur; finRecharge = 0; }
        public void Choisit(int i)
        {
            Index = Mathf.Clamp(i, 0, 2); for (int k = 0; k < 3; k++) modeles[k].SetActive(k == Index); finRecharge = 0; entre = 1; Gachette = false; dernier = Time.time - 9; bloc.Clear(); bloc.SetColor(Matieres.Teinte, Progression.Peintures[Progression.PeintureChoisie].C); foreach (var r in peints[Index]) r.SetPropertyBlock(bloc); chargeurs[Index].localPosition = Vector3.zero; Change?.Invoke();
        }
        public void Recharge() { if (!Permis || EnRecharge || mun[Index] >= Def.Chargeur) return; finRecharge = Time.time + Def.Recharge; claque = false; Sons.I.Joue(Sons.I.Recharge1); Change?.Invoke(); }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0) return; var cam = MondeAR.I.Cam.transform;
            if (EnRecharge) { if (!claque && finRecharge - Time.time < .22f) { claque = true; Sons.I.Joue(Sons.I.Recharge2); } if (Time.time >= finRecharge) { finRecharge = 0; mun[Index] = Def.Chargeur; Change?.Invoke(); } }
            if (Gachette && Permis) Tente(cam);
            Ouverture = Mathf.Lerp(Ouverture, 0, dt * 7); recul = Mathf.Lerp(recul, 0, dt * 13); entre = Mathf.Lerp(entre, 0, dt * 9);
            if (!pris) { avant = cam.rotation; pris = true; } var d = (Quaternion.Inverse(avant) * cam.rotation).eulerAngles; avant = cam.rotation;
            bal = Vector2.Lerp(bal, new Vector2(Mathf.Clamp(Mathf.DeltaAngle(0, d.y), -4, 4), Mathf.Clamp(Mathf.DeltaAngle(0, d.x), -4, 4)), dt * 10);
            float cote = Progression.Gaucher ? -1 : 1, a = EnRecharge ? Mathf.Sin(Mathf.Clamp01(Avancement) * Mathf.PI) : 0, s = Mathf.Sin(Time.time * 1.7f) * .0015f; Vector3 b = Index == 0 ? new Vector3(.1f, -.115f, .36f) : Index == 1 ? new Vector3(.12f, -.13f, .45f) : new Vector3(.125f, -.145f, .45f);
            transform.localPosition = new Vector3(b.x * cote - bal.x * .003f, b.y + s + bal.y * .003f - entre * .16f - a * .03f, b.z - recul * .045f); transform.localRotation = Quaternion.Euler(-recul * 5 + a * 22 + entre * 35 - bal.y * .8f, -cote * 4 - bal.x * 1.2f, a * -18 * cote - bal.x);
            chargeurs[Index].localPosition = (Index == 2 ? Vector3.up : Vector3.down) * (a * .13f);
        }
        void Tente(Transform cam)
        {
            var w = Def; if (EnRecharge || Time.time - dernier < w.Cadence) return; if (!w.Auto) Gachette = false;
            if (mun[Index] <= 0) { Sons.I.Joue(Sons.I.Vide); Recharge(); return; }
            // En automatique, on garde la cadence exacte même si une image saute.
            dernier = w.Auto && Time.time - dernier < w.Cadence * 2 ? dernier + w.Cadence : Time.time; mun[Index]--;
            Vector2 c = Random.insideUnitCircle * (w.Dispersion + Ouverture * 1.4f); Vector3 dir = cam.rotation * Quaternion.Euler(c.y, c.x, 0) * Vector3.forward, bouche = transform.TransformPoint(bouches[Index]);
            // La bille part de l'arme mais rejoint la ligne de visée à la distance de la cible.
            float loin = Physics.Raycast(cam.position, cam.forward, out var h, 15, 1 << MondeAR.Decor | 1 << MondeAR.Cibles) ? Mathf.Max(h.distance, .8f) : 6; bouche = Vector3.Lerp(cam.position + cam.forward * .1f, bouche, .8f); Vector3 v = Balistique.Vise(bouche, cam.position + dir * loin, w.Vitesse) * w.Vitesse;
            Tirs.I.Souffle(bouche, w.Recul * .035f + .03f); Tire?.Invoke(bouche, v); Sons.I.Joue(Sons.I.Tirs[Index], .9f); recul = Mathf.Min(1.6f, recul + w.Recul * .7f); Ouverture = Mathf.Min(1.2f, Ouverture + w.Recul * .35f); if (!w.Auto) Sons.Vibre(); Change?.Invoke(); if (mun[Index] == 0) Recharge();
        }
    }
}
