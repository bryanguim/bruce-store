using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static FrontCouleur.Interface;

namespace FrontCouleur
{
    /// <summary>Chef d'orchestre : écrans, modes, score, victoire et défaite.</summary>
    public sealed class Jeu : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Demarre() { if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "Principale") new GameObject("Front Couleur").AddComponent<Jeu>(); }

        enum Etat { Menu, Analyse, Compte, Jeu, Pause, Fin }
        struct Info { public Mode M; public string Nom, Aide; }
        static readonly Info[] Modes =
        {
            new Info { M = Mode.Entrainement, Nom = "Entraînement", Aide = "60 secondes. Objectif : 1 200 points." }, new Info { M = Mode.Robots, Nom = "Contre les robots", Aide = "Élimine 10 robots avant d'être éliminé." }, new Info { M = Mode.Chrono, Nom = "Match chronométré", Aide = "2 minutes. Atteins 1 500 points pour gagner." },
            new Info { M = Mode.Survie, Nom = "Survie", Aide = "Des vagues sans fin, de plus en plus dures." }, new Info { M = Mode.Libre, Nom = "Mode libre", Aide = "Pose des cibles et des abris, tire sans limite." }, new Info { M = Mode.Multi, Nom = "Entre potes", Aide = "2 à 8 téléphones sur le même Wi-Fi." },
        };
        Interface ui; MondeAR ar; ArmeVue arme; Match match; Etat etat = Etat.Menu; Mode mode; int score, pv, kos, serie, vague, tires, touches; float temps, debutJeu, dernierDegat, prochain, serieFin, finCompte; bool preneur; readonly List<GameObject> objets = new List<GameObject>(); int robotsEnVie, aVenir;
        // HUD
        Text tScore, tTemps, tMun, tVie, tAnnonce, tAide, tArme, tSerie, tAnalyse; Image barre, vieBarre, analyseBarre, chargeBarre; RectTransform[] mire; Image marque; Graphic[] marques; float marqueT, annonceFin; readonly Image[] vitre = new Image[7]; int iv; RectTransform fleche; Button bAnalyse, bPose; RectTransform hudBas, pose; int objetPose; Image tirImage;
        // Menus
        Text aNiveau, aRecord, fTitre, fDetail, fGain, sCode, sListe, sAide, alTexte; Image aBarre, alBarre; RawImage sRepere; Button sLance, sAligne, fRejouer; Text alerte; float alerteFin; RectTransform alerteCadre; InputField nom, code; Transform vitrine; GameObject expose; int exposeI = -1; readonly List<System.Action> rafraichit = new List<System.Action>();

        void Awake()
        {
            Input_(); Matieres.Prepare(); gameObject.AddComponent<Sons>(); ar = gameObject.AddComponent<MondeAR>(); gameObject.AddComponent<Tirs>();
            var a = new GameObject("Arme") { layer = MondeAR.Arme }; a.transform.SetParent(ar.Cam.transform, false); arme = a.AddComponent<ArmeVue>(); arme.Tire = Tire; arme.Change = MajArme; Tirs.I.JoueurTouche = Encaisse; Tirs.I.Manque = () => { };
            var c = new GameObject("Interface"); c.transform.SetParent(transform); ui = c.AddComponent<Interface>();
            var cam = new GameObject("Caméra menu").AddComponent<Camera>(); cam.transform.SetParent(transform); cam.transform.position = new Vector3(0, 500, 0); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Asphalte; cam.cullingMask = 1 << MondeAR.Arme; cam.fieldOfView = 24; cam.nearClipPlane = .1f; cam.farClipPlane = 10; cam.depth = 5; vitrine = cam.transform;
            CreeAccueil(); CreeModes(); CreeArmurerie(); CreeReglages(); CreeTuto(); CreeSalon(); CreeHud(); CreePause(); CreeFin(); CreeAlerte(); Accueil();
        }
        static void Input_() { Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false; Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true; Screen.orientation = ScreenOrientation.AutoRotation; QualitySettings.vSyncCount = 0; Images(); }
        static void Images() => Application.targetFrameRate = Progression.Eco ? 30 : 60;

        /* ================= Menus ================= */
        void Entete(RectTransform e, string t, System.Action retour) { Bande(Texte(e, t, 84, Craie, TextAnchor.MiddleLeft, true), 0, .7f, 1, -40, 110, 50); Bande(Bouton(e, "Retour", retour), .82f, 1, 1, -40, 110, 0, 50); }
        void CreeAccueil()
        {
            var e = ui.Ecran("accueil", false); var tache = Image(e, Orange, Matieres.Goutte); Pose(tache, 0, 1, 560, -20, 300, 300); var t = Texte(e, "FRONT\nCOULEUR", 170, Craie, TextAnchor.UpperLeft, true); t.lineSpacing = .62f; Bande(t, 0, .6f, 1, -10, 340, 60);
            aNiveau = Texte(e, "", 44, Craie); Bande(aNiveau, 0, .52f, 0, 100, 60, 60, 0); aRecord = Texte(e, "", 38, Gris, TextAnchor.MiddleRight); Bande(aRecord, 0, .52f, 0, 100, 60, 60, 0); var f = Image(e, Beton, Matieres.Cadre); Bande(f, 0, .52f, 0, 70, 18, 60, 0); aBarre = Image(f.transform, Orange, Matieres.Cadre);
            Bande(Bouton(e, "JOUER", () => ui.Montre("modes"), true, 100), .6f, 1, 0, 700, 230, 0, 60); Bande(Bouton(e, "Armurerie", () => { ui.Montre("armurerie"); Expose(Progression.Arme); }), .6f, 1, 0, 535, 145, 0, 60); Bande(Bouton(e, "Tutoriel", () => ui.Montre("tuto")), .6f, 1, 0, 370, 145, 0, 60); Bande(Bouton(e, "Réglages", () => ui.Montre("reglages")), .6f, 1, 0, 205, 145, 0, 60);
            Bande(Texte(e, "Joue dans un endroit dégagé et surveille où tu marches.", 34, Gris, TextAnchor.UpperLeft), .6f, 1, 0, 60, 125, 0, 60);
        }
        void Accueil()
        {
            etat = Etat.Menu; ui.Montre("accueil"); int n = Progression.Niveau, a = Progression.Seuil(n), b = Progression.Seuil(n + 1); aNiveau.text = "Niveau " + n; aRecord.text = "Record survie : " + Progression.Meilleur(Mode.Survie); Barre(aBarre, (Progression.Xp - a) / (float)(b - a)); vitrine.gameObject.SetActive(true); Expose(Progression.Arme);
        }
        static void Barre(Image i, float k) { i.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(k), 1); i.enabled = k > .004f; }
        void Expose(int i)
        {
            if (exposeI == i && expose != null) return; if (expose) Destroy(expose); exposeI = i; expose = ArmeVue.Construit(i, vitrine, MondeAR.Arme, out _, out var p); expose.transform.localPosition = i == 0 ? new Vector3(-.29f, -.02f, 1.35f) : new Vector3(-.55f, -.04f, 2.6f); var b = new MaterialPropertyBlock(); b.SetColor(Matieres.Teinte, Progression.Peintures[Progression.PeintureChoisie].C); foreach (var r in p) r.SetPropertyBlock(b);
        }
        void CreeModes()
        {
            var e = ui.Ecran("modes", true); Entete(e, "Choisis ton mode", Accueil);
            for (int i = 0; i < Modes.Length; i++)
            {
                var m = Modes[i]; int c = i % 3; var b = Bouton(e, "", () => Choisit(m.M)); Bande(b, c / 3f, (c + 1) / 3f, 0, i < 3 ? 490 : 70, 390, c == 0 ? 50 : 14, c == 2 ? 50 : 14); var t = Texte(b.transform, m.Nom, 64, Craie, TextAnchor.UpperLeft, true); t.rectTransform.offsetMin = new Vector2(38, 0); t.rectTransform.offsetMax = new Vector2(-20, -24); var d = Texte(b.transform, m.Aide, 42, Gris, TextAnchor.UpperLeft); d.rectTransform.offsetMin = new Vector2(38, 0); d.rectTransform.offsetMax = new Vector2(-30, -135);
                if (m.M == Mode.Libre || m.M == Mode.Multi) continue; var r = Texte(b.transform, "", 42, Orange, TextAnchor.LowerLeft); r.rectTransform.offsetMin = new Vector2(38, 22); rafraichit.Add(() => r.text = Progression.Meilleur(m.M) > 0 ? "Record " + Progression.Meilleur(m.M) : "");
            }
            e.gameObject.AddComponent<Reveil>().Fait = Rafraichit;
        }
        void Rafraichit() { foreach (var r in rafraichit) r(); }
        void Choisit(Mode m) { mode = m; if (m == Mode.Multi) { ui.Montre("multi"); return; } if (!Progression.TutoVu) { ui.Montre("tuto"); return; } StartCoroutine(Prepare()); }
        void CreeArmurerie()
        {
            var e = ui.Ecran("armurerie", false); Entete(e, "Armurerie", Accueil); var titre = Texte(e, "", 76, Craie, TextAnchor.MiddleLeft, true); Bande(titre, .52f, 1, 0, 805, 90, 0, 50); var type = Texte(e, "", 40, Gris, TextAnchor.MiddleRight); Bande(type, .52f, 1, 0, 805, 90, 0, 50);
            string[] noms = { "Cadence", "Précision", "Portée", "Chargeur", "Rechargement" }; var barres = new Image[5]; var vals = new Text[5];
            for (int i = 0; i < 5; i++) { float y = 730 - i * 66; Bande(Texte(e, noms[i], 38, Gris), .52f, .66f, 0, y, 60, 0, 0); var b = Image(e, Beton, Matieres.Cadre); Bande(b, .66f, .86f, 0, y + 22, 16, 0, 0); barres[i] = Image(b.transform, Orange, Matieres.Cadre); vals[i] = Texte(e, "", 38, Craie, TextAnchor.MiddleRight); Bande(vals[i], .86f, 1, 0, y, 60, 0, 50); }
            var choix = new Button[3]; System.Action maj = null; for (int i = 0; i < 3; i++) { int k = i; choix[i] = Bouton(e, Armes.Toutes[i].Nom, () => { Progression.Arme = k; maj(); }, false, 40); Bande(choix[i], .52f + i * .16f, .68f + i * .16f, 0, 330, 115, i == 0 ? 0 : 8, i == 2 ? 50 : 8); }
            Bande(Texte(e, "Peinture", 38, Gris), .52f, 1, 0, 262, 60, 0, 50); var pots = new Image[Progression.Peintures.Length]; var cad = new Text[pots.Length];
            for (int i = 0; i < pots.Length; i++) { int k = i; var b = Bouton(e, "", () => { if (Progression.Peintures[k].Niveau > Progression.Niveau) { Alerte(Progression.Peintures[k].Nom + " : à débloquer au niveau " + Progression.Peintures[k].Niveau + "."); return; } Progression.PeintureChoisie = k; exposeI = -1; maj(); }); { int c = i % 4; Bande(b, .52f + c * .12f, .64f + c * .12f, 0, i < 4 ? 155 : 45, 100, c == 0 ? 0 : 7, c == 3 ? 50 : 7); } pots[i] = Image(b.transform, Progression.Peintures[i].C, Matieres.Disque); Pose(pots[i], .5f, .5f, 0, 0, 66, 66); cad[i] = Texte(b.transform, "", 32, Craie, TextAnchor.MiddleCenter); }
            maj = () =>
            {
                int a = Progression.Arme; var w = Armes.Toutes[a]; titre.text = w.Nom; type.text = w.Type; Barre(barres[0], .085f / w.Cadence); vals[0].text = (1 / w.Cadence).ToString("0.#") + " /s"; Barre(barres[1], 1 - w.Dispersion / 3); vals[1].text = "± " + w.Dispersion.ToString("0.0#") + "°"; float p = Armes.Portee(w); Barre(barres[2], p / 15); vals[2].text = p.ToString("0") + " m"; Barre(barres[3], w.Chargeur / 60f); vals[3].text = w.Chargeur + " billes"; Barre(barres[4], 1.1f / w.Recharge); vals[4].text = w.Recharge.ToString("0.0") + " s";
                for (int i = 0; i < 3; i++) ((Image)choix[i].targetGraphic).color = i == a ? new Color(.48f, .25f, .11f) : Beton; for (int i = 0; i < pots.Length; i++) { bool ok = Progression.Peintures[i].Niveau <= Progression.Niveau; pots[i].enabled = ok; cad[i].text = ok ? "" : "Niv. " + Progression.Peintures[i].Niveau; ((Image)pots[i].transform.parent.GetComponent<Image>()).color = i == Progression.PeintureChoisie ? new Color(.48f, .25f, .11f) : Beton; } Expose(a);
            };
            e.gameObject.AddComponent<Reveil>().Fait = maj;
        }
        void CreeReglages()
        {
            var e = ui.Ecran("reglages", true); Entete(e, "Réglages", Accueil); Bande(Texte(e, "Ton nom, pour les parties entre potes", 38, Gris), 0, .5f, 0, 805, 60, 50); nom = Champ(e, "Ton nom", 12); Bande(nom, 0, .5f, 0, 655, 145, 50); nom.onEndEdit.AddListener(v => { Progression.Nom = v; nom.text = Progression.Nom; });
            void Choix(string t, string aide, int col, float y, System.Func<bool> lit, System.Action<bool> met)
            {
                Button b = null; Text v = null; b = Bouton(e, "", () => { met(!lit()); v.text = lit() ? "Oui" : "Non"; v.color = lit() ? Orange : Gris; }); Bande(b, col * .5f, .5f + col * .5f, 0, y, 200, col == 0 ? 50 : 14, col == 0 ? 14 : 50); var x = Texte(b.transform, t, 50, Craie); x.rectTransform.offsetMin = new Vector2(36, 60); var d = Texte(b.transform, aide, 38, Gris); d.rectTransform.offsetMin = new Vector2(36, 0); d.rectTransform.offsetMax = new Vector2(-130, -84); v = Texte(b.transform, "", 46, Gris, TextAnchor.MiddleRight, true); v.rectTransform.offsetMax = new Vector2(-40, 0); rafraichit.Add(() => { v.text = lit() ? "Oui" : "Non"; v.color = lit() ? Orange : Gris; });
            }
            Choix("Sons", "Tirs, impacts et menus", 1, 655, () => Progression.Son, v => Progression.Son = v); Choix("Vibrations", "Au tir et quand tu es touché", 0, 425, () => Progression.Vibration, v => Progression.Vibration = v); Choix("Inverser les commandes", "Arme et tir à gauche, pour les gauchers", 1, 425, () => Progression.Gaucher, v => { Progression.Gaucher = v; Cote(); }); Choix("Économie de batterie", "30 images par seconde au lieu de 60", 0, 195, () => Progression.Eco, v => { Progression.Eco = v; Images(); }); Choix("Montrer les surfaces", "Garde la grille visible en partie", 1, 195, () => Progression.Grille, v => Progression.Grille = v);
            e.gameObject.AddComponent<Reveil>().Fait = () => { nom.text = Progression.Nom; Rafraichit(); };
        }
        void CreeTuto()
        {
            var e = ui.Ecran("tuto", true); Entete(e, "Comment jouer", Accueil);
            string[,] p = { { "Analyse la pièce", "Vise le sol et déplace le téléphone lentement. La grille montre les surfaces reconnues. Il faut de la lumière et un sol pas trop uni." }, { "Vise et tire", "Bouge le téléphone pour viser. Les billes retombent : de loin, vise un peu plus haut. Garde le doigt appuyé avec le lanceur automatique." }, { "Esquive pour de vrai", "Un trait rouge prévient avant chaque tir. Fais un pas de côté ou mets-toi derrière un abri. Ta vie remonte si tu n'es plus touché." }, { "Trouve les points faibles", "La tête compte double. Le robot blindé est protégé de face : contourne-le ou vise au-dessus de sa plaque." } };
            for (int i = 0; i < 4; i++) { float x = i % 2 * .5f, y = i < 2 ? -190 : -500; var c = Texte(e, (i + 1).ToString(), 150, Orange, TextAnchor.UpperLeft, true); Bande(c, x, x + .5f, 1, y + 38, 180, 50); Bande(Texte(e, p[i, 0], 56, Craie, TextAnchor.UpperLeft, true), x, x + .5f, 1, y, 70, 170, 20); Bande(Texte(e, p[i, 1], 40, Gris, TextAnchor.UpperLeft), x, x + .5f, 1, y - 82, 210, 170, 40); }
            Bande(Bouton(e, "Compris, on joue", () => { Progression.TutoVu = true; ui.Montre("modes"); }, true, 64), .3f, .7f, 0, 55, 160);
        }

        /* ================= Entre potes ================= */
        void CreeSalon()
        {
            var e = ui.Ecran("multi", true); Entete(e, "Entre potes", () => ui.Montre("modes")); Bande(Texte(e, "Mettez tous les téléphones sur le même Wi-Fi, ou sur le partage de connexion de l'un de vous. Internet n'est pas nécessaire.", 44, Gris, TextAnchor.UpperLeft), 0, .5f, 1, -200, 260, 50, 40);
            Bande(Bouton(e, "Créer une partie", () => StartCoroutine(OuvreSalon(null)), true, 72), 0, .5f, 0, 250, 220, 50, 40); Bande(Texte(e, "Ou entre le code de l'hôte", 44, Gris), .5f, 1, 0, 780, 70, 40, 50); code = Champ(e, "ABCDE-FGHJ", 11); Bande(code, .5f, 1, 0, 610, 160, 40, 50); code.contentType = InputField.ContentType.Standard; code.onValueChanged.AddListener(v => { var u = v.ToUpperInvariant(); if (u != v) code.text = u; }); Bande(Bouton(e, "Rejoindre", () => { if (!CodePartie.Lit(code.text, out _, out _)) { Alerte("Le code fait 9 caractères, comme ABCDE-FGHJ."); return; } StartCoroutine(OuvreSalon(code.text)); }), .5f, 1, 0, 430, 160, 40, 50);
            var s = ui.Ecran("salon", true); sCode = Texte(s, "", 96, Orange, TextAnchor.MiddleLeft, true); Bande(sCode, 0, .28f, 1, -40, 120, 50, 0); sAide = Texte(s, "", 40, Gris, TextAnchor.UpperLeft); Bande(sAide, 0, .28f, 1, -175, 420, 50, 10); var cadre = Image(s, Craie); Pose(cadre, .5f, .5f, 0, 0, 100, 100); sRepere = Cadre(s, "Repère").gameObject.AddComponent<RawImage>(); sRepere.raycastTarget = false; cadre.gameObject.SetActive(false);
            sListe = Texte(s, "", 42, Craie, TextAnchor.UpperLeft); Bande(sListe, .73f, 1, 1, -50, 560, 10, 50); sLance = Bouton(s, "Lancer la partie", () => match.Lance(), true, 56); Bande(sLance, .73f, 1, 0, 205, 170, 10, 50); sAligne = Bouton(s, "Scanner le repère", () => { if (ar.ChercheRepere(true)) ui.Montre("scan"); else Alerte("L'AR démarre encore. Réessaie dans un instant."); }, true, 54); Bande(sAligne, .73f, 1, 0, 205, 170, 10, 50); Bande(Bouton(s, "Quitter", () => Arrete(null)), .73f, 1, 0, 55, 130, 10, 50);
            var k = ui.Ecran("scan", false); var fond = Image(k, Voile, Matieres.Cadre); Bande(fond, .22f, .78f, 0, 45, 190); alTexte = Texte(fond.transform, "", 42, Craie, TextAnchor.MiddleCenter); alTexte.rectTransform.offsetMin = new Vector2(30, 40); alTexte.rectTransform.offsetMax = new Vector2(-30, 0); var bf = Image(fond.transform, Beton, Matieres.Cadre); Large(bf, 0, 22, 16, 40); alBarre = Image(bf.transform, Orange, Matieres.Cadre); Bande(Bouton(k, "Retour au salon", () => { ar.ChercheRepere(false); ui.Montre("salon"); }), .8f, 1, 0, 45, 130, 0, 50);
        }
        IEnumerator OuvreSalon(string c)
        {
            if (preneur) yield break; preneur = true; vitrine.gameObject.SetActive(false); yield return ar.Allume(); preneur = false; if (ar.Indisponible) { SansAR(); yield break; }
            match = new GameObject("Match").AddComponent<Match>(); match.Change = MajSalon; match.Fini = m => Arrete(m); match.NouvellePhase = PhaseMatch; match.Signal = Signal; if (c == null) match.Heberge(Progression.Nom); else match.Rejoint(c, Progression.Nom); if (match.Net.Erreur != null) { Arrete(match.Net.Erreur); yield break; }
            ar.Grille(false); ui.Montre("salon"); MajSalon();
        }
        void MajSalon()
        {
            if (match == null || match.Net == null || ui.Actuel != "salon" && ui.Actuel != "scan") return; bool h = match.Net.Hote; sCode.text = h ? match.Net.Code : match.Moi == 0 ? "Connexion…" : "Connecté"; var moi = match.MoiMeme;
            sAide.text = h ? "Donne ce code à tes potes. Puis tiens ton téléphone couché, droit et immobile : chacun scanne l'image au centre." : match.Aligne ? "Ton téléphone est calé sur celui de l'hôte. En attente du lancement." : "Place-toi à 50 cm du téléphone de l'hôte et scanne l'image affichée à son écran.";
            float px = Mathf.Min((Screen.dpi > 60 ? Screen.dpi : 420) / 2.54f * 5.5f, Screen.height * .86f); sRepere.enabled = h; if (h) { sRepere.texture = ar.Repere(); float k = GetComponentInChildren<Canvas>().scaleFactor; var r = sRepere.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.sizeDelta = Vector2.one * px / k; r.position = new Vector3(Screen.width / 2f, Screen.height / 2f, 0); }
            var t = new System.Text.StringBuilder(); foreach (var j in match.Joueurs.Values) t.Append(j.Nom).Append(j.Id == match.Moi ? " (toi)" : "").Append(!j.EnLigne ? " : déconnecté" : j.Aligne ? " : prêt" : " : doit scanner").Append('\n'); sListe.text = t.ToString(); sLance.gameObject.SetActive(h); sLance.interactable = match.Pret; sAligne.gameObject.SetActive(!h && moi != null); Titre(sAligne, match.Aligne ? "Scanner à nouveau" : "Scanner le repère");
        }
        void PhaseMatch(Phase p)
        {
            if (p == Phase.Compte) { mode = Mode.Multi; ar.ChercheRepere(false); Commence(5); }
            else if (p == Phase.Jeu) { if (etat != Etat.Compte) { mode = Mode.Multi; Commence(0); } etat = Etat.Jeu; Annonce("Feu !", 1); Sons.I.Joue(Sons.I.Depart); arme.Permis = true; }
            else if (p == Phase.Fin && etat != Etat.Menu) { var l = new List<Match.Pote>(match.Joueurs.Values); l.Sort((a, b) => a.Touches != b.Touches ? b.Touches.CompareTo(a.Touches) : a.Chutes.CompareTo(b.Chutes)); bool eg = l.Count > 1 && l[0].Touches == l[1].Touches && l[0].Chutes == l[1].Chutes; var t = new System.Text.StringBuilder(); foreach (var j in l) t.Append(j.Nom).Append("   ").Append(j.Touches).Append(j.Touches > 1 ? " touches, " : " touche, ").Append(j.Chutes).Append(" éliminations subies\n"); var m = match.MoiMeme; score = m == null ? 0 : m.Touches * 100; Finit(!eg && l.Count > 0 && l[0].Id == match.Moi, eg ? "Égalité" : l.Count > 0 && l[0].Id != match.Moi ? l[0].Nom + " gagne" : null, t.ToString()); }
            else if (p == Phase.Salon && (etat == Etat.Fin || etat == Etat.Menu)) { etat = Etat.Menu; arme.gameObject.SetActive(false); ui.Montre("salon"); MajSalon(); }
        }
        void Signal(Effet e, byte de, byte vers)
        {
            string N(byte i) => match.Joueurs.TryGetValue(i, out var j) ? j.Nom : "?"; if (e == Effet.Touche) { if (de == match.Moi) Marque(false); if (vers == match.Moi) { Degat(); if (match.Joueurs.TryGetValue(de, out var j) && j.Dernier > 0) Fleche(j.Pos - ar.Cam.transform.position); } }
            if (e == Effet.Pare && de == match.Moi) Sons.I.Joue(Sons.I.Pare, .5f); if (e == Effet.Chute) { if (de == match.Moi) { Marque(true); Annonce("Éliminé : " + N(vers), 1.4f); } else if (vers == match.Moi) Annonce("Touché par " + N(de) + "\nLève le bras et recule", 4.5f); else Annonce(N(de) + " élimine " + N(vers), 1.4f); }
        }

        /* ================= HUD ================= */
        void CreeHud()
        {
            for (int i = 0; i < vitre.Length; i++) { vitre[i] = Image(ui.Fond, Color.clear, Matieres.Goutte); Pose(vitre[i], .5f, .5f, 0, 0, 500, 500); }
            var a = ui.Ecran("analyse", false); var f = Image(a, Voile, Matieres.Cadre); Bande(f, .16f, .68f, 0, 55, 210); tAnalyse = Texte(f.transform, "", 46, Craie, TextAnchor.MiddleCenter); tAnalyse.rectTransform.offsetMin = new Vector2(30, 50); tAnalyse.rectTransform.offsetMax = new Vector2(-30, 0); var bf = Image(f.transform, Beton, Matieres.Cadre); Large(bf, 0, 28, 18, 40); analyseBarre = Image(bf.transform, Orange, Matieres.Cadre); bAnalyse = Bouton(a, "C'est parti", () => Commence(3), true, 64); Bande(bAnalyse, .7f, 1, 0, 200, 170, 0, 50); Bande(Bouton(a, "Annuler", () => Arrete(null)), .7f, 1, 0, 55, 125, 0, 50);
            var h = ui.Ecran("hud", false); var tapis = Cadre(h, "Tape").gameObject.AddComponent<Image>(); tapis.color = Color.clear; tapis.gameObject.AddComponent<Tape>().Fait = PoseIci;
            var pause = Bouton(h, "", () => Pause(true)); Pose(pause, 0, 1, 40, -30, 116, 116); pause.targetGraphic.color = Voile; Pose(Image(pause.transform, Craie), .5f, .5f, -16, 0, 14, 48); Pose(Image(pause.transform, Craie), .5f, .5f, 16, 0, 14, 48);
            tScore = Texte(h, "0", 92, Craie, TextAnchor.UpperRight, true); Pose(tScore, 1, 1, -45, -24, 420, 100); Ombre(tScore); tSerie = Texte(h, "", 44, Orange, TextAnchor.UpperRight); Pose(tSerie, 1, 1, -45, -122, 420, 60); Ombre(tSerie); tTemps = Texte(h, "", 72, Craie, TextAnchor.UpperCenter, true); Pose(tTemps, .5f, 1, 0, -34, 400, 90); Ombre(tTemps); tAide = Texte(h, "", 40, Craie, TextAnchor.UpperCenter); Pose(tAide, .5f, 1, 0, -118, 460, 100); Ombre(tAide); tAnnonce = Texte(h, "", 104, Craie, TextAnchor.MiddleCenter, true); Pose(tAnnonce, .5f, .5f, 0, 230, 1300, 260); Ombre(tAnnonce);
            mire = new RectTransform[4]; for (int i = 0; i < 4; i++) { var b = Image(h, new Color(.08f, .09f, .1f, .8f)); Pose(b, .5f, .5f, 0, 0, 10, 38); var j = Image(b.transform, Craie); j.rectTransform.offsetMin = new Vector2(3, 3); j.rectTransform.offsetMax = new Vector2(-3, -3); mire[i] = b.rectTransform; mire[i].localRotation = Quaternion.Euler(0, 0, i * 90); } Pose(Image(h, Orange, Matieres.Disque), .5f, .5f, 0, 0, 9, 9);
            var m = Cadre(h, "Touché"); Pose(m, .5f, .5f, 0, 0, 10, 10); marques = new Graphic[4]; for (int i = 0; i < 4; i++) { var b = Image(m, Color.clear); Pose(b, .5f, .5f, 0, 0, 8, 34); b.transform.localRotation = Quaternion.Euler(0, 0, 45 + i * 90); b.rectTransform.anchoredPosition = Quaternion.Euler(0, 0, 45 + i * 90) * Vector3.up * 44; marques[i] = b; }
            fleche = Cadre(h, "Direction"); Pose(fleche, .5f, .5f, 0, 0, 10, 10); var arc = Image(fleche, Rouge, Matieres.Cadre); Pose(arc, .5f, .5f, 0, 250, 170, 26); fleche.gameObject.SetActive(false);
            hudBas = Cadre(h, "Commandes"); Cote();
        }
        static void Ombre(Text t) { var o = t.gameObject.AddComponent<Shadow>(); o.effectColor = new Color(0, 0, 0, .75f); o.effectDistance = new Vector2(3, -3); }
        /// <summary>Commandes du pouce, à droite ou à gauche selon le réglage.</summary>
        void Cote()
        {
            if (hudBas == null) return; foreach (Transform c in hudBas) Destroy(c.gameObject); float x = Progression.Gaucher ? 0 : 1, o = 1 - x, s = x > .5f ? 1 : -1;
            var tir = Rond(hudBas, Orange, x, 70, 80, 270); tir.Bas = () => arme.Gachette = true; tir.Haut = () => { if (arme != null) arme.Gachette = false; }; tirImage = tir.GetComponent<Image>(); Pose(Image(tir.transform, Asphalte, Matieres.Anneau), .5f, .5f, 0, 0, 186, 186); Pose(Image(tir.transform, Asphalte, Matieres.Disque), .5f, .5f, 0, 0, 34, 34);
            var rec = Rond(hudBas, Voile, x, 370, 60, 180); rec.Bas = () => arme.Recharge(); chargeBarre = Image(rec.transform, Orange, Matieres.Anneau); chargeBarre.type = UnityEngine.UI.Image.Type.Filled; chargeBarre.fillMethod = UnityEngine.UI.Image.FillMethod.Radial360; chargeBarre.fillOrigin = 2; tMun = Texte(rec.transform, "", 74, Craie, TextAnchor.MiddleCenter, true); tMun.rectTransform.offsetMin = new Vector2(0, 26); var l = Texte(rec.transform, "Recharger", 30, Gris, TextAnchor.MiddleCenter); l.rectTransform.offsetMax = new Vector2(0, -88);
            var ch = Rond(hudBas, Voile, x, 110, 385, 180); ch.Bas = () => { arme.Choisit((arme.Index + 1) % 3); Progression.Arme = arme.Index; Sons.I.Joue(Sons.I.Clic); }; tArme = Texte(ch.transform, "", 34, Craie, TextAnchor.MiddleCenter);
            tVie = Texte(hudBas, "100", 84, Craie, o > .5f ? TextAnchor.LowerRight : TextAnchor.LowerLeft, true); Pose(tVie, o, 0, s * 50, 120, 300, 100); Ombre(tVie); var f = Image(hudBas, Voile, Matieres.Cadre); Pose(f, o, 0, s * 50, 92, 330, 26); vieBarre = Image(f.transform, Craie, Matieres.Cadre);
            pose = Cadre(hudBas, "Poser"); string[] n = { "Tir seul", "Cible", "Cible mobile", "Muret", "Tour", "Robot" }; bPose = Bouton(pose, n[objetPose], null, false, 38); Pose(bPose, o, 0, s * 50, 250, 330, 110); bPose.onClick.RemoveAllListeners(); bPose.onClick.AddListener(() => { objetPose = (objetPose + 1) % n.Length; Titre(bPose, n[objetPose]); Sons.I.Joue(Sons.I.Clic); Annonce(objetPose == 0 ? "" : "Touche une surface pour poser", 1.6f); }); var vide = Bouton(pose, "Tout effacer", () => { VideObjets(); Tirs.I.Vide(); }, false, 38); Pose(vide, o, 0, s * 50, 375, 330, 110); pose.gameObject.SetActive(mode == Mode.Libre); MajArme();
        }
        void MajArme() { if (tMun == null || arme == null || tArme == null) return; tMun.text = arme.EnRecharge ? "…" : arme.Munitions.ToString(); tMun.color = arme.Munitions <= arme.Def.Chargeur / 5 ? Orange : Craie; tArme.text = arme.Def.Nom.Replace(' ', '\n'); }
        void Annonce(string t, float d) { tAnnonce.text = t; annonceFin = Time.unscaledTime + d; }
        void Marque(bool ko) { marqueT = 1; foreach (var g in marques) g.color = ko ? Orange : Craie; Sons.I.Joue(ko ? Sons.I.Ko : Sons.I.TouchePlus, .8f); }
        void Fleche(Vector3 vers) { fleche.gameObject.SetActive(true); Vector3 f = ar.Cam.transform.forward; f.y = 0; vers.y = 0; fleche.localRotation = Quaternion.Euler(0, 0, -Vector3.SignedAngle(f, vers, Vector3.up)); CancelInvoke(nameof(CacheFleche)); Invoke(nameof(CacheFleche), 1.1f); }
        void CacheFleche() => fleche.gameObject.SetActive(false);
        void Degat()
        {
            dernierDegat = Time.time; Sons.I.Joue(Sons.I.Aie); Sons.Vibre(); var i = vitre[iv = (iv + 1) % vitre.Length]; Color c = Rouge; c.a = .92f; i.color = c; float t = Random.Range(380, 760); i.rectTransform.sizeDelta = new Vector2(t, t); i.rectTransform.anchoredPosition = new Vector2(Random.Range(-900, 900), Random.Range(-380, 420)); i.rectTransform.localRotation = Quaternion.Euler(0, 0, Random.Range(0, 360));
        }

        /* ================= Partie ================= */
        void SansAR() { ar.Eteint(); Accueil(); Alerte("La réalité augmentée ne démarre pas. Autorise la caméra dans les réglages, et installe « Services Google Play pour la RA » sur Android."); }
        IEnumerator Prepare()
        {
            if (preneur) yield break; preneur = true; vitrine.gameObject.SetActive(false); ui.Montre("analyse"); etat = Etat.Analyse; tAnalyse.text = "Démarrage de la caméra…"; Barre(analyseBarre, 0); bAnalyse.interactable = false; Nettoie(); yield return ar.Allume(); preneur = false; if (ar.Indisponible) { SansAR(); yield break; } if (etat != Etat.Analyse) { ar.Eteint(); yield break; } ar.Grille(true);
        }
        void Nettoie() { VideObjets(); Tirs.I.Vide(); Tirs.I.CherchePote = null; Tirs.I.PoteTouche = null; foreach (var i in vitre) i.color = Color.clear; }
        void VideObjets() { foreach (var o in objets) if (o) Destroy(o); objets.Clear(); robotsEnVie = aVenir = 0; }
        void Commence(float compte)
        {
            Time.timeScale = 1; Nettoie(); score = kos = serie = vague = tires = touches = 0; pv = 100; temps = mode == Mode.Entrainement ? 60 : mode == Mode.Chrono ? 120 : 0; arme.gameObject.SetActive(true); arme.Remplit(); arme.Choisit(Progression.Arme); arme.Permis = false; prochain = 0; ar.Grille(Progression.Grille); pose.gameObject.SetActive(mode == Mode.Libre); objetPose = 0; Cote(); tAide.text = tSerie.text = ""; etat = Etat.Compte; finCompte = Time.time + compte; compteVu = -1; ui.Montre("hud");
            if (mode == Mode.Multi) { Tirs.I.CherchePote = match.Cherche; Tirs.I.PoteTouche = (a, p, d) => { touches++; match.JaiTouche(a); }; } else if (mode != Mode.Libre && mode != Mode.Entrainement) for (int i = 0; i < 2; i++) objets.Add(Abri.Cree(ar.PointLibre(1.3f, 2.4f, 70), i));
        }
        int compteVu;
        void Tire(Vector3 p, Vector3 v) { tires++; Tirs.I.Tire(p, v, arme.Index, mode == Mode.Multi && match != null && match.MoiMeme != null ? Progression.Peintures[match.MoiMeme.Couleur].C : Progression.Peintures[Progression.PeintureChoisie].C, Tirs.Moi); if (mode == Mode.Multi && match != null) match.JaiTire(arme.Index, p, v); }
        void Points(int n) { if (Time.time < serieFin) serie++; else serie = 1; serieFin = Time.time + 3.5f; int m = Mathf.Min(4, 1 + serie / 3); score += n * m; tSerie.text = m > 1 ? "Série x" + m : ""; }
        void Encaisse(Vector3 dou) { if (etat != Etat.Jeu || mode == Mode.Multi) return; Degat(); Fleche(dou); serie = 0; tSerie.text = ""; if (mode == Mode.Libre) return; pv = Mathf.Max(0, pv - 10); if (pv == 0) Finit(false, null, null); }
        void Envoie(Genre g, float dur)
        {
            var r = Robot.Cree(g, ar.PointLibre(2.2f, 4.2f, vague < 2 && mode != Mode.Chrono ? 60 : 130), dur); robotsEnVie++; r.Touche = (q, ko) => { touches++; Marque(ko); if (!ko) return; robotsEnVie--; kos++; Points(q.Type == Genre.Rempart ? 250 : q.Type == Genre.Eclaireur ? 120 : 100); }; objets.Add(r.gameObject);
        }
        Genre Hasard(int n) { float r = Random.value; return n > 3 && r < .18f ? Genre.Rempart : n > 1 && r < .5f ? Genre.Eclaireur : Genre.Rouleur; }
        void Joue()
        {
            float t = Time.time; if (mode == Mode.Entrainement || mode == Mode.Chrono) { temps -= Time.deltaTime; if (temps <= 0) { Finit(mode == Mode.Entrainement ? score >= 1200 : score >= 1500, null, null); return; } } else temps += Time.deltaTime;
            if (mode != Mode.Multi && t - dernierDegat > 4 && pv < 100 && mode != Mode.Survie) pv = Mathf.Min(100, pv + Mathf.CeilToInt(Time.deltaTime * 12)); if (t > serieFin && serie > 0) { serie = 0; tSerie.text = ""; }
            switch (mode)
            {
                case Mode.Entrainement: objets.RemoveAll(o => o == null); if (objets.Count < 3 && t > prochain) { prochain = t + .5f; var c = Cible.Cree(ar.PointLibre(1.8f, 4.5f, 75), Random.value < .4f, false); c.Touche = (_, n) => { touches++; Marque(n == 50); Points(n); }; objets.Add(c.gameObject); } break;
                case Mode.Robots: tAide.text = kos + " / 10 robots"; if (kos >= 10) { Finit(true, null, null); return; } if (robotsEnVie < Mathf.Min(3, 1 + kos / 3) && kos + robotsEnVie < 10 && t > prochain) { prochain = t + 1.6f; Envoie(Hasard(kos), kos * .6f); } break;
                case Mode.Chrono: tAide.text = "Objectif 1 500"; if (robotsEnVie < 3 && t > prochain) { prochain = t + 1.1f; Envoie(Hasard(kos), kos * .4f); } break;
                case Mode.Survie:
                    if (robotsEnVie == 0 && aVenir == 0) { if (prochain < 0) prochain = t + 2.2f; else if (t > prochain) { vague++; aVenir = 2 + vague; pv = Mathf.Min(100, pv + (vague > 1 ? 35 : 0)); Annonce("Vague " + vague, 1.6f); Sons.I.Joue(Sons.I.Depart, .7f); prochain = t + 1.2f; } }
                    else if (aVenir > 0 && robotsEnVie < Mathf.Min(5, 2 + vague / 3) && t > prochain) { prochain = t + .9f; aVenir--; Envoie(vague % 4 == 0 && aVenir == 0 ? Genre.Rempart : Hasard(vague), vague); } else if (aVenir == 0 && robotsEnVie > 0) prochain = -1; tAide.text = "Vague " + Mathf.Max(1, vague); break;
                case Mode.Multi: var m = match.MoiMeme; if (m == null) break; pv = m.Pv; arme.Permis = m.Vivant; score = m.Touches; temps = match.Reste; tAide.text = "Premier à " + Arbitre.Objectif; break;
            }
        }
        void PoseIci(Vector2 p)
        {
            if (etat != Etat.Jeu || mode != Mode.Libre || objetPose == 0) return; if (!ar.Rayon(p, out var h) || h.normal.y < .7f) { Annonce("Touche le sol ou une table", 1.4f); return; } if (objets.Count > 30) { Annonce("Efface d'abord quelques objets", 1.4f); return; }
            if (objetPose == 5) { var r = Robot.Cree(Hasard(5), h.point, 2); r.Touche = (_, ko) => Marque(ko); objets.Add(r.gameObject); } else if (objetPose < 3) { var c = Cible.Cree(h.point, objetPose == 2, true); c.Touche = (_, n) => { Marque(n == 50); Points(n); }; objets.Add(c.gameObject); } else objets.Add(Abri.Cree(h.point, objetPose - 3)); objets.RemoveAll(o => o == null); Sons.I.Joue(Sons.I.Clic);
        }
        void CreePause() { var e = ui.Ecran("pause", false); var v = Image(e, new Color(.08f, .09f, .1f, .82f)); v.rectTransform.offsetMin = new Vector2(-200, -300); v.rectTransform.offsetMax = new Vector2(200, 300); v.raycastTarget = true; var t = Texte(e, "Pause", 130, Craie, TextAnchor.MiddleLeft, true); Bande(t, 0, .5f, 1, -330, 160, 80); var n = Texte(e, "", 42, Gris, TextAnchor.UpperLeft); Bande(n, 0, .5f, 1, -510, 120, 80); e.gameObject.AddComponent<Reveil>().Fait = () => n.text = mode == Mode.Multi ? "La partie continue pour les autres." : ""; Bande(Bouton(e, "Reprendre", () => Pause(false), true, 64), .55f, 1, 0, 640, 200, 0, 80); Bande(Bouton(e, "Recaler le sol", () => { if (mode == Mode.Multi) { Alerte("Impossible pendant une partie entre potes : les téléphones perdraient leur alignement."); return; } Time.timeScale = 1; arme.gameObject.SetActive(false); ar.Repart(); StartCoroutine(Prepare()); }), .55f, 1, 0, 455, 160, 0, 80); Bande(Bouton(e, "Quitter la partie", () => Arrete(null)), .55f, 1, 0, 270, 160, 0, 80); }
        void Pause(bool oui) { if (oui && etat != Etat.Jeu && etat != Etat.Compte) return; if (oui) { avantPause = etat; etat = Etat.Pause; if (mode != Mode.Multi) Time.timeScale = 0; arme.Gachette = false; ui.Montre("pause"); } else { etat = mode == Mode.Multi && match != null ? match.Phase == Phase.Jeu ? Etat.Jeu : Etat.Compte : avantPause; Time.timeScale = 1; ui.Montre("hud"); } }
        Etat avantPause;
        void OnApplicationPause(bool p) { if (p && ui != null && mode != Mode.Multi) Pause(true); }
        void CreeFin() { var e = ui.Ecran("fin", true); fTitre = Texte(e, "", 150, Craie, TextAnchor.UpperLeft, true); fTitre.lineSpacing = .66f; Bande(fTitre, 0, .55f, 1, -40, 330, 60); fDetail = Texte(e, "", 50, Craie, TextAnchor.UpperLeft); Bande(fDetail, 0, .55f, 1, -400, 600, 60); fGain = Texte(e, "", 46, Orange, TextAnchor.LowerLeft); Bande(fGain, .58f, 1, 0, 500, 400, 0, 60); fRejouer = Bouton(e, "Rejouer", () => { if (mode == Mode.Multi) { if (match != null && match.Net.Hote) match.Salon(); } else Commence(3); }, true, 64); Bande(fRejouer, .58f, 1, 0, 265, 190, 0, 60); Bande(Bouton(e, "Accueil", () => Arrete(null)), .58f, 1, 0, 90, 150, 0, 60); }
        void Finit(bool gagne, string titre, string detail)
        {
            if (etat == Etat.Fin) return; etat = Etat.Fin; Time.timeScale = 1; arme.Gachette = false; arme.Permis = false; arme.gameObject.SetActive(false); int s = score; if (mode == Mode.Survie) gagne = s > Progression.Meilleur(mode); var b = Progression.Termine(mode, s, gagne); Sons.I.Joue(gagne ? Sons.I.Victoire : Sons.I.Defaite); fTitre.text = titre ?? (mode == Mode.Survie ? gagne ? "Nouveau\nrecord" : "Fin de\nla survie" : mode == Mode.Entrainement ? gagne ? "Objectif\natteint" : "Temps\nécoulé" : gagne ? "Victoire" : "Défaite"); fTitre.color = gagne ? Orange : Craie;
            int pr = tires == 0 ? 0 : Mathf.Min(100, Mathf.RoundToInt(100f * touches / tires)); fDetail.text = detail ?? $"Score : {s}\nRecord : {Progression.Meilleur(mode)}\nPrécision : {pr} %" + (mode == Mode.Entrainement ? "\nObjectif : 1 200" : $"\nRobots éliminés : {kos}") + (mode == Mode.Survie ? $"\nVague atteinte : {vague}" : ""); fGain.text = $"+ {b.Gain} points d'expérience" + (b.Apres > b.Avant ? $"\nNiveau {b.Apres} atteint" : "") + (b.Deblocage != null ? "\nPeinture débloquée : " + b.Deblocage : "");
            bool client = mode == Mode.Multi && match != null && !match.Net.Hote; fRejouer.gameObject.SetActive(!client); Titre(fRejouer, mode == Mode.Multi ? "Retour au salon" : "Rejouer"); VideObjets(); ui.Montre("fin");
        }
        void Arrete(string message)
        {
            Time.timeScale = 1; if (match != null) { var m = match; match = null; m.Quitte(); } ar.ChercheRepere(false); Nettoie(); arme.Gachette = false; arme.gameObject.SetActive(false); ar.Eteint(); Accueil(); if (message != null) Alerte(message);
        }
        void CreeAlerte() { var i = Image(ui.Zone, Craie, Matieres.Cadre); Bande(i, .2f, .8f, 1, -30, 160); alerteCadre = i.rectTransform; alerte = Texte(i.transform, "", 42, Asphalte, TextAnchor.MiddleCenter); alerte.rectTransform.offsetMin = new Vector2(36, 0); alerte.rectTransform.offsetMax = new Vector2(-36, 0); i.gameObject.SetActive(false); }
        void Alerte(string t) { alerte.text = t; alerteCadre.gameObject.SetActive(true); alerteCadre.SetAsLastSibling(); alerteFin = Time.unscaledTime + 5; }

        void Update()
        {
            float u = Time.unscaledTime, dt = Time.unscaledDeltaTime; if (alerteCadre.gameObject.activeSelf && u > alerteFin) alerteCadre.gameObject.SetActive(false); if (expose && vitrine.gameObject.activeSelf) expose.transform.localRotation = Quaternion.Euler(8, 90 + Mathf.Sin(u * .6f) * 38, 0);
            if (etat == Etat.Analyse && ar.Actif) { bool ok = ar.SolTrouve; float s = ar.SurfaceSol; tAnalyse.text = !ar.Suivi ? "Bouge le téléphone lentement" : !ok ? "Vise le sol et avance doucement" : s < 3 ? "Sol trouvé. Continue pour agrandir le terrain" : "Terrain prêt : " + s.ToString("0") + " m²"; Barre(analyseBarre, ok ? s / 3 : 0); bAnalyse.interactable = ok; }
            if (ui.Actuel == "scan" && match != null) { alTexte.text = match.Aligne ? "" : match.Alignement > 0 ? "Repère vu. Ne bougez plus, ni l'un ni l'autre" : "Vise l'image sur l'écran de l'hôte, à 50 cm"; Barre(alBarre, match.Alignement); if (match.Aligne) { ar.ChercheRepere(false); ui.Montre("salon"); MajSalon(); } }
            if (etat == Etat.Compte && mode != Mode.Multi) { float r = finCompte - Time.time; int c = Mathf.CeilToInt(r); if (r <= 0) { etat = Etat.Jeu; arme.Permis = true; Annonce("Feu !", .9f); Sons.I.Joue(Sons.I.Depart); } else if (c != compteVu) { compteVu = c; Annonce(c.ToString(), 1.2f); Sons.I.Joue(Sons.I.Bip); } }
            else if (etat == Etat.Compte && match != null) { int c = Mathf.CeilToInt(match.Compte); if (c != compteVu && c > 0) { compteVu = c; Annonce(c.ToString(), 1.2f); Sons.I.Joue(Sons.I.Bip); } }
            if (etat == Etat.Jeu) Joue(); if (ui.Actuel != "hud") return; if (arme.EnRecharge != chargeBarre.enabled) chargeBarre.enabled = arme.EnRecharge; chargeBarre.fillAmount = arme.Avancement; Hud(dt, u);
        }
        int hScore = -1, hTemps = -1, hPv = -1;
        void Hud(float dt, float u)
        {
            if (hScore != score) { hScore = score; tScore.text = score.ToString(); } int s = Mathf.CeilToInt(Mathf.Max(0, temps)); if (hTemps != s) { hTemps = s; tTemps.text = mode == Mode.Libre ? "" : s / 60 + ":" + (s % 60).ToString("00"); } if (hPv != pv || tVie.text.Length == 0) { hPv = pv; tVie.text = pv.ToString(); Barre(vieBarre, pv / 100f); vieBarre.color = tVie.color = pv <= 30 ? Orange : Craie; }
            if (tAnnonce.text.Length > 0 && u > annonceFin) tAnnonce.text = ""; float o = 26 + arme.Ouverture * 34 + arme.Def.Dispersion * 8; for (int i = 0; i < 4; i++) mire[i].anchoredPosition = mire[i].localRotation * Vector3.up * o;
            if (marqueT > 0) { marqueT = Mathf.Max(0, marqueT - dt * 4); foreach (var g in marques) { var c = g.color; c.a = marqueT; g.color = c; } } foreach (var i in vitre) if (i.color.a > 0) { var c = i.color; c.a = Mathf.Max(0, c.a - dt * .42f); i.color = c; }
        }
    }
    /// <summary>Appelle une fonction à chaque ouverture d'écran.</summary>
    public sealed class Reveil : MonoBehaviour { public System.Action Fait; void OnEnable() => Fait?.Invoke(); }
}
