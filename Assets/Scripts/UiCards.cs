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
    /// Karta w sklepie (ulepszenie albo naprawa wiezy) - ta sama na PC (klik / klawisz)
    /// i w VR (dotknij albo zestrzel). Na dole cena w monetach.
    /// </summary>
    public class UpgradeCard
    {
        public const float Height = 530f;
        public RectTransform root, anim;
        public Image bg, frame, glow;
        public Color frameNormal, frameHover;
        /// <summary>Mozna kliknac (nie sprzedane, nie zablokowane).</summary>
        public bool active = true;

        /// <summary>Wspolna ramka karty: tlo, pasek koloru u gory, rama, poswiata.</summary>
        public static UpgradeCard Frame(Transform parent, string id, Color color, Vector2 pos, float w, float h = Height)
        {
            var c = new UpgradeCard();
            c.root = UiKit.Rect("Card_" + id, parent);
            c.root.Place(new Vector2(0.5f, 0.5f), pos, new Vector2(w, h));
            c.anim = UiKit.Rect("Anim", c.root);
            c.anim.Stretch();
            c.anim.Group();

            c.glow = UiKit.Img(c.anim, "Glow", UiKit.Glow, new Color(color.r, color.g, color.b, 0f));
            c.glow.rectTransform.Stretch(-80f);
            c.bg = UiKit.Img(c.anim, "Bg", UiKit.Rounded, new Color(0.055f, 0.04f, 0.075f, 0.95f), true);
            c.bg.rectTransform.Stretch();
            c.bg.raycastTarget = true;
            UiKit.Img(c.anim, "Bg2", UiKit.Rounded, new Color(0.03f, 0.02f, 0.045f, 0.9f), true).rectTransform.Stretch(2f);
            var band = UiKit.Img(c.anim, "Band", UiKit.VGrad, new Color(color.r, color.g, color.b, 0.3f));
            band.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(w - 8f, 216f), new Vector2(0.5f, 0.5f));
            band.rectTransform.localScale = new Vector3(1f, -1f, 1f);
            c.frameNormal = new Color(color.r, color.g, color.b, 0.5f);
            c.frameHover = Color.Lerp(color, Color.white, 0.3f);
            c.frame = UiKit.Img(c.anim, "Frame", UiKit.Frame, c.frameNormal, true);
            c.frame.rectTransform.Stretch();
            return c;
        }

        static Text Title(RectTransform parent, string text, Color color, float w, float y)
        {
            var name = UiKit.Txt(parent, "Name", text, 30, Color.white, TextAnchor.MiddleCenter).Display();
            name.Gradient(Color.white, Color.Lerp(color, Color.white, 0.45f)).Shadowed(2f, 0.7f);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 18;
            name.resizeTextMaxSize = 30;
            name.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(w - 30f, 44f), new Vector2(0.5f, 0.5f));
            return name;
        }

        static Text Desc(RectTransform parent, string text, float w)
        {
            var desc = UiKit.Txt(parent, "Desc", text, 24, UiKit.Parchment, TextAnchor.UpperCenter, true);
            desc.horizontalOverflow = HorizontalWrapMode.Wrap;
            desc.lineSpacing = 1.12f;
            desc.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -318f), new Vector2(w - 40f, 130f), new Vector2(0.5f, 1f));
            return desc;
        }

        /// <param name="price">cena w monetach, 0 = za darmo (wybor za nowy poziom), -1 = bez ceny</param>
        public static UpgradeCard Build(Transform parent, UpgradeDef d, string key, Vector2 pos, float w, int price = -1, bool sold = false)
        {
            var gm = GameManager.I;
            int have = gm ? gm.Up.Level(d.type) : 0, next = sold ? have : have + 1;
            var c = Frame(parent, d.type.ToString(), d.color, pos, w);

            var icon = UiKit.Icon(c.anim, d.type, 128f, d.color);
            icon.Place(new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(128f, 128f), new Vector2(0.5f, 0.5f));
            Title(c.anim, d.name, d.color, w, -222f);

            // poziomy
            float pip = 13f, pgap = 9f;
            float px0 = -(d.max - 1) * (pip + pgap) * 0.5f;
            for (int k = 1; k <= d.max; k++)
            {
                var col = k <= have && !(sold && k == have) ? UiKit.Gold : k == next ? d.color : new Color(1f, 1f, 1f, 0.15f);
                var pp = UiKit.Img(c.anim, "Pip", UiKit.Rounded, col, true, 4f);
                pp.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(px0 + (k - 1) * (pip + pgap), -262f), new Vector2(pip, pip), new Vector2(0.5f, 0.5f));
                pp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            }
            UiKit.Txt(c.anim, "Lvl", next <= 1 ? "NOWE" : "POZIOM " + next, 18, Color.Lerp(d.color, Color.white, 0.3f), TextAnchor.MiddleCenter).Display()
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(w, 26f), new Vector2(0.5f, 0.5f));
            Desc(c.anim, d.desc(Mathf.Max(1, next)), w);

            // rzadkosc w prawym gornym rogu
            var rc = Upgrades.RarityColor(d.rarity);
            var rt = UiKit.Txt(c.anim, "Rarity", Upgrades.RarityName(d.rarity), 17, rc, TextAnchor.MiddleRight).Display().Shadowed(1.5f, 0.7f);
            rt.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-18f, -30f), new Vector2(160f, 24f), new Vector2(1f, 0.5f));
            if (d.rarity == Rarity.Epic) c.frameNormal = new Color(rc.r, rc.g, rc.b, 0.85f);
            c.frame.color = c.frameNormal;

            c.Footer(key, price, sold ? "WYBRANE" : null);
            return c;
        }

        /// <summary>Naprawa wiezy w sklepie: mozna kupic kilka razy, dopoki mury nie sa cale.</summary>
        public static UpgradeCard BuildRepair(Transform parent, string key, Vector2 pos, float w, int price, float hpFrac)
        {
            var col = new Color(0.45f, 0.9f, 0.55f);
            var c = Frame(parent, "Repair", col, pos, w);
            var icon = UiKit.Emblem(c.anim, "Repair", 128f, col);
            icon.Place(new Vector2(0.5f, 1f), new Vector2(0f, -112f), new Vector2(128f, 128f), new Vector2(0.5f, 0.5f));
            Title(c.anim, "Naprawa wieży", col, w, -222f);

            // stan wiezy: pasek
            var track = UiKit.Img(c.anim, "Track", UiKit.Rounded, new Color(0f, 0f, 0f, 0.6f), true, 3f);
            track.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -262f), new Vector2(w - 90f, 14f), new Vector2(0.5f, 0.5f));
            var fill = UiKit.Img(track.transform, "Fill", UiKit.Rounded, Color.white, true, 3f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(hpFrac), 1f);
            fill.rectTransform.offsetMin = new Vector2(2f, 2f);
            fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            fill.Gradient(Color.Lerp(col, Color.white, 0.3f), hpFrac < 0.35f ? new Color(0.85f, 0.2f, 0.1f) : col * 0.8f);
            bool full = hpFrac >= 0.995f;
            UiKit.Txt(c.anim, "Lvl", "STAN WIEŻY: " + Mathf.RoundToInt(hpFrac * 100f) + "%", 18, Color.Lerp(col, Color.white, 0.3f), TextAnchor.MiddleCenter).Display()
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -290f), new Vector2(w, 26f), new Vector2(0.5f, 0.5f));
            Desc(c.anim, "Łata mury: <b>+" + Mathf.RoundToInt(GameManager.RepairHp) + "</b> wytrzymałości.\nMożna kupić kilka razy.", w);
            c.Footer(key, price, full ? "WIEŻA CAŁA" : null);
            return c;
        }

        /// <summary>Dol karty: cena w monetach (czerwona, gdy za malo) i klawisz (PC). blocked = napis zamiast ceny.</summary>
        void Footer(string key, int price, string blocked)
        {
            var gm = GameManager.I;
            if (!string.IsNullOrEmpty(key))
            {
                var kc = UiKit.KeyCap(anim, key, Vector2.zero, new Vector2(0f, 1f), 36f, 19);
                kc.pivot = new Vector2(0f, 1f);
                kc.anchoredPosition = new Vector2(16f, -16f);
            }
            if (blocked != null)
            {
                active = false;
                var cover = UiKit.Img(anim, "Sold", UiKit.Rounded, new Color(0.02f, 0.01f, 0.03f, 0.62f), true);
                cover.rectTransform.Stretch(2f);
                var st = UiKit.Txt(anim, "SoldText", blocked, 34, Color.white, TextAnchor.MiddleCenter).Display()
                    .Gradient(UiKit.GoldLight, UiKit.Gold).Outlined(new Color(0f, 0f, 0f, 0.9f), 2f).Shadowed(3f, 0.6f);
                st.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(root.sizeDelta.x + 40f, 60f));
                st.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 12f);
                return;
            }
            if (price < 0) return;
            if (price == 0)
            {
                // wybor za nowy poziom
                var ft = UiKit.Rect("Free", anim);
                ft.Place(new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(200f, 46f), new Vector2(0.5f, 0f));
                UiKit.Img(ft, "Bg", UiKit.Rounded, new Color(0.1f, 0.3f, 0.12f, 0.75f), true, 2.2f).rectTransform.Stretch();
                UiKit.Img(ft, "Frame", UiKit.Frame, new Color(0.55f, 1f, 0.55f, 0.75f), true, 2.2f).rectTransform.Stretch();
                UiKit.Txt(ft, "Val", "ZA DARMO", 26, new Color(0.75f, 1f, 0.7f), TextAnchor.MiddleCenter).Display().Shadowed(2f, 0.6f)
                    .rectTransform.Stretch();
                return;
            }
            bool afford = !gm || gm.Coins >= price;
            var tag = UiKit.Rect("Price", anim);
            tag.Place(new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(180f, 46f), new Vector2(0.5f, 0f));
            var pill = UiKit.Img(tag, "Bg", UiKit.Rounded, new Color(0f, 0f, 0f, 0.45f), true, 2.2f);
            pill.rectTransform.Stretch();
            var pf = UiKit.Img(tag, "Frame", UiKit.Frame, afford ? new Color(1f, 0.82f, 0.45f, 0.6f) : new Color(1f, 0.35f, 0.3f, 0.6f), true, 2.2f);
            pf.rectTransform.Stretch();
            var txt = UiKit.Txt(tag, "Val", price.ToString(), 30, afford ? UiKit.GoldLight : new Color(1f, 0.45f, 0.4f), TextAnchor.MiddleCenter).Display().Shadowed(2f, 0.6f);
            float tw = txt.preferredWidth;
            var coin = UiKit.CoinIcon(tag, 30f);
            coin.Place(new Vector2(0.5f, 0.5f), new Vector2(-(tw + 38f) * 0.5f + 15f, 0f), new Vector2(30f, 30f));
            txt.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(19f, 0f), new Vector2(tw + 10f, 40f));
        }

        /// <summary>Podswietlenie (0..1) - w VR, gdy reka jest blisko karty.</summary>
        public void SetHover(float h)
        {
            if (!active) h = 0f;
            frame.color = Color.Lerp(frameNormal, frameHover, h);
            var gc = glow.color;
            gc.a = 0.55f * h;
            glow.color = gc;
        }
    }

    /// <summary>
    /// Karta postaci (PC: menu "Graj", VR: obok kuli startowej). Herb, luk, paski statystyk,
    /// cecha i stan: wybrana / do wyboru / zablokowana (z warunkiem odblokowania).
    /// </summary>
    public class HeroCard
    {
        public const float Height = 600f;
        public UpgradeCard c;
        public bool unlocked, selected;

        public static HeroCard Build(Transform parent, HeroDef h, string key, Vector2 pos, float w, bool vr)
        {
            var hc = new HeroCard { unlocked = Heroes.IsUnlocked(h), selected = Heroes.Current == h };
            var c = hc.c = UpgradeCard.Frame(parent, h.id.ToString(), h.color, pos, w, Height);
            var body = UiKit.Rect("Body", c.anim);
            body.Stretch();
            var bodyGroup = body.Group();

            var icon = UiKit.HeroIcon(body, h.id, 124f, h.color);
            icon.Place(new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(124f, 124f), new Vector2(0.5f, 0.5f));
            var name = UiKit.Txt(body, "Name", h.name.ToUpperInvariant(), 36, Color.white, TextAnchor.MiddleCenter).Display();
            name.Gradient(Color.white, Color.Lerp(h.color, Color.white, 0.4f)).Shadowed(2f, 0.7f);
            name.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -196f), new Vector2(w - 20f, 46f), new Vector2(0.5f, 0.5f));
            UiKit.Txt(body, "Bow", h.bow, 21, Color.Lerp(h.color, Color.white, 0.35f), TextAnchor.MiddleCenter, true)
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -232f), new Vector2(w - 20f, 28f), new Vector2(0.5f, 0.5f));

            // paski: obrazenia, naciag, predkosc strzaly
            float y = -276f;
            void Stat(string label, int val)
            {
                UiKit.Txt(body, "L", label, 19, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleLeft, true)
                    .rectTransform.Place(new Vector2(0f, 1f), new Vector2(26f, y), new Vector2(150f, 26f), new Vector2(0f, 0.5f));
                for (int i = 0; i < 5; i++)
                {
                    var pip = UiKit.Img(body, "Pip", UiKit.Rounded, i < val ? h.color : new Color(1f, 1f, 1f, 0.13f), true, 4f);
                    pip.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-26f - (4 - i) * 24f, y), new Vector2(19f, 11f), new Vector2(1f, 0.5f));
                }
                y -= 32f;
            }
            Stat("Obrażenia", h.pipDamage);
            Stat("Naciąg", h.pipDraw);
            Stat("Prędkość strzał", h.pipSpeed);

            var line = UiKit.Img(body, "Line", UiKit.HGrad, new Color(h.color.r, h.color.g, h.color.b, 0.35f));
            line.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-(w - 60f) * 0.5f, -378f), new Vector2(w - 60f, 2f), new Vector2(0f, 0.5f));
            var perk = UiKit.Txt(body, "Perk", h.perk, 21, UiKit.Parchment, TextAnchor.UpperCenter, true);
            perk.horizontalOverflow = HorizontalWrapMode.Wrap;
            perk.lineSpacing = 1.1f;
            perk.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -392f), new Vector2(w - 36f, 60f), new Vector2(0.5f, 1f));
            var lore = UiKit.Txt(body, "Lore", h.lore, 18, new Color(1f, 1f, 1f, 0.5f), TextAnchor.UpperCenter, true);
            lore.horizontalOverflow = HorizontalWrapMode.Wrap;
            lore.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -456f), new Vector2(w - 36f, 48f), new Vector2(0.5f, 1f));

            if (!string.IsNullOrEmpty(key))
            {
                var kc = UiKit.KeyCap(c.anim, key, Vector2.zero, new Vector2(0f, 1f), 36f, 19);
                kc.pivot = new Vector2(0f, 1f);
                kc.anchoredPosition = new Vector2(16f, -16f);
            }

            // stan na dole karty
            var foot = UiKit.Rect("Foot", c.anim);
            foot.Place(new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(w - 40f, 50f), new Vector2(0.5f, 0f));
            if (!hc.unlocked)
            {
                c.active = false;
                bodyGroup.alpha = 0.32f;
                var lockIc = UiKit.Padlock(c.anim, 84f, new Color(0.8f, 0.75f, 0.7f));
                lockIc.Place(new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(84f, 84f), new Vector2(0.5f, 0.5f));
                var lt = UiKit.Txt(foot, "Unlock", Heroes.UnlockProgress(h), 19, new Color(1f, 0.8f, 0.6f), TextAnchor.LowerCenter, true).Shadowed(2f, 0.6f);
                lt.horizontalOverflow = HorizontalWrapMode.Wrap;
                lt.rectTransform.Stretch();
            }
            else if (hc.selected)
            {
                var badge = UiKit.Img(foot, "Badge", UiKit.Rounded, Color.white, true, 2.2f);
                badge.rectTransform.Stretch();
                badge.Gradient(Color.Lerp(h.color, Color.white, 0.35f), h.color * 0.8f);
                UiKit.Txt(foot, "T", "WYBRANA POSTAĆ", 22, new Color(0.12f, 0.06f, 0.02f), TextAnchor.MiddleCenter).Display().rectTransform.Stretch();
                c.frameNormal = Color.Lerp(h.color, Color.white, 0.25f);
                c.frame.color = c.frameNormal;
                var gc = c.glow.color;
                gc.a = 0.35f;
                c.glow.color = gc;
            }
            else
            {
                var pill = UiKit.Img(foot, "Bg", UiKit.Rounded, new Color(0f, 0f, 0f, 0.4f), true, 2.2f);
                pill.rectTransform.Stretch();
                UiKit.Img(foot, "Frame", UiKit.Frame, new Color(h.color.r, h.color.g, h.color.b, 0.6f), true, 2.2f).rectTransform.Stretch();
                UiKit.Txt(foot, "T", vr ? "DOTKNIJ, ABY WYBRAĆ" : "KLIKNIJ, ABY WYBRAĆ", 19, UiKit.Parchment, TextAnchor.MiddleCenter).Display().rectTransform.Stretch();
            }
            return hc;
        }

        public void SetHover(float h)
        {
            if (selected) return;
            c.SetHover(h);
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
