using System.Collections;
using System.Collections.Generic;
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
        public bool isBoss;
        public bool isBomber;
        public float bombDamage = 12f;
        public float bombRadius = 3.6f;
        public Light fuseLight;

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

        float maxHpScaled = 1f, slowT, slowAmt, burnT, burnDps, fuseT = -1f;
        int tint = -1;
        GameObject burnFx;
        float hp, phase, attackTimer, swingT = -1f, hitFlash, stopR, speedMul = 1f, cheerT;
        bool swingHitDone;
        float flinch;
        Transform poppedHead;
        Vector3 center, knock;
        Renderer[] rends;
        MaterialPropertyBlock mpb;
        bool registered;

        public bool IsDead => state == S.Dead;
        public float HpFrac => Mathf.Clamp01(hp / maxHpScaled);
        public bool IsBurning => burnT > 0f;
        public bool IsSlowed => slowT > 0f;
        public Vector3 AimPoint => transform.position + Vector3.up * 0.7f * transform.lossyScale.y;
        /// <summary>Predkosc marszu (bez odrzutu) - luk na PC celuje z wyprzedzeniem.</summary>
        public Vector3 Velocity { get; private set; }
        public Transform HeadPart => head;
        public bool HeadPopped => poppedHead != null;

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
            maxHpScaled = maxHp;
            phase = Random.value * 10f;
        }

        Transform Find(string n)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name == n) return t;
            return null;
        }

        public void Init(Vector3 towerCenter, float stopRadius, float speedMultiplier, float hpMul = 1f)
        {
            hp = maxHp * hpMul;
            maxHpScaled = hp;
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

            // statusy z ulepszen: spowolnienie i podpalenie
            float slowMul = 1f;
            if (slowT > 0f) { slowT -= dt; slowMul = 1f - slowAmt; }
            if (burnT > 0f)
            {
                burnT -= dt;
                hp -= burnDps * dt;
                if (hp <= 0f) { Die(transform.position); return; }
                if (burnT <= 0f) StopBurn();
            }

            Vector3 pos = transform.position;
            Vector3 to = center - pos; to.y = 0f;
            float dist = to.magnitude;

            switch (state)
            {
                case S.Walk:
                {
                    float sp = speed * speedMul * slowMul;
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
                    if (isBomber)
                    {
                        // lont: trzesie sie i miga, po chwili wybuch pod murem
                        if (fuseT < 0f) { fuseT = 0f; Sfx.Play(Sfx.Id.Fizzle, transform.position, 1f, 0.7f); }
                        fuseT += dt;
                        AnimateWalk(0.4f);
                        phase += dt * 30f;
                        if (fuseLight) fuseLight.intensity = Mathf.Repeat(fuseT * 8f, 1f) < 0.5f ? 6f : 1f;
                        if (fuseT >= 0.9f) { Detonate(); return; }
                        break;
                    }
                    AnimateWalk(0f);
                    attackTimer -= dt * slowMul;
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

            // drgniecie po trafieniu: tulow i glowa odchylaja sie do tylu
            if (flinch > 0f && state != S.Cheer)
            {
                flinch = Mathf.Max(0f, flinch - dt * 4.5f);
                float f = Mathf.Sin(flinch * Mathf.PI * 0.5f);
                if (body) body.localRotation *= Quaternion.Euler(-30f * f, 0f, 0f);
                if (head) head.localRotation *= Quaternion.Euler(-22f * f, 0f, 0f);
            }

            // odrzut po trafieniu
            Vector3 walk = pos - transform.position;
            pos += knock * dt;
            knock = Vector3.Lerp(knock, Vector3.zero, dt * 5f);
            if (GameManager.I) pos.y = GameManager.I.GroundHeight(pos);
            if (dt > 0f)
            {
                walk.y = 0f;
                Velocity = Vector3.Lerp(Velocity, Vector3.ClampMagnitude(walk / dt, 10f), Mathf.Clamp01(dt * 12f));
            }
            transform.position = pos;

            if (dist > 0.1f)
            {
                var look = Quaternion.LookRotation(to.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, dt * 6f);
            }

            if (hitFlash > 0f) hitFlash -= dt;
            UpdateTint();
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
                ThrownRock.Throw(rockMesh, rockMaterial, hand, target, isBoss ? 0.6f : isBrute ? 0.3f : 0.18f, damage, poofPrefab);
            else
                gm.DamageTower(damage, target);
            Sfx.Play(Sfx.Id.Swing, hand, 0.8f, isBoss ? 0.5f : isBrute ? 0.7f : 1.1f);
        }

        void UpdateTint()
        {
            int want = hitFlash > 0f ? 1 : slowT > 0f ? 2 : burnT > 0f && Mathf.Repeat(Time.time * 5f, 1f) < 0.45f ? 3 : 0;
            if (want == tint) return;
            tint = want;
            var c = want == 1 ? new Color(1f, 0.95f, 0.85f) : want == 2 ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.45f, 0.12f);
            foreach (var r in rends)
            {
                if (!r) continue;
                if (want == 0) { r.SetPropertyBlock(null); continue; }
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", c);
                r.SetPropertyBlock(mpb);
            }
        }

        public void Ignite(float dps, float duration)
        {
            if (state == S.Dead || dps <= 0f) return;
            burnDps = Mathf.Max(burnDps, dps);
            burnT = Mathf.Max(burnT, duration);
            var gm = GameManager.I;
            if (!burnFx && gm && gm.burnFxPrefab)
            {
                burnFx = Instantiate(gm.burnFxPrefab, transform);
                burnFx.transform.localPosition = Vector3.up * 0.75f;
                burnFx.transform.localScale = Vector3.one * 2.2f;
            }
        }

        void StopBurn()
        {
            burnT = 0f;
            burnDps = 0f;
            if (burnFx) Destroy(burnFx);
        }

        public void Chill(float amount, float duration)
        {
            if (state == S.Dead || amount <= 0f) return;
            slowAmt = Mathf.Max(isBoss ? amount * 0.5f : amount, slowT > 0f ? slowAmt : 0f);
            slowT = Mathf.Max(slowT, duration);
        }

        /// <summary>Bombowiec doszedl pod mur.</summary>
        void Detonate()
        {
            Vector3 p = transform.position + Vector3.up * 0.8f;
            BombFx(p, 1.5f);
            if (GameManager.I) GameManager.I.DamageTower(bombDamage, p);
            Unregister();
            Destroy(gameObject);
        }

        /// <summary>Bombowiec zabity w polu - jego beczka rani gobliny dookola.</summary>
        void BombBlast(Vector3 p)
        {
            BombFx(p, 1.6f);
            var set = new HashSet<Goblin> { this };
            int kills = 0;
            foreach (var c in Physics.OverlapSphere(p, bombRadius, ~0, QueryTriggerInteraction.Ignore))
            {
                var g = c.GetComponentInParent<Goblin>();
                if (g && set.Add(g) && g.Hit(4f, p)) kills++;
            }
            if (kills >= 2 && GameManager.I) GameManager.I.AddCombo(kills, p);
        }

        static void BombFx(Vector3 p, float size)
        {
            var gm = GameManager.I;
            if (gm && gm.explosionPrefab)
            {
                var ex = Instantiate(gm.explosionPrefab, p, Quaternion.identity);
                ex.Setup(size);
            }
            Sfx.Play(Sfx.Id.BigExplosion, p, 1f, 1f);
            Haptics.Pulse(0.5f, 0.15f);
        }

        /// <returns>true jesli goblin zginal od tego trafienia</returns>
        public bool Hit(float dmg, Vector3 from, bool headshot = false)
        {
            if (state == S.Dead) return false;
            hp -= dmg;
            hitFlash = 0.12f;
            flinch = 1f;
            UpdateTint();
            Vector3 away = transform.position - from; away.y = 0f;
            knock = away.normalized * (isBoss ? 0.25f : isBrute ? 1.5f : 4f);
            if (hp <= 0f)
            {
                Die(from, headshot);
                return true;
            }
            Sfx.Play(isBrute ? Sfx.Id.BruteDie : Sfx.Id.GoblinHit, transform.position, isBrute ? 0.6f : 0.8f, isBoss ? 0.55f : isBrute ? 1.2f : 1f);
            return false;
        }

        void Die(Vector3 from, bool headshot = false)
        {
            state = S.Dead;
            Velocity = Vector3.zero;
            Unregister();
            if (GameManager.I) GameManager.I.AddKill(points, transform.position);
            if (isBoss && GameManager.I) GameManager.I.OnBossKilled(this);
            Sfx.Play(isBrute ? Sfx.Id.BruteDie : Sfx.Id.GoblinDie, transform.position, 1f, isBoss ? 0.6f : 1f);
            StopBurn();
            slowT = 0f;
            hitFlash = 0f;
            UpdateTint();
            if (fuseLight) fuseLight.enabled = false;
            if (isBomber) BombBlast(transform.position + Vector3.up * 0.7f);

            var rb = GetComponent<Rigidbody>();
            if (!rb) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = false;
            rb.useGravity = true;
            rb.mass = isBoss ? 20f : isBrute ? 3f : 1f;
            Vector3 dir = transform.position - from; dir.y = 0f;
            dir = dir.sqrMagnitude < 0.01f ? -transform.forward : dir.normalized;
            rb.linearVelocity = isBoss ? dir * 2f + Vector3.up * 4f : dir * Random.Range(4f, 7f) + Vector3.up * Random.Range(5f, 8f);
            rb.angularVelocity = Random.insideUnitSphere * 10f;

            // efekt: biale mrugniecie, oblok przy trafieniu, glowa odlatuje po strzale w glowe
            if (poofPrefab) Destroy(Instantiate(poofPrefab, AimPoint, Quaternion.identity), 3f);
            if (headshot && head) PopHead(dir);
            StartCoroutine(DeathFlash());
            StartCoroutine(VanishLater());
        }

        void PopHead(Vector3 dir)
        {
            var rs = head.GetComponentsInChildren<Renderer>();
            var b = rs.Length > 0 ? rs[0].bounds : new Bounds(head.position, Vector3.one * 0.3f);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            head.SetParent(null, true);
            poppedHead = head;
            var hc = head.gameObject.AddComponent<SphereCollider>();
            hc.radius = Mathf.Max(0.05f, b.extents.magnitude * 0.55f / Mathf.Max(0.01f, head.lossyScale.x));
            hc.center = head.InverseTransformPoint(b.center);
            var own = GetComponent<Collider>();
            if (own) Physics.IgnoreCollision(hc, own);
            var hrb = head.gameObject.AddComponent<Rigidbody>();
            hrb.mass = isBoss ? 4f : 0.4f;
            hrb.interpolation = RigidbodyInterpolation.Interpolate;
            hrb.linearVelocity = dir * Random.Range(2.5f, 4f) + Vector3.up * Random.Range(7f, 9f);
            hrb.angularVelocity = new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), Random.Range(-1f, 1f)) * 18f;
            if (poofPrefab) Destroy(Instantiate(poofPrefab, b.center, Quaternion.identity), 3f);
        }

        IEnumerator DeathFlash()
        {
            // jasne mrugniecie (ten sam blok materialu co przy trafieniu)
            var all = new List<Renderer>(rends);
            if (poppedHead) all.AddRange(poppedHead.GetComponentsInChildren<Renderer>());
            foreach (var r in all)
            {
                if (!r) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_BaseColor", new Color(1f, 0.97f, 0.9f));
                mpb.SetColor("_EmissionColor", new Color(1f, 0.9f, 0.75f) * 1.5f);
                r.SetPropertyBlock(mpb);
            }
            yield return new WaitForSeconds(0.08f);
            foreach (var r in all) if (r) r.SetPropertyBlock(null);
            tint = 0;
        }

        IEnumerator VanishLater()
        {
            yield return new WaitForSeconds(2.2f);
            Vector3 s0 = transform.localScale;
            Vector3 h0 = poppedHead ? poppedHead.localScale : Vector3.one;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.35f)
            {
                transform.localScale = s0 * (1f - t);
                if (poppedHead) poppedHead.localScale = h0 * (1f - t);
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
            if (poppedHead) Destroy(poppedHead.gameObject);
            Unregister();
            Destroy(gameObject);
        }
    }
}
