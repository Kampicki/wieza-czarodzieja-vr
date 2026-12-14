using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Drewniana tablica na wiezy + duzy napis nad polem bitwy.
    /// Wszystkie elementy tworzy skrypt budujacy scene (WizardTowerBuilder).
    /// </summary>
    public class HudBoard : MonoBehaviour
    {
        public TextMesh waveText, scoreText, bestText, hpText, manaText;
        public Transform hpFill, manaFill;
        public Renderer hpFillRenderer;
        public TextMesh bigText, subText;
        public GameObject menuInfo;
        public GameObject boardRoot;

        float msgTimer, msgDuration, damageFlash;
        Color bigColor = new Color(1f, 0.86f, 0.45f);
        Color subColor = new Color(1f, 1f, 1f);
        MaterialPropertyBlock mpb;

        void Awake() => mpb = new MaterialPropertyBlock();

        void Update()
        {
            var gm = GameManager.I;
            if (!gm) return;

            float hp = gm.TowerHp / gm.maxTowerHp;
            float mana = gm.Mana / gm.maxMana;
            if (hpFill) hpFill.localScale = new Vector3(Mathf.Max(0.001f, hp), 1f, 1f);
            if (manaFill) manaFill.localScale = new Vector3(Mathf.Max(0.001f, mana), 1f, 1f);
            if (hpText) hpText.text = "Wieża  " + Mathf.CeilToInt(gm.TowerHp);
            if (manaText) manaText.text = "Mana  " + Mathf.FloorToInt(gm.Mana);
            if (waveText) waveText.text = gm.State == GameState.Menu ? "Fala  -" : "Fala  " + gm.Wave;
            if (scoreText) scoreText.text = "Wynik  " + gm.Score;
            if (bestText) bestText.text = "Rekord  " + gm.Best;

            damageFlash = Mathf.MoveTowards(damageFlash, 0f, Time.deltaTime * 3f);
            if (hpFillRenderer)
            {
                Color c = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), new Color(0.3f, 0.9f, 0.3f), hp);
                c = Color.Lerp(c, Color.white, damageFlash);
                hpFillRenderer.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c);
                hpFillRenderer.SetPropertyBlock(mpb);
            }

            if (msgDuration > 0f)
            {
                msgTimer += Time.deltaTime;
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
            Sticky("Wieża Czarodzieja", "Dotknij magicznej kuli, aby zacząć");
        }

        public void ShowPlaying()
        {
            if (menuInfo) menuInfo.SetActive(false);
        }

        public void ShowGameOver(bool record)
        {
            var gm = GameManager.I;
            Sticky("Wieża padła!", (record ? "NOWY REKORD!  " : "") + "Wynik: " + gm.Score + "   Fala: " + gm.Wave +
                                   "\nDotknij kuli, aby zagrać jeszcze raz");
            if (menuInfo) menuInfo.SetActive(!Platform.Ready || Platform.IsVR);
        }

        public void FlashDamage() => damageFlash = 1f;
    }
}
