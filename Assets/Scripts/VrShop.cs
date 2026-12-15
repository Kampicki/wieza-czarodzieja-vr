using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WizardTower
{
    /// <summary>
    /// VR: przycisk w swiecie (karta w sklepie, karta postaci, plytka "Nastepna fala").
    /// Dotknij go reka albo zestrzel. Po nacisnieciu reka musi sie odsunac, zanim zadziala znowu.
    /// </summary>
    public class ShopButton : MonoBehaviour
    {
        public System.Func<bool> onPress;
        public UpgradeCard card;
        public HeroCard hero;
        public RectTransform anim;
        public Image plateFrame;
        public int index;
        public bool animateIn = true;

        float spawnT, hover, cooldown = 0.5f;
        bool armed, wasNear;
        BoxCollider box;

        public static ShopButton Make(Transform parent, string name, Vector3 pos, Quaternion rot, Vector2 sizePx, float px, out RectTransform canvas)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var b = go.AddComponent<ShopButton>();
            canvas = VrUi.Canvas("Canvas", go.transform, sizePx, px);
            b.box = go.AddComponent<BoxCollider>();
            b.box.size = new Vector3(sizePx.x * px, sizePx.y * px, 0.04f);
            return b;
        }

        bool Active => (card == null || card.active) && (hero == null || hero.unlocked);

        void Start()
        {
            if (!animateIn) cooldown = 0.2f;   // przebudowane po zakupie - bez czekania na animacje
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            spawnT += dt;
            cooldown -= dt;

            // wejscie jak na PC: po kolei, z dolu
            float e = animateIn ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((spawnT - 0.1f - index * 0.12f) / 0.35f)) : 1f;

            // najblizsza reka
            float near = 9f;
            var gm = GameManager.I;
            if (gm && gm.hands != null)
                foreach (var h in gm.hands)
                    if (h) near = Mathf.Min(near, Vector3.Distance(box.ClosestPoint(h.position), h.position));

            bool close = near < 0.15f && e > 0.9f && Active;
            if (close && !wasNear) Haptics.Pulse(0.15f, 0.03f);
            wasNear = close;
            hover = Mathf.MoveTowards(hover, close ? 1f : 0f, dt * 8f);

            if (anim)
            {
                anim.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, e) * (1f + 0.06f * hover);
                anim.anchoredPosition = new Vector2(0f, (1f - e) * -60f);
                anim.Group().alpha = e;
            }
            card?.SetHover(hover);
            hero?.SetHover(hover);
            if (plateFrame) plateFrame.color = Color.Lerp(new Color(1f, 0.85f, 0.5f, 0.45f), new Color(1f, 0.95f, 0.8f, 1f), hover);

            if (near > 0.08f) armed = true;   // reka musi sie odsunac (tez po pojawieniu sie przycisku)
            if (armed && cooldown <= 0f && e > 0.9f && near < 0.03f)
            {
                armed = false;
                Press();
            }
        }

        /// <summary>Dotkniecie albo trafienie strzala.</summary>
        public void Press()
        {
            if (cooldown > 0f || onPress == null) return;
            cooldown = 0.35f;
            bool ok = onPress();
            Haptics.Pulse(ok ? 0.7f : 0.15f, ok ? 0.15f : 0.05f);
        }

        /// <summary>Plytka z napisem (VR): "Nastepna fala", "Losuj ponownie".</summary>
        public static ShopButton Plate(Transform parent, string name, string label, int price, bool primary, Vector3 pos, Quaternion rot, int index)
        {
            const float px = 0.0009f;
            var size = new Vector2(360f, 104f);
            var b = Make(parent, name, pos, rot, size, px, out var canvas);
            b.anim = UiKit.Rect("Anim", canvas);
            b.anim.Stretch();
            b.index = index;
            var bg = UiKit.Img(b.anim, "Bg", UiKit.Rounded, primary ? Color.white : new Color(0.06f, 0.05f, 0.08f, 0.9f), true);
            bg.rectTransform.Stretch();
            if (primary) bg.Gradient(new Color(1f, 0.82f, 0.42f), new Color(0.86f, 0.47f, 0.14f));
            b.plateFrame = UiKit.Img(b.anim, "Frame", UiKit.Frame, new Color(1f, 0.85f, 0.5f, 0.45f), true);
            b.plateFrame.rectTransform.Stretch();
            var t = UiKit.Txt(b.anim, "Label", label, 30, primary ? new Color(0.22f, 0.1f, 0.03f) : UiKit.Parchment, TextAnchor.MiddleCenter).Display();
            t.rectTransform.Stretch();
            if (price >= 0)
            {
                t.rectTransform.offsetMax = new Vector2(-92f, 0f);
                var gm = GameManager.I;
                bool afford = !gm || gm.Coins >= price;
                var coin = UiKit.CoinIcon(b.anim, 30f);
                coin.Place(new Vector2(1f, 0.5f), new Vector2(-70f, 0f), new Vector2(30f, 30f));
                UiKit.Txt(b.anim, "Price", price.ToString(), 28, afford ? UiKit.GoldLight : new Color(1f, 0.45f, 0.4f), TextAnchor.MiddleLeft).Display()
                    .rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-50f, 0f), new Vector2(60f, 40f), new Vector2(0f, 0.5f));
            }
            return b;
        }
    }

    /// <summary>
    /// VR: sklep miedzy falami - te same karty co na PC, zawieszone lukiem przed graczem
    /// (3 ulepszenia + naprawa wiezy), nizej "Losuj ponownie" i "Nastepna fala".
    /// </summary>
    public static class VrShop
    {
        const float Px = 0.0008f;      // metry na piksel karty (karta ~0.3 x 0.42 m)
        const float Radius = 0.6f;     // w zasiegu reki
        const float Step = 31f;        // stopnie miedzy kartami
        const float CardW = 370f;

        static GameObject panel;
        static Vector3 head, fwd;

        public static bool Visible => panel;

        /// <param name="headPos">pozycja glowy gracza</param>
        public static void Show(Vector3 headPos, Vector3 forward)
        {
            Hide();
            head = headPos;
            fwd = VrUi.Flat(forward);
            var gm = GameManager.I;
            if (gm) gm.ShopChanged += OnChanged;
            Build(true);
        }

        public static void Hide()
        {
            if (GameManager.I) GameManager.I.ShopChanged -= OnChanged;
            if (panel) Object.Destroy(panel);
            panel = null;
        }

        static void OnChanged()
        {
            if (panel) Build(false);
        }

        static void Build(bool animate)
        {
            var gm = GameManager.I;
            if (!gm) return;
            if (panel) Object.Destroy(panel);
            panel = new GameObject("VrShop");

            Vector3 center = head + Vector3.down * 0.3f;
            int n = gm.Shop.Count + 1;   // + naprawa
            for (int i = 0; i < n; i++)
            {
                float ang = (i - (n - 1) * 0.5f) * Step;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * fwd;
                var b = ShopButton.Make(panel.transform, "ShopCard_" + i, center + dir * Radius, Quaternion.LookRotation(dir),
                    new Vector2(CardW, UpgradeCard.Height), Px, out var canvas);
                UpgradeCard card;
                if (i < gm.Shop.Count)
                {
                    var s = gm.Shop[i];
                    card = UpgradeCard.Build(canvas, s.def, null, Vector2.zero, CardW, s.price, s.sold);
                    int k = i;
                    b.onPress = () => gm.Buy(k);
                }
                else
                {
                    card = UpgradeCard.BuildRepair(canvas, null, Vector2.zero, CardW, GameManager.RepairPrice, gm.TowerHp / gm.MaxHp);
                    b.onPress = gm.BuyRepair;
                }
                b.card = card;
                b.anim = card.anim;
                b.index = i;
                b.animateIn = animate;
                if (animate) card.anim.Group().alpha = 0f;
            }

            // dolny rzad: losuj ponownie + nastepna fala (nizej, blizej - w zasiegu reki)
            Vector3 side = Vector3.Cross(Vector3.up, fwd);
            Vector3 low = head + Vector3.down * 0.64f + fwd * 0.48f;
            ShopButton Plate(string name, string label, int price, bool primary, Vector3 p, int idx)
            {
                var pb = ShopButton.Plate(panel.transform, name, label, price, primary, p, Quaternion.LookRotation(p - head), idx);
                pb.animateIn = animate;
                if (animate) pb.anim.Group().alpha = 0f;
                return pb;
            }
            Plate("Reroll", "LOSUJ", gm.RerollPrice, false, low - side * 0.18f, n).onPress = gm.Reroll;
            Plate("Next", "NASTĘPNA FALA", -1, true, low + side * 0.18f, n + 1).onPress = () =>
            {
                gm.CloseShop();
                return true;
            };

            // naglowek dalej i wyzej - nad kartami: tytul, monety
            var hdr = VrUi.Canvas("Header", panel.transform, new Vector2(1200f, 220f), 0.0011f);
            hdr.position = head + fwd * 1.1f + Vector3.up * 0.08f;
            hdr.rotation = Quaternion.LookRotation(fwd);
            UiKit.Txt(hdr, "Title", "SKLEP", 64, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.GoldDark).Outlined(new Color(0.2f, 0.08f, 0.02f, 0.9f), 3f).Shadowed(5f, 0.5f)
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -6f), new Vector2(1200f, 86f), new Vector2(0.5f, 1f));
            string sub = "Fala " + gm.Wave + " odparta   ·   dotknij karty albo ją zestrzel";
            UiKit.Txt(hdr, "Sub", sub, 28, UiKit.Parchment, TextAnchor.MiddleCenter, true).Shadowed(2f, 0.7f)
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(1200f, 40f), new Vector2(0.5f, 1f));
            var coinsRow = UiKit.Rect("Coins", hdr);
            coinsRow.Place(new Vector2(0.5f, 1f), new Vector2(0f, -144f), new Vector2(400f, 60f), new Vector2(0.5f, 1f));
            var val = UiKit.Txt(coinsRow, "Val", gm.Coins.ToString(), 50, Color.white, TextAnchor.MiddleLeft).Display()
                .Gradient(UiKit.GoldLight, UiKit.Gold).Shadowed(3f, 0.6f);
            float vw = val.preferredWidth;
            float x0 = -(vw + 58f) * 0.5f;
            UiKit.CoinIcon(coinsRow, 46f).Place(new Vector2(0.5f, 0.5f), new Vector2(x0 + 23f, 0f), new Vector2(46f, 46f));
            val.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x0 + 58f, 0f), new Vector2(vw + 10f, 60f), new Vector2(0f, 0.5f));
        }
    }

    /// <summary>
    /// VR: trzy karty postaci po lewej stronie kuli startowej (w menu i po przegranej).
    /// Dotknij karty albo ja zestrzel, zeby wybrac postac - luk w dloni od razu sie zmienia.
    /// </summary>
    public class VrHeroPanel : MonoBehaviour
    {
        const float Px = 0.0007f, Radius = 0.62f, Step = 28f, FirstAngle = -40f, CardW = 380f;

        GameObject panel;
        GameState lastState = GameState.Menu;
        float stateT;

        void OnEnable() => Heroes.Changed += OnChanged;
        void OnDisable() => Heroes.Changed -= OnChanged;

        void OnChanged()
        {
            if (panel) Build(false);
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm) return;
            if (gm.State != lastState)
            {
                lastState = gm.State;
                stateT = 0f;
            }
            stateT += Time.unscaledDeltaTime;
            // po przegranej karty wracaja razem z kula startowa
            bool want = Platform.Ready && Platform.IsVR && !VrControls.Paused &&
                        (gm.State == GameState.Menu || (gm.State == GameState.GameOver && stateT > 3f));
            if (want && !panel) Build(true);
            else if (!want && panel)
            {
                Destroy(panel);
                panel = null;
            }
        }

        void Build(bool animate)
        {
            if (panel) Destroy(panel);
            var cam = Camera.main;
            var gm = GameManager.I;
            Vector3 head = cam ? cam.transform.position : new Vector3(0f, 10.6f, 1.6f);
            // przod = w strone kuli startowej (karty na lewo od niej)
            Vector3 fwd = gm && gm.startOrb ? VrUi.Flat(gm.startOrb.transform.position - head) : Vector3.forward;
            panel = new GameObject("VrHeroes");
            Vector3 center = head + Vector3.down * 0.3f;
            for (int i = 0; i < Heroes.All.Length; i++)
            {
                var h = Heroes.All[i];
                Vector3 dir = Quaternion.Euler(0f, FirstAngle - i * Step, 0f) * fwd;
                var b = ShopButton.Make(panel.transform, "Hero_" + h.id, center + dir * Radius, Quaternion.LookRotation(dir),
                    new Vector2(CardW, HeroCard.Height), Px, out var canvas);
                var hc = HeroCard.Build(canvas, h, null, Vector2.zero, CardW, true);
                b.hero = hc;
                b.anim = hc.c.anim;
                b.index = i;
                b.animateIn = animate;
                if (animate) hc.c.anim.Group().alpha = 0f;
                var id = h.id;
                Vector3 above = b.transform.position + Vector3.up * 0.28f;
                b.onPress = () => Pick(id, above);
            }
            var mid = Quaternion.Euler(0f, FirstAngle - Step, 0f) * fwd;
            var hdr = VrUi.Canvas("Header", panel.transform, new Vector2(700f, 90f), 0.0009f);
            hdr.position = center + mid * (Radius + 0.05f) + Vector3.up * 0.3f;
            hdr.rotation = Quaternion.LookRotation(mid);
            UiKit.Txt(hdr, "Title", "WYBIERZ POSTAĆ", 46, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.GoldDark).Outlined(new Color(0.2f, 0.08f, 0.02f, 0.9f), 2f).Shadowed(4f, 0.5f)
                .rectTransform.Stretch();
        }

        static bool Pick(HeroId id, Vector3 at)
        {
            var h = Heroes.Get(id);
            Vector3 ear = Camera.main ? Camera.main.transform.position : Vector3.zero;
            if (!Heroes.IsUnlocked(h))
            {
                Sfx.Play(Sfx.Id.UiClick, ear, 0.7f, 0.55f, 0f);
                FloatingText.Spawn(at, h.unlock, new Color(1f, 0.75f, 0.55f), 0.035f);
                return false;
            }
            if (Heroes.Current == h) return true;
            Heroes.Select(id);
            Sfx.Play(Sfx.Id.Upgrade, ear, 0.7f, 1.2f, 0f);
            Sfx.Play(Sfx.Id.Nock, ear, 0.8f, 1f, 0f);
            FloatingText.Spawn(at, h.bow + "!", h.color, 0.04f);
            return true;
        }
    }
}
