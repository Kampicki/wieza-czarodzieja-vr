using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Pokazuje w swiecie, skad nadchodza gobliny (dziala tez w goglach VR):
    /// - na koncu kazdej sciezki czerwony slup swiatla (oboz goblinow),
    /// - po ziemi strzalki prowadzace do wiezy; na aktywnych sciezkach "plyna" w strone wiezy.
    /// Tworzone w locie, wiec nie potrzeba nic ustawiac w scenie.
    /// </summary>
    public class PathMarkers : MonoBehaviour
    {
        public static PathMarkers I;

        class PathVis
        {
            public float angle;
            public LineRenderer beam, beamCore;
            public Light light;
            public readonly List<LineRenderer> chevrons = new List<LineRenderer>();
            public readonly List<float> chevronDist = new List<float>();
            public float active, flash;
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
            Vector3 c = sp.towerCenter ? sp.towerCenter.position : Vector3.zero;

            foreach (float a in sp.pathAngles)
            {
                var pv = new PathVis { angle = a };
                Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, dir);
                Vector3 camp = c + dir * (sp.spawnRadius - 7f);   // przed wylotem jaskini
                camp.y = gm.GroundHeight(camp);

                var root = new GameObject("Path_" + Mathf.RoundToInt(a)).transform;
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

                // strzalki "V" na ziemi, grot w strone wiezy
                for (float r = sp.spawnRadius - 8.5f; r > sp.stopRadius + 3f; r -= 3.4f)
                {
                    Vector3 tip = c + dir * (r - 0.9f);
                    Vector3 l = c + dir * r + side * 0.95f, rr = c + dir * r - side * 0.95f;
                    var ch = Line(root, "Chevron", 3, 0.42f, LineAlignment.TransformZ);
                    ch.transform.rotation = Quaternion.LookRotation(Vector3.up, dir);
                    ch.SetPosition(0, Ground(gm, l));
                    ch.SetPosition(1, Ground(gm, tip));
                    ch.SetPosition(2, Ground(gm, rr));
                    pv.chevrons.Add(ch);
                    pv.chevronDist.Add(r);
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

        /// <summary>Ktore sciezki sa aktywne w tej fali (indeksy jak w WaveSpawner.pathAngles).</summary>
        public void SetActive(List<int> active)
        {
            for (int i = 0; i < paths.Count; i++)
            {
                bool on = active != null && active.Contains(i);
                paths[i].active = on ? 1f : 0f;
                if (on) paths[i].flash = 1f;
            }
        }

        /// <summary>Samouczek: na chwile pokaz wszystkie sciezki.</summary>
        public void ShowAll(float seconds)
        {
            showAll = seconds;
            foreach (var p in paths) p.flash = 1f;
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
                float act = playing ? Mathf.Max(p.active, showAll > 0f ? 1f : 0f) : 0f;
                if (gm.ChoosingUpgrade) act *= 0.3f;
                p.flash = Mathf.MoveTowards(p.flash, 0f, Time.deltaTime * 0.35f);
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f + p.angle);
                float baseA = playing ? 0.1f : 0.05f;
                float beamA = baseA + act * (0.32f + 0.12f * pulse) + p.flash * 0.45f;
                SetCol(p.beam, Red, beamA, 0f);
                SetCol(p.beamCore, new Color(1f, 0.55f, 0.35f), beamA * 1.3f, 0f);
                p.light.intensity = (0.4f + act * (2.5f + pulse) + p.flash * 4f) * (playing ? 1f : 0.3f);

                // strzalki: fala swiatla biegnaca w strone wiezy
                for (int i = 0; i < p.chevrons.Count; i++)
                {
                    float d = p.chevronDist[i];
                    float wave = Mathf.Repeat(d * 0.09f + t * 0.9f, 1f);
                    float glow = Mathf.Pow(wave, 6f);
                    float a = (playing ? 0.07f : 0.03f) + act * (0.18f + 0.62f * glow) + p.flash * 0.4f;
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
