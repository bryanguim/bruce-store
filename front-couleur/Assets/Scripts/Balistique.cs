using UnityEngine;

namespace FrontCouleur
{
    public static class Balistique
    {
        public const float Gravite = 9.81f, Frein = .012f;   // frein de l'air, par mètre parcouru
        public static void Avance(ref Vector3 p, ref Vector3 v, float dt)
        {
            Vector3 a = v * (-Frein * v.magnitude); a.y -= Gravite;
            p += v * dt + a * (.5f * dt * dt); v += a * dt;
        }
        /// <summary>Direction de tir pour atteindre une cible malgré la chute de la bille.</summary>
        public static Vector3 Vise(Vector3 de, Vector3 vers, float vitesse)
        {
            Vector3 d = vers - de; float t = d.magnitude / vitesse;
            return (d + Vector3.up * (.5f * Gravite * t * t)).normalized;
        }
        /// <summary>Plus petite distance entre un point et le segment a-b.</summary>
        public static float Distance(Vector3 p, Vector3 a, Vector3 b, out float k)
        {
            Vector3 ab = b - a; float l = ab.sqrMagnitude; k = l < 1e-9f ? 0 : Mathf.Clamp01(Vector3.Dot(p - a, ab) / l);
            return (a + ab * k - p).magnitude;
        }
        /// <summary>Plus petite distance entre deux segments (trajet de bille, corps d'un joueur).</summary>
        public static float Segments(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2, out float s)
        {
            Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2; float a = Vector3.Dot(d1, d1), e = Vector3.Dot(d2, d2), f = Vector3.Dot(d2, r), t;
            if (a < 1e-9f) { s = 0; return Distance(p1, p2, q2, out _); }
            float c = Vector3.Dot(d1, r), b = Vector3.Dot(d1, d2), den = a * e - b * b;
            s = den > 1e-9f ? Mathf.Clamp01((b * f - c * e) / den) : 0; t = e > 1e-9f ? (b * s + f) / e : 0;
            if (t < 0) { t = 0; s = Mathf.Clamp01(-c / a); } else if (t > 1) { t = 1; s = Mathf.Clamp01((b - c) / a); }
            return (p1 + d1 * s - p2 - d2 * t).magnitude;
        }
        /// <summary>Aligne deux mondes AR à partir d'un repère vu des deux côtés. Les deux ont déjà la même verticale.</summary>
        public static void Recale(Vector3 mHote, Vector3 nHote, Vector3 mMoi, Vector3 nMoi, out Quaternion rot, out Vector3 pos)
        {
            nHote.y = 0; nMoi.y = 0; rot = Quaternion.Euler(0, Mathf.Atan2(nMoi.x, nMoi.z) * Mathf.Rad2Deg - Mathf.Atan2(nHote.x, nHote.z) * Mathf.Rad2Deg, 0); pos = mMoi - rot * mHote;
        }
    }
}
