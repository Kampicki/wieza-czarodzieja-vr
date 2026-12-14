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
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!gm) return;

            if (waveText) waveText.text = gm.State == GameState.Menu ? "-" : gm.Wave.ToString();
            if (scoreText) scoreText.text = gm.Score.ToString();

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

        public void ShowMenu()
        {
            if (menuInfo) menuInfo.SetActive(!Platform.Ready || Platform.IsVR);
            Sticky("Wieża Łucznika", "Dotknij kuli albo ją zestrzel, aby zacząć");
        }

        public void ShowPlaying()
        {
            if (menuInfo) menuInfo.SetActive(false);
        }

        public void ShowGameOver(bool record)
        {
            var gm = GameManager.I;
            Sticky("Wieża padła", (record ? "Nowy rekord!   " : "") + "Wynik " + gm.Score + "   Fala " + gm.Wave +
                                  "\nDotknij kuli, aby zagrać jeszcze raz");
            if (menuInfo) menuInfo.SetActive(!Platform.Ready || Platform.IsVR);
        }

        public void FlashDamage() => damageFlash = 1f;
    }
}
