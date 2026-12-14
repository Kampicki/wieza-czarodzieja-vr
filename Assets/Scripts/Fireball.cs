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

        Vector3 vel;
        float charge, age;
        Goblin target;
        bool done;
        public static string LastHit = "";
        public static Vector3 ExplodedAt;
        public static float ExplodedAge;

        public void Launch(Vector3 velocity, float chargeAmount, Goblin homingTarget)
        {
            vel = velocity;
            charge = chargeAmount;
            target = homingTarget;
            transform.localScale = Vector3.one * (1f + 0.9f * charge);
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
            float r = 2.2f + 1.8f * charge;
            float dmg = 1f + 2.2f * charge;
            var hitSet = new HashSet<Goblin>();
            int kills = 0;
            foreach (var c in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Ignore))
            {
                var g = c.GetComponentInParent<Goblin>();
                if (g && hitSet.Add(g) && g.Hit(dmg, p)) kills++;
                var orb = c.GetComponentInParent<StartOrb>();
                if (orb) orb.Activate();
            }
            // fizyka na wszystkim co lata (martwe gobliny, mikstury)
            foreach (var c in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Ignore))
            {
                var rb = c.attachedRigidbody;
                if (rb && !rb.isKinematic && !rb.GetComponent<Potion>())
                    rb.AddExplosionForce(6f + 6f * charge, p, r, 1.2f, ForceMode.Impulse);
            }
            if (kills >= 2 && GameManager.I) GameManager.I.AddCombo(kills, p);

            if (explosionPrefab)
            {
                var ex = Instantiate(explosionPrefab, p, Quaternion.identity);
                ex.Setup(1f + charge * 0.8f);
            }
            Sfx.Play(Sfx.Id.Explosion, p, 1f, 1.1f - 0.3f * charge);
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
