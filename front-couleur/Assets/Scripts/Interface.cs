using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace FrontCouleur
{
    /// <summary>Un bouton qui prévient à l'appui et au relâché. Suit le doigt même s'il glisse dehors.</summary>
    public sealed class Appui : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action Bas, Haut; public void OnPointerDown(PointerEventData e) { transform.localScale = Vector3.one * .94f; Bas?.Invoke(); } public void OnPointerUp(PointerEventData e) { transform.localScale = Vector3.one; Haut?.Invoke(); } void OnDisable() { transform.localScale = Vector3.one; Haut?.Invoke(); }
    }
    public sealed class Tape : MonoBehaviour, IPointerClickHandler { public Action<Vector2> Fait; public void OnPointerClick(PointerEventData e) => Fait?.Invoke(e.position); }

    /// <summary>Boîte à outils de l'interface. Écran de référence : 2160 x 1080, téléphone couché, commandes sous les deux pouces.</summary>
    public sealed class Interface : MonoBehaviour
    {
        public static readonly Color Asphalte = new Color32(27, 30, 33, 255), Beton = new Color32(52, 57, 61, 255), Craie = new Color32(244, 243, 238, 255), Gris = new Color32(168, 173, 176, 255), Orange = new Color32(255, 106, 19, 255), Rouge = new Color32(214, 34, 34, 255), Voile = new Color(.08f, .09f, .1f, .72f);
        public RectTransform Zone { get; private set; } public RectTransform Fond { get; private set; } readonly Dictionary<string, RectTransform> ecrans = new Dictionary<string, RectTransform>(); public string Actuel { get; private set; } Rect sure;
        void Awake()
        {
            var c = gameObject.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; var s = gameObject.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(2160, 1080); s.matchWidthOrHeight = 1; gameObject.AddComponent<GraphicRaycaster>();
            var e = new GameObject("Entrées"); e.transform.SetParent(transform.parent); e.AddComponent<EventSystem>(); e.AddComponent<InputSystemUIInputModule>().AssignDefaultActions(); Fond = Cadre(transform, "Fond"); Zone = Cadre(transform, "Zone sûre");
        }
        void Update()
        {
            var r = Screen.safeArea; if (r == sure || Screen.width == 0) return; sure = r; Zone.anchorMin = new Vector2(r.xMin / Screen.width, r.yMin / Screen.height); Zone.anchorMax = new Vector2(r.xMax / Screen.width, r.yMax / Screen.height); Zone.offsetMin = Zone.offsetMax = Vector2.zero;
        }
        public static RectTransform Cadre(Transform p, string n) { var g = new GameObject(n, typeof(RectTransform)); var r = (RectTransform)g.transform; r.SetParent(p, false); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r; }
        public RectTransform Ecran(string n, bool fond) { var r = Cadre(Zone, n); r.gameObject.SetActive(false); ecrans[n] = r; if (fond) { var i = Cadre(r, "Fond").gameObject.AddComponent<Image>(); i.color = Asphalte; i.rectTransform.offsetMin = new Vector2(-200, -300); i.rectTransform.offsetMax = new Vector2(200, 300); } return r; }
        public void Montre(string n) { Actuel = n; foreach (var e in ecrans) if (e.Value.gameObject.activeSelf != (e.Key == n)) e.Value.gameObject.SetActive(e.Key == n); }
        /// <summary>Place un élément : ancre (0 à 1), décalage et taille en unités d'écran.</summary>
        public static RectTransform Pose(Component c, float ax, float ay, float x, float y, float l, float h) { var r = (RectTransform)c.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(l, h); return r; }
        public static RectTransform Large(Component c, float ay, float y, float h, float marge = 60) { var r = (RectTransform)c.transform; r.anchorMin = new Vector2(0, ay); r.anchorMax = new Vector2(1, ay); r.pivot = new Vector2(.5f, ay); r.anchoredPosition = new Vector2(0, y); r.sizeDelta = new Vector2(-2 * marge, h); return r; }
        /// <summary>Place un élément entre deux fractions de la largeur (0 à 1), avec une marge de chaque côté.</summary>
        public static RectTransform Bande(Component c, float x0, float x1, float ay, float y, float h, float g = 14, float d = 14) { var r = (RectTransform)c.transform; r.anchorMin = new Vector2(x0, ay); r.anchorMax = new Vector2(x1, ay); r.pivot = new Vector2(.5f, ay); r.offsetMin = new Vector2(g, ay > .5f ? y - h : y); r.offsetMax = new Vector2(-d, ay > .5f ? y : y + h); return r; }
        public static Text Texte(Transform p, string t, int taille, Color c, TextAnchor a = TextAnchor.MiddleLeft, bool titre = false)
        {
            var x = Cadre(p, "Texte").gameObject.AddComponent<Text>(); x.font = titre ? Matieres.Titre : Matieres.Texte; x.text = t; x.fontSize = taille; x.color = c; x.alignment = a; x.raycastTarget = false; x.horizontalOverflow = HorizontalWrapMode.Wrap; x.verticalOverflow = VerticalWrapMode.Overflow; x.supportRichText = false; x.lineSpacing = .95f; return x;
        }
        public static Image Image(Transform p, Color c, Sprite s = null) { var i = Cadre(p, "Image").gameObject.AddComponent<Image>(); i.color = c; i.sprite = s; if (s == Matieres.Cadre && s != null) { i.type = UnityEngine.UI.Image.Type.Sliced; i.pixelsPerUnitMultiplier = .8f; } i.raycastTarget = false; return i; }
        public static Button Bouton(Transform p, string t, Action f, bool fort = false, int taille = 46)
        {
            var i = Image(p, fort ? Orange : Beton, Matieres.Cadre); i.raycastTarget = true; var b = i.gameObject.AddComponent<Button>(); b.targetGraphic = i; var k = b.colors; k.pressedColor = new Color(.75f, .75f, .75f); k.disabledColor = new Color(1, 1, 1, .35f); k.fadeDuration = .05f; b.colors = k; b.navigation = new Navigation { mode = Navigation.Mode.None };
            var x = Texte(b.transform, t, taille, fort ? Asphalte : Craie, TextAnchor.MiddleCenter, fort); x.gameObject.name = "Titre"; x.rectTransform.offsetMin = new Vector2(20, 0); x.rectTransform.offsetMax = new Vector2(-20, 0); b.onClick.AddListener(() => { Sons.I.Joue(Sons.I.Clic, .6f); f(); }); return b;
        }
        public static void Titre(Button b, string t) => b.transform.Find("Titre").GetComponent<Text>().text = t;
        public static Appui Rond(Transform p, Color c, float ax, float x, float y, float d) { var i = Image(p, c, Matieres.Disque); i.raycastTarget = true; Pose(i, ax, 0, ax > .5f ? -x : x, y, d, d); return i.gameObject.AddComponent<Appui>(); }
        public static InputField Champ(Transform p, string indice, int max)
        {
            var i = Image(p, Beton, Matieres.Cadre); i.raycastTarget = true; var f = i.gameObject.AddComponent<InputField>(); var t = Texte(i.transform, "", 50, Craie); t.rectTransform.offsetMin = new Vector2(34, 0); t.rectTransform.offsetMax = new Vector2(-20, 0); t.horizontalOverflow = HorizontalWrapMode.Overflow; var h = Texte(i.transform, indice, 50, Gris); h.rectTransform.offsetMin = new Vector2(34, 0); f.textComponent = t; f.placeholder = h; f.characterLimit = max; f.targetGraphic = i; f.caretColor = Orange; f.customCaretColor = true; f.caretWidth = 4; return f;
        }
    }
}
