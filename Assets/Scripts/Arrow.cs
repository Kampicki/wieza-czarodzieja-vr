using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Strzala. Lot balistyczny liczony recznie (SphereCast od grotu co klatke), wbija sie w gobliny i ziemie.
    /// Trafienie w glowe = mnoznik obrazen. Ulepszenia: przebicie, ogien, lod, piorun, wybuchowe groty.
    /// Poczatek obiektu = nasadka (tyl), grot jest na +Z w odleglosci <see cref="length"/>.
    /// </summary>
    public class Arrow : MonoBehaviour
    {
        public float length = 0.78f;
        public float radius = 0.06f;
        public float gravityScale = 0.55f;
        public float life = 7f;
        public float homingDegPerSec = 28f;
        public TrailRenderer trail;
        public Light glow;

        public static string LastHit = "";
        public static int Fired;

        Vector3 vel;
        float power, dmgMul = 1f, age;
        int pierceLeft, kills;
        bool flying, done;
        Goblin homing;
        readonly HashSet<Goblin> hitSet = new HashSet<Goblin>();

        public bool Flying => flying;
        public Vector3 Tip => transform.position + transform.forward * length;

        static readonly Color FireCol = new Color(1f, 0.45f, 0.1f), IceCol = new Color(0.5f, 0.85f, 1f),
            BoltCol = new Color(0.65f, 0.75f, 1f), PlainCol = new Color(1f, 0.95f, 0.85f);

        /// <summary>Wystrzal. velocity = predkosc grotu, power 0..1 = sila naciagniecia.</summary>
        public void Launch(Vector3 velocity, float power01, float damageMul = 1f, Goblin target = null)
        {
            transform.SetParent(null, true);
            vel = velocity;
            power = Mathf.Clamp01(power01);
            dmgMul = damageMul;
            homing = target;
            flying = true;
            age = 0f;
            Fired++;
            var gm = GameManager.I;
            var up = gm ? gm.Up : null;
            pierceLeft = up != null ? up.Pierce : 0;
            if (vel.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(vel);

            Color c = PlainCol;
            if (up != null)
            {
                if (up.BurnDps > 0f) c = FireCol;
                else if (up.FrostSlow > 0f) c = IceCol;
                else if (up.ChainTargets > 0) c = BoltCol;
            }
            if (trail)
            {
                trail.Clear();
                trail.emitting = true;
                bool magic = c != PlainCol;
                trail.startColor = new Color(c.r, c.g, c.b, magic ? 0.9f : 0.35f);
                trail.endColor = new Color(c.r, c.g, c.b, 0f);
                trail.widthMultiplier = magic ? 1.6f : 1f;
            }
            if (glow)
            {
                glow.enabled = c != PlainCol;
                glow.color = c;
            }
        }

        void Update()
        {
            if (!flying || done) return;
            float dt = Time.deltaTime;
            age += dt;
            if (age > life)
            {
                Destroy(gameObject);
                return;
            }

            if (homing && !homing.IsDead && age > 0.04f)
            {
                Vector3 want = (homing.AimPoint - Tip).normalized * vel.magnitude;
                vel = Vector3.RotateTowards(vel, want, Mathf.Deg2Rad * homingDegPerSec * dt, 0f);
            }
            vel += Physics.gravity * gravityScale * dt;

            Vector3 step = vel * dt;
            float dist = step.magnitude;
            if (dist < 1e-5f) return;
            Vector3 dir = step / dist;
            Vector3 tip = Tip;
            var hits = Physics.SphereCastAll(tip, radius, dir, dist, ~0, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var h in hits)
            {
                if (Ignore(h.collider)) continue;
                Vector3 p = h.distance > 0f ? tip + dir * h.distance : tip;
                LastHit = h.collider.name;
                if (OnHit(h.collider, p, dir)) return;
            }
            transform.position += step;
            transform.rotation = Quaternion.LookRotation(vel);
        }

        bool Ignore(Collider c)
        {
            if (c.GetComponentInParent<XROrigin>()) return true;
            if (c.GetComponentInParent<Arrow>()) return true;
            if (c.GetComponentInParent<Fireball>()) return true;
            if (c.GetComponentInParent<PassThrough>()) return true;
            var g = c.GetComponentInParent<Goblin>();
            return g && (g.IsDead || hitSet.Contains(g));
        }

        /// <summary>Zwraca true, gdy strzala sie zatrzymala.</summary>
        bool OnHit(Collider col, Vector3 p, Vector3 dir)
        {
            var gm = GameManager.I;
            var g = col.GetComponentInParent<Goblin>();
            if (g)
            {
                hitSet.Add(g);
                bool killed = DamageGoblin(g, p, out bool headPop);
                if (pierceLeft > 0)
                {
                    pierceLeft--;
                    vel *= 0.85f;
                    return false;   // leci dalej przez goblina
                }
                // strzal w glowe, ktory zabil: glowa odlatuje razem ze strzala
                Stick(p, dir, headPop && g.HeadPart ? g.HeadPart : col.transform);
                return true;
            }
            var orb = col.GetComponentInParent<StartOrb>();
            if (orb)
            {
                orb.Activate();
                Finish();
                return true;
            }
            var uo = col.GetComponentInParent<UpgradeOrb>();
            if (uo)
            {
                uo.Choose();
                Finish();
                return true;
            }
            // ziemia, mur, drzewo...
            var up = gm ? gm.Up : null;
            if (up != null && up.BlastRadius > 0f) Blast(p, BaseDamage() * 0.6f);
            Sfx.Play(Sfx.Id.ArrowHit, p, 0.55f, Random.Range(0.9f, 1.15f));
            Stick(p, dir, col.attachedRigidbody ? col.transform : null);
            return true;
        }

        float BaseDamage()
        {
            var gm = GameManager.I;
            return (0.8f + 2.4f * power) * dmgMul * (gm ? gm.Up.DamageMul : 1f);
        }

        bool DamageGoblin(Goblin g, Vector3 p, out bool headPop)
        {
            var gm = GameManager.I;
            var up = gm ? gm.Up : null;
            float dmg = BaseDamage();
            float h = (p.y - g.transform.position.y) / Mathf.Max(0.01f, g.transform.lossyScale.y);
            bool head = h > 0.88f;
            bool crit = up != null && Random.value < up.CritChance;
            if (head) dmg *= up != null ? up.HeadshotMul : 2f;
            if (crit) dmg *= 2.5f;
            bool killed = g.Hit(dmg, p - transform.forward * 0.5f, head);
            headPop = killed && head && g.HeadPopped;
            if (killed) kills++;
            else if (up != null)
            {
                if (up.BurnDps > 0f) g.Ignite(up.BurnDps, 3f);
                if (up.FrostSlow > 0f)
                {
                    g.Chill(up.FrostSlow, 3f);
                    Sfx.Play(Sfx.Id.Freeze, p, 0.5f);
                }
            }
            // dzwiek trafienia: plask + "ding" przy glowie + mocne lupniecie przy zabiciu
            Sfx.Play(Sfx.Id.ArrowHit, p, 0.3f, Random.Range(1.2f, 1.4f));
            Sfx.Play(Sfx.Id.FleshHit, p, killed ? 0.9f : 0.75f, Random.Range(0.95f, 1.1f));
            var cam = Camera.main;
            Vector3 ear = cam ? cam.transform.position : p;
            if (head) Sfx.Play(Sfx.Id.Headshot, ear, 0.55f, killed ? 1.12f : 1.25f, 0f);
            if (killed) Sfx.Play(Sfx.Id.KillThump, p, 0.85f, Random.Range(0.9f, 1.05f));
            if (gm) gm.OnArrowHit(p, head, killed);
            if (up != null && up.ChainTargets > 0) kills += Lightning.Chain(p, hitSet, up.ChainTargets, dmg * 0.6f);
            if (up != null && up.BlastRadius > 0f) Blast(p, BaseDamage() * 0.6f);
            if (gm && (head || crit)) gm.Crit(p, head && !crit);
            if (kills >= 2 && gm)
            {
                gm.AddCombo(kills, p);
                kills = 0;
            }
            return killed;
        }

        /// <summary>Ulepszenie "Wybuchowe Groty".</summary>
        void Blast(Vector3 p, float dmg)
        {
            var gm = GameManager.I;
            float r = gm.Up.BlastRadius;
            foreach (var c in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Ignore))
            {
                var g = c.GetComponentInParent<Goblin>();
                if (g && !g.IsDead && hitSet.Add(g) && g.Hit(dmg, p)) kills++;
            }
            if (gm.explosionPrefab)
            {
                var ex = Instantiate(gm.explosionPrefab, p, Quaternion.identity);
                ex.Setup(0.45f + 0.2f * r);
            }
            Sfx.Play(Sfx.Id.Explosion, p, 0.6f, 1.25f);
        }

        void Stick(Vector3 p, Vector3 dir, Transform parent)
        {
            flying = false;
            done = true;
            transform.rotation = Quaternion.LookRotation(dir);
            transform.position = p + dir * 0.12f - transform.forward * length;
            if (parent) transform.SetParent(parent, true);
            Finish(6f);
        }

        void Finish(float delay = 0f)
        {
            flying = false;
            done = true;
            if (trail) trail.emitting = false;
            if (glow) glow.enabled = false;
            Destroy(gameObject, delay);
        }
    }
}
