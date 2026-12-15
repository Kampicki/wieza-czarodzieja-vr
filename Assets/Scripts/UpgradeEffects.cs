using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Efekty ulepszen dzialajace same z siebie: meteory i ognisty duch.
    /// </summary>
    public class UpgradeEffects : MonoBehaviour
    {
        float meteorT, spiritT, orbitA;
        GameObject spirit;

        void Update()
        {
            var gm = GameManager.I;
            if (!gm) return;
            bool playing = gm.State == GameState.Playing && !gm.InShop;
            var up = gm.Up;

            // ---- meteory
            if (playing && up.MeteorInterval > 0f)
            {
                meteorT += Time.deltaTime;
                if (meteorT >= up.MeteorInterval)
                {
                    var t = BestCluster(gm);
                    if (t) { Meteor(gm, t); meteorT = 0f; }
                }
            }
            else meteorT = 0f;

            // ---- ognisty duch
            bool wantSpirit = gm.State == GameState.Playing && up.SpiritInterval > 0f;
            if (wantSpirit && !spirit) spirit = MakeSpirit(gm);
            if (!wantSpirit && spirit) { Destroy(spirit); spirit = null; }
            if (spirit)
            {
                var cam = Camera.main;
                Vector3 anchor = cam ? cam.transform.position : Vector3.up * 10f;
                orbitA += Time.deltaTime * 35f;
                Vector3 fwd = cam ? Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized : Vector3.forward;
                if (fwd.sqrMagnitude < 0.1f) fwd = Vector3.forward;
                // krazy przed graczem, lekko z boku i u gory - widac go, ale nie zaslania
                Vector3 side = Vector3.Cross(Vector3.up, fwd);
                float a = Mathf.Sin(orbitA * Mathf.Deg2Rad) * 1.2f;
                Vector3 target = anchor + fwd * 2.4f + side * (1.9f + a * 0.4f) + Vector3.up * (1.1f + Mathf.Sin(Time.time * 2f) * 0.15f);
                spirit.transform.position = Vector3.Lerp(spirit.transform.position, target, Time.deltaTime * 3f);

                if (playing)
                {
                    spiritT += Time.deltaTime;
                    if (spiritT >= up.SpiritInterval)
                    {
                        var g = Nearest(gm, spirit.transform.position, 45f);
                        if (g) { SpiritShot(gm, spirit.transform.position, g); spiritT = 0f; }
                    }
                }
            }
        }

        /// <summary>Tylko gobliny blizej niz tyle od wiezy - katapulta nie rozbija ich przy wylocie jaskini.</summary>
        const float MeteorRange = 42f;

        static Goblin BestCluster(GameManager gm)
        {
            Goblin best = null;
            int bestN = -1;
            Vector3 c = gm.towerCenter ? gm.towerCenter.position : Vector3.zero;
            foreach (var g in gm.Goblins)
            {
                if (!g || g.IsDead) continue;
                Vector3 d = g.transform.position - c;
                if (d.x * d.x + d.z * d.z > MeteorRange * MeteorRange) continue;
                int n = 0;
                foreach (var o in gm.Goblins)
                    if (o && !o.IsDead && (o.transform.position - g.transform.position).sqrMagnitude < 16f) n++;
                if (g.isBoss) n += 3;
                if (n > bestN) { bestN = n; best = g; }
            }
            return best;
        }

        static Goblin Nearest(GameManager gm, Vector3 from, float max)
        {
            Goblin best = null;
            float bd = max * max;
            foreach (var g in gm.Goblins)
            {
                if (!g || g.IsDead) continue;
                float d = (g.AimPoint - from).sqrMagnitude;
                // bombowce maja pierwszenstwo
                if (g.isBomber) d *= 0.3f;
                if (d < bd) { bd = d; best = g; }
            }
            return best;
        }

        static void Meteor(GameManager gm, Goblin target)
        {
            if (!gm.fireballPrefab) return;
            Vector3 aim = target.transform.position;
            Vector3 from = aim + new Vector3(Random.Range(-10f, 10f), 55f, Random.Range(-10f, 10f));
            var fb = Instantiate(gm.fireballPrefab, from, Quaternion.LookRotation(aim - from));
            fb.isMeteor = true;
            fb.Launch((aim - from).normalized * 45f, 1f, target, 1.6f, 1.35f);
            fb.transform.localScale *= 1.8f;
            Sfx.Play(Sfx.Id.Cast, aim + Vector3.up * 20f, 1f, 0.6f, 0.6f);
        }

        static void SpiritShot(GameManager gm, Vector3 from, Goblin g)
        {
            if (!gm.fireballPrefab) return;
            Vector3 delta = g.AimPoint - from;
            float speed = 30f;
            float t = Mathf.Max(0.05f, delta.magnitude / speed);
            Vector3 v = delta / t - 0.5f * Physics.gravity * gm.fireballPrefab.gravityScale * t;
            var fb = Instantiate(gm.fireballPrefab, from, Quaternion.LookRotation(v));
            fb.Launch(v, 0.15f, g, 0.8f, 0.6f);
            Sfx.Play(Sfx.Id.Cast, from, 0.35f, 1.4f, 0.5f);
        }

        static GameObject MakeSpirit(GameManager gm)
        {
            if (!gm.fireballPrefab) return null;
            var fb = Instantiate(gm.fireballPrefab);
            fb.name = "FireSpirit";
            fb.enabled = false;               // tylko wyglad kuli ognia
            foreach (var c in fb.GetComponentsInChildren<Collider>()) Destroy(c);
            fb.transform.localScale = Vector3.one * 2.2f;
            var cam = Camera.main;
            fb.transform.position = cam ? cam.transform.position + Vector3.up * 3f : Vector3.up * 12f;
            foreach (var l in fb.GetComponentsInChildren<Light>()) { l.range *= 2f; }
            return fb.gameObject;
        }
    }

    /// <summary>Lancuch piorunow - przeskakuje z wybuchu na kolejne gobliny.</summary>
    public static class Lightning
    {
        public static int Chain(Vector3 from, HashSet<Goblin> already, int count, float dmg)
        {
            var gm = GameManager.I;
            if (!gm) return 0;
            int kills = 0;
            Vector3 cur = from;
            for (int i = 0; i < count; i++)
            {
                Goblin best = null;
                float bd = 11f * 11f;
                foreach (var g in gm.Goblins)
                {
                    if (!g || g.IsDead || already.Contains(g)) continue;
                    float d = (g.AimPoint - cur).sqrMagnitude;
                    if (d < bd) { bd = d; best = g; }
                }
                if (!best) break;
                already.Add(best);
                Bolt(gm, cur, best.AimPoint);
                if (best.Hit(dmg, cur)) kills++;
                cur = best.AimPoint;
            }
            if (kills > 0 || count > 0) Sfx.Play(Sfx.Id.Lightning, from, 0.7f, Random.Range(0.9f, 1.15f));
            return kills;
        }

        static void Bolt(GameManager gm, Vector3 a, Vector3 b)
        {
            var go = new GameObject("Bolt");
            var lr = go.AddComponent<LineRenderer>();
            int seg = 10;
            lr.positionCount = seg + 1;
            Vector3 dir = b - a;
            Vector3 n1 = Vector3.Cross(dir, Vector3.up).normalized;
            Vector3 n2 = Vector3.Cross(dir, n1).normalized;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg;
                Vector3 p = Vector3.Lerp(a, b, t);
                if (i > 0 && i < seg)
                {
                    float amp = Mathf.Sin(t * Mathf.PI) * Mathf.Min(1.2f, dir.magnitude * 0.12f);
                    p += n1 * Random.Range(-amp, amp) + n2 * Random.Range(-amp, amp);
                }
                lr.SetPosition(i, p);
            }
            lr.widthMultiplier = 0.16f;
            lr.numCapVertices = 2;
            if (gm.fxMaterial) lr.sharedMaterial = gm.fxMaterial;
            var col = new Color(0.65f, 0.9f, 1f);
            lr.startColor = col;
            lr.endColor = col;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var light = new GameObject("L").AddComponent<Light>();
            light.transform.SetParent(go.transform, false);
            light.transform.position = b;
            light.color = col;
            light.range = 6f;
            light.intensity = 4f;
            go.AddComponent<BoltFade>();
        }
    }

    public class BoltFade : MonoBehaviour
    {
        float t;
        LineRenderer lr;
        Light l;

        void Awake()
        {
            lr = GetComponent<LineRenderer>();
            l = GetComponentInChildren<Light>();
        }

        void Update()
        {
            t += Time.deltaTime / 0.3f;
            float a = 1f - t;
            if (lr) lr.widthMultiplier = 0.16f * a;
            if (l) l.intensity = 4f * a;
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
