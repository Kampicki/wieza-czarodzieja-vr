using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace WizardTower
{
    /// <summary>
    /// VR: wybor ulepszenia - te same karty co na PC, zawieszone lukiem przed graczem.
    /// Dotknij karty reka albo ja zestrzel.
    /// </summary>
    public class UpgradeOrb : MonoBehaviour
    {
        const float Px = 0.0008f;      // metry na piksel karty (karta ~0.3 x 0.42 m)
        const float Radius = 0.6f;     // w zasiegu reki
        const float Step = 31f;        // stopnie miedzy kartami

        public UpgradeType type;
        int index;
        float spawnT, cooldown = 0.6f, hover;
        bool wasNear;
        UpgradeCard card;
        BoxCollider box;

        static GameObject panel;
        static readonly List<UpgradeOrb> Active = new List<UpgradeOrb>();

        /// <param name="head">pozycja glowy gracza</param>
        public static void ShowChoices(List<UpgradeDef> defs, Vector3 head, Vector3 forward)
        {
            HideAll();
            forward = VrUi.Flat(forward);
            panel = new GameObject("VrUpgradePanel");
            Vector3 center = head + Vector3.down * 0.3f;
            for (int i = 0; i < defs.Count; i++)
            {
                float ang = (i - (defs.Count - 1) * 0.5f) * Step;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * forward;
                Make(defs[i], i, center + dir * Radius, dir);
            }

            // naglowek dalej i wyzej - nad kartami
            var hdr = VrUi.Canvas("Header", panel.transform, new Vector2(1200f, 170f), 0.0011f);
            hdr.position = head + forward * 1.1f + Vector3.up * 0.05f;
            hdr.rotation = Quaternion.LookRotation(forward);
            UiKit.Txt(hdr, "Title", "WYBIERZ ULEPSZENIE", 60, Color.white, TextAnchor.MiddleCenter).Display()
                .Gradient(UiKit.GoldLight, UiKit.GoldDark).Outlined(new Color(0.2f, 0.08f, 0.02f, 0.9f), 3f).Shadowed(5f, 0.5f)
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(1200f, 90f), new Vector2(0.5f, 1f));
            var gm = GameManager.I;
            string sub = (gm ? "Fala " + gm.Wave + " odparta   ·   " : "") + "dotknij karty albo ją zestrzel";
            UiKit.Txt(hdr, "Sub", sub, 28, UiKit.Parchment, TextAnchor.MiddleCenter, true).Shadowed(2f, 0.7f)
                .rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(1200f, 44f), new Vector2(0.5f, 1f));
        }

        public static void HideAll()
        {
            foreach (var o in Active.ToArray()) if (o) Destroy(o.gameObject);
            Active.Clear();
            if (panel) Destroy(panel);
            panel = null;
        }

        static void Make(UpgradeDef d, int idx, Vector3 pos, Vector3 dir)
        {
            var go = new GameObject("UpgradeCard_" + d.type);
            go.transform.SetParent(panel.transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(dir);
            var orb = go.AddComponent<UpgradeOrb>();
            orb.type = d.type;
            orb.index = idx;

            const float w = 370f;
            var canvas = VrUi.Canvas("Canvas", go.transform, new Vector2(w, UpgradeCard.Height), Px);
            orb.card = UpgradeCard.Build(canvas, d, null, Vector2.zero, w);
            orb.card.anim.Group().alpha = 0f;

            orb.box = go.AddComponent<BoxCollider>();
            orb.box.size = new Vector3(w * Px, UpgradeCard.Height * Px, 0.04f);
            Active.Add(orb);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            spawnT += dt;
            cooldown -= dt;

            // wejscie jak na PC: po kolei, z dolu
            float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((spawnT - 0.1f - index * 0.12f) / 0.35f));

            // najblizsza reka
            float near = 9f;
            var gm = GameManager.I;
            if (gm && gm.hands != null)
                foreach (var h in gm.hands)
                    if (h) near = Mathf.Min(near, Vector3.Distance(box.ClosestPoint(h.position), h.position));

            bool close = near < 0.15f && e > 0.9f;
            if (close && !wasNear) Haptics.Pulse(0.15f, 0.03f);
            wasNear = close;
            hover = Mathf.MoveTowards(hover, close ? 1f : 0f, dt * 8f);

            card.anim.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, e) * (1f + 0.06f * hover);
            card.anim.anchoredPosition = new Vector2(0f, (1f - e) * -60f);
            card.anim.Group().alpha = e;
            card.SetHover(hover);

            if (cooldown <= 0f && e > 0.9f && near < 0.03f) Choose();
        }

        public void Choose()
        {
            var gm = GameManager.I;
            if (!gm || cooldown > 0f || !gm.ChoosingUpgrade) return;
            Haptics.Pulse(0.7f, 0.2f);
            gm.ChooseUpgrade(type);
        }
    }
}
