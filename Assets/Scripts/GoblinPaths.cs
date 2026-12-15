using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Krete sciezki goblinow: od jaskini (ok. 60 m od wiezy) do wiezy. Wspolne dla edytora (teren, dekoracje)
    /// i gry (marsz goblinow, znaczniki). Jaskinie otwieraja sie po kolei - na starcie tylko pierwsza,
    /// kazdy pokonany boss wypycha z ziemi nastepna (patrz <see cref="Caves"/>).
    /// Wspolrzedne: wieza w (0,0,0), kat 0 = na wprost wiezy (+Z), dodatni kat = w prawo.
    /// </summary>
    public static class GoblinPaths
    {
        /// <summary>Wylot jaskini (odleglosc od srodka wiezy).</summary>
        public const float CaveR = 60f;
        /// <summary>Polowa szerokosci udeptanej sciezki.</summary>
        public const float HalfWidth = 1.9f;

        // punkty kontrolne (promien, kat w stopniach) od wnetrza jaskini do wiezy; sciezka lagodnie sie wije
        static readonly Vector2[][] Ctrl =
        {
            new[] { P(63, 0), P(57, 0), P(49, -4), P(40, 11), P(29, -9), P(18, 5), P(7, 0) },
            new[] { P(63, -46), P(57, -46), P(49, -50), P(40, -35), P(29, -50), P(18, -36), P(7, -30) },
            new[] { P(63, 46), P(57, 46), P(49, 50), P(40, 35), P(29, 50), P(18, 36), P(7, 30) },
            new[] { P(63, -84), P(57, -84), P(49, -80), P(40, -68), P(30, -79), P(19, -64), P(8, -56) },
        };

        /// <summary>Skad ida gobliny - z punktu widzenia gracza na wiezy.</summary>
        public static readonly string[] Names = { "z przodu", "z lewej", "z prawej", "z lewej flanki" };

        public static int Count => Ctrl.Length;

        static Vector2 P(float r, float deg) => new Vector2(r, deg);

        static Vector3[][] pts;
        static float[][] cum;

        static void Ensure()
        {
            if (pts != null) return;
            pts = new Vector3[Ctrl.Length][];
            cum = new float[Ctrl.Length][];
            for (int i = 0; i < Ctrl.Length; i++)
            {
                var c = Ctrl[i];
                var ctrl = new Vector3[c.Length];
                for (int k = 0; k < c.Length; k++) ctrl[k] = Quaternion.Euler(0f, c[k].y, 0f) * Vector3.forward * c[k].x;
                // Catmull-Rom przez punkty kontrolne, probkowane co ok. 1 m
                var list = new System.Collections.Generic.List<Vector3>();
                for (int k = 0; k < ctrl.Length - 1; k++)
                {
                    Vector3 p0 = ctrl[Mathf.Max(0, k - 1)], p1 = ctrl[k], p2 = ctrl[k + 1], p3 = ctrl[Mathf.Min(ctrl.Length - 1, k + 2)];
                    int n = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(p1, p2)));
                    for (int s = 0; s < n; s++)
                    {
                        float t = s / (float)n;
                        list.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (-p0 + 3f * p1 - 3f * p2 + p3) * t * t * t));
                    }
                }
                list.Add(ctrl[ctrl.Length - 1]);
                pts[i] = list.ToArray();
                cum[i] = new float[pts[i].Length];
                for (int k = 1; k < pts[i].Length; k++) cum[i][k] = cum[i][k - 1] + Vector3.Distance(pts[i][k - 1], pts[i][k]);
            }
        }

        /// <summary>Punkty sciezki (y = 0) od wnetrza jaskini do wiezy, co ok. 1 m.</summary>
        public static Vector3[] Points(int i) { Ensure(); return pts[i]; }

        public static float Length(int i) { Ensure(); return cum[i][cum[i].Length - 1]; }

        /// <summary>Kierunek, w ktorym patrzy jaskinia (od wiezy na zewnatrz).</summary>
        public static Vector3 CaveDir(int i) => Quaternion.Euler(0f, Ctrl[i][0].y, 0f) * Vector3.forward;

        /// <summary>Srodek podlogi wylotu jaskini (y = 0).</summary>
        public static Vector3 CaveMouth(int i) => CaveDir(i) * CaveR;

        /// <summary>Punkt na sciezce w odleglosci 'along' metrow od jaskini.</summary>
        public static Vector3 PointAt(int i, float along)
        {
            Ensure();
            var p = pts[i];
            var c = cum[i];
            along = Mathf.Clamp(along, 0f, c[c.Length - 1]);
            int k = 1;
            while (k < c.Length - 1 && c[k] < along) k++;
            float seg = Mathf.Max(1e-4f, c[k] - c[k - 1]);
            return Vector3.Lerp(p[k - 1], p[k], (along - c[k - 1]) / seg);
        }

        /// <summary>Kierunek marszu (w strone wiezy) w odleglosci 'along' od jaskini.</summary>
        public static Vector3 DirAt(int i, float along)
        {
            Vector3 d = PointAt(i, along + 0.8f) - PointAt(i, along - 0.8f);
            d.y = 0f;
            return d.sqrMagnitude > 1e-6f ? d.normalized : -CaveDir(i);
        }

        /// <summary>Miejsce na sciezce (metry od jaskini), w ktorym jest ona radius m od srodka wiezy.</summary>
        public static float AlongAtRadius(int i, float radius)
        {
            float len = Length(i);
            for (float a = len; a > 0f; a -= 0.25f)
            {
                Vector3 q = PointAt(i, a);
                if (q.x * q.x + q.z * q.z >= radius * radius) return a;
            }
            return 0f;
        }

        /// <summary>Ile metrow od jaskini lezy punkt sciezki o indeksie k.</summary>
        public static float AlongAt(int i, int k)
        {
            Ensure();
            return cum[i][Mathf.Clamp(k, 0, cum[i].Length - 1)];
        }

        /// <summary>Indeks punktu sciezki najblizszego 'along' (do wznowienia marszu po teleporcie itp.).</summary>
        public static int IndexAt(int i, float along)
        {
            Ensure();
            var c = cum[i];
            int k = 0;
            while (k < c.Length - 1 && c[k] < along) k++;
            return k;
        }

        /// <summary>Odleglosc (w poziomie) od najblizszej sciezki. path = ktora, along = ile metrow od jaskini.</summary>
        public static float Distance(Vector3 q, out int path, out float along)
        {
            Ensure();
            float best = float.MaxValue;
            path = -1;
            along = 0f;
            for (int i = 0; i < pts.Length; i++)
            {
                float d = DistanceTo(i, q, out float a);
                if (d < best) { best = d; path = i; along = a; }
            }
            return best;
        }

        public static float Distance(Vector3 q) => Distance(q, out _, out _);

        /// <summary>Odleglosc (w poziomie) od jednej sciezki i miejsce na niej (metry od jaskini).</summary>
        public static float DistanceTo(int i, Vector3 q, out float along)
        {
            Ensure();
            float best = float.MaxValue;
            along = 0f;
            q.y = 0f;
            var p = pts[i];
            for (int k = 0; k < p.Length - 1; k++)
            {
                Vector3 a = p[k], ab = p[k + 1] - a;
                a.y = 0f; ab.y = 0f;
                float len2 = ab.sqrMagnitude;
                float t = len2 > 1e-6f ? Mathf.Clamp01(Vector3.Dot(q - a, ab) / len2) : 0f;
                float d = (a + ab * t - q).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    along = cum[i][k] + Mathf.Sqrt(len2) * t;
                }
            }
            return Mathf.Sqrt(best);
        }
    }
}
