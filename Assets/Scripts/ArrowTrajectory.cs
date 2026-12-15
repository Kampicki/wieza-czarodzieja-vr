using UnityEngine;
using UnityEngine.Rendering;

namespace WizardTower
{
    /// <summary>
    /// Tor lotu strzaly zamiast celownika (VR i PC): przy naciaganiu luku widac linie od grotu do miejsca,
    /// w ktore strzala trafi. Liczona tym samym modelem lotu co strzala (<see cref="Arrow.Predict"/>), wiec uwzglednia
    /// naciag, postac i ulepszenia. Im mocniejszy naciag, tym linia wyrazniejsza; pelny = kolor postaci.
    /// Tworzona w locie przez luk, nie trzeba nic ustawiac w scenie.
    /// </summary>
    [DefaultExecutionOrder(100)]   // po kamerze i luku (ich LateUpdate), zeby linia nie zostawala klatke w tyle
    public class ArrowTrajectory : MonoBehaviour
    {
        const float NearWidth = 0.018f, WidthPerMeter = 0.017f;   // szerokosc rosnie z odlegloscia, zeby koniec bylo widac
        const float FadeIn = 0.7f;                                // przy samym luku przezroczysta, zeby go nie zaslaniac

        Bow bow;
        LineRenderer line;
        Material mat;
        float show;
        readonly Vector3[] path = new Vector3[240];
        readonly Gradient grad = new Gradient();
        readonly GradientColorKey[] colorKeys = new GradientColorKey[2];
        readonly GradientAlphaKey[] alphaKeys = new GradientAlphaKey[3];

        /// <summary>Czy tor jest teraz widoczny i gdzie sie konczy (testy).</summary>
        public bool Visible => line && line.enabled;
        public Vector3 End { get; private set; }

        public static void Create(Bow bow)
        {
            var go = new GameObject("Trajectory");
            go.transform.SetParent(bow.transform, false);
            go.AddComponent<ArrowTrajectory>().bow = bow;
        }

        void Awake()
        {
            line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;
            line.textureMode = LineTextureMode.Stretch;
            line.numCornerVertices = 2;
            line.numCapVertices = 4;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.enabled = false;
        }

        void OnDisable()
        {
            line.enabled = false;
            show = 0f;
        }

        void OnDestroy()
        {
            if (!mat) return;
            Destroy(mat.mainTexture);
            Destroy(mat);
        }

        bool EnsureMaterial()
        {
            if (mat) return true;
            var gm = GameManager.I;
            if (!gm || !gm.fxMaterial) return false;
            // zwykla przezroczystosc zamiast dodawania swiatla: na jasnym niebie linia dalej jest widoczna
            mat = new Material(gm.fxMaterial) { name = "Trajectory", mainTexture = LineTexture() };
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            line.sharedMaterial = mat;
            return true;
        }

        /// <summary>Przekroj linii (v = w poprzek): jasny srodek i miekka ciemna obwodka - czytelna na trawie i na niebie.</summary>
        static Texture2D LineTexture()
        {
            const int H = 32;
            var t = new Texture2D(4, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "TrajectoryLine" };
            for (int y = 0; y < H; y++)
            {
                float v = Mathf.Abs((y + 0.5f) / H - 0.5f) * 2f;   // 0 = srodek, 1 = brzeg
                float core = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 0.68f, v));
                float edge = 0.45f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.68f, 1f, v)));
                var c = new Color(core, core, core, Mathf.Lerp(edge, 1f, core));
                for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
            }
            t.Apply();
            return t;
        }

        void LateUpdate()
        {
            // timeScale 0 = pauza albo sklep
            if (Time.timeScale == 0f || !bow.TryGetShot(out var from, out var v) || !EnsureMaterial())
            {
                line.enabled = false;
                show = 0f;
                return;
            }
            int n = bow.arrowPrefab.Predict(from, v, path);
            End = path[n - 1];
            line.enabled = true;
            line.positionCount = n;
            line.SetPositions(path);

            float len = 0f;
            for (int i = 1; i < n; i++) len += Vector3.Distance(path[i - 1], path[i]);
            line.startWidth = NearWidth;
            line.endWidth = NearWidth + len * WidthPerMeter;

            show = Mathf.MoveTowards(show, 1f, Time.deltaTime / 0.15f);
            Color c = Color.Lerp(Color.white, Heroes.Current.trail, bow.Draw);
            float a = show * Mathf.Lerp(0.5f, 1f, bow.Draw);
            colorKeys[0] = new GradientColorKey(c, 0f);
            colorKeys[1] = new GradientColorKey(c, 1f);
            alphaKeys[0] = new GradientAlphaKey(0f, 0f);
            alphaKeys[1] = new GradientAlphaKey(a, Mathf.Clamp(FadeIn / Mathf.Max(len, 0.01f), 0.01f, 0.5f));
            alphaKeys[2] = new GradientAlphaKey(a, 1f);
            grad.SetKeys(colorKeys, alphaKeys);
            line.colorGradient = grad;
        }
    }
}
