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

        [Header("Rodzaj")]
        public EnemyKind kind = EnemyKind.Goblin;
        [Tooltip("Imie bossa na pasku zycia")]
        public string displayName = "";
        [Tooltip("Mnoznik obrazen przy trafieniu poza glowe (kamienna skora trolla)")]
        public float bodyArmor = 1f;
        [Tooltip("Zwiadowca: bieg zygzakiem (amplituda w metrach)")]
        public float weave;
        [Tooltip("Wspinacz: drabina na plecach, wchodzi nia na wieze")]
        public bool isClimber;
        public Transform ladder;
        public float climbTime = 6f;
        [Header("Szaman: leczy gobliny wokol")]
        public float healRadius;
        public float healAmount;
        public float healInterval;
        public GameObject magicFx;
        [Header("Boss: moce")]
        public float summonInterval;
        public int summonCount;
        public EnemyKind summonKind = EnemyKind.Runner;
        public float teleportInterval;
        [Tooltip("Ponizej tego ulamka zycia wpada w szal (szybciej idzie i rzuca)")]
        public float enrageAt;
        [Tooltip("Krol: przy 2/3 i 1/3 zycia tarcza i posilki")]
        public bool kingPhases;
        public GameObject bubble;

        [Header("Efekty")]
        public GameObject poofPrefab;
        [Header("Rzut kamieniem")]
        public Mesh rockMesh;
        public Material rockMaterial;
        [Tooltip("Rozmiar pocisku (0 = wedlug rodzaju goblina)")]
        public float rockSize;

        enum S { Walk, Attack, Cheer, Dead, Climb }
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

        // marsz po kretej sciezce
        Vector3[] path;
        int wp;
        bool pathSynced;
        float lateral;
        public int PathIndex { get; private set; } = -1;

        // moce
        float healT, summonT, teleportT, healFlash, invulnT, climbT;
        bool enraged;
        int phase2;
        Vector3 climbFrom;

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

        public bool Invulnerable => invulnT > 0f;

        /// <param name="pathIndex">sciezka z <see cref="GoblinPaths"/> (-1 = prosto do wiezy)</param>
        /// <param name="lateralOffset">przesuniecie w bok od srodka sciezki (gobliny ida obok siebie)</param>
        public void Init(Vector3 towerCenter, float stopRadius, float speedMultiplier, float hpMul = 1f, int pathIndex = -1, float lateralOffset = 0f)
        {
            hp = maxHp * hpMul;
            maxHpScaled = hp;
            center = towerCenter;
            stopR = stopRadius;
            speedMul = speedMultiplier;
            PathIndex = pathIndex;
            path = pathIndex >= 0 ? GoblinPaths.Points(pathIndex) : null;
            lateral = lateralOffset;
            pathSynced = false;
            healT = healInterval * Random.Range(0.4f, 0.8f);
            summonT = summonInterval * 0.6f;
            teleportT = teleportInterval;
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
                if (invulnT <= 0f) hp -= burnDps * dt;
                if (hp <= 0f) { Die(transform.position); return; }
                if (burnT <= 0f) StopBurn();
            }

            UpdatePowers(dt);
            if (state == S.Dead || !this) return;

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
                        if (isClimber) { StartClimb(pos); break; }
                        state = S.Attack;
                        attackTimer = Random.Range(0.2f, 0.8f);
                        break;
                    }
                    Vector3 mv = WalkTarget(pos) - pos;
                    mv.y = 0f;
                    float ml = mv.magnitude;
                    if (ml > 1e-3f)
                    {
                        moveDir = mv / ml;
                        pos += moveDir * Mathf.Min(ml, sp * dt);
                    }
                    phase += dt * sp * (isBrute ? 2.4f : 3.4f);
                    AnimateWalk(1f);
                    break;
                }
                case S.Climb:
                {
                    // wspinacz: po drabinie na szczyt muru; jesli dojdzie - wdziera sie na wieze
                    climbT += dt * slowMul * speedMul / Mathf.Max(0.5f, climbTime);
                    float u = Mathf.Clamp01(climbT);
                    Vector3 inward = center - climbFrom; inward.y = 0f;
                    inward = inward.sqrMagnitude > 1e-4f ? inward.normalized : Vector3.forward;
                    pos = climbFrom + inward * (0.45f * u) + Vector3.up * (ClimbHeight * u);
                    phase += dt * 9f;
                    AnimateClimb();
                    if (u >= 1f)
                    {
                        if (GameManager.I)
                        {
                            GameManager.I.DamageTower(damage, pos);
                            GameManager.I.Msg("Wspinacz na murach!", "Zestrzel ich, zanim wejdą na górę", 2f);
                        }
                        Sfx.Play(Sfx.Id.WarCry, pos, 1f, 1.2f);
                        Vanish();
                        return;
                    }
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
            if (state != S.Climb)
            {
                pos += knock * dt;
                if (GameManager.I) pos.y = GameManager.I.GroundHeight(pos);
            }
            knock = Vector3.Lerp(knock, Vector3.zero, dt * 5f);
            if (dt > 0f)
            {
                walk.y = 0f;
                Velocity = Vector3.Lerp(Velocity, Vector3.ClampMagnitude(walk / dt, 10f), Mathf.Clamp01(dt * 12f));
            }
            transform.position = pos;

            // idzie: patrzy przed siebie (sciezka sie wije); stoi: patrzy na wieze
            Vector3 face = state == S.Walk && moveDir.sqrMagnitude > 0.01f ? moveDir : dist > 0.1f ? to.normalized : Vector3.zero;
            if (face.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face, Vector3.up), dt * 6f);

            if (hitFlash > 0f) hitFlash -= dt;
            UpdateTint();
        }

        // ---------------------------------------------------------------- marsz po sciezce

        Vector3 moveDir;
        float weaveSeed;

        static float FlatSq(Vector3 v) => v.x * v.x + v.z * v.z;

        /// <summary>Nastepny punkt kretej sciezki (z przesunieciem w bok), a po jej koncu - wieza.</summary>
        Vector3 WalkTarget(Vector3 pos)
        {
            if (path == null) return center;
            if (!pathSynced)
            {
                // start (albo goblin przestawiony recznie, np. w tescie): ruszaj od najblizszego punktu sciezki
                pathSynced = true;
                weaveSeed = Random.value * 10f;
                float best = float.MaxValue;
                int bi = 0;
                for (int k = 0; k < path.Length; k++)
                {
                    float d = FlatSq(path[k] - pos);
                    if (d < best) { best = d; bi = k; }
                }
                wp = Mathf.Min(bi + 1, path.Length);
            }
            while (wp < path.Length)
            {
                Vector3 t = PathPoint(wp);
                if (FlatSq(t - pos) > 0.64f) return t;
                wp++;
            }
            return center;
        }

        Vector3 PathPoint(int k)
        {
            Vector3 seg = path[k] - path[Mathf.Max(0, k - 1)];
            seg.y = 0f;
            Vector3 side = seg.sqrMagnitude > 1e-6f ? Vector3.Cross(Vector3.up, seg.normalized) : Vector3.zero;
            // zwiadowca biegnie zygzakiem
            float lat = lateral + weave * Mathf.Sin(Time.time * 2.3f + weaveSeed);
            return path[k] + side * lat;
        }

        // ---------------------------------------------------------------- wspinacz

        const float ClimbHeight = 9.1f;
        GameObject plantedLadder;

        void StartClimb(Vector3 pos)
        {
            state = S.Climb;
            climbT = 0f;
            climbFrom = pos;
            Vector3 inward = center - pos; inward.y = 0f;
            inward = inward.sqrMagnitude > 1e-4f ? inward.normalized : Vector3.forward;
            Material wood = null;
            if (ladder)
            {
                var r = ladder.GetComponentInChildren<Renderer>();
                if (r) wood = r.sharedMaterial;
                ladder.gameObject.SetActive(false);
            }
            plantedLadder = BuildLadder(pos + inward * 0.25f, inward, ClimbHeight + 1.2f, wood);
            Sfx.Play(Sfx.Id.Swing, pos, 0.9f, 0.6f);
        }

        /// <summary>Drabina oparta o mur (z prostych klockow, szczeble co 45 cm).</summary>
        static GameObject BuildLadder(Vector3 foot, Vector3 inward, float height, Material mat)
        {
            var root = new GameObject("Ladder");
            root.transform.position = foot;
            root.transform.rotation = Quaternion.LookRotation(-inward) * Quaternion.Euler(-7f, 0f, 0f);
            void Part(Vector3 c, Vector3 s)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(p.GetComponent<Collider>());
                p.transform.SetParent(root.transform, false);
                p.transform.localPosition = c;
                p.transform.localScale = s;
                if (mat) p.GetComponent<Renderer>().sharedMaterial = mat;
            }
            foreach (float x in new[] { -0.3f, 0.3f }) Part(new Vector3(x, height * 0.5f, 0f), new Vector3(0.09f, height, 0.09f));
            for (float y = 0.4f; y < height - 0.2f; y += 0.45f) Part(new Vector3(0f, y, 0f), new Vector3(0.62f, 0.06f, 0.07f));
            return root;
        }

        void AnimateClimb()
        {
            float s = Mathf.Sin(phase);
            if (armL) armL.localRotation = qArmL * Quaternion.Euler(-150f + s * 25f, 0, 0);
            if (armR) armR.localRotation = qArmR * Quaternion.Euler(-150f - s * 25f, 0, 0);
            if (legL) legL.localRotation = qLegL * Quaternion.Euler(-35f + s * 30f, 0, 0);
            if (legR) legR.localRotation = qLegR * Quaternion.Euler(-35f - s * 30f, 0, 0);
        }

        // ---------------------------------------------------------------- moce: leczenie, przywolywanie, teleport, szal

        void UpdatePowers(float dt)
        {
            var gm = GameManager.I;
            if (!gm || state == S.Cheer) return;
            if (healFlash > 0f) healFlash -= dt;
            if (invulnT > 0f)
            {
                invulnT -= dt;
                if (invulnT <= 0f && bubble) bubble.SetActive(false);
            }
            if (healInterval > 0f && (healT -= dt) <= 0f)
            {
                healT = healInterval;
                int n = 0;
                foreach (var g in gm.Goblins)
                    if (g && g != this && !g.IsDead && g.HpFrac < 0.999f && FlatSq(g.transform.position - transform.position) < healRadius * healRadius)
                    {
                        g.Heal(healAmount);
                        n++;
                    }
                if (n > 0)
                {
                    MagicBurst(transform.position + Vector3.up * 1.4f * transform.lossyScale.y, 1f);
                    Sfx.Play(Sfx.Id.Drink, transform.position, 0.8f, 1.3f);
                }
            }
            if (summonInterval > 0f && (summonT -= dt) <= 0f)
            {
                summonT = summonInterval;
                Summon(summonKind, summonCount);
            }
            if (teleportInterval > 0f && state == S.Walk && (teleportT -= dt) <= 0f)
            {
                teleportT = teleportInterval;
                Teleport(9f);
            }
            if (enrageAt > 0f && !enraged && HpFrac < enrageAt)
            {
                enraged = true;
                speedMul *= 1.8f;
                attackInterval *= 0.6f;
                Sfx.Play(Sfx.Id.WarCry, transform.position, 1f, 0.45f);
                Haptics.Pulse(0.4f, 0.3f);
                gm.Msg(displayName + " wpada w szał!", "Idzie szybciej i mocniej rzuca", 2.5f);
            }
            if (kingPhases && phase2 < 2 && HpFrac < (phase2 == 0 ? 0.66f : 0.33f))
            {
                phase2++;
                invulnT = 3.5f;
                if (bubble) bubble.SetActive(true);
                speedMul *= 1.2f;
                Summon(EnemyKind.Brute, 2);
                Summon(EnemyKind.Bomber, 3);
                Sfx.Play(Sfx.Id.WarCry, transform.position, 1f, 0.5f);
                gm.Msg(displayName + " wzywa posiłki!", "Tarcza zaraz zniknie", 2.5f);
            }
        }

        public void Heal(float fraction)
        {
            if (state == S.Dead) return;
            hp = Mathf.Min(maxHpScaled, hp + maxHpScaled * fraction);
            healFlash = 0.4f;
            UpdateTint();
        }

        void MagicBurst(Vector3 p, float size)
        {
            if (!magicFx) return;
            var fx = Instantiate(magicFx, p, Quaternion.identity);
            fx.transform.localScale = Vector3.one * size;
            Destroy(fx, 3f);
        }

        float AlongNow() => path != null ? GoblinPaths.AlongAt(PathIndex, Mathf.Clamp(wp - 1, 0, path.Length - 1)) : 0f;

        void Summon(EnemyKind k, int count)
        {
            var gm = GameManager.I;
            if (!gm || !gm.spawner || PathIndex < 0 || state == S.Dead) return;
            float along = AlongNow();
            var plan = gm.spawner.Plan;
            for (int i = 0; i < count; i++)
            {
                var g = gm.spawner.SpawnOnPath(k, PathIndex, Mathf.Max(0f, along + Random.Range(-4f, 1f)), Random.Range(-1.6f, 1.6f),
                    plan != null ? plan.speedMul : 1f, plan != null ? plan.hpMul : 1f);
                if (g) MagicBurst(g.transform.position + Vector3.up * 0.8f, 1f);
            }
            Sfx.Play(Sfx.Id.Cast, transform.position, 1f, 0.7f);
        }

        void Teleport(float forward)
        {
            if (path == null) return;
            float along = AlongNow() + forward;
            Vector3 np = GoblinPaths.PointAt(PathIndex, along);
            if (FlatSq(np - center) < (stopR + 2f) * (stopR + 2f)) return;
            if (poofPrefab) Destroy(Instantiate(poofPrefab, AimPoint, Quaternion.identity), 3f);
            MagicBurst(AimPoint, 1.6f);
            if (GameManager.I) np.y = GameManager.I.GroundHeight(np);
            transform.position = np;
            wp = Mathf.Min(GoblinPaths.IndexAt(PathIndex, along) + 1, path.Length);
            MagicBurst(AimPoint, 1.6f);
            Sfx.Play(Sfx.Id.Cast, np, 1f, 1.3f);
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
                ThrownRock.Throw(rockMesh, rockMaterial, hand, target, rockSize > 0f ? rockSize : isBoss ? 0.6f : isBrute ? 0.3f : 0.18f, damage, poofPrefab);
            else
                gm.DamageTower(damage, target);
            Sfx.Play(Sfx.Id.Swing, hand, 0.8f, isBoss ? 0.5f : isBrute ? 0.7f : 1.1f);
        }

        void UpdateTint()
        {
            int want = hitFlash > 0f ? 1 : healFlash > 0f ? 4 : invulnT > 0f ? 6 : slowT > 0f ? 2
                : burnT > 0f && Mathf.Repeat(Time.time * 5f, 1f) < 0.45f ? 3 : enraged ? 5 : 0;
            if (want == tint) return;
            tint = want;
            var c = want switch
            {
                1 => new Color(1f, 0.95f, 0.85f),
                2 => new Color(0.55f, 0.85f, 1f),
                4 => new Color(0.55f, 1f, 0.6f),
                5 => new Color(1f, 0.55f, 0.5f),
                6 => new Color(1f, 0.92f, 0.55f),
                _ => new Color(1f, 0.45f, 0.12f)
            };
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
            if (invulnT > 0f)
            {
                // tarcza krola: strzaly odbijaja sie z brzekiem
                Sfx.Play(Sfx.Id.ArrowHit, transform.position + Vector3.up, 0.8f, 1.7f);
                return false;
            }
            if (!headshot) dmg *= bodyArmor;   // kamienna skora: boli tylko w glowe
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
            if (bubble) bubble.SetActive(false);
            if (plantedLadder) Destroy(plantedLadder, 2.5f);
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
            if (plantedLadder) Destroy(plantedLadder);
            Unregister();
            Destroy(gameObject);
        }
    }
}
