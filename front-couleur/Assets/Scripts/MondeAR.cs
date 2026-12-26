using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace FrontCouleur
{
    /// <summary>Caméra, suivi, sols, murs, profondeur et repère partagé. Seul fichier qui parle à AR Foundation.</summary>
    public sealed class MondeAR : MonoBehaviour
    {
        public const int Decor = 8, Cibles = 9, Arme = 10;
        public static MondeAR I; public Camera Cam { get; private set; } public bool Actif { get; private set; } public bool Indisponible { get; private set; }
        ARSession session; XROrigin origine; ARCameraManager camera_; AROcclusionManager profondeur; ARPlaneManager plans; ARTrackedImageManager images; ARPlane sol; GameObject racine; Texture2D repere; float prochain;

        void Awake()
        {
            I = this;
            racine = new GameObject("AR"); racine.SetActive(false);
            var s = new GameObject("Session"); s.transform.SetParent(racine.transform); session = s.AddComponent<ARSession>();
            var o = new GameObject("Origine"); o.transform.SetParent(racine.transform); origine = o.AddComponent<XROrigin>();
            var d = new GameObject("Décalage"); d.transform.SetParent(o.transform);
            var c = new GameObject("Caméra") { tag = "MainCamera" }; c.transform.SetParent(d.transform);
            Cam = c.AddComponent<Camera>(); Cam.clearFlags = CameraClearFlags.SolidColor; Cam.backgroundColor = new Color(.09f, .1f, .11f); Cam.nearClipPlane = .05f; Cam.farClipPlane = 40; Cam.cullingMask = ~(1 << Arme); c.AddComponent<AudioListener>();
            var suivi = c.AddComponent<TrackedPoseDriver>();
            suivi.positionInput = new InputActionProperty(Entree("position", "Vector3", "<XRHMD>/centerEyePosition", "<HandheldARInputDevice>/devicePosition"));
            suivi.rotationInput = new InputActionProperty(Entree("rotation", "Quaternion", "<XRHMD>/centerEyeRotation", "<HandheldARInputDevice>/deviceRotation"));
            suivi.trackingStateInput = new InputActionProperty(Entree("état", "Integer", "<XRHMD>/trackingState", "<HandheldARInputDevice>/trackingState")); suivi.ignoreTrackingState = true;
            camera_ = c.AddComponent<ARCameraManager>(); camera_.requestedLightEstimation = LightEstimation.AmbientIntensity | LightEstimation.AmbientColor | LightEstimation.MainLightDirection | LightEstimation.MainLightIntensity; camera_.frameReceived += Image;
            c.AddComponent<ARCameraBackground>();
            profondeur = c.AddComponent<AROcclusionManager>(); profondeur.requestedEnvironmentDepthMode = EnvironmentDepthMode.Fastest; profondeur.requestedOcclusionPreferenceMode = OcclusionPreferenceMode.PreferEnvironmentOcclusion;
            origine.Camera = Cam; origine.CameraFloorOffsetObject = d; origine.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Device;
            // Modèles gardés sous un parent éteint : leurs copies s'allument toutes seules.
            var modeles = new GameObject("Modèles"); modeles.SetActive(false); modeles.transform.SetParent(transform);
            var mp = new GameObject("Surface") { layer = Decor }; mp.transform.SetParent(modeles.transform); mp.AddComponent<MeshFilter>(); Matieres.Sobre(mp.AddComponent<MeshRenderer>()); mp.GetComponent<MeshRenderer>().sharedMaterial = Matieres.Plan; mp.AddComponent<MeshCollider>(); mp.AddComponent<ARPlane>(); mp.AddComponent<ARPlaneMeshVisualizer>();
            plans = o.AddComponent<ARPlaneManager>(); plans.planePrefab = mp; plans.requestedDetectionMode = PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical;
#if UNITY_IOS && !UNITY_EDITOR
            // iPhone et iPad avec LiDAR : le relief de la pièce entière reçoit la peinture.
            var mm = new GameObject("Relief") { layer = Decor }; mm.transform.SetParent(modeles.transform); mm.AddComponent<MeshFilter>(); var mr = mm.AddComponent<MeshRenderer>(); mr.sharedMaterial = Matieres.Plan; Matieres.Sobre(mr); mm.AddComponent<MeshCollider>();
            var g = new GameObject("Reliefs"); g.transform.SetParent(o.transform, false); var ma = g.AddComponent<ARMeshManager>(); ma.meshPrefab = mm.GetComponent<MeshFilter>(); ma.density = .4f; ma.normals = false; ma.tangents = false; ma.textureCoordinates = false; ma.colors = false;
#endif
            var vue = new GameObject("Caméra arme"); vue.transform.SetParent(c.transform, false); var cv = vue.AddComponent<Camera>(); cv.clearFlags = CameraClearFlags.Depth; cv.cullingMask = 1 << Arme; cv.depth = 1; cv.fieldOfView = 52; cv.nearClipPlane = .02f; cv.farClipPlane = 5;
        }
        static InputAction Entree(string n, string type, string a, string b) { var i = new InputAction("fc " + n, InputActionType.Value, a, null, null, type); i.AddBinding(b); return i; }

        /// <summary>Allume la caméra et le suivi. Éteint tout dans les menus, pour la batterie.</summary>
        public System.Collections.IEnumerator Allume()
        {
            Indisponible = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
            {
                bool fini = false; var r = new UnityEngine.Android.PermissionCallbacks(); r.PermissionGranted += _ => fini = true; r.PermissionDenied += _ => fini = true;
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera, r); while (!fini) yield return null;
                if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera)) { Indisponible = true; yield break; }
            }
#endif
            if (ARSession.state == ARSessionState.None || ARSession.state == ARSessionState.CheckingAvailability) yield return ARSession.CheckAvailability();
            if (ARSession.state == ARSessionState.NeedsInstall) yield return ARSession.Install();
            if (ARSession.state == ARSessionState.Unsupported || ARSession.state == ARSessionState.NeedsInstall) { Indisponible = true; yield break; }
            racine.SetActive(true); Actif = true; Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }
        public void Eteint() { racine.SetActive(false); Actif = false; sol = null; Screen.sleepTimeout = SleepTimeout.SystemSetting; }
        public void Repart() { if (Actif) session.Reset(); sol = null; }
        public bool Suivi => Actif && ARSession.state == ARSessionState.SessionTracking;
        public void Grille(bool visible) => Shader.SetGlobalFloat(Matieres.Grille, visible ? 1 : 0);
        void Image(ARCameraFrameEventArgs e)
        {
            var l = e.lightEstimation; float f = l.averageMainLightBrightness ?? l.averageBrightness * 1.7f ?? 1; Color c = l.mainLightColor ?? l.colorCorrection ?? Color.white; float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); if (m > .01f) c /= m;
            Matieres.Lumiere(l.mainLightDirection ?? new Vector3(-.35f, -.85f, .4f), Color.Lerp(Color.white, c, .5f), Mathf.Lerp(.6f, 1.2f, Mathf.Clamp01(f)));
        }

        /// <summary>Le sol : la surface horizontale la plus basse et assez grande, sous le téléphone.</summary>
        void Update()
        {
            if (!Actif || Time.unscaledTime < prochain) return; prochain = Time.unscaledTime + .4f;
            ARPlane m = null; float note = 0, h = Cam.transform.position.y;
            foreach (var p in plans.trackables)
            {
                if (p.subsumedBy != null || p.alignment != PlaneAlignment.HorizontalUp) continue; float a = p.size.x * p.size.y, sous = h - p.center.y; if (a < .4f || sous < .35f) continue;
                float n = Mathf.Min(a, 6) + sous * 6; if (n > note) { note = n; m = p; }
            }
            if (m != null) sol = m;
        }
        public bool SolTrouve => sol != null; public float SurfaceSol => sol == null ? 0 : sol.size.x * sol.size.y;
        public float HauteurSol => sol != null ? sol.center.y : Cam.transform.position.y - 1.35f;
        public bool SurSol(Vector3 p)
        {
            if (sol == null) return false; Vector3 l = sol.transform.InverseTransformPoint(p); var b = sol.boundary; bool dedans = false;
            for (int i = 0, j = b.Length - 1; i < b.Length; j = i++) if (b[i].y > l.z != b[j].y > l.z && l.x < (b[j].x - b[i].x) * (l.z - b[i].y) / (b[j].y - b[i].y) + b[i].x) dedans = !dedans;
            return dedans;
        }
        /// <summary>Point libre au sol autour du joueur, dans la zone analysée si possible.</summary>
        public Vector3 PointLibre(float min, float max, float ouverture = 180)
        {
            Vector3 c = Cam.transform.position, f = Cam.transform.forward; f.y = 0; f = f.sqrMagnitude < .01f ? Vector3.forward : f.normalized; Vector3 r = c + f * min;
            for (int i = 0; i < 24; i++)
            {
                r = c + Quaternion.Euler(0, Random.Range(-ouverture, ouverture), 0) * f * Random.Range(min, max); r.y = HauteurSol;
                Vector3 d = r + Vector3.up * .6f - c; if (Physics.Raycast(c, d, d.magnitude, 1 << Decor)) continue;    // derrière un mur
                if (SurSol(r) || i > 14) break;
            }
            r.y = HauteurSol; return r;
        }
        public bool Rayon(Vector2 ecran, out RaycastHit h) => Physics.Raycast(Cam.ScreenPointToRay(ecran), out h, 12, 1 << Decor);

        /* ---------- Repère partagé entre téléphones ---------- */
        /// <summary>Motif affiché par l'hôte et reconnu par les autres : le même sur tous les téléphones.</summary>
        public Texture2D Repere()
        {
            if (repere != null) return repere; const int S = 512; var p = new Color32[S * S]; var al = new System.Random(20261); for (int i = 0; i < p.Length; i++) p[i] = new Color32(244, 243, 238, 255);
            var gris = new byte[] { 12, 12, 70, 130, 190, 244 };
            for (int k = 0; k < 150; k++)
            {
                byte g = gris[al.Next(gris.Length)]; var col = new Color32(g, g, g, 255); int cx = al.Next(S), cy = al.Next(S), t = al.Next(12, k < 40 ? 80 : 34); bool rond = al.Next(3) == 0; double a = al.NextDouble() * 3.14; float ca = (float)System.Math.Cos(a), sa = (float)System.Math.Sin(a); float ap = .35f + (float)al.NextDouble() * .65f; int R = (int)(t * 1.5f);
                for (int y = Mathf.Max(0, cy - R); y < Mathf.Min(S, cy + R); y++) for (int x = Mathf.Max(0, cx - R); x < Mathf.Min(S, cx + R); x++) { float dx = x - cx, dy = y - cy, u = dx * ca + dy * sa, v = -dx * sa + dy * ca; if (rond ? dx * dx + dy * dy < t * t : Mathf.Abs(u) < t && Mathf.Abs(v) < t * ap) p[y * S + x] = col; }
            }
            repere = new Texture2D(S, S, TextureFormat.RGBA32, false); repere.SetPixels32(p); repere.Apply(); return repere;
        }
        public bool ChercheRepere(bool oui, float largeur = .055f)
        {
            if (!oui) { if (images != null) images.enabled = false; return true; }
            if (!Actif) return false;
            if (images == null)
            {
                var o = origine.gameObject; o.SetActive(false); images = o.AddComponent<ARTrackedImageManager>(); images.enabled = false; o.SetActive(true);
                if (images.descriptor == null && images.subsystem == null) { images.enabled = true; }
            }
            if (images.subsystem == null) return false;
            if (images.referenceLibrary == null)
            {
                if (!(images.CreateRuntimeLibrary() is MutableRuntimeReferenceImageLibrary b)) return false;
                b.ScheduleAddImageWithValidationJob(Repere(), "repere", largeur); images.referenceLibrary = b; images.requestedMaxNumberOfMovingImages = 1;
            }
            images.enabled = true; return true;
        }
        public bool RepereVu(out Vector3 pos, out Vector3 normale)
        {
            if (images != null) foreach (var i in images.trackables) if (i.trackingState == TrackingState.Tracking) { pos = i.transform.position; normale = i.transform.up; return true; }
            pos = normale = Vector3.zero; return false;
        }
        /// <summary>Le centre de l'écran de ce téléphone, vu dans son propre monde.</summary>
        public void MonRepere(out Vector3 pos, out Vector3 normale) {
            // Téléphone couché : l'objectif est à un bout, du côté du haut de l'appareil.
            var t = Cam.transform; float s = Screen.orientation == ScreenOrientation.LandscapeRight ? -1 : 1; pos = t.position + t.right * (.055f * s) - t.up * (.018f * s) - t.forward * .008f; normale = -t.forward;
        }
    }
}
