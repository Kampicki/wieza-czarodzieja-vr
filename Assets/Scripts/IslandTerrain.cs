using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Wyspa z zamkiem: plaska laka wokol wiezy, wzgorza za jaskiniami, klif do morza. Generowana w kodzie
    /// (lowpoly, plaskie cieniowanie, kolor scianki z materialu), wiec ksztalt sciezek zawsze zgadza sie
    /// z <see cref="GoblinPaths"/>. Sciezka jest "udeptana" (ziemia zamiast trawy) dopiero, gdy jej jaskinia
    /// sie otworzy - SetReveal odkrywa ja od jaskini w strone wiezy.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class IslandTerrain : MonoBehaviour
    {
        public static IslandTerrain I { get; private set; }

        [Tooltip("Grass, GrassDark, Dirt, Sand, Rock")]
        public Material[] materials = new Material[5];
        public float size = 210f;
        public int cells = 84;

        /// <summary>Od tego promienia teren wznosi sie we wzgorza (za jaskiniami).</summary>
        public const float HillR = 64f;
        /// <summary>Klif do morza.</summary>
        public const float CliffR = 90f;

        const int Grass = 0, GrassDark = 1, Dirt = 2, Sand = 3, Rock = 4;

        Mesh mesh;
        int[] faceMat, facePath;
        float[] faceAlong;
        readonly float[] reveal = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        bool dirty;

        void OnEnable()
        {
            I = this;
            Build();
        }

        void OnDisable()
        {
            if (I == this) I = null;
        }

        static float Noise(float x, float z, float seed) =>
            (Mathf.PerlinNoise(x + seed * 17.31f + 500f, z - seed * 9.13f + 500f) * 2f - 1f) * 0.8f;

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Wysokosc terenu (bez losowego przesuniecia wierzcholkow).</summary>
        public static float Height(float x, float z)
        {
            float r = Mathf.Sqrt(x * x + z * z);
            float n1 = Noise(x * 0.045f, z * 0.045f, 0.3f), n2 = Noise(x * 0.13f, z * 0.13f, 5.1f);
            float h = 0f;
            if (r > HillR) h += Smooth((r - HillR) / 20f) * (5.5f + 5f * n1 + 1.5f * n2);
            if (r > CliffR)
            {
                float t = Smooth((r - CliffR) / 9f);
                h = h * (1f - t) - 5f * t;
            }
            return h;
        }

        public void Build()
        {
            var rng = new System.Random(7);
            int n = cells + 1;
            float step = size / cells, half = size * 0.5f;
            var grid = new Vector3[n, n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = -half + i * step, z = -half + j * step;
                if (i > 0 && i < cells && j > 0 && j < cells)
                {
                    x += ((float)rng.NextDouble() * 2f - 1f) * 0.35f * step;
                    z += ((float)rng.NextDouble() * 2f - 1f) * 0.35f * step;
                }
                grid[i, j] = new Vector3(x, Height(x, z), z);
            }

            int tris = cells * cells * 2;
            var verts = new Vector3[tris * 3];
            var norms = new Vector3[tris * 3];
            faceMat = new int[tris];
            facePath = new int[tris];
            faceAlong = new float[tris];
            int f = 0;

            void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 nrm = Vector3.Cross(b - a, c - a).normalized;
                if (nrm.y < 0f) { (b, c) = (c, b); nrm = -nrm; }
                verts[f * 3] = a; verts[f * 3 + 1] = b; verts[f * 3 + 2] = c;
                norms[f * 3] = norms[f * 3 + 1] = norms[f * 3 + 2] = nrm;

                Vector3 m = (a + b + c) / 3f;
                float r = Mathf.Sqrt(m.x * m.x + m.z * m.z);
                float pn = Noise(m.x * 0.2f, m.z * 0.2f, 2f);
                int mat = Noise(m.x * 0.08f, m.z * 0.08f, 9f) > -0.1f ? Grass : GrassDark;
                facePath[f] = -1;
                if (r < 7.5f + pn) mat = Dirt;   // udeptany plac pod wieza
                else if (r < GoblinPaths.CaveR + 5f)
                {
                    float d = GoblinPaths.Distance(m, out int pi, out float along);
                    if (pi >= 0 && d < GoblinPaths.HalfWidth + 0.8f * pn)
                    {
                        facePath[f] = pi;
                        faceAlong[f] = along / GoblinPaths.Length(pi);
                    }
                }
                if (r > CliffR - 22f && m.y < 0.4f) mat = Sand;
                if (nrm.y < 0.72f || (r > CliffR && m.y < -1.2f)) mat = Rock;
                faceMat[f] = mat;
                f++;
            }

            for (int j = 0; j < cells; j++)
            for (int i = 0; i < cells; i++)
            {
                Vector3 a = grid[i, j], b = grid[i + 1, j], c = grid[i + 1, j + 1], d = grid[i, j + 1];
                Tri(a, c, b);
                Tri(a, d, c);
            }

            if (!mesh)
            {
                mesh = new Mesh { name = "IslandGen", hideFlags = HideFlags.DontSave };
                mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            }
            mesh.Clear();
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.subMeshCount = 5;
            dirty = true;
            ApplyTriangles();
            mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = mesh;
            GetComponent<MeshRenderer>().sharedMaterials = materials;
            var mc = GetComponent<MeshCollider>();
            mc.sharedMesh = null;
            mc.sharedMesh = mesh;
        }

        /// <summary>Ile sciezki 'path' jest udeptane: 0 = nic (trawa), 1 = cala, od jaskini do wiezy.</summary>
        public void SetReveal(int path, float t)
        {
            if (path < 0 || path >= reveal.Length) return;
            t = Mathf.Clamp01(t);
            if (Mathf.Approximately(reveal[path], t)) return;
            reveal[path] = t;
            dirty = true;
            if (!Application.isPlaying) ApplyTriangles();
        }

        public float Reveal(int path) => path >= 0 && path < reveal.Length ? reveal[path] : 0f;

        void LateUpdate()
        {
            if (dirty) ApplyTriangles();
        }

        void ApplyTriangles()
        {
            if (!mesh || faceMat == null) return;
            dirty = false;
            var lists = new List<int>[5];
            for (int i = 0; i < 5; i++) lists[i] = new List<int>(faceMat.Length / 2);
            for (int f = 0; f < faceMat.Length; f++)
            {
                int m = faceMat[f];
                int p = facePath[f];
                if (p >= 0 && m != Rock && faceAlong[f] <= reveal[p]) m = Dirt;
                var l = lists[m];
                l.Add(f * 3); l.Add(f * 3 + 1); l.Add(f * 3 + 2);
            }
            for (int i = 0; i < 5; i++) mesh.SetTriangles(lists[i], i, false);
        }
    }
}
