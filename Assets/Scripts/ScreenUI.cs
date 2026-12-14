using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace WizardTower
{
    /// <summary>
    /// Interfejs trybu PC: menu glowne, pauza, ustawienia, instrukcja, ekran porazki i HUD.
    /// Wszystko budowane w kodzie przy starcie (UiKit).
    /// </summary>
    public class ScreenUI : MonoBehaviour
    {
        public Font font;
        public Font fontLight;
        public Font fontDisplay;
        public Font fontTitle;
        public PcPlayer player;
        public Volume volume;
        public ScriptableRendererFeature ssao;

        enum Panel { None, Main, HowTo, Settings, Pause, GameOver, Upgrade }

        Panel current = Panel.None, back = Panel.Main;
        bool built;
        readonly Dictionary<Panel, CanvasGroup> panels = new Dictionary<Panel, CanvasGroup>();

        RectTransform root;
        CanvasGroup hudGroup, hintGroup;
        Image fader, damageVig, lowHpVig;
        float fadeTarget, fade = 1f, damage;

        // HUD
        Text waveVal, goblinVal, scoreVal, hpVal, manaVal, toastText, comboText, comboSub, headText;
        RectTransform hpFill, hpGhost, manaFill, manaGhost, scoreRt, comboRt;

        Image hpFillImg, chargeRing, hitMarkerGroupImg;
        RectTransform hitMarker;
        float hpGhostV = 1f, manaGhostV = 1f, scorePop, hitT, headT, comboT, toastT, hintT;
        int lastScore;
        RectTransform markerRoot;
        CanvasGroup centerGroup;
        readonly List<Marker> markers = new List<Marker>();

        class Marker
        {
            public RectTransform root;
            public Image tri, barBg, bar;
        }

        // strzalki przy krawedzi ekranu (wrogowie poza kadrem)
        readonly List<Image> edgeArrows = new List<Image>();

        // samouczek
        RectTransform tutRt;
        Text tutTitle, tutBody, tutProgress, tutStep;
        readonly List<Image> tutPips = new List<Image>();
        float tutT;
        int tutShown = -1;
        bool tutOn;
        Button tutBtn;
        RectTransform howBackRt;

        // boss i ulepszenia w HUD
        RectTransform bossRt, bossFill, bossGhost, ownedRt;
        CanvasGroup bossGroup;
        float bossGhostV = 1f;
        int ownedVersion = -1;

        // wybor ulepszenia
        RectTransform upCards;
        Text upSub;
        float upT;
        readonly List<UpgradeType> upTypes = new List<UpgradeType>();
        readonly List<RectTransform> upAnims = new List<RectTransform>();

        // rozdzielczosc
        readonly List<Vector2Int> resList = new List<Vector2Int>();
        int resIdx;
        Text resLabel;

        // komunikaty
        Text msgBig, msgSub;
        RectTransform msgRt;
        float msgT, msgDur;

        // menu
        RectTransform titleRt, menuCol;
        const float TitleX = 110f;
        float menuT;

        // game over
        Text goTitle, goRecord, goStats;
        Coroutine goRoutine;

        DepthOfField dof;
        bool fullscreen = true, highQuality = true;

        public void Activate()
        {
            if (built) return;
            UiKit.Font = font ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            UiKit.FontLight = UiKit.Font;
            UiKit.FontDisplay = fontDisplay ? fontDisplay : UiKit.Font;
            UiKit.FontTitle = fontTitle ? fontTitle : UiKit.FontDisplay;
            if (volume)
            {
                var prof = volume.profile; // kopia w pamieci, asset zostaje nietkniety
                prof.TryGet(out dof);
            }
            EnsureEventSystem();
            BuildCanvas();
            BuildHud();
            BuildMain();
            BuildHowTo();
            BuildSettings();
            BuildPause();
            BuildGameOver();
            BuildUpgrade();
            fader.transform.SetAsLastSibling();
            built = true;
            LoadSettings();
            fade = 1f;
            fadeTarget = 0f;
            Show(GameManager.I && GameManager.I.State == GameState.Playing ? Panel.None : Panel.Main);
            hudGroup.alpha = 0f;
        }

        // ================================================================== budowa

        void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>()) return;
            var es = new GameObject("EventSystem", typeof(EventSystem));
            var mod = es.AddComponent<InputSystemUIInputModule>();
            mod.AssignDefaultActions();
        }

        void BuildCanvas()
        {
            var go = new GameObject("ScreenCanvas", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            root = (RectTransform)go.transform;

            damageVig = UiKit.Img(root, "DamageVignette", UiKit.Vignette, new Color(0.85f, 0.05f, 0.02f, 0f));
            damageVig.rectTransform.Stretch(-40f);
            lowHpVig = UiKit.Img(root, "LowHpVignette", UiKit.Vignette, new Color(0.6f, 0f, 0f, 0f));
            lowHpVig.rectTransform.Stretch(-40f);

            fader = UiKit.Img(root, "Fader", null, Color.black);
            fader.rectTransform.Stretch(-10f);
        }

        RectTransform PanelRoot(Panel p, string name)
        {
            var rt = UiKit.Rect(name, root);
            rt.Stretch();
            var g = rt.Group();
            g.alpha = 0f;
            g.interactable = false;
            g.blocksRaycasts = false;
            panels[p] = g;
            return rt;
        }

        RectTransform Dim(RectTransform parent, Color c)
        {
            var d = UiKit.Img(parent, "Dim", null, c);
            d.rectTransform.Stretch(-10f);
            d.raycastTarget = true;
            return d.rectTransform;
        }

        void BuildHud()
        {
            var hud = UiKit.Rect("HUD", root);
            hud.Stretch();
            hudGroup = hud.Group();
            hudGroup.blocksRaycasts = false;
            hudGroup.interactable = false;

            // gorny pasek: cien od gory
            var topShade = UiKit.Img(hud, "TopShade", UiKit.VGrad, new Color(0f, 0f, 0f, 0.45f));
            topShade.rectTransform.anchorMin = new Vector2(0f, 1f);
            topShade.rectTransform.anchorMax = new Vector2(1f, 1f);
            topShade.rectTransform.pivot = new Vector2(0.5f, 1f);
            topShade.rectTransform.sizeDelta = new Vector2(0f, 170f);
            topShade.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            var botShade = UiKit.Img(hud, "BottomShade", UiKit.VGrad, new Color(0f, 0f, 0f, 0.5f));
            botShade.rectTransform.anchorMin = Vector2.zero;
            botShade.rectTransform.anchorMax = new Vector2(1f, 0f);
            botShade.rectTransform.pivot = new Vector2(0.5f, 0f);
            botShade.rectTransform.sizeDelta = new Vector2(0f, 230f);

            // --- fala (lewy gorny rog)
            var wave = UiKit.Card(hud, "WavePanel", new Vector2(330f, 108f), new Vector2(36f, -32f), new Vector2(0f, 1f));
            UiKit.Txt(wave, "L", "FALA", 20, UiKit.Gold, TextAnchor.UpperLeft).Display().rectTransform.Place(new Vector2(0f, 1f), new Vector2(24f, -14f), new Vector2(120f, 26f));
            waveVal = UiKit.Txt(wave, "V", "1", 56, Color.white, TextAnchor.UpperLeft).Shadowed();
            waveVal.rectTransform.Place(new Vector2(0f, 1f), new Vector2(22f, -36f), new Vector2(120f, 64f));
            var sep = UiKit.Img(wave, "Sep", null, new Color(1f, 0.8f, 0.45f, 0.3f));
            sep.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(140f, 0f), new Vector2(2f, 64f));
            UiKit.Txt(wave, "GL", "GOBLINY", 20, new Color(0.65f, 0.9f, 0.45f), TextAnchor.UpperLeft).Display().rectTransform.Place(new Vector2(0f, 1f), new Vector2(162f, -14f), new Vector2(150f, 26f));
            goblinVal = UiKit.Txt(wave, "GV", "0", 44, Color.white, TextAnchor.UpperLeft).Shadowed();
            goblinVal.rectTransform.Place(new Vector2(0f, 1f), new Vector2(160f, -42f), new Vector2(150f, 54f));

            // --- wynik (prawy gorny rog)
            var score = UiKit.Card(hud, "ScorePanel", new Vector2(330f, 108f), new Vector2(-36f, -32f), new Vector2(1f, 1f));
            UiKit.Txt(score, "L", "WYNIK", 20, UiKit.Gold, TextAnchor.UpperRight).Display().rectTransform.Place(new Vector2(1f, 1f), new Vector2(-24f, -14f), new Vector2(200f, 26f));
            scoreVal = UiKit.Txt(score, "V", "0", 50, Color.white, TextAnchor.MiddleRight).Gradient(UiKit.GoldLight, UiKit.Gold).Shadowed();
            scoreRt = scoreVal.rectTransform;
            scoreRt.Place(new Vector2(1f, 1f), new Vector2(-24f, -64f), new Vector2(280f, 58f), new Vector2(1f, 0.5f));


            // --- pasek bossa (gora, srodek)
            bossRt = UiKit.Rect("BossBar", hud);
            bossRt.Place(new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(780f, 74f), new Vector2(0.5f, 1f));
            bossGroup = bossRt.Group();
            bossGroup.alpha = 0f;
            UiKit.Txt(bossRt, "Name", "WÓDZ OGRÓW", 28, new Color(1f, 0.78f, 0.62f), TextAnchor.UpperCenter).Display()
                .Outlined(new Color(0.15f, 0.02f, 0f, 0.8f), 1.5f).Shadowed()
                .rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(780f, 36f));
            var btrack = UiKit.Img(bossRt, "Track", UiKit.Rounded, new Color(0f, 0f, 0f, 0.7f), true, 1.6f);
            btrack.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(760f, 24f), new Vector2(0.5f, 0f));
            bossGhost = MakeFill(btrack.rectTransform, "Ghost", new Color(1f, 0.9f, 0.7f, 0.5f), out _);
            bossFill = MakeFill(btrack.rectTransform, "Fill", Color.white, out var bfImg);
            bfImg.Gradient(new Color(1f, 0.38f, 0.25f), new Color(0.65f, 0.04f, 0.04f));
            UiKit.Img(btrack.transform, "Frame", UiKit.Frame, new Color(1f, 0.6f, 0.4f, 0.6f), true, 1.6f).rectTransform.Stretch(-1f);

            // --- zdobyte ulepszenia (pod karta fali)
            ownedRt = UiKit.Rect("Owned", hud);
            ownedRt.Place(new Vector2(0f, 1f), new Vector2(40f, -158f), new Vector2(700f, 54f), new Vector2(0f, 1f));

            BuildTutorialCard(hud);

            // --- znaczniki wrogow
            markerRoot = UiKit.Rect("Markers", hud);
            markerRoot.Stretch();
            markerRoot.SetAsFirstSibling();

            // elementy srodka ekranu - chowane w pauzie
            var center = UiKit.Rect("Center", hud);
            center.Stretch();
            centerGroup = center.Group();

            // --- celownik
            var cross = UiKit.Rect("Crosshair", center);
            cross.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(80f, 80f));
            chargeRing = UiKit.Img(cross, "Charge", UiKit.Ring, new Color(1f, 0.6f, 0.2f, 0f));
            chargeRing.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f));
            chargeRing.type = Image.Type.Filled;
            chargeRing.fillMethod = Image.FillMethod.Radial360;
            chargeRing.fillOrigin = (int)Image.Origin360.Top;
            chargeRing.fillClockwise = true;
            var dot = UiKit.Img(cross, "Dot", UiKit.Circle, new Color(1f, 1f, 1f, 0.9f));
            dot.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(6f, 6f));
            dot.Shadowed(1f, 0.6f);
            for (int i = 0; i < 4; i++)
            {
                var tick = UiKit.Img(cross, "Tick", null, new Color(1f, 1f, 1f, 0.75f));
                var d = Quaternion.Euler(0f, 0f, i * 90f) * Vector3.up;
                tick.rectTransform.Place(new Vector2(0.5f, 0.5f), (Vector2)(d * 14f), i % 2 == 0 ? new Vector2(2f, 9f) : new Vector2(9f, 2f));
                tick.Shadowed(1f, 0.5f);
            }
            hitMarker = UiKit.Rect("HitMarker", cross);
            hitMarker.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(40f, 40f));
            hitMarker.localRotation = Quaternion.Euler(0f, 0f, 45f);
            for (int i = 0; i < 4; i++)
            {
                var d = Quaternion.Euler(0f, 0f, i * 90f) * Vector3.up;
                var hm = UiKit.Img(hitMarker, "H", null, Color.white);
                hm.rectTransform.Place(new Vector2(0.5f, 0.5f), (Vector2)(d * 16f), i % 2 == 0 ? new Vector2(3f, 12f) : new Vector2(12f, 3f));
            }
            hitMarker.Group().alpha = 0f;
            headText = UiKit.Txt(cross, "Head", "W GŁOWĘ", 21, new Color(1f, 0.55f, 0.45f), TextAnchor.MiddleCenter).Display().Shadowed(1.5f, 0.7f);
            headText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 46f), new Vector2(300f, 30f));
            headText.rectTransform.Group().alpha = 0f;

            // combo pod celownikiem
            comboRt = UiKit.Rect("Combo", center);
            comboRt.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(600f, 100f));
            comboText = UiKit.Txt(comboRt, "C", "", 40, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.Gold).Shadowed(2f, 0.6f);
            comboText.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(600f, 70f));
            comboSub = UiKit.Txt(comboRt, "S", "", 22, UiKit.Parchment, TextAnchor.MiddleCenter).Shadowed();
            comboSub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -32f), new Vector2(600f, 34f));
            comboRt.Group().alpha = 0f;

            // duzy komunikat
            msgRt = UiKit.Rect("Message", center);
            msgRt.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1400f, 160f));
            msgBig = UiKit.Txt(msgRt, "Big", "", 62, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.GoldDark).Outlined(new Color(0.18f, 0.08f, 0.02f, 0.85f), 2.5f).Shadowed(4f, 0.5f);
            msgBig.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 24f), new Vector2(1400f, 100f));
            msgSub = UiKit.Txt(msgRt, "Sub", "", 27, UiKit.Parchment, TextAnchor.MiddleCenter, true).Shadowed(2f, 0.7f);
            msgSub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -34f), new Vector2(1400f, 40f));
            msgRt.Group().alpha = 0f;

            // toast (krotkie info)
            toastText = UiKit.Txt(center, "Toast", "", 26, new Color(0.75f, 0.88f, 1f), TextAnchor.MiddleCenter).Shadowed(2f, 0.8f);
            toastText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 230f), new Vector2(1200f, 40f));
            toastText.color = new Color(1f, 1f, 1f, 0f);

            // podpowiedz sterowania
            var hint = UiKit.Rect("Hint", center);
            hint.Place(new Vector2(0.5f, 0f), new Vector2(0f, 214f), new Vector2(900f, 60f));
            hintGroup = hint.Group();
            float x = 0f;
            void H(string key, string what)
            {
                var k = UiKit.KeyCap(hint, key, new Vector2(x, 0f), new Vector2(0.5f, 0.5f));
                k.pivot = new Vector2(0f, 0.5f);
                k.anchoredPosition = new Vector2(x, 0f);
                x += k.sizeDelta.x + 10f;
                if (string.IsNullOrEmpty(what)) return;
                var t = UiKit.Txt(hint, "T", what, 21, UiKit.Parchment, TextAnchor.MiddleLeft, true).Shadowed(2f, 0.7f);
                t.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(200f, 30f), new Vector2(0f, 0.5f));
                x += t.preferredWidth + 30f;
            }
            H("LPM", "naciągnij i strzelaj");
            H("WASD", "ruch");
            H("ESC", "pauza");
            float shift = -(x - 30f) * 0.5f;   // wysrodkuj caly rzad
            foreach (RectTransform c in hint) c.anchoredPosition += new Vector2(shift, 0f);
            hintGroup.alpha = 0f;
        }

        void BuildTutorialCard(RectTransform hud)
        {
            tutRt = UiKit.Card(hud, "Tutorial", new Vector2(500f, 200f), new Vector2(36f, 30f), new Vector2(0f, 0.5f));
            var accent = UiKit.Img(tutRt, "Accent", UiKit.Rounded, Color.white, true, 6f);
            accent.rectTransform.anchorMin = new Vector2(0f, 0f);
            accent.rectTransform.anchorMax = new Vector2(0f, 1f);
            accent.rectTransform.pivot = new Vector2(0f, 0.5f);
            accent.rectTransform.sizeDelta = new Vector2(4f, -36f);
            accent.rectTransform.anchoredPosition = new Vector2(10f, 0f);
            accent.Gradient(UiKit.GoldLight, UiKit.GoldDark);
            tutStep = UiKit.Txt(tutRt, "Step", "SAMOUCZEK", 15, new Color(1f, 0.8f, 0.45f, 0.8f), TextAnchor.UpperLeft).Display();
            tutStep.rectTransform.Place(new Vector2(0f, 1f), new Vector2(30f, -18f), new Vector2(320f, 20f));
            for (int i = 0; i < Tutorial.Steps; i++)
            {
                var pip = UiKit.Img(tutRt, "Pip" + i, UiKit.Rounded, Color.white, true, 4f);
                pip.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-30f - (Tutorial.Steps - 1 - i) * 17f, -27f), new Vector2(8f, 8f));
                pip.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                tutPips.Add(pip);
            }
            tutTitle = UiKit.Txt(tutRt, "Title", "", 30, Color.white, TextAnchor.UpperLeft).Display()
                .Gradient(UiKit.GoldLight, UiKit.Gold).Shadowed(2f, 0.6f);
            tutTitle.rectTransform.Place(new Vector2(0f, 1f), new Vector2(28f, -42f), new Vector2(450f, 40f));
            tutBody = UiKit.Txt(tutRt, "Body", "", 22, UiKit.Parchment, TextAnchor.UpperLeft);
            tutBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            tutBody.verticalOverflow = VerticalWrapMode.Overflow;
            tutBody.supportRichText = true;
            tutBody.lineSpacing = 1.1f;
            tutBody.rectTransform.Place(new Vector2(0f, 1f), new Vector2(30f, -88f), new Vector2(440f, 90f));
            tutProgress = UiKit.Txt(tutRt, "Progress", "", 30, UiKit.GoldLight, TextAnchor.MiddleRight).Display().Shadowed(2f, 0.6f);
            tutProgress.rectTransform.Place(new Vector2(1f, 0f), new Vector2(-26f, 16f), new Vector2(160f, 40f), new Vector2(1f, 0f));
            UiKit.Txt(tutRt, "Skip", "TAB - pomiń", 16, new Color(1f, 1f, 1f, 0.42f), TextAnchor.MiddleLeft)
                .rectTransform.Place(Vector2.zero, new Vector2(30f, 18f), new Vector2(240f, 26f), Vector2.zero);
            tutRt.Group().alpha = 0f;
        }

        public void ShowTutorial(int step, int total, string title, string body, string progress)
        {
            if (!built) return;
            if (step != tutShown)
            {
                tutShown = step;
                tutT = 0f;
                for (int i = 0; i < tutPips.Count; i++)
                    tutPips[i].color = i < step - 1 ? UiKit.Gold : i == step - 1 ? UiKit.GoldLight : new Color(1f, 1f, 1f, 0.18f);
            }
            tutStep.text = "SAMOUCZEK";
            tutTitle.text = title.ToUpperInvariant();
            tutBody.text = body;
            tutProgress.text = progress;
            float bh = Mathf.Max(30f, tutBody.preferredHeight);
            tutRt.sizeDelta = new Vector2(500f, 88f + bh + 58f);
            tutOn = true;
        }

        public void HideTutorial()
        {
            tutOn = false;
            tutShown = -1;
        }

        void UpdateTutorial(float udt)
        {
            if (!tutRt) return;
            tutT += udt;
            var g = tutRt.Group();
            float target = tutOn && current == Panel.None ? 1f : 0f;
            g.alpha = Mathf.MoveTowards(g.alpha, target, udt * 5f);
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tutT / 0.45f));
            tutRt.anchoredPosition = new Vector2(36f - (1f - e) * 50f, 30f);
            tutTitle.color = new Color(1f, 1f, 1f, e);
            if (tutProgress.text != "")
                tutProgress.rectTransform.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f));
        }

        static Color EnemyColor(Goblin g) =>
            g.isBomber ? new Color(1f, 0.88f, 0.1f, 0.95f)
            : g.isBoss ? new Color(1f, 0.2f, 0.5f, 1f)
            : g.isBrute ? new Color(1f, 0.55f, 0.1f, 0.95f) : new Color(1f, 0.22f, 0.18f, 0.92f);

        void EdgeArrow(ref int e, Goblin g, Vector3 sp)
        {
            var ctr = new Vector2(Screen.width, Screen.height) * 0.5f;
            var d = new Vector2(sp.x, sp.y) - ctr;
            if (sp.z < 0f) d = -d;
            if (d.sqrMagnitude < 1f) d = Vector2.down;
            d.Normalize();
            float inset = 64f * Screen.height / 1080f;
            float mx = ctr.x - inset, my = ctr.y - inset;
            float k = Mathf.Min(mx / Mathf.Max(0.001f, Mathf.Abs(d.x)), my / Mathf.Max(0.001f, Mathf.Abs(d.y)));
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(markerRoot, ctr + d * k, null, out var lp)) return;
            if (e >= edgeArrows.Count)
            {
                var im = UiKit.Img(markerRoot, "Edge", UiKit.Tri, Color.red);
                im.rectTransform.anchorMin = im.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                im.Shadowed(1.5f, 0.6f);
                edgeArrows.Add(im);
            }
            var a = edgeArrows[e++];
            a.gameObject.SetActive(true);
            a.rectTransform.anchoredPosition = lp;
            a.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg + 90f);
            float s = g.isBoss ? 46f : g.isBrute || g.isBomber ? 36f : 28f;
            a.rectTransform.sizeDelta = new Vector2(s, s * 0.8f);
            var col = EnemyColor(g);
            col.a *= 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
            a.color = col;
        }

        void BuildBar(RectTransform parent, string label, float y, Color color, out Text val,
            out RectTransform fill, out RectTransform ghost, out Image fillImg)
        {
            UiKit.Txt(parent, label, label, 20, UiKit.Gold, TextAnchor.UpperLeft).Display()
                .rectTransform.Place(new Vector2(0f, 1f), new Vector2(26f, -16f + y), new Vector2(200f, 26f));
            val = UiKit.Txt(parent, label + "Val", "100", 22, Color.white, TextAnchor.UpperRight);
            val.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-26f, -14f + y), new Vector2(200f, 28f));

            var track = UiKit.Img(parent, label + "Track", UiKit.Rounded, new Color(0f, 0f, 0f, 0.6f), true, 1.6f);
            track.rectTransform.Place(new Vector2(0f, 1f), new Vector2(24f, -46f + y), new Vector2(512f, 24f));
            ghost = MakeFill(track.rectTransform, "Ghost", new Color(1f, 0.95f, 0.7f, 0.55f), out _);
            fill = MakeFill(track.rectTransform, "Fill", color, out fillImg);
            var shine = UiKit.Img(fill, "Shine", UiKit.Rounded, new Color(1f, 1f, 1f, 0.22f), true, 2.6f);
            shine.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            shine.rectTransform.anchorMax = Vector2.one;
            shine.rectTransform.offsetMin = new Vector2(4f, 0f);
            shine.rectTransform.offsetMax = new Vector2(-4f, -3f);
            var fr = UiKit.Img(track.transform, "Frame", UiKit.Frame, new Color(1f, 0.85f, 0.55f, 0.35f), true, 1.6f);
            fr.rectTransform.Stretch(-1f);
        }

        static RectTransform MakeFill(RectTransform track, string name, Color c, out Image img)
        {
            img = UiKit.Img(track, name, UiKit.Rounded, c, true, 1.6f);
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);
            return rt;
        }

        static void SetFill(RectTransform fill, float v)
        {
            v = Mathf.Clamp01(v);
            fill.anchorMax = new Vector2(v, 1f);
            fill.gameObject.SetActive(v > 0.005f);
        }

        void BuildMain()
        {
            var p = PanelRoot(Panel.Main, "MainMenu");
            var shade = UiKit.Img(p, "Shade", UiKit.HGrad, new Color(0.02f, 0.01f, 0.04f, 0.92f));
            shade.rectTransform.anchorMin = Vector2.zero;
            shade.rectTransform.anchorMax = new Vector2(0f, 1f);
            shade.rectTransform.pivot = new Vector2(0f, 0.5f);
            shade.rectTransform.sizeDelta = new Vector2(1250f, 0f);
            var bshade = UiKit.Img(p, "BottomShade", UiKit.VGrad, new Color(0f, 0f, 0f, 0.5f));
            bshade.rectTransform.anchorMin = Vector2.zero;
            bshade.rectTransform.anchorMax = new Vector2(1f, 0f);
            bshade.rectTransform.pivot = new Vector2(0.5f, 0f);
            bshade.rectTransform.sizeDelta = new Vector2(0f, 220f);

            titleRt = UiKit.Rect("Title", p);
            titleRt.Place(new Vector2(0f, 1f), new Vector2(TitleX, -110f), new Vector2(820f, 320f), new Vector2(0f, 1f));
            var glow = UiKit.Img(titleRt, "Glow", UiKit.Glow, new Color(1f, 0.5f, 0.15f, 0.26f));
            glow.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(1100f, 520f));
            UiKit.Txt(titleRt, "T1", "WIEŻA", 136, Color.white, TextAnchor.UpperCenter).Display()
                .Gradient(new Color(1f, 0.97f, 0.82f), new Color(0.94f, 0.58f, 0.18f))
                .Outlined(new Color(0.22f, 0.09f, 0.02f, 0.95f), 3f).Shadowed(7f, 0.6f)
                .rectTransform.Place(new Vector2(0.5f, 1f), Vector2.zero, new Vector2(900f, 180f));
            // ornament: linia - rombik - linia
            var lineL = UiKit.Img(titleRt, "LineL", UiKit.HGrad, UiKit.Gold);
            lineL.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-22f, -198f), new Vector2(250f, 2f), new Vector2(0f, 0.5f));
            lineL.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            var lineR = UiKit.Img(titleRt, "LineR", UiKit.HGrad, UiKit.Gold);
            lineR.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(22f, -198f), new Vector2(250f, 2f), new Vector2(0f, 0.5f));
            var gem = UiKit.Img(titleRt, "Gem", UiKit.Rounded, UiKit.GoldLight, true, 4f);
            gem.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -198f), new Vector2(15f, 15f));
            gem.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            UiKit.Txt(titleRt, "T2", "ŁUCZNIKA", 62, Color.white, TextAnchor.UpperCenter).Display()
                .Gradient(new Color(1f, 0.95f, 0.8f), new Color(0.95f, 0.62f, 0.25f))
                .Outlined(new Color(0.08f, 0.03f, 0.18f, 0.95f), 2f).Shadowed(5f, 0.6f)
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(900f, 80f));

            menuCol = UiKit.Rect("Buttons", p);
            menuCol.Place(new Vector2(0f, 1f), new Vector2(TitleX + 410f, -500f), new Vector2(600f, 420f), new Vector2(0.5f, 1f));
            float y = 0f;
            void B(string label, UnityEngine.Events.UnityAction a, int size, bool primary = false)
            {
                var b = UiKit.MakeMenuItem(menuCol, label, a, size, primary);
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                y -= rt.sizeDelta.y + (primary ? 14f : 2f);
            }
            B("GRAJ", OnPlay, 66, true);
            B("JAK GRAĆ", () => Open(Panel.HowTo), 38);
            B("USTAWIENIA", () => Open(Panel.Settings), 38);
            B("WYJDŹ", Quit, 38);
        }

        RectTransform Modal(Panel p, string name, string title, Vector2 size)
        {
            var rt = PanelRoot(p, name);
            Dim(rt, new Color(0.02f, 0.01f, 0.04f, 0.55f));
            var card = UiKit.Card(rt, "Card", size, Vector2.zero, new Vector2(0.5f, 0.5f));
            var glow = UiKit.Img(card, "Glow", UiKit.Glow, new Color(0.6f, 0.4f, 1f, 0.18f));
            glow.rectTransform.Stretch(-160f);
            glow.transform.SetAsFirstSibling();
            UiKit.Txt(card, "Title", title, 54, Color.white, TextAnchor.UpperCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.GoldDark).Outlined(new Color(0.18f, 0.08f, 0.02f, 0.85f)).Shadowed(3f, 0.5f)
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(size.x, 70f));
            var line = UiKit.Img(card, "Line", null, new Color(1f, 0.8f, 0.45f, 0.35f));
            line.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(size.x - 120f, 2f));
            return card;
        }

        void BuildHowTo()
        {
            var card = Modal(Panel.HowTo, "HowTo", "JAK GRAĆ", new Vector2(1240f, 860f));
            void Column(float x, string head, (string key, string text)[] rows)
            {
                UiKit.Txt(card, head, head, 30, UiKit.Gold, TextAnchor.UpperLeft).Display()
                    .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(x, -140f), new Vector2(520f, 40f), new Vector2(0f, 1f));
                float yy = -200f;
                foreach (var r in rows)
                {
                    var k = UiKit.KeyCap(card, r.key, Vector2.zero, new Vector2(0.5f, 1f), 40f, 19);
                    k.pivot = new Vector2(0f, 0.5f);
                    k.anchoredPosition = new Vector2(x, yy);
                    UiKit.Txt(card, "D", r.text, 23, UiKit.Parchment, TextAnchor.MiddleLeft, true)
                        .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(x + 150f, yy), new Vector2(400f, 40f), new Vector2(0f, 0.5f));
                    yy -= 54f;
                }
            }
            Column(-570f, "KOMPUTER", new[]
            {
                ("MYSZ", "rozglądanie się i celowanie"),
                ("LPM", "przytrzymaj = naciągnij łuk"),
                ("PUŚĆ", "strzał - mocniej naciągnięty leci dalej"),
                ("WASD", "chodzenie po szczycie wieży"),
                ("1 2 3", "wybór ulepszenia po fali"),
                ("ESC", "pauza"),
            });
            Column(40f, "GOGLE VR", new[]
            {
                ("ŁUK", "lewa ręka trzyma łuk"),
                ("SPUST", "prawą złap cięciwę, naciągnij, puść"),
                ("GAŁKA", "obrót"),
                ("KULA", "dotknij lub zestrzel kulę = start"),
                ("ULEPSZ.", "zestrzel kulę z ulepszeniem"),
            });
            UiKit.Txt(card, "Goal",
                    "Strzał w głowę = podwójne obrażenia.  Bombowce zestrzel jako pierwsze.",
                    22, new Color(1f, 1f, 1f, 0.75f), TextAnchor.UpperCenter, true)
                .rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1100f, 70f), new Vector2(0.5f, 0f));
            var b = UiKit.MakeButton(card, "WRÓĆ", Back, new Vector2(260f, 60f));
            howBackRt = (RectTransform)b.transform;
            howBackRt.Place(new Vector2(0.5f, 0f), new Vector2(-145f, 36f), new Vector2(260f, 60f), new Vector2(0.5f, 0f));
            tutBtn = UiKit.MakeButton(card, "SAMOUCZEK", PlayTutorial, new Vector2(260f, 60f), true);
            ((RectTransform)tutBtn.transform).Place(new Vector2(0.5f, 0f), new Vector2(145f, 36f), new Vector2(260f, 60f), new Vector2(0.5f, 0f));
        }

        void PlayTutorial()
        {
            var gm = GameManager.I;
            if (!gm || gm.State == GameState.Playing) return;
            GameManager.ForceTutorial = true;
            if (gm.State == GameState.GameOver) Restart();
            else OnPlay();
        }

        Text fsLabel, qLabel;

        void BuildSettings()
        {
            var card = Modal(Panel.Settings, "Settings", "USTAWIENIA", new Vector2(860f, 940f));
            var list = UiKit.Rect("List", card);
            list.Place(new Vector2(0.5f, 1f), new Vector2(0f, -136f), new Vector2(680f, 700f), new Vector2(0.5f, 1f));
            float y = 0f;
            void Add(RectTransform rt, float h)
            {
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                y -= h;
            }
            Add((RectTransform)UiKit.MakeSlider(list, "Czułość myszy", 0.2f, 3f, PcPlayer.Sensitivity, v => v.ToString("0.00"),
                v => { PcPlayer.Sensitivity = v; PlayerPrefs.SetFloat("pc_sens", v); }, 680f).transform, 96f);
            Add((RectTransform)UiKit.MakeSlider(list, "Pole widzenia (FOV)", 55f, 100f, PlayerPrefs.GetFloat("pc_fov", 72f), v => Mathf.RoundToInt(v) + "°",
                v => { PcPlayer.BaseFov = v; PlayerPrefs.SetFloat("pc_fov", v); }, 680f).transform, 96f);
            Add((RectTransform)UiKit.MakeSlider(list, "Głośność ogólna", 0f, 1f, PlayerPrefs.GetFloat("volume", 1f), v => Mathf.RoundToInt(v * 100f) + "%",
                v => { AudioListener.volume = v; PlayerPrefs.SetFloat("volume", v); }, 680f).transform, 96f);
            Add((RectTransform)UiKit.MakeSlider(list, "Muzyka", 0f, 1f, PlayerPrefs.GetFloat("music", 0.6f), v => Mathf.RoundToInt(v * 100f) + "%",
                v => { Music.Volume = v; PlayerPrefs.SetFloat("music", v); }, 680f).transform, 110f);

            var res = UiKit.MakeButton(list, "", CycleResolution, new Vector2(680f, 58f), false, 24);
            resLabel = res.GetComponentInChildren<Text>();
            Add((RectTransform)res.transform, 74f);

            var fs = UiKit.MakeButton(list, "", ToggleFullscreen, new Vector2(680f, 58f), false, 24);
            fsLabel = fs.GetComponentInChildren<Text>();
            Add((RectTransform)fs.transform, 74f);
            var q = UiKit.MakeButton(list, "", ToggleQuality, new Vector2(680f, 58f), false, 24);
            qLabel = q.GetComponentInChildren<Text>();
            Add((RectTransform)q.transform, 74f);

            var b = UiKit.MakeButton(card, "WRÓĆ", Back, new Vector2(260f, 60f));
            ((RectTransform)b.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 36f), new Vector2(260f, 60f), new Vector2(0.5f, 0f));
        }

        void BuildPause()
        {
            var p = PanelRoot(Panel.Pause, "Pause");
            Dim(p, new Color(0.02f, 0.01f, 0.05f, 0.5f));
            UiKit.Txt(p, "Title", "PAUZA", 110, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.GoldDark).Outlined(new Color(0.2f, 0.08f, 0.02f, 0.9f), 3f).Shadowed(5f, 0.5f)
                .rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(900f, 140f));
            float y = 150f;
            void B(string label, UnityEngine.Events.UnityAction a, bool primary = false)
            {
                var b = UiKit.MakeButton(p, label, a, new Vector2(420f, primary ? 74f : 62f), primary, primary ? 32 : 26);
                ((RectTransform)b.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(420f, primary ? 74f : 62f));
                y -= primary ? 96f : 80f;
            }
            B("WZNÓW", Resume, true);
            B("JAK GRAĆ", () => Open(Panel.HowTo));
            B("USTAWIENIA", () => Open(Panel.Settings));
            B("MENU GŁÓWNE", ToMenu);
            B("WYJDŹ Z GRY", Quit);
        }

        void BuildGameOver()
        {
            var p = PanelRoot(Panel.GameOver, "GameOver");
            Dim(p, new Color(0.12f, 0.01f, 0.02f, 0.55f));
            goTitle = UiKit.Txt(p, "Title", "WIEŻA PADŁA", 92, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(new Color(1f, 0.75f, 0.5f), new Color(0.85f, 0.12f, 0.08f)).Outlined(new Color(0.15f, 0.02f, 0f, 0.9f), 3f).Shadowed(6f, 0.6f);
            goTitle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 290f), new Vector2(1400f, 150f));
            goRecord = UiKit.Txt(p, "Record", "NOWY REKORD!", 40, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.Gold).Outlined(new Color(0.25f, 0.1f, 0f, 0.9f)).Shadowed();
            goRecord.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 190f), new Vector2(800f, 60f));

            var card = UiKit.Card(p, "Stats", new Vector2(640f, 250f), new Vector2(0f, 10f), new Vector2(0.5f, 0.5f));
            goStats = UiKit.Txt(card, "S", "", 30, UiKit.Parchment, TextAnchor.MiddleCenter, true);
            goStats.lineSpacing = 1.25f;
            goStats.rectTransform.Stretch(20f);

            var again = UiKit.MakeButton(p, "ZAGRAJ PONOWNIE", Restart, new Vector2(440f, 76f), true, 32);
            ((RectTransform)again.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -190f), new Vector2(440f, 76f));
            var menu = UiKit.MakeButton(p, "MENU GŁÓWNE", ToMenu, new Vector2(440f, 62f), false, 26);
            ((RectTransform)menu.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -280f), new Vector2(440f, 62f));
        }

        void BuildUpgrade()
        {
            var p = PanelRoot(Panel.Upgrade, "Upgrade");
            Dim(p, new Color(0.02f, 0.01f, 0.05f, 0.6f));
            UiKit.Txt(p, "Title", "WYBIERZ ULEPSZENIE", 60, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.GoldDark).Outlined(new Color(0.2f, 0.08f, 0.02f, 0.9f), 3f).Shadowed(5f, 0.5f)
                .rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 372f), new Vector2(1700f, 110f));
            upSub = UiKit.Txt(p, "Sub", "", 28, UiKit.Parchment, TextAnchor.MiddleCenter, true).Shadowed(2f, 0.7f);
            upSub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1400f, 40f));
            upCards = UiKit.Rect("Cards", p);
            upCards.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(1300f, 540f));
        }

        public void ShowUpgrades(List<UpgradeDef> offer)
        {
            if (!built) return;
            foreach (Transform c in upCards) Destroy(c.gameObject);
            upTypes.Clear();
            upAnims.Clear();
            var gm = GameManager.I;
            upSub.text = "Fala " + gm.Wave + " odparta";
            float w = 370f, gap = 46f;
            float x0 = -(offer.Count - 1) * (w + gap) * 0.5f;
            for (int i = 0; i < offer.Count; i++) BuildUpgradeCard(offer[i], i, new Vector2(x0 + i * (w + gap), 0f), w);
            upT = 0f;
            Show(Panel.Upgrade);
        }

        public void HideUpgrades()
        {
            if (built && current == Panel.Upgrade) Show(Panel.None);
        }

        void BuildUpgradeCard(UpgradeDef d, int idx, Vector2 pos, float w)
        {
            var gm = GameManager.I;
            int have = gm.Up.Level(d.type), next = have + 1;
            var root = UiKit.Rect("Card_" + d.type, upCards);
            root.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(w, 530f));
            var anim = UiKit.Rect("Anim", root);
            anim.Stretch();
            anim.Group();
            upAnims.Add(anim);
            upTypes.Add(d.type);

            var glow = UiKit.Img(anim, "Glow", UiKit.Glow, new Color(d.color.r, d.color.g, d.color.b, 0f));
            glow.rectTransform.Stretch(-80f);
            var bg = UiKit.Img(anim, "Bg", UiKit.Rounded, new Color(0.055f, 0.04f, 0.075f, 0.95f), true);
            bg.rectTransform.Stretch();
            bg.raycastTarget = true;
            UiKit.Img(anim, "Bg2", UiKit.Rounded, new Color(0.03f, 0.02f, 0.045f, 0.9f), true).rectTransform.Stretch(2f);
            var band = UiKit.Img(anim, "Band", UiKit.VGrad, new Color(d.color.r, d.color.g, d.color.b, 0.3f));
            band.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(w - 8f, 216f), new Vector2(0.5f, 0.5f));
            band.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            var frame = UiKit.Img(anim, "Frame", UiKit.Frame, new Color(d.color.r, d.color.g, d.color.b, 0.5f), true);
            frame.rectTransform.Stretch();

            var icon = UiKit.Icon(anim, d.type, 128f, d.color);
            icon.Place(new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(128f, 128f), new Vector2(0.5f, 0.5f));

            var name = UiKit.Txt(anim, "Name", d.name, 30, Color.white, TextAnchor.MiddleCenter).Display();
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
                var c = k <= have ? UiKit.Gold : k == next ? d.color : new Color(1f, 1f, 1f, 0.15f);
                var pp = UiKit.Img(anim, "Pip", UiKit.Rounded, c, true, 4f);
                pp.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(px0 + (k - 1) * (pip + pgap), -262f), new Vector2(pip, pip), new Vector2(0.5f, 0.5f));
                pp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            UiKit.Txt(anim, "Lvl", have == 0 ? "NOWE" : "POZIOM " + next, 18, Color.Lerp(d.color, Color.white, 0.3f), TextAnchor.MiddleCenter).Display()
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(w, 26f), new Vector2(0.5f, 0.5f));

            var desc = UiKit.Txt(anim, "Desc", d.desc(next), 24, UiKit.Parchment, TextAnchor.UpperCenter, true);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.lineSpacing = 1.12f;
            desc.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -318f), new Vector2(w - 40f, 140f), new Vector2(0.5f, 1f));

            var key = UiKit.KeyCap(anim, (idx + 1).ToString(), new Vector2(0f, 26f), new Vector2(0.5f, 0f), 42f, 22);
            key.pivot = new Vector2(0.5f, 0f);
            key.anchoredPosition = new Vector2(0f, 24f);

            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.transition = Selectable.Transition.None;
            var t = d.type;
            btn.onClick.AddListener(() => Pick(t));
            var hover = root.gameObject.AddComponent<UIHover>();
            hover.frame = frame;
            hover.glow = glow;
            hover.hoverScale = 1.06f;
            hover.frameNormal = new Color(d.color.r, d.color.g, d.color.b, 0.5f);
            hover.frameHover = Color.Lerp(d.color, Color.white, 0.3f);
        }

        void Pick(UpgradeType t)
        {
            var gm = GameManager.I;
            if (gm && gm.ChoosingUpgrade && upT > 0.35f) gm.ChooseUpgrade(t);
        }

        void RebuildOwned(GameManager gm)
        {
            ownedVersion = gm.Up.Version;
            foreach (Transform c in ownedRt) Destroy(c.gameObject);
            float x = 0f;
            foreach (var d in gm.Up.Owned())
            {
                var ic = UiKit.Icon(ownedRt, d.type, 46f, d.color);
                ic.Place(new Vector2(0f, 1f), new Vector2(x, 0f), new Vector2(46f, 46f), new Vector2(0f, 1f));
                if (d.max > 1)
                {
                    var lv = UiKit.Txt(ic, "Lv", gm.Up.Level(d.type).ToString(), 18, Color.white, TextAnchor.LowerRight)
                        .Outlined(new Color(0f, 0f, 0f, 0.9f), 1.5f);
                    lv.rectTransform.Stretch(-4f);
                }
                x += 56f;
            }
        }

        // ================================================================== logika paneli

        void Show(Panel p)
        {
            current = p;
            foreach (var kv in panels)
            {
                bool on = kv.Key == p;
                kv.Value.interactable = on;
                kv.Value.blocksRaycasts = on;
            }
            if (p == Panel.Main) menuT = 0f;
        }

        void Open(Panel p)
        {
            back = current;
            Show(p);
        }

        void Back() => Show(back == Panel.HowTo || back == Panel.Settings ? Panel.Main : back);

        public bool IsPaused => current == Panel.Pause || current == Panel.Upgrade || ((current == Panel.Settings || current == Panel.HowTo) && back == Panel.Pause);

        void OnPlay()
        {
            var gm = GameManager.I;
            if (!gm || gm.State == GameState.Playing || (player && player.Flying)) return;
            Show(Panel.None);
            if (player) player.FlyIn(() => gm.StartGame());
            else gm.StartGame();
        }

        void Restart()
        {
            var gm = GameManager.I;
            if (!gm) return;
            if (player) player.ResetOnTower();
            Show(Panel.None);
            gm.StartGame();
        }

        void Resume() => Show(Panel.None);

        void ToMenu()
        {
            Time.timeScale = 1f;
            fade = 1f;
            if (GameManager.I) GameManager.I.ReturnToMenu();
            if (goRoutine != null) StopCoroutine(goRoutine);
            Show(Panel.Main);
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ToggleFullscreen()
        {
            fullscreen = !fullscreen;
            PlayerPrefs.SetInt("fullscreen", fullscreen ? 1 : 0);
            ApplyScreen();
            UpdateToggleLabels();
        }

        void InitResolutions()
        {
            resList.Clear();
            var seen = new HashSet<long>();
            int sw = Display.main.systemWidth, sh = Display.main.systemHeight;
            foreach (var r in Screen.resolutions)
            {
                if (r.width < 1280 || r.height < 720 || r.width > sw || r.height > sh) continue;
                if (seen.Add(r.width * 100000L + r.height)) resList.Add(new Vector2Int(r.width, r.height));
            }
            if (seen.Add(sw * 100000L + sh)) resList.Add(new Vector2Int(sw, sh));
            resList.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
            // domyslnie natywna rozdzielczosc monitora (na monitorze FHD = 1920x1080)
            int w = PlayerPrefs.GetInt("res_w", sw), h = PlayerPrefs.GetInt("res_h", sh);
            resIdx = resList.FindIndex(v => v.x == w && v.y == h);
            if (resIdx < 0) resIdx = resList.Count - 1;
        }

        void CycleResolution()
        {
            if (resList.Count == 0) return;
            resIdx = (resIdx + 1) % resList.Count;
            PlayerPrefs.SetInt("res_w", resList[resIdx].x);
            PlayerPrefs.SetInt("res_h", resList[resIdx].y);
            ApplyScreen();
            UpdateToggleLabels();
        }

        void ApplyScreen()
        {
            // w edytorze i przy automatycznych zrzutach (-screen-width) nie ruszamy okna
            if (Application.isEditor || resList.Count == 0 || Platform.HasArg("-screen-width") || Platform.HasArg("-shots")) return;
            var r = resList[resIdx];
            if (fullscreen) Screen.SetResolution(r.x, r.y, FullScreenMode.FullScreenWindow);
            else
            {
                int sw = Display.main.systemWidth, sh = Display.main.systemHeight;
                float k = Mathf.Min(1f, Mathf.Min((sw - 120f) / r.x, (sh - 140f) / r.y));
                Screen.SetResolution(Mathf.RoundToInt(r.x * k), Mathf.RoundToInt(r.y * k), FullScreenMode.Windowed);
            }
        }

        void ToggleQuality()
        {
            highQuality = !highQuality;
            ApplyQuality();
            PlayerPrefs.SetInt("quality_high", highQuality ? 1 : 0);
            UpdateToggleLabels();
        }

        void ApplyQuality()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = highQuality ? 1f : 0.8f;
                urp.msaaSampleCount = highQuality ? 4 : 1;
                urp.shadowDistance = highQuality ? 120f : 60f;
            }
            if (ssao) ssao.SetActive(highQuality);
        }

        void UpdateToggleLabels()
        {
            if (fsLabel) fsLabel.text = "Pełny ekran:  " + (fullscreen ? "TAK" : "NIE");
            if (resLabel && resList.Count > 0)
            {
                var r = resList[resIdx];
                resLabel.text = "Rozdzielczość:  " + r.x + " × " + r.y + (r.x == 1920 && r.y == 1080 ? "  (Full HD)" : "");
            }
            if (qLabel) qLabel.text = "Jakość grafiki:  " + (highQuality ? "WYSOKA" : "NISKA (szybciej)");
        }

        void LoadSettings()
        {
            AudioListener.volume = PlayerPrefs.GetFloat("volume", 1f);
            fullscreen = PlayerPrefs.GetInt("fullscreen", 1) == 1;
            InitResolutions();
            ApplyScreen();
            highQuality = PlayerPrefs.GetInt("quality_high", 1) == 1;
            ApplyQuality();
            UpdateToggleLabels();
        }

        /// <summary>Do automatycznych zrzutow ekranu (DemoShots).</summary>
        public void Demo(string what)
        {
            switch (what)
            {
                case "play": OnPlay(); break;
                case "howto": Open(Panel.HowTo); break;
                case "settings": Open(Panel.Settings); break;
                case "pause": Open(Panel.Pause); break;
                case "resume": Resume(); break;
                case "main": Show(Panel.Main); break;
                case "upgrade": if (GameManager.I) GameManager.I.OfferUpgrades(); break;
                case "pick": if (GameManager.I && upTypes.Count > 0) { upT = 1f; Pick(upTypes[0]); } break;
            }
        }

        // ================================================================== API dla GameManager / PcPlayer

        public void OnGameStarted()
        {
            if (!built) return;
            if (goRoutine != null) StopCoroutine(goRoutine);
            Show(Panel.None);
            hintT = 0f;
            hpGhostV = manaGhostV = 1f;
            lastScore = 0;
        }

        public void Message(string big, string sub, float duration)
        {
            if (!built) return;
            msgBig.text = big;
            msgSub.text = sub;
            msgT = 0f;
            msgDur = duration;
        }

        public void Toast(string text)
        {
            if (!built) return;
            toastText.text = text;
            toastT = 2.2f;
        }

        public void HitMarker(bool big, bool head = false)
        {
            if (!built) return;
            hitT = 1f;
            if (head) headT = 1f;
        }

        public void Combo(int kills, int bonus)
        {
            if (!built) return;
            comboText.text = "COMBO x" + kills + "!";
            comboSub.text = "+" + bonus + " pkt";
            comboT = 1.6f;
        }

        public void FlashDamage() { if (built) damage = 1f; }

        public void ShowGameOver(bool record)
        {
            if (!built) return;
            if (goRoutine != null) StopCoroutine(goRoutine);
            goRoutine = StartCoroutine(GameOverRoutine(record));
        }

        IEnumerator GameOverRoutine(bool record)
        {
            var gm = GameManager.I;
            int t = Mathf.FloorToInt(gm.PlayTime);
            goStats.text =
                "Wynik:  <color=#FFD36B><b>" + gm.Score + "</b></color>\n" +
                "Fala:  <b>" + gm.Wave + "</b>      Pokonane gobliny:  <b>" + gm.Kills + "</b>\n" +
                "Czas obrony:  <b>" + (t / 60) + ":" + (t % 60).ToString("00") + "</b>      Rekord:  <b>" + gm.Best + "</b>";
            goRecord.gameObject.SetActive(record);
            yield return new WaitForSecondsRealtime(1.8f);
            Show(Panel.GameOver);
            goRoutine = null;
        }

        // ================================================================== petla

        void Update()
        {
            if (!built) return;
            var gm = GameManager.I;
            if (!gm) return;
            float udt = Time.unscaledDeltaTime;

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (current == Panel.HowTo || current == Panel.Settings) Back();
                else if (current == Panel.Pause) Resume();
                else if (current == Panel.None && gm.State == GameState.Playing && !(player && player.Flying)) Open(Panel.Pause);
            }

            if (kb != null && current == Panel.Upgrade && upT > 0.35f)
            {
                int k = kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame ? 0
                      : kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame ? 1
                      : kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame ? 2 : -1;
                if (k >= 0 && k < upTypes.Count) Pick(upTypes[k]);
            }
            if (current == Panel.Upgrade)
            {
                upT += udt;
                for (int i = 0; i < upAnims.Count; i++)
                {
                    if (!upAnims[i]) continue;
                    float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((upT - 0.15f - i * 0.12f) / 0.35f));
                    upAnims[i].localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, e);
                    upAnims[i].anchoredPosition = new Vector2(0f, (1f - e) * -60f);
                    upAnims[i].Group().alpha = e;
                }
            }

            bool paused = IsPaused;
            Time.timeScale = paused ? 0f : 1f;
            if (player) player.Paused = paused;

            bool wantLock = gm.State == GameState.Playing && current == Panel.None && !(player && player.Flying);
            var lockMode = wantLock ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != lockMode) Cursor.lockState = lockMode;
            Cursor.visible = !wantLock;

            // panele - plynne przejscia
            foreach (var kv in panels)
                kv.Value.alpha = Mathf.MoveTowards(kv.Value.alpha, kv.Key == current ? 1f : 0f, udt * 5f);

            if (dof)
            {
                bool blur = current != Panel.None && current != Panel.Main;
                dof.active = blur;
            }

            fade = Mathf.MoveTowards(fade, fadeTarget, udt * 0.9f);
            fader.color = new Color(0f, 0f, 0f, fade);
            fader.raycastTarget = fade > 0.5f;

            // menu: tytul wjezdza
            if (current == Panel.Main)
            {
                menuT += udt;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((menuT - 0.2f) / 1.1f));
                titleRt.anchoredPosition = new Vector2(TitleX, -110f + (1f - k) * 40f);
                titleRt.Group().alpha = k;
                float k2 = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((menuT - 0.6f) / 0.9f));
                menuCol.Group().alpha = k2;
                menuCol.anchoredPosition = new Vector2(TitleX + 410f, -500f - (1f - k2) * 30f);
            }

            bool showHud = gm.State == GameState.Playing && !(player && player.Flying);
            hudGroup.alpha = Mathf.MoveTowards(hudGroup.alpha, showHud ? 1f : 0f, udt * 4f);
            UpdateHud(gm, udt);
        }

        void UpdateHud(GameManager gm, float udt)
        {
            float dt = Time.deltaTime;
            float hp = gm.TowerHp / gm.MaxHp;
            if (ownedVersion != gm.Up.Version) RebuildOwned(gm);
            var boss = gm.Boss;
            bool bossOn = boss && !boss.IsDead && gm.State == GameState.Playing && current == Panel.None;
            bossGroup.alpha = Mathf.MoveTowards(bossGroup.alpha, bossOn ? 1f : 0f, udt * 3f);
            if (bossOn)
            {
                float bf = boss.HpFrac;
                SetFill(bossFill, bf);
                bossGhostV = bossGhostV > bf ? Mathf.MoveTowards(bossGhostV, bf, udt * 0.3f) : bf;
                SetFill(bossGhost, bossGhostV);
            }
            else bossGhostV = 1f;

            waveVal.text = Mathf.Max(1, gm.Wave).ToString();
            goblinVal.text = gm.AliveGoblins.ToString();
            if (gm.Score != lastScore)
            {
                if (gm.Score > lastScore) scorePop = 1f;
                lastScore = gm.Score;
            }
            scoreVal.text = gm.Score.ToString();
            scorePop = Mathf.MoveTowards(scorePop, 0f, udt * 3f);
            scoreRt.localScale = Vector3.one * (1f + 0.22f * Mathf.Sin(scorePop * Mathf.PI * 0.5f));


            damage = Mathf.MoveTowards(damage, 0f, udt * 2.2f);
            damageVig.color = new Color(0.85f, 0.05f, 0.02f, damage * 0.6f * hudGroup.alpha);
            float low = gm.State == GameState.Playing && hp < 0.3f ? (0.3f - hp) / 0.3f : 0f;
            lowHpVig.color = new Color(0.6f, 0f, 0f, low * (0.35f + 0.25f * Mathf.Sin(Time.unscaledTime * 5f)) * hudGroup.alpha);

            // celownik
            var bow = player ? player.bow : null;
            float charge = bow ? bow.Draw : 0f;
            chargeRing.fillAmount = charge;
            var cc = Color.Lerp(new Color(1f, 0.6f, 0.2f), new Color(1f, 0.95f, 0.5f), charge >= 0.999f ? 1f : 0f);
            cc.a = Mathf.MoveTowards(chargeRing.color.a, bow && bow.IsDrawing ? 0.95f : 0f, udt * 8f);
            chargeRing.color = cc;
            hitT = Mathf.MoveTowards(hitT, 0f, udt * 4f);
            hitMarker.Group().alpha = hitT;
            hitMarker.localScale = Vector3.one * (1f + 0.4f * (1f - hitT));
            headT = Mathf.MoveTowards(headT, 0f, udt * 1.6f);
            headText.rectTransform.Group().alpha = Mathf.Clamp01(headT * 2f);
            headText.rectTransform.localScale = Vector3.one * (1f + 0.5f * Mathf.Max(0f, headT - 0.8f) * 5f);

            // combo
            comboT = Mathf.MoveTowards(comboT, 0f, udt);
            var cg = comboRt.Group();
            cg.alpha = Mathf.Clamp01(comboT / 0.4f);
            comboRt.localScale = Vector3.one * (1f + Mathf.Max(0f, comboT - 1.3f) * 1.5f);

            // komunikat
            if (msgDur > 0f)
            {
                msgT += dt;
                float a = Mathf.Clamp01(msgT / 0.25f) * Mathf.Clamp01((msgDur - msgT) / 0.5f);
                var mg = msgRt.Group();
                mg.alpha = a;
                float pop = Mathf.Clamp01(msgT / 0.3f);
                msgRt.localScale = Vector3.one * Mathf.Lerp(1.25f, 1f, Mathf.SmoothStep(0f, 1f, pop));
                if (msgT >= msgDur)
                {
                    msgDur = 0f;
                    mg.alpha = 0f;
                }
            }

            toastT = Mathf.MoveTowards(toastT, 0f, udt);
            var tc = toastText.color;
            tc.a = Mathf.Clamp01(toastT / 0.4f);
            toastText.color = tc;

            if (gm.State == GameState.Playing) hintT += dt;
            hintGroup.alpha = 0f;

            centerGroup.alpha = Mathf.MoveTowards(centerGroup.alpha, current == Panel.None ? 1f : 0f, udt * 6f);
            UpdateMarkers(gm);
            UpdateTutorial(udt);
            if (tutBtn && current == Panel.HowTo)
            {
                bool can = gm.State != GameState.Playing;
                tutBtn.gameObject.SetActive(can);
                howBackRt.anchoredPosition = new Vector2(can ? -145f : 0f, 36f);
            }
        }

        void UpdateMarkers(GameManager gm)
        {
            int n = 0, e = 0;
            var cam = player && player.cam ? player.cam : Camera.main;
            if (cam && gm.State == GameState.Playing && current == Panel.None)
            {
                foreach (var g in gm.Goblins)
                {
                    if (!g || g.IsDead) continue;
                    float s = g.transform.lossyScale.y;
                    var wp = g.transform.position + Vector3.up * (1.75f * s + 0.35f);
                    var sp = cam.WorldToScreenPoint(wp);
                    bool onScreen = sp.z > 0.5f && sp.x > 0f && sp.x < Screen.width && sp.y > 0f && sp.y < Screen.height;
                    if (!onScreen)
                    {
                        EdgeArrow(ref e, g, sp);
                        continue;
                    }
                    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(markerRoot, sp, null, out var lp)) continue;
                    if (n >= markers.Count) markers.Add(MakeMarker());
                    var m = markers[n++];
                    m.root.gameObject.SetActive(true);
                    float near = Mathf.InverseLerp(8f, 45f, sp.z);
                    float size = Mathf.Lerp(26f, 13f, near) * (g.isBoss ? 1.8f : g.isBrute || g.isBomber ? 1.35f : 1f);
                    m.tri.rectTransform.sizeDelta = new Vector2(size, size * 0.8f);
                    float bob = Mathf.Abs(Mathf.Sin(Time.time * (g.isBomber ? 9f : 4f) + n)) * 5f;
                    m.root.anchoredPosition = lp;
                    m.tri.rectTransform.anchoredPosition = new Vector2(0f, 10f + bob);
                    m.tri.color = EnemyColor(g);
                    float hpf = g.HpFrac;
                    bool showBar = hpf < 0.999f && !g.isBoss;
                    m.barBg.gameObject.SetActive(showBar);
                    if (showBar)
                    {
                        float bw = Mathf.Lerp(46f, 28f, near) * (g.isBrute ? 1.3f : 1f);
                        m.barBg.rectTransform.sizeDelta = new Vector2(bw, 6f);
                        m.bar.rectTransform.anchorMax = new Vector2(hpf, 1f);
                        m.bar.color = g.IsSlowed ? new Color(0.5f, 0.85f, 1f) : g.IsBurning ? new Color(1f, 0.55f, 0.1f) : new Color(1f, 0.25f, 0.2f);
                    }
                }
            }
            for (int i = n; i < markers.Count; i++) markers[i].root.gameObject.SetActive(false);
            for (int i = e; i < edgeArrows.Count; i++) edgeArrows[i].gameObject.SetActive(false);
        }

        Marker MakeMarker()
        {
            var m = new Marker();
            m.root = UiKit.Rect("M", markerRoot);
            m.root.anchorMin = m.root.anchorMax = new Vector2(0.5f, 0.5f);
            m.root.sizeDelta = Vector2.zero;
            m.tri = UiKit.Img(m.root, "Tri", UiKit.Tri, Color.red);
            m.tri.rectTransform.anchorMin = m.tri.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            m.tri.rectTransform.pivot = new Vector2(0.5f, 0f);
            m.tri.Shadowed(1.5f, 0.6f);
            m.barBg = UiKit.Img(m.root, "BarBg", null, new Color(0f, 0f, 0f, 0.7f));
            m.barBg.rectTransform.anchorMin = m.barBg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            m.barBg.rectTransform.pivot = new Vector2(0.5f, 0f);
            m.barBg.rectTransform.anchoredPosition = Vector2.zero;
            m.bar = UiKit.Img(m.barBg.transform, "Bar", null, Color.red);
            m.bar.rectTransform.anchorMin = Vector2.zero;
            m.bar.rectTransform.anchorMax = Vector2.one;
            m.bar.rectTransform.offsetMin = new Vector2(1f, 1f);
            m.bar.rectTransform.offsetMax = new Vector2(-1f, -1f);
            return m;
        }

        void OnApplicationFocus(bool focus)
        {
            if (!focus && built && current == Panel.None && GameManager.I && GameManager.I.State == GameState.Playing && !Application.isEditor)
                Open(Panel.Pause);
        }
    }
}
