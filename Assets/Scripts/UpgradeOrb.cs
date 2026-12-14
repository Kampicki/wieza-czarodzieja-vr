using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// VR: wybor ulepszenia - trzy swiecace kule przed graczem. Dotknij kuli rozdzka/dlonia albo traf ja kula ognia.
    /// </summary>
    public class UpgradeOrb : MonoBehaviour
    {
        public UpgradeType type;
        float spawnT, cooldown = 0.6f;
        Vector3 basePos;

        static readonly List<UpgradeOrb> Active = new List<UpgradeOrb>();

        public static void ShowChoices(List<UpgradeDef> defs, Vector3 center, Vector3 forward)
        {
            HideAll();
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.1f) forward = Vector3.forward;
            for (int i = 0; i < defs.Count; i++)
            {
                float ang = (i - (defs.Count - 1) * 0.5f) * 38f;
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * forward;
                var pos = center + dir * 0.85f;
                Make(defs[i], pos, center);
            }
        }

        public static void HideAll()
        {
            foreach (var o in Active.ToArray()) if (o) Destroy(o.gameObject);
            Active.Clear();
        }

        static void Make(UpgradeDef d, Vector3 pos, Vector3 lookFrom)
        {
            var go = new GameObject("UpgradeOrb_" + d.type);
            go.transform.position = pos;
            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.14f;
            var orb = go.AddComponent<UpgradeOrb>();
            orb.type = d.type;
            orb.basePos = pos;
            Active.Add(orb);

            var vis = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.Destroy(vis.GetComponent<Collider>());
            vis.transform.SetParent(go.transform, false);
            vis.transform.localScale = Vector3.one * 0.2f;
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh)
            {
                var m = new Material(sh);
                m.SetColor("_BaseColor", d.color);
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", d.color * 0.85f);
                vis.GetComponent<MeshRenderer>().sharedMaterial = m;
            }
            var l = new GameObject("Light").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.color = d.color;
            l.range = 1.5f;
            l.intensity = 1.2f;

            var gm = GameManager.I;
            int next = gm ? gm.Up.Level(d.type) + 1 : 1;
            var label = new GameObject("Label").transform;
            label.SetParent(go.transform, false);
            label.localPosition = Vector3.up * 0.2f;
            Vector3 away = pos - lookFrom; away.y = 0f;
            label.rotation = Quaternion.LookRotation(away.sqrMagnitude > 0.001f ? away.normalized : Vector3.forward);
            var title = TextUtil.Make(label, d.name + (d.max > 1 ? "  " + next + "/" + d.max : ""), 0.045f, Color.Lerp(d.color, Color.white, 0.45f), TextAnchor.LowerCenter, true);
            title.transform.localPosition = new Vector3(0f, 0.06f, 0f);
            var desc = TextUtil.Make(label, Plain(d.desc(next)), 0.026f, new Color(1f, 1f, 1f, 0.85f), TextAnchor.LowerCenter);
            desc.transform.localPosition = Vector3.zero;
        }

        static string Plain(string s) => s.Replace("<b>", "").Replace("</b>", "");

        void Update()
        {
            spawnT += Time.deltaTime;
            cooldown -= Time.deltaTime;
            float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(spawnT / 0.4f));
            transform.localScale = Vector3.one * s;
            transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 2f + basePos.x * 3f) * 0.03f;

            var gm = GameManager.I;
            if (!gm || cooldown > 0f || gm.hands == null) return;
            foreach (var h in gm.hands)
                if (h && Vector3.Distance(h.position, transform.position) < 0.2f)
                {
                    Choose();
                    return;
                }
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
