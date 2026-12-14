using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WizardTower
{
    /// <summary>
    /// Karta samouczka - ta sama na PC (ekran) i w VR (plotno w swiecie).
    /// </summary>
    public class TutorialCard
    {
        public RectTransform rt;
        public Text step, title, body, progress;
        public readonly List<Image> pips = new List<Image>();
        public bool on;
        float t;
        int shown = -1;
        readonly float width;

        TutorialCard(float w) { width = w; }

        public static TutorialCard Build(Transform parent, bool vr, Vector2 pos, Vector2 anchor, float w = 500f)
        {
            var c = new TutorialCard(w);
            c.rt = UiKit.Card(parent, "Tutorial", new Vector2(w, 200f), pos, anchor);
            var accent = UiKit.Img(c.rt, "Accent", UiKit.Rounded, Color.white, true, 6f);
            accent.rectTransform.anchorMin = new Vector2(0f, 0f);
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.sizeDelta = new Vector2(4f, -36f);
            accent.rectTransform.anchoredPosition = new Vector2(10f, 0f);
            accent.Gradient(UiKit.GoldLight, UiKit.GoldDark);
            c.step = UiKit.Txt(c.rt, "Step", "SAMOUCZEK", 15, new Color(1f, 0.8f, 0.45f, 0.8f), TextAnchor.UpperLeft).Display();
            c.step.rectTransform.Place(new Vector2(0f, 1f), new Vector2(30f, -18f), new Vector2(320f, 20f));
            for (int i = 0; i < Tutorial.Steps; i++)
            {
                var pip = UiKit.Img(c.rt, "Pip" + i, UiKit.Rounded, Color.white, true, 4f);
                pip.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-30f - (Tutorial.Steps - 1 - i) * 17f, -27f), new Vector2(8f, 8f));
                pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                c.pips.Add(pip);
            }
            c.title = UiKit.Txt(c.rt, "Title", "", 30, Color.white, TextAnchor.UpperLeft).Display()
                .Gradient(UiKit.GoldLight, UiKit.Gold).Shadowed(2f, 0.6f);
            c.title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(28f, -42f), new Vector2(w - 50f, 40f));
            c.body = UiKit.Txt(c.rt, "Body", "", 22, UiKit.Parchment, TextAnchor.UpperLeft);
            c.body.horizontalOverflow = HorizontalWrapMode.Wrap;
            c.body.verticalOverflow = VerticalWrapMode.Overflow;
            c.body.supportRichText = true;
            c.body.lineSpacing = 1.1f;
            c.body.rectTransform.Place(new Vector2(0f, 1f), new Vector2(30f, -88f), new Vector2(w - 60f, 90f));
            c.progress = UiKit.Txt(c.rt, "Progress", "", 30, UiKit.GoldLight, TextAnchor.MiddleRight).Display().Shadowed(2f, 0.6f);
            c.progress.rectTransform.Place(new Vector2(1f, 0f), new Vector2(-26f, 16f), new Vector2(160f, 40f), new Vector2(1f, 0f));
            UiKit.HintRow(c.rt, vr ? "B" : "TAB", vr, vr ? "pomiń samouczek" : "pomiń", Vector2.zero, new Vector2(30f, 30f), 28f, 16, new Color(1f, 1f, 1f, 0.55f));
            c.rt.Group().alpha = 0f;
            return c;
        }

        public void Set(int stepNo, string titleText, string bodyText, string progressText)
        {
            if (stepNo != shown)
            {
                shown = stepNo;
                t = 0f;
                for (int i = 0; i < pips.Count; i++)
                    pips[i].color = i < stepNo - 1 ? UiKit.Gold : i == stepNo - 1 ? UiKit.GoldLight : new Color(1f, 1f, 1f, 0.18f);
            }
            title.text = titleText.ToUpperInvariant();
            body.text = bodyText;
            progress.text = progressText;
            float bh = Mathf.Max(30f, body.preferredHeight);
            rt.sizeDelta = new Vector2(width, 88f + bh + 58f);
            on = true;
        }

        public void Hide()
        {
            on = false;
            shown = -1;
        }

        /// <summary>Zanikanie i wejscie karty. Zwraca postep animacji wejscia (0..1).</summary>
        public float Tick(float udt, bool visible)
        {
            t += udt;
            var g = rt.Group();
            g.alpha = Mathf.MoveTowards(g.alpha, on && visible ? 1f : 0f, udt * 5f);
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.45f));
            title.color = new Color(1f, 1f, 1f, e);
            if (progress.text != "")
                progress.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f));
            return e;
        }
    }

    /// <summary>
    /// Karta ulepszenia - ta sama na PC (klik / 1-2-3) i w VR (dotknij albo zestrzel).
    /// </summary>
    public class UpgradeCard
    {
        public const float Height = 530f;
        public RectTransform root, anim;
        public Image bg, frame, glow;
        public Color frameNormal, frameHover;

        public static UpgradeCard Build(Transform parent, UpgradeDef d, string key, Vector2 pos, float w)
        {
            var gm = GameManager.I;
            int have = gm ? gm.Up.Level(d.type) : 0, next = have + 1;
            var c = new UpgradeCard();
            c.root = UiKit.Rect("Card_" + d.type, parent);
            c.root.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(w, Height));
            c.anim = UiKit.Rect("Anim", c.root);
            c.anim.Stretch();
            c.anim.Group();

            c.glow = UiKit.Img(c.anim, "Glow", UiKit.Glow, new Color(d.color.r, d.color.g, d.color.b, 0f));
            c.glow.rectTransform.Stretch(-80f);
            c.bg = UiKit.Img(c.anim, "Bg", UiKit.Rounded, new Color(0.055f, 0.04f, 0.075f, 0.95f), true);
            c.bg.rectTransform.Stretch();
            c.bg.raycastTarget = true;
            UiKit.Img(c.anim, "Bg2", UiKit.Rounded, new Color(0.03f, 0.02f, 0.045f, 0.9f), true).rectTransform.Stretch(2f);
            var band = UiKit.Img(c.anim, "Band", UiKit.VGrad, new Color(d.color.r, d.color.g, d.color.b, 0.3f));
            band.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(w - 8f, 216f), new Vector2(0.5f, 0.5f));
            band.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            c.frameNormal = new Color(d.color.r, d.color.g, d.color.b, 0.5f);
            c.frameHover = Color.Lerp(d.color, Color.white, 0.3f);
            c.frame = UiKit.Img(c.anim, "Frame", UiKit.Frame, c.frameNormal, true);
            c.frame.rectTransform.Stretch();

            var icon = UiKit.Icon(c.anim, d.type, 128f, d.color);
            icon.Place(new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(128f, 128f), new Vector2(0.5f, 0.5f));

            var name = UiKit.Txt(c.anim, "Name", d.name, 30, Color.white, TextAnchor.MiddleCenter).Display();
            name.Gradient(Color.white, Color.Lerp(d.color, Color.white, 0.45f)).Shadowed(2f, 0.7f);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 18;
            name.resizeTextMaxSize = 30;
            name.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -222f), new Vector2(w - 30f, 44f), new Vector2(0.5f, 0.5f));

            // poziomy
            float pip = 13f, pgap = 9f;
            float px0 = -(d.max - 1) * (pip + pgap) * 0.5f;
            for (int k = 1; k <= d.max; k++)
            {
                var col = k <= have ? UiKit.Gold : k == next ? d.color : new Color(1f, 1f, 1f, 0.15f);
                var pp = UiKit.Img(c.anim, "Pip", UiKit.Rounded, col, true, 4f);
                pp.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(px0 + (k - 1) * (pip + pgap), -262f), new Vector2(pip, pip), new Vector2(0.5f, 0.5f));
                pp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            UiKit.Txt(c.anim, "Lvl", have == 0 ? "NOWE" : "POZIOM " + next, 18, Color.Lerp(d.color, Color.white, 0.3f), TextAnchor.MiddleCenter).Display()
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(w, 26f), new Vector2(0.5f, 0.5f));

            var desc = UiKit.Txt(c.anim, "Desc", d.desc(next), 24, UiKit.Parchment, TextAnchor.UpperCenter, true);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.lineSpacing = 1.12f;
            desc.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -318f), new Vector2(w - 40f, 140f), new Vector2(0.5f, 1f));

            if (!string.IsNullOrEmpty(key))
            {
                var kc = UiKit.KeyCap(c.anim, key, new Vector2(0f, 26f), new Vector2(0.5f, 0f), 42f, 22);
                kc.pivot = new Vector2(0.5f, 0f);
                kc.anchoredPosition = new Vector2(0f, 24f);
            }
            return c;
        }

        /// <summary>Podswietlenie (0..1) - w VR, gdy reka jest blisko karty.</summary>
        public void SetHover(float h)
        {
            frame.color = Color.Lerp(frameNormal, frameHover, h);
            var gc = glow.color;
            gc.a = 0.55f * h;
            glow.color = gc;
        }
    }

    /// <summary>Plotna UI zawieszone w swiecie (VR).</summary>
    public static class VrUi
    {
        /// <summary>Czcionki UiKit sa ustawiane przez ScreenUI - w VR ekran PC nie startuje, wiec bierzemy je stad.</summary>
        public static void EnsureKit()
        {
            if (UiKit.Font) return;
            var s = GameManager.I ? GameManager.I.screen : null;
            if (!s) s = Object.FindAnyObjectByType<ScreenUI>(FindObjectsInactive.Include);
            if (s) s.InitKit();
            if (!UiKit.Font)
            {
                UiKit.Font = UiKit.FontLight = UiKit.FontDisplay = UiKit.FontTitle = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
        }

        public static RectTransform Canvas(string name, Transform parent, Vector2 size, float metersPerPx)
        {
            EnsureKit();
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            var sc = go.AddComponent<CanvasScaler>();
            sc.dynamicPixelsPerUnit = 3f; // ostry tekst z bliska w goglach
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.localPosition = Vector3.zero;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * metersPerPx;
            return rt;
        }

        public static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 0.0001f ? Vector3.forward : v.normalized;
        }
    }

    /// <summary>VR: karta pauzy przed graczem, z przyciskami kontrolera.</summary>
    public static class VrPausePanel
    {
        static GameObject go;

        public static void Show()
        {
            Hide();
            var cam = Camera.main;
            if (!cam) return;
            go = new GameObject("VrPause");
            var f = VrUi.Flat(cam.transform.forward);
            go.transform.position = cam.transform.position + f * 1.1f;
            go.transform.rotation = Quaternion.LookRotation(f);
            var canvas = VrUi.Canvas("Canvas", go.transform, new Vector2(560f, 340f), 0.0011f);
            var card = UiKit.Card(canvas, "Pause", new Vector2(480f, 290f), Vector2.zero, new Vector2(0.5f, 0.5f));
            UiKit.Txt(card, "Title", "PAUZA", 64, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.GoldDark).Shadowed(3f, 0.6f)
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(460f, 80f), new Vector2(0.5f, 1f));
            var line = UiKit.Img(card, "Line", UiKit.HGrad, new Color(1f, 0.8f, 0.45f, 0.5f));
            line.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(360f, 2f), new Vector2(0.5f, 0.5f));
            UiKit.HintRow(card, "MENU", true, "Wróć do gry", new Vector2(0f, 1f), new Vector2(96f, -160f), 44f, 26);
            UiKit.HintRow(card, "B", true, "Menu główne", new Vector2(0f, 1f), new Vector2(96f, -226f), 44f, 26);
        }

        public static void Hide()
        {
            if (go) Object.Destroy(go);
            go = null;
        }
    }

    /// <summary>
    /// VR: karta samouczka jak na PC, unosi sie przed graczem lekko po lewej
    /// i podaza za wzrokiem, gdy gracz sie odwroci.
    /// </summary>
    public class VrTutorialPanel : MonoBehaviour
    {
        const float Px = 0.0011f, Dist = 1.25f, Yaw = 22f;
        static VrTutorialPanel inst;
        TutorialCard card;
        Vector3 dir, targetDir;
        bool placed;

        public static void Show(int step, int total, string title, string body, string progress)
        {
            if (!inst)
            {
                var go = new GameObject("VrTutorial");
                inst = go.AddComponent<VrTutorialPanel>();
                var canvas = VrUi.Canvas("Canvas", go.transform, new Vector2(560f, 420f), Px);
                inst.card = TutorialCard.Build(canvas, true, Vector2.zero, new Vector2(0.5f, 0.5f), 520f);
            }
            if (!inst.card.on) inst.placed = false;
            inst.card.Set(step, title, body, progress);
        }

        public static void Hide()
        {
            if (inst) inst.card.Hide();
        }

        void OnDestroy()
        {
            if (inst == this) inst = null;
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            card.Tick(dt, !VrControls.Paused);
            var cam = Camera.main;
            if (!cam) return;
            Vector3 want = Quaternion.Euler(0f, Yaw, 0f) * VrUi.Flat(cam.transform.forward);
            if (!placed)
            {
                dir = targetDir = want;
                placed = true;
            }
            else if (Vector3.Angle(targetDir, want) > 40f) targetDir = want;
            dir = Vector3.Slerp(dir, targetDir, dt * 3f);
            transform.position = cam.transform.position + dir * Dist + Vector3.down * 0.05f;
            transform.rotation = Quaternion.LookRotation(dir);
        }
    }
}
