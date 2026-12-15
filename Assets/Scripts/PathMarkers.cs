using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Pokazuje w swiecie, skad nadchodza gobliny (dziala tez w goglach VR):
    /// - przed wylotem kazdej otwartej jaskini czerwony slup swiatla,
    /// - po ziemi strzalki wzdluz kretej sciezki do wiezy; na aktywnych sciezkach "plyna" w strone wiezy.
    /// Sciezki zamknietych jaskin sa niewidoczne. Tworzone w locie, wiec nie trzeba nic ustawiac w scenie.
    /// </summary>
    public class PathMarkers : MonoBehaviour
    {
        public static PathMarkers I;

        class PathVis
        {
            public int index;
            public LineRenderer beam, beamCore;
            public Light light;
            public readonly List<LineRenderer> chevrons = new List<LineRenderer>();
            public readonly List<float> chevronDist = new List<float>();
            public float active, flash, open;
        }

        readonly List<PathVis> paths = new List<PathVis>();
        Material mat;
        float showAll;
        static readonly Color Red = new Color(1f, 0.16f, 0.08f);

        public void Build(WaveSpawner sp, Material additive)
        {
            I = this;
            var gm = GameManager.I;
            mat = new Material(additive) { name = "PathMarkers" };
            mat.mainTexture = StripTexture();
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mat.mainTexture);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);

            for (int i = 0; i < GoblinPaths.Count; i++)
            {
                var pv = new PathVis { index = i };
                float len = GoblinPaths.Length(i);
                Vector3 camp = GoblinPaths.PointAt(i, 10f);   // przed wylotem jaskini
                camp.y = gm.GroundHeight(camp);

                var root = new GameObject("Path_" + i).transform;
                root.SetParent(transform, false);

                pv.beam = Line(root, "Beam", 2, 2.6f, LineAlignment.View);
                pv.beam.SetPosition(0, camp);
                pv.beam.SetPosition(1, camp + Vector3.up * 34f);
                pv.beamCore = Line(root, "Core", 2, 0.7f, LineAlignment.View);
                pv.beamCore.SetPosition(0, camp);
                pv.beamCore.SetPosition(1, camp + Vector3.up * 26f);

                var lgo = new GameObject("CampLight");
                lgo.transform.SetParent(root, false);
                lgo.transform.position = camp + Vector3.up * 2f;
                pv.light = lgo.AddComponent<Light>();
                pv.light.type = LightType.Point;
                pv.light.color = Red;
                pv.light.range = 14f;
                pv.light.intensity = 0f;
                pv.light.shadows = LightShadows.None;

                // strzalki "V" na ziemi wzdluz sciezki, grot w strone wiezy
                for (float a = 12f; a < len - 8f; a += 3.4f)
                {
                    Vector3 c = GoblinPaths.PointAt(i, a), dir = GoblinPaths.DirAt(i, a);
                    Vector3 side = Vector3.Cross(Vector3.up, dir);
                    var ch = Line(root, "Chevron", 3, 0.42f, LineAlignment.TransformZ);
                    ch.transform.rotation = Quaternion.LookRotation(Vector3.up, dir);
                    ch.SetPosition(0, Ground(gm, c - dir * 0.45f + side * 0.95f));
                    ch.SetPosition(1, Ground(gm, c + dir * 0.45f));
                    ch.SetPosition(2, Ground(gm, c - dir * 0.45f - side * 0.95f));
                    pv.chevrons.Add(ch);
                    pv.chevronDist.Add(len - a);
                }
                paths.Add(pv);
            }
        }

        static Vector3 Ground(GameManager gm, Vector3 p)
        {
            p.y = gm.GroundHeight(p) + 0.18f;
            return p;
        }

        LineRenderer Line(Transform parent, string name, int count, float width, LineAlignment align)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.positionCount = count;
            lr.useWorldSpace = true;
            lr.widthMultiplier = width;
            lr.alignment = align;
            lr.numCornerVertices = 2;
            lr.numCapVertices = 2;
            lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        /// <summary>Tekstura paska: pelny srodek, miekkie brzegi (v = w poprzek linii).</summary>
        static Texture2D StripTexture()
        {
            var t = new Texture2D(4, 32, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Strip" };
            for (int y = 0; y < 32; y++)
            {
                float v = Mathf.Abs((y + 0.5f) / 32f - 0.5f) * 2f;
                float a = Mathf.Clamp01(1f - v);
                a = a * a * (3f - 2f * a);
                for (int x = 0; x < 4; x++) t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
            t.Apply();
            return t;
        }

        /// <summary>Ktore sciezki sa aktywne w tej fali (indeksy jak w GoblinPaths).</summary>
        public void SetActive(List<int> active)
        {
            for (int i = 0; i < paths.Count; i++)
            {
                bool on = active != null && active.Contains(i);
                paths[i].active = on ? 1f : 0f;
                if (on) paths[i].flash = 1f;
            }
        }

        /// <summary>Samouczek: na chwile pokaz wszystkie (otwarte) sciezki.</summary>
        public void ShowAll(float seconds)
        {
            showAll = seconds;
            foreach (var p in paths) if (!Caves.I || Caves.I.IsOpen(p.index)) p.flash = 1f;
        }

        /// <summary>Rozblysk jednej sciezki (np. nowa jaskinia).</summary>
        public void Flash(int i)
        {
            if (i >= 0 && i < paths.Count) paths[i].flash = 1.5f;
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || paths.Count == 0) return;
            bool playing = gm.State == GameState.Playing;
            float t = Time.time;
            showAll = Mathf.Max(0f, showAll - Time.deltaTime);

            foreach (var p in paths)
            {
                bool isOpen = !Caves.I || Caves.I.IsOpen(p.index);
                // sciezka nowej jaskini pojawia sie razem z udeptana ziemia
                float reveal = IslandTerrain.I ? IslandTerrain.I.Reveal(p.index) : 1f;
                p.open = Mathf.MoveTowards(p.open, isOpen ? 1f : 0f, Time.deltaTime * 0.8f);
                float vis = p.open;
                bool on = vis > 0.001f;
                p.beam.enabled = p.beamCore.enabled = p.light.enabled = on;
                foreach (var ch in p.chevrons) ch.enabled = on;
                float act = playing ? Mathf.Max(p.active, showAll > 0f ? 1f : 0f) : 0f;
                if (gm.InShop) act *= 0.3f;
                p.flash = Mathf.MoveTowards(p.flash, 0f, Time.deltaTime * 0.35f);
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f + p.index * 0.9f);
                float baseA = playing ? 0.1f : 0.05f;
                float beamA = (baseA + act * (0.32f + 0.12f * pulse) + p.flash * 0.45f) * vis;
                SetCol(p.beam, Red, beamA, 0f);
                SetCol(p.beamCore, new Color(1f, 0.55f, 0.35f), beamA * 1.3f, 0f);
                p.light.intensity = (0.4f + act * (2.5f + pulse) + p.flash * 4f) * vis * (playing ? 1f : 0.3f);

                // strzalki: fala swiatla biegnaca w strone wiezy
                float len = GoblinPaths.Length(p.index);
                for (int i = 0; i < p.chevrons.Count; i++)
                {
                    float d = p.chevronDist[i];
                    float shown = (len - d) / len <= reveal ? 1f : 0f;
                    float wave = Mathf.Repeat(d * 0.09f + t * 0.9f, 1f);
                    float glow = Mathf.Pow(wave, 6f);
                    float a = ((playing ? 0.07f : 0.03f) + act * (0.18f + 0.62f * glow) + p.flash * 0.4f) * vis * shown;
                    SetCol(p.chevrons[i], Red, a, a);
                }
            }
        }

        static void SetCol(LineRenderer lr, Color c, float a0, float a1)
        {
            lr.startColor = new Color(c.r, c.g, c.b, Mathf.Clamp01(a0));
            lr.endColor = new Color(c.r, c.g, c.b, Mathf.Clamp01(a1));
        }
    }
}
