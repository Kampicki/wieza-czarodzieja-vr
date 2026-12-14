using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Magiczna kula: dotknij jej dlonia/rozdzka albo trafic kula ognia, zeby zaczac gre.
    /// </summary>
    public class StartOrb : MonoBehaviour
    {
        public GameObject visual;
        public float touchRadius = 0.25f;
        float scale = 1f, target = 1f, cooldown;

        void Update()
        {
            scale = Mathf.MoveTowards(scale, target, Time.deltaTime * 3f);
            if (visual)
            {
                visual.transform.localScale = Vector3.one * scale;
                visual.SetActive(scale > 0.01f);
            }
            cooldown -= Time.deltaTime;

            var gm = GameManager.I;
            if (!gm || target < 0.5f || gm.State == GameState.Playing || cooldown > 0f) return;
            if (gm.hands == null) return;
            foreach (var h in gm.hands)
            {
                if (h && Vector3.Distance(h.position, transform.position) < touchRadius)
                {
                    Activate();
                    return;
                }
            }
        }

        public void Activate()
        {
            var gm = GameManager.I;
            if (!gm || target < 0.5f || gm.State == GameState.Playing || cooldown > 0f) return;
            cooldown = 1f;
            Haptics.Pulse(0.7f, 0.2f);
            gm.StartGame();
        }

        public void Hide()
        {
            target = 0f;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        public void Show()
        {
            target = 1f;
            cooldown = 0.5f;
            foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = true;
        }
    }
}
