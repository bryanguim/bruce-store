using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace FrontCouleur
{
    /// <summary>Partie à plusieurs téléphones : salon, alignement des mondes, positions, tirs et touches.</summary>
    public sealed class Match : MonoBehaviour
    {
        public sealed class Pote { public byte Id; public string Nom = ""; public int Couleur, Pv, Touches, Chutes; public bool Aligne, EnLigne, Vivant, Protege, Vu; public Vector3 Pos, Vise; public Quaternion Rot = Quaternion.identity, ViseR = Quaternion.identity; public GameObject Objet; public TextMesh Titre; public Renderer Cercle; public float Dernier; }
        public Reseau Net { get; private set; } public byte Moi { get; private set; } public Phase Phase { get; private set; } public float Compte { get; private set; } public float Reste { get; private set; } public bool Pret { get; private set; }
        public readonly SortedDictionary<byte, Pote> Joueurs = new SortedDictionary<byte, Pote>(); public System.Action Change; public System.Action<Phase> NouvellePhase; public System.Action<Effet, byte, byte> Signal; public System.Action<string> Fini;
        Arbitre arbitre; Quaternion rot = Quaternion.identity; Vector3 dec; bool aligne; float pEtat, pPose, debut; Vector3 repPos, repN; bool repOk; readonly List<(Vector3, Vector3)> mesures = new List<(Vector3, Vector3)>(); public float Alignement => Mathf.Clamp01(mesures.Count / 25f); public bool Aligne => aligne; float dernierRecu; Material mCercle;
        static double T => Time.realtimeSinceStartupAsDouble;
        public Pote MoiMeme => Joueurs.TryGetValue(Moi, out var p) ? p : null;

        public void Heberge(string nom) { Net = Reseau.Heberge(); debut = Time.unscaledTime; if (Net.Erreur != null) return; arbitre = new Arbitre { Signal = (e, a, b) => { Net.Envoie(Reseau.Paquet(Msg.Effet, w => { w.Write((byte)e); w.Write(a); w.Write(b); })); Signal?.Invoke(e, a, b); } }; var j = arbitre.Ajoute(nom, T); j.Aligne = true; Moi = j.Id; aligne = true; Applique(EcritEtat()); }
        public void Rejoint(string code, string nom) { Net = Reseau.Rejoint(code, nom); debut = dernierRecu = Time.unscaledTime; }
        public void Quitte() { Net?.Dispose(); Net = null; foreach (var p in Joueurs.Values) if (p.Objet) Destroy(p.Objet); Destroy(gameObject); }
        void OnDestroy() => Net?.Dispose();
        public void Lance() { if (arbitre != null && arbitre.Lance(T)) Diffuse(); }
        public void Salon() { if (arbitre != null && arbitre.Phase == Phase.Fin) { arbitre.Phase = Phase.Salon; Diffuse(); } }
        public void Realigne() { if (Net.Hote) return; aligne = false; mesures.Clear(); Net.Envoie(Reseau.Paquet(Msg.Aligne, w => w.Write(false))); }

        // Le monde de l'hôte sert de référence commune.
        Vector3 VersHote(Vector3 p) => Quaternion.Inverse(rot) * (p - dec); Vector3 VersMoi(Vector3 p) => rot * p + dec;
        static void V(BinaryWriter w, Vector3 v) { w.Write(v.x); w.Write(v.y); w.Write(v.z); }
        static Vector3 V(BinaryReader r) { var v = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); if (!(v.sqrMagnitude < 1e6f)) throw new InvalidDataException(); return v; }

        byte[] EcritEtat() => Reseau.Paquet(Msg.Etat, w =>
        {
            double t = T; w.Write((byte)arbitre.Phase); w.Write((float)(arbitre.Phase == Phase.Compte ? arbitre.Depart - t : 0)); w.Write((float)(arbitre.Phase == Phase.Jeu ? arbitre.Fin - t : 0)); w.Write(arbitre.Pret()); w.Write((byte)arbitre.Joueurs.Count);
            foreach (var j in arbitre.Joueurs.Values) { w.Write(j.Id); w.Write(j.Nom); w.Write((byte)j.Couleur); w.Write((byte)j.Pv); w.Write((byte)Mathf.Min(255, j.Touches)); w.Write((byte)Mathf.Min(255, j.Chutes)); w.Write((byte)((j.Aligne ? 1 : 0) | (j.EnLigne ? 2 : 0) | (j.Vivant ? 4 : 0) | (j.Protege > t ? 8 : 0))); }
        });
        void Diffuse() { var e = EcritEtat(); Net.Envoie(e); Applique(e); }
        void Applique(byte[] b)
        {
            using (var r = new BinaryReader(new MemoryStream(b)))
            {
                r.ReadByte(); var ph = (Phase)r.ReadByte(); Compte = r.ReadSingle(); Reste = r.ReadSingle(); Pret = r.ReadBoolean(); int n = Mathf.Min(r.ReadByte(), Arbitre.Max); foreach (var p in Joueurs.Values) p.Vu = false;
                for (int i = 0; i < n; i++)
                {
                    byte id = r.ReadByte(); string nom = Arbitre.Propre(r.ReadString()); if (!Joueurs.TryGetValue(id, out var p)) Joueurs[id] = p = new Pote { Id = id }; p.Nom = nom; p.Couleur = Mathf.Min(r.ReadByte(), Progression.Peintures.Length - 1); p.Pv = r.ReadByte(); p.Touches = r.ReadByte(); p.Chutes = r.ReadByte(); int f = r.ReadByte(); p.Aligne = (f & 1) > 0; p.EnLigne = (f & 2) > 0; p.Vivant = (f & 4) > 0; p.Protege = (f & 8) > 0; p.Vu = true;
                }
                var partis = new List<byte>(); foreach (var p in Joueurs.Values) if (!p.Vu) partis.Add(p.Id); foreach (var id in partis) { if (Joueurs[id].Objet) Destroy(Joueurs[id].Objet); Joueurs.Remove(id); }
                if (ph != Phase) { Phase = ph; NouvellePhase?.Invoke(ph); } Change?.Invoke();
            }
        }
        void Recu(Lien l, byte[] b)
        {
            double t = T; if (Net.Hote) { if (t - l.Fenetre > 1) { l.Fenetre = t; l.Compte = 0; } if (++l.Compte > 90) return; }
            using (var r = new BinaryReader(new MemoryStream(b)))
            {
                var m = (Msg)r.ReadByte();
                if (Net.Hote)
                {
                    if (m == Msg.Salut)
                    {
                        if (l.Joueur != 0) return; bool ok = r.ReadByte() == 1 && Net.CleBonne(r.ReadUInt16()); var j = ok ? arbitre.Ajoute(r.ReadString(), t) : null; if (j == null) { l.Envoie(Reseau.Paquet(Msg.Refus, w => w.Write(ok))); l.Ferme(); return; }
                        l.Joueur = j.Id; l.Envoie(Reseau.Paquet(Msg.Bienvenue, w => w.Write(j.Id))); Diffuse(); return;
                    }
                    if (l.Joueur == 0 || !arbitre.Joueurs.TryGetValue(l.Joueur, out var moi)) return; moi.Vu = t; moi.EnLigne = true;
                    switch (m)
                    {
                        case Msg.Pose: { var p = V(r); var d = V(r); Bouge(l.Joueur, p, d); Net.Envoie(PaquetPose(l.Joueur, p, d), l); break; }
                        case Msg.Aligne: moi.Aligne = r.ReadBoolean(); Diffuse(); break;
                        case Msg.Tir: { int a = r.ReadByte(); var p = V(r); var v = V(r); if (a >= Armes.Toutes.Length || !moi.Vivant) return; Tir(l.Joueur, a, p, v); Net.Envoie(PaquetTir(l.Joueur, a, p, v), l); break; }
                        case Msg.Touche: { byte c = r.ReadByte(); arbitre.Touche(l.Joueur, c, r.ReadByte(), t); Diffuse(); break; }
                        case Msg.Adieu: arbitre.Joueurs.Remove(l.Joueur); l.Joueur = 0; l.Ferme(); Diffuse(); break;
                    }
                    return;
                }
                dernierRecu = Time.unscaledTime;
                switch (m)
                {
                    case Msg.Bienvenue: Moi = r.ReadByte(); Change?.Invoke(); break;
                    case Msg.Refus: Fini?.Invoke(r.ReadBoolean() ? "La partie est pleine." : "Ce code n'est plus valable. Demande le nouveau à l'hôte."); break;
                    case Msg.Etat: Applique(b); break;
                    case Msg.Repere: repPos = V(r); repN = V(r); repOk = true; break;
                    case Msg.Pose: { byte id = r.ReadByte(); Bouge(id, V(r), V(r)); break; }
                    case Msg.Tir: { byte id = r.ReadByte(); int a = r.ReadByte(); Tir(id, a, V(r), V(r)); break; }
                    case Msg.Effet: { var e = (Effet)r.ReadByte(); Signal?.Invoke(e, r.ReadByte(), r.ReadByte()); break; }
                    case Msg.Adieu: Fini?.Invoke("L'hôte a quitté la partie."); break;
                }
            }
        }
        static byte[] PaquetPose(byte id, Vector3 p, Vector3 d) => Reseau.Paquet(Msg.Pose, w => { w.Write(id); V(w, p); V(w, d); });
        static byte[] PaquetTir(byte id, int a, Vector3 p, Vector3 v) => Reseau.Paquet(Msg.Tir, w => { w.Write(id); w.Write((byte)a); V(w, p); V(w, v); });
        void Bouge(byte id, Vector3 p, Vector3 d) { if (id == Moi || !aligne || !Joueurs.TryGetValue(id, out var j)) return; j.Vise = VersMoi(p); d = rot * d; d.y = 0; if (d.sqrMagnitude > .01f) j.ViseR = Quaternion.LookRotation(d); if (j.Dernier == 0) { j.Pos = j.Vise; j.Rot = j.ViseR; } j.Dernier = Time.unscaledTime; }
        void Tir(byte id, int a, Vector3 p, Vector3 v) { if (id == Moi || !aligne || a >= Armes.Toutes.Length || !Joueurs.TryGetValue(id, out var j)) return; p = VersMoi(p); Tirs.I.Tire(p, Vector3.ClampMagnitude(rot * v, 60), a, Progression.Peintures[j.Couleur].C, Tirs.Distant); Sons.I.Ici(Sons.I.Tirs[a], p, .8f); }

        public void JaiTire(int a, Vector3 p, Vector3 v) { p = VersHote(p); v = Quaternion.Inverse(rot) * v; if (Net.Hote) Net.Envoie(PaquetTir(Moi, a, p, v)); else Net.Envoie(Reseau.Paquet(Msg.Tir, w => { w.Write((byte)a); V(w, p); V(w, v); })); }
        byte trouve; public float Cherche(Vector3 a, Vector3 b)
        {
            float mieux = 2; foreach (var j in Joueurs.Values) { if (j.Id == Moi || !j.Vivant || !j.EnLigne || j.Dernier == 0) continue; Corps(j, out var haut, out var bas); if (Balistique.Segments(a, b, haut, bas, out float k) < .24f && k < mieux) { mieux = k; trouve = j.Id; } } return mieux > 1 ? -1 : mieux;
        }
        public void JaiTouche(int a) { if (Net.Hote) { arbitre.Touche(Moi, trouve, a, T); Diffuse(); } else { byte c = trouve; Net.Envoie(Reseau.Paquet(Msg.Touche, w => { w.Write(c); w.Write((byte)a); })); } }
        /// <summary>Le corps se trouve derrière le téléphone tenu devant soi.</summary>
        void Corps(Pote j, out Vector3 haut, out Vector3 bas) { haut = j.Pos - j.Rot * Vector3.forward * .32f; bas = haut; haut.y += .16f; bas.y = Mathf.Max(MondeAR.I.HauteurSol + .25f, bas.y - 1.05f); }

        void Update()
        {
            if (Net == null) return; float t = Time.unscaledTime; if (Net.Erreur != null) { var e = Net.Erreur; Fini?.Invoke(e); return; }
            for (int i = 0; i < 200 && Net != null && Net.Recus.TryDequeue(out var m); i++) try { Recu(m.Item1, m.Item2); } catch (IOException) { m.Item1.Ferme(); }
            if (Net == null) return; Compte = Mathf.Max(0, Compte - Time.unscaledDeltaTime); Reste = Mathf.Max(0, Reste - Time.unscaledDeltaTime);
            if (Net.Hote) { arbitre.Joueurs[Moi].Vu = T; arbitre.Tic(T, Moi); if (t > pEtat || arbitre.Phase != Phase) { pEtat = t + .25f; Diffuse(); } }
            else if (Net.Coupe() || (Moi != 0 && t - dernierRecu > 8) || (Moi == 0 && t - debut > 10)) { Fini?.Invoke(Moi == 0 ? "L'hôte ne répond pas. Vérifie le code et le Wi-Fi." : "Liaison perdue avec l'hôte."); return; }
            var cam = MondeAR.I.Cam.transform;
            if (t > pPose && Moi != 0)
            {
                pPose = t + .06f; if (Net.Hote) { Net.Envoie(PaquetPose(Moi, cam.position, cam.forward)); if (Phase == Phase.Salon && MondeAR.I.Suivi) { MondeAR.I.MonRepere(out var p, out var n); Net.Envoie(Reseau.Paquet(Msg.Repere, w => { V(w, p); V(w, n); })); } }
                else { Vector3 p = VersHote(cam.position), d = Quaternion.Inverse(rot) * cam.forward; Net.Envoie(Reseau.Paquet(Msg.Pose, w => { V(w, p); V(w, d); })); if (!aligne) Mesure(); }
            }
            foreach (var j in Joueurs.Values) if (j.Id != Moi) Dessine(j, cam);
        }
        void Mesure()
        {
            if (!repOk || !MondeAR.I.Suivi || !MondeAR.I.RepereVu(out var p, out var n)) return; Balistique.Recale(repPos, repN, p, n, out var q, out var d); Vector3 angle = q * Vector3.forward;
            if (mesures.Count > 0) { Vector3 s = Vector3.zero; foreach (var x in mesures) s += x.Item1; if ((s / mesures.Count - d).magnitude > .12f + d.magnitude * .03f) mesures.Clear(); }   // l'un des deux a bougé
            mesures.Add((d, angle)); if (mesures.Count < 25) return; Vector3 sp = Vector3.zero, sa = Vector3.zero; foreach (var x in mesures) { sp += x.Item1; sa += x.Item2; }
            rot = Quaternion.LookRotation(sa.normalized, Vector3.up); dec = sp / mesures.Count; aligne = true; Net.Envoie(Reseau.Paquet(Msg.Aligne, w => w.Write(true))); Sons.I.Joue(Sons.I.Ko); Sons.Vibre();
        }
        void Dessine(Pote j, Transform cam)
        {
            float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 16); j.Pos = Vector3.Lerp(j.Pos, j.Vise, k); j.Rot = Quaternion.Slerp(j.Rot, j.ViseR, k); bool vu = j.Dernier > 0 && j.EnLigne && Phase != Phase.Salon;
            if (j.Objet == null)
            {
                if (!vu) return; j.Objet = new GameObject("Joueur " + j.Id); var g = new GameObject("Nom"); g.transform.SetParent(j.Objet.transform, false); var gr = g.AddComponent<MeshRenderer>(); j.Titre = g.AddComponent<TextMesh>(); j.Titre.font = Matieres.Titre; j.Titre.fontSize = 72; j.Titre.characterSize = .012f; j.Titre.anchor = TextAnchor.LowerCenter; j.Titre.richText = false; gr.sharedMaterial = Matieres.Titre.material;
                var c = new GameObject("Cercle"); c.transform.SetParent(j.Objet.transform, false); var l = c.AddComponent<LineRenderer>(); if (mCercle == null) mCercle = Matieres.Voile(Texture2D.whiteTexture); l.sharedMaterial = mCercle; l.useWorldSpace = false; l.loop = true; l.widthMultiplier = .02f; l.positionCount = 40; for (int i = 0; i < 40; i++) { float a = i * .15708f; l.SetPosition(i, new Vector3(Mathf.Cos(a) * .36f, 0, Mathf.Sin(a) * .36f)); } Matieres.Sobre(l); j.Cercle = l;
            }
            if (j.Objet.activeSelf != vu) j.Objet.SetActive(vu); if (!vu) return; Corps(j, out var haut, out _); Color col = Progression.Peintures[j.Couleur].C; if (!j.Vivant) col.a = .35f; j.Titre.transform.position = haut + Vector3.up * .32f; j.Titre.transform.rotation = Quaternion.LookRotation(j.Titre.transform.position - cam.position); j.Titre.text = j.Vivant ? j.Nom : j.Nom + " (éliminé)"; j.Titre.color = col;
            var ce = (LineRenderer)j.Cercle; ce.transform.position = new Vector3(haut.x, MondeAR.I.HauteurSol + .02f, haut.z); ce.startColor = ce.endColor = j.Protege ? Color.white : col;
        }
    }
}
