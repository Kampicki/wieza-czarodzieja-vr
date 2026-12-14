using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Pocisk sterowany recznie (SphereCast co klatke) - nie przelatuje przez ziemie przy duzej predkosci.
    /// </summary>
    public class Fireball : MonoBehaviour
    {
        public float radius = 0.14f;
        public float gravityScale = 0.22f;
        public float life = 6f;
        public float homingDegPerSec = 80f;
        public Explosion explosionPrefab;
        public GameObject visualRoot;
        [HideInInspector] public bool isMeteor;

        float dmgMul = 1f, radiusMul = 1f;

        Vector3 vel;
        float charge, age;
        Goblin target;
        bool done;
        public static string LastHit = "";
        public static Vector3 ExplodedAt;
        public static float ExplodedAge;

        public void Launch(Vector3 velocity, float chargeAmount, Goblin homingTarget, float damageMul = 1f, float areaMul = 1f)
        {
            vel = velocity;
            charge = chargeAmount;
            target = homingTarget;
            dmgMul = damageMul;
            radiusMul = areaMul;
            transform.localScale = Vector3.one * (1f + 0.9f * charge) * Mathf.Lerp(0.75f, 1f, Mathf.Clamp01(dmgMul));
        }

        void Update()
        {
            if (done) return;
            float dt = Time.deltaTime;
            age += dt;
            if (age > life)
            {
                Explode(transform.position);
                return;
            }

            if (target && !target.IsDead && age > 0.05f)
            {
                Vector3 want = (target.AimPoint - transform.position).normalized * vel.magnitude;
                vel = Vector3.RotateTowards(vel, want, Mathf.Deg2Rad * homingDegPerSec * dt, 0f);
            }
            vel += Physics.gravity * gravityScale * dt;

            Vector3 step = vel * dt;
            float dist = step.magnitude;
            if (dist > 1e-5f)
            {
                float r = radius * transform.localScale.x;
                var hits = Physics.SphereCastAll(transform.position, r, step / dist, dist, ~0, QueryTriggerInteraction.Ignore);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (var h in hits)
                {
                    if (Ignore(h.collider)) continue;
                    Vector3 p = h.distance > 0f ? transform.position + step / dist * h.distance : transform.position;
                    LastHit = h.collider.name;
                    Explode(p);
                    return;
                }
            }
            transform.position += step;
            if (vel.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(vel);
        }

        static bool Ignore(Collider c)
        {
            if (c.GetComponentInParent<XROrigin>()) return true;
            if (c.GetComponentInParent<Fireball>()) return true;
            if (c.GetComponentInParent<Potion>()) return true;
            if (c.GetComponentInParent<PassThrough>()) return true;
            var g = c.GetComponentInParent<Goblin>();
            return g && g.IsDead;
        }

        void Explode(Vector3 p)
        {
            done = true;
            ExplodedAt = p;
            ExplodedAge = age;
            var gm = GameManager.I;
            var up = gm ? gm.Up : null;
            float r = (2.2f + 1.8f * charge) * radiusMul * (up != null ? up.RadiusMul : 1f);
            float dmg = (1f + 2.2f * charge) * dmgMul * (up != null ? up.DamageMul : 1f);
            bool crit = up != null && Random.value < up.CritChance;
            if (crit) dmg *= 2.5f;
            var hitSet = new HashSet<Goblin>();
            int kills = 0;
            bool chilled = false;
            UpgradeOrb bestOrb = null;
            float bestOrbD = float.MaxValue;
            foreach (var c in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Ignore))
            {
                var g = c.GetComponentInParent<Goblin>();
                if (g && hitSet.Add(g))
                {
                    if (g.Hit(dmg, p)) kills++;
                    else if (up != null)
                    {
                        if (up.BurnDps > 0f) g.Ignite(up.BurnDps, 3f);
                        if (up.FrostSlow > 0f) { g.Chill(up.FrostSlow, 3f); chilled = true; }
                    }
                }
                var orb = c.GetComponentInParent<StartOrb>();
                if (orb) orb.Activate();
                var uo = c.GetComponentInParent<UpgradeOrb>();
                if (uo)
                {
                    float d = (uo.transform.position - p).sqrMagnitude;
                    if (d < bestOrbD) { bestOrbD = d; bestOrb = uo; }
                }
            }
            if (bestOrb) bestOrb.Choose();
            if (up != null && up.ChainTargets > 0 && hitSet.Count > 0)
                kills += Lightning.Chain(p, hitSet, up.ChainTargets, dmg * 0.6f);
            if (chilled) Sfx.Play(Sfx.Id.Freeze, p, 0.6f);
            if (crit && hitSet.Count > 0 && gm) gm.Crit(p);
            // fizyka na wszystkim co lata (martwe gobliny, mikstury)
            foreach (var c in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Ignore))
            {
                var rb = c.attachedRigidbody;
                if (rb && !rb.isKinematic && !rb.GetComponent<Potion>())
                    rb.AddExplosionForce(6f + 6f * charge, p, r, 1.2f, ForceMode.Impulse);
            }
            if (kills >= 2 && gm) gm.AddCombo(kills, p);

            if (explosionPrefab)
            {
                var ex = Instantiate(explosionPrefab, p, Quaternion.identity);
                ex.Setup((1f + charge * 0.8f) * Mathf.Lerp(0.7f, 1f, Mathf.Clamp01(radiusMul)) * (isMeteor ? 1.6f : 1f));
            }
            if (isMeteor || charge > 0.85f) Sfx.Play(Sfx.Id.BigExplosion, p, 1f, isMeteor ? 0.85f : 1f);
            else Sfx.Play(Sfx.Id.Explosion, p, dmgMul < 0.9f ? 0.6f : 1f, 1.1f - 0.3f * charge);
            Haptics.Pulse(0.15f + 0.2f * charge, 0.06f);

            // zgas kule, pozwol dogasnac smudze
            if (visualRoot) visualRoot.SetActive(false);
            foreach (var l in GetComponentsInChildren<Light>()) l.enabled = false;
            foreach (var ps in GetComponentsInChildren<ParticleSystem>())
                ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            foreach (var tr in GetComponentsInChildren<TrailRenderer>()) tr.emitting = false;
            Destroy(gameObject, 1.5f);
        }
    }
}
