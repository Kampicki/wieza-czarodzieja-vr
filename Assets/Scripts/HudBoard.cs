using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Drewniana tablica na wiezy (fala i wynik) + duzy napis nad polem bitwy.
    /// Wszystkie elementy tworzy skrypt budujacy scene (WizardTowerBuilder).
    /// Stanu wiezy nie ma na tablicy - widac go po samej wiezy (TowerFire).
    /// </summary>
    public class HudBoard : MonoBehaviour
    {
        public TextMesh waveText, scoreText;
        [Tooltip("Pasek doswiadczenia na tablicy (skalowany w osi X) i napis z poziomem")]
        public Transform xpBar;
        public TextMesh levelText;
        public TextMesh bigText, subText;
        public GameObject menuInfo;
        public GameObject boardRoot;
        [Tooltip("Czcionki napisow w swiecie (tablica, kule ulepszen, liczby obrazen)")]
        public Font bodyFont, titleFont;

        float msgTimer, msgDuration, damageFlash;
        readonly Color bigColor = new Color(1f, 0.86f, 0.45f);
        readonly Color subColor = new Color(1f, 0.97f, 0.9f);
        readonly Color numColor = new Color(0.98f, 0.92f, 0.75f);

        void Awake()
        {
            if (bodyFont) TextUtil.Body = bodyFont;
            if (titleFont) TextUtil.Title = titleFont;
            // tablica: zamiast wyniku sa monety
            var root = boardRoot ? boardRoot.transform : transform;
            foreach (var tm in root.GetComponentsInChildren<TextMesh>(true))
            {
                if (tm.text == "WYNIK") tm.text = "MONETY";
                if (tm.text == "FALA") tm.text = "FALA  (z " + WaveDefs.Total + ")";
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm) return;
            if (!controlsBuilt && Platform.Ready && Platform.IsVR) BuildControlsCard();

            if (waveText) waveText.text = gm.State == GameState.Menu ? "-" : Mathf.Max(1, gm.Wave).ToString();
            if (xpBar) xpBar.localScale = new Vector3(Mathf.Max(0.001f, gm.XpFrac), 1f, 1f);
            if (levelText)
                levelText.text = "POZIOM " + gm.Level + "   " + gm.Xp + " / " + gm.XpToNext + " XP" + (gm.Picks > 0 ? "   -   ulepszenie po fali!" : "");
            if (scoreText) scoreText.text = gm.Coins.ToString();

            // trafienie w wieze: liczby na tablicy na chwile czerwienieja
            damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.unscaledDeltaTime * 2.5f);
            var nc = Color.Lerp(numColor, new Color(1f, 0.3f, 0.2f), damageFlash);
            if (waveText) waveText.color = nc;
            if (scoreText) scoreText.color = nc;

            // czas bez skalowania: napis "Pauza" ma byc widoczny, gdy gra stoi
            if (msgDuration > 0f)
            {
                msgTimer += Time.unscaledDeltaTime;
                float a = Mathf.Clamp01(msgTimer / 0.25f) * Mathf.Clamp01((msgDuration - msgTimer) / 0.5f);
                SetAlpha(a);
                if (msgTimer >= msgDuration)
                {
                    msgDuration = 0f;
                    SetAlpha(0f);
                }
            }
        }

        void SetAlpha(float a)
        {
            if (bigText) { var c = bigColor; c.a = a; bigText.color = c; }
            if (subText) { var c = subColor; c.a = a; subText.color = c; }
        }

        public void Message(string big, string sub, float duration)
        {
            if (bigText) bigText.text = big;
            if (subText) subText.text = sub;
            msgTimer = 0f;
            msgDuration = duration;
        }

        void Sticky(string big, string sub)
        {
            if (bigText) bigText.text = big;
            if (subText) subText.text = sub;
            msgDuration = 0f;
            SetAlpha(1f);
        }

        bool controlsBuilt;

        /// <summary>VR: karta "sterowanie" nad kula startowa - z ikonami przyciskow kontrolera.</summary>
        void BuildControlsCard()
        {
            if (controlsBuilt || !menuInfo || !Platform.IsVR) return;
            controlsBuilt = true;
            foreach (var r in menuInfo.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
            var canvas = VrUi.Canvas("Controls", menuInfo.transform, new Vector2(640f, 220f), 0.00085f);
            canvas.localPosition = new Vector3(0f, 0.1f, 0f);
            var card = UiKit.Card(canvas, "Card", new Vector2(620f, 200f), Vector2.zero, new Vector2(0.5f, 0.5f));
            UiKit.Txt(card, "Title", "STEROWANIE", 20, UiKit.GoldLight, TextAnchor.MiddleLeft).Display()
                .rectTransform.Place(new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(400f, 30f), new Vector2(0f, 0.5f));
            UiKit.Txt(card, "Bow", "Łuk trzymasz w lewej ręce", 20, new Color(1f, 1f, 1f, 0.6f), TextAnchor.MiddleRight)
                .rectTransform.Place(new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(360f, 30f), new Vector2(1f, 0.5f));
            UiKit.HintRow(card, "SPUST", true, "prawą ręką złap cięciwę, naciągnij i puść", new Vector2(0f, 1f), new Vector2(30f, -88f), 40f, 22);
            UiKit.HintRow(card, "MENU", true, "pauza", new Vector2(0f, 1f), new Vector2(30f, -146f), 40f, 22);
        }

        public void ShowMenu()
        {
            BuildControlsCard();
            if (menuInfo) menuInfo.SetActive(!Platform.Ready || Platform.IsVR);
            Sticky("Wieża Łucznika", "Po lewej wybierz postać, potem dotknij kuli albo ją zestrzel");
        }

        public void ShowPlaying()
        {
            if (menuInfo) menuInfo.SetActive(false);
            Message("", "", 0.01f);   // zdejmij napis z menu (Wieza Lucznika / dotknij kuli)
        }

        public void ShowGameOver(bool record)
        {
            var gm = GameManager.I;
            string unlocked = gm.NewHeroes.Count > 0 ? "   Nowa postać: " + gm.NewHeroes[0].name + "!" : "";
            Sticky(gm.Won ? "Zwycięstwo!" : "Wieża padła", (gm.Won ? "Wszystkie " + WaveDefs.Total + " fal odparte!   " : "") + (record ? "Nowy rekord!   " : "") + "Przetrwane fale " + gm.WavesCleared + "   Monety " + gm.CoinsEarned + unlocked +
                                  "\nWybierz postać po lewej i dotknij kuli, aby zagrać jeszcze raz");
            if (menuInfo) menuInfo.SetActive(!Platform.Ready || Platform.IsVR);
        }

        public void FlashDamage() => damageFlash = 1f;
    }
}
