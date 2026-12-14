using System.Collections;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Goblin z proceduralna animacja (czesci ciala z Blendera jako osobne obiekty).
    /// </summary>
    public class Goblin : MonoBehaviour
    {
        [Header("Statystyki")]
        public float maxHp = 2f;
        public float speed = 2.3f;
        public float damage = 2f;
        public float attackInterval = 1.3f;
        public int points = 10;
        public bool isBrute;

        [Header("Efekty")]
        public GameObject poofPrefab;
        [Header("Rzut kamieniem")]
        public Mesh rockMesh;
        public Material rockMaterial;

        enum S { Walk, Attack, Cheer, Dead }
        S state = S.Walk;

        Transform body, head, armL, armR, legL, legR;
        Quaternion qBody, qHead, qArmL, qArmR, qLegL, qLegR;
        Vector3 pBody, pHead;

        float hp, phase, attackTimer, swingT = -1f, hitFlash, stopR, speedMul = 1f, cheerT;
        bool swingHitDone;
        Vector3 center, knock;
        Renderer[] rends;
        MaterialPropertyBlock mpb;
        bool registered;

        public bool IsDead => state == S.Dead;
        public Vector3 AimPoint => transform.position + Vector3.up * 0.7f * transform.lossyScale.y;

        void Awake()
        {
            body = Find("Body"); head = Find("Head");
            armL = Find("ArmL"); armR = Find("ArmR");
            legL = Find("LegL"); legR = Find("LegR");
            if (body) { qBody = body.localRotation; pBody = body.localPosition; }
            if (head) { qHead = head.localRotation; pHead = head.localPosition; }
            if (armL) qArmL = armL.localRotation;
            if (armR) qArmR = armR.localRotation;
            if (legL) qLegL = legL.localRotation;
            if (legR) qLegR = legR.localRotation;
            rends = GetComponentsInChildren<Renderer>();
            mpb = new MaterialPropertyBlock();
            hp = maxHp;
            phase = Random.value * 10f;
        }

        Transform Find(string n)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == n) return t;
            return null;
        }

        public void Init(Vector3 towerCenter, float stopRadius, float speedMultiplier)
        {
            center = towerCenter;
            stopR = stopRadius;
            speedMul = speedMultiplier;
            if (GameManager.I && !registered)
            {
                GameManager.I.Goblins.Add(this);
                registered = true;
            }
        }

        void Unregister()
        {
            if (registered && GameManager.I) GameManager.I.Goblins.Remove(this);
            registered = false;
        }

        void OnDestroy() => Unregister();

        void Update()
        {
            float dt = Time.deltaTime;
            if (state == S.Dead) return;

            Vector3 pos = transform.position;
            Vector3 to = center - pos; to.y = 0f;
            float dist = to.magnitude;

            switch (state)
            {
                case S.Walk:
                {
                    float sp = speed * speedMul;
                    if (dist <= stopR)
                    {
                        state = S.Attack;
                        attackTimer = Random.Range(0.2f, 0.8f);
                        break;
                    }
                    pos += to / dist * sp * dt;
                    phase += dt * sp * (isBrute ? 2.4f : 3.4f);
                    AnimateWalk(1f);
                    break;
                }
                case S.Attack:
                {
                    AnimateWalk(0f);
                    attackTimer -= dt;
                    if (attackTimer <= 0f && swingT < 0f)
                    {
                        swingT = 0f;
                        swingHitDone = false;
                        attackTimer = attackInterval;
                    }
                    AnimateSwing(dt);
                    break;
                }
                case S.Cheer:
                {
                    cheerT += dt * 7f;
                    float j = Mathf.Abs(Mathf.Sin(cheerT)) * 0.35f;
                    if (body) body.localPosition = pBody + Vector3.up * j;
                    if (head) head.localPosition = pHead + Vector3.up * j;
                    if (armL) armL.localRotation = qArmL * Quaternion.Euler(-160f + Mathf.Sin(cheerT * 2f) * 15f, 0, 0);
                    if (armR) armR.localRotation = qArmR * Quaternion.Euler(-160f - Mathf.Sin(cheerT * 2f) * 15f, 0, 0);
                    break;
                }
            }

            // odrzut po trafieniu
            pos += knock * dt;
            knock = Vector3.Lerp(knock, Vector3.zero, dt * 5f);
            if (GameManager.I) pos.y = GameManager.I.GroundHeight(pos);
            transform.position = pos;

            if (dist > 0.1f)
            {
                var look = Quaternion.LookRotation(to.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, dt * 6f);
            }

            if (hitFlash > 0f)
            {
                hitFlash -= dt;
                if (hitFlash <= 0f) SetFlash(false);
            }
        }

        void AnimateWalk(float amount)
        {
            float s = Mathf.Sin(phase) * amount;
            float b = Mathf.Abs(Mathf.Sin(phase)) * amount;
            if (legL) legL.localRotation = qLegL * Quaternion.Euler(s * 38f, 0, 0);
            if (legR) legR.localRotation = qLegR * Quaternion.Euler(-s * 38f, 0, 0);
            if (armL) armL.localRotation = qArmL * Quaternion.Euler(-s * 30f, 0, 0);
            if (armR && swingT < 0f) armR.localRotation = qArmR * Quaternion.Euler(s * 18f - 15f, 0, 0);
            if (body)
            {
                body.localPosition = pBody + Vector3.up * b * 0.06f;
                body.localRotation = qBody * Quaternion.Euler(0, 0, s * 7f);
            }
            if (head)
            {
                head.localPosition = pHead + Vector3.up * b * 0.06f;
                head.localRotation = qHead * Quaternion.Euler(Mathf.Sin(phase * 2f) * 4f * amount, 0, -s * 6f);
            }
        }

        void AnimateSwing(float dt)
        {
            if (!armR) return;
            if (swingT < 0f)
            {
                // czeka z uniesiona palka
                armR.localRotation = Quaternion.Slerp(armR.localRotation, qArmR * Quaternion.Euler(-150f, 0, 0), dt * 3f);
                return;
            }
            float dur = isBrute ? 0.6f : 0.4f;
            swingT += dt / dur;
            float t = Mathf.Clamp01(swingT);
            // zamach: od gory w dol
            float ang = t < 0.6f ? Mathf.Lerp(-165f, -20f, t / 0.6f) : Mathf.Lerp(-20f, -150f, (t - 0.6f) / 0.4f);
            armR.localRotation = qArmR * Quaternion.Euler(ang, 0, 0);
            if (body) body.localRotation = qBody * Quaternion.Euler(t < 0.6f ? t * 25f : (1 - t) * 37f, 0, 0);
            if (!swingHitDone && t >= 0.55f)
            {
                swingHitDone = true;
                ThrowRock();
            }
            if (swingT >= 1f) swingT = -1f;
        }

        void ThrowRock()
        {
            var gm = GameManager.I;
            if (!gm) return;
            Vector3 c = gm.towerCenter ? gm.towerCenter.position : Vector3.zero;
            Vector3 hand = armR ? armR.position + Vector3.up * 0.5f * transform.lossyScale.y : AimPoint;
            Vector3 flat = hand - c;
            flat.y = 0f;
            Vector3 target = c + flat.normalized * 4.75f + Vector3.up * Random.Range(1.5f, 6.5f);
            if (rockMesh && rockMaterial)
                ThrownRock.Throw(rockMesh, rockMaterial, hand, target, isBrute ? 0.3f : 0.18f, damage, poofPrefab);
            else
                gm.DamageTower(damage, target);
            Sfx.Play(Sfx.Id.Swing, hand, 0.6f, isBrute ? 0.7f : 1.1f);
        }

        void SetFlash(bool on)
        {
            foreach (var r in rends)
            {
                if (!r) continue;
                if (on)
                {
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor("_BaseColor", new Color(1f, 0.95f, 0.85f));
                    r.SetPropertyBlock(mpb);
                }
                else r.SetPropertyBlock(null);
            }
        }

        /// <returns>true jesli goblin zginal od tego trafienia</returns>
        public bool Hit(float dmg, Vector3 from)
        {
            if (state == S.Dead) return false;
            hp -= dmg;
            hitFlash = 0.12f;
            SetFlash(true);
            Vector3 away = transform.position - from; away.y = 0f;
            knock = away.normalized * (isBrute ? 1.5f : 4f);
            if (hp <= 0f)
            {
                Die(from);
                return true;
            }
            Sfx.Play(Sfx.Id.GoblinHit, transform.position, 0.8f, isBrute ? 0.6f : 1f);
            return false;
        }

        void Die(Vector3 from)
        {
            state = S.Dead;
            Unregister();
            if (GameManager.I) GameManager.I.AddKill(points, transform.position);
            Sfx.Play(Sfx.Id.GoblinDie, transform.position, 0.9f, isBrute ? 0.6f : 1f);
            SetFlash(false);

            var rb = GetComponent<Rigidbody>();
            if (!rb) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.mass = isBrute ? 3f : 1f;
            Vector3 dir = transform.position - from; dir.y = 0f;
            dir = dir.sqrMagnitude < 0.01f ? -transform.forward : dir.normalized;
            rb.linearVelocity = dir * Random.Range(4f, 7f) + Vector3.up * Random.Range(5f, 8f);
            rb.angularVelocity = Random.insideUnitSphere * 10f;
            StartCoroutine(VanishLater());
        }

        IEnumerator VanishLater()
        {
            yield return new WaitForSeconds(2.2f);
            Vector3 s0 = transform.localScale;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
            {
                transform.localScale = s0 * (1f - t);
                yield return null;
            }
            Vanish();
        }

        public void Celebrate()
        {
            if (state == S.Dead) return;
            state = S.Cheer;
            cheerT = Random.value * 3f;
        }

        public void Vanish()
        {
            if (poofPrefab) Destroy(Instantiate(poofPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity), 3f);
            Unregister();
            Destroy(gameObject);
        }
    }
}
