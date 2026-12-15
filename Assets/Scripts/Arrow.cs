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
        [Header("Lot")]
        [Tooltip("Grawitacja na poczatku lotu: przy pelnym naciagu z ~50 m trzeba mierzyc lekko nad glowe goblina")]
        public float gravityScale = 0.22f;
        [Tooltip("Po tym czasie (s) strzala zaczyna tracic predkosc i mocniej spadac")]
        public float lateStart = 0.6f;
        [Tooltip("Od tego czasu (s) opor i grawitacja sa pelne - strzal w niebo zatacza pelny luk")]
        public float lateFull = 1.4f;
        public float lateGravity = 3f;
        public float lateDrag = 1.1f;
        public float life = 7f;
        public TrailRenderer trail;
        public Light glow;

        public static string LastHit = "";
        public static int Fired;

        Vector3 vel;
        float power, dmgMul = 1f, age, gravMul = 1f;
        HeroDef hero;
        int pierceLeft, kills;
        bool flying, done;
        readonly HashSet<Goblin> hitSet = new HashSet<Goblin>();

        public bool Flying => flying;
        public Vector3 Tip => transform.position + transform.forward * length;

        static readonly Color FireCol = new Color(1f, 0.45f, 0.1f), IceCol = new Color(0.5f, 0.85f, 1f),
            BoltCol = new Color(0.65f, 0.75f, 1f), PlainCol = new Color(1f, 0.95f, 0.85f);

        /// <summary>Predkosc wylotu, z ktora strzala trafi w punkt 'to' poruszajacy sie z 'targetVel'
        /// (poprawka na opadanie i ruch celu). Tylko dla testow i zrzutow ekranu - w grze nie ma pomocy w celowaniu.</summary>
        public Vector3 SolveHit(Vector3 from, Vector3 to, Vector3 targetVel, float speed)
        {
            // metoda strzelecka: symuluj lot, popraw punkt celowania o chybienie, powtorz
            Vector3 aim = to;
            float tHit = 0f;
            for (int it = 0; it < 8; it++)
            {
                Vector3 target = to + targetVel * tHit;
                Vector3 flatTo = target - from; flatTo.y = 0f;
                Vector3 p = from, v = (aim - from).normalized * speed;
                float t = 0f;
                const float dt = 0.005f;
                while (t < 6f)
                {
                    Vector3 flat = p - from; flat.y = 0f;
                    if (flat.sqrMagnitude >= flatTo.sqrMagnitude) break;
                    Fly(ref v, t, dt, Heroes.Current.gravity);
                    p += v * dt;
                    t += dt;
                }
                tHit = t;
                aim += target - p;
            }
            return (aim - from).normalized * speed;
        }

        /// <summary>Model lotu: przez pierwsze ~0.6 s strzala leci prawie prosto (lekka grawitacja), potem traci
        /// predkosc (opor powietrza) i spada coraz mocniej - strzal w niebo zatacza pelny luk i wraca na ziemie.</summary>
        void Fly(ref Vector3 v, float t, float dt, float gMul)
        {
            float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(lateStart, lateFull, t));
            v += Physics.gravity * (Mathf.Lerp(gravityScale, lateGravity, k) * gMul * dt);
            v *= Mathf.Max(0f, 1f - lateDrag * k * dt);
        }

        /// <summary>Lot jest liczony krokami nie dluzszymi niz ten, wiec tor nie zalezy od liczby klatek
        /// i podglad toru (<see cref="Predict"/>) zgadza sie z prawdziwym strzalem.</summary>
        const float SimStep = 1f / 240f;

        /// <summary>Przesuniecie grotu w czasie dt (t = wiek strzaly na poczatku kroku).</summary>
        Vector3 Advance(ref Vector3 v, float t, float dt, float gMul)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(dt / SimStep));
            float h = dt / n;
            Vector3 move = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                Fly(ref v, t + i * h, h, gMul);
                move += v * h;
            }
            return move;
        }

        const float PredictStep = 1f / 30f;
        static readonly RaycastHit[] PredictHits = new RaycastHit[32];

        /// <summary>
        /// Tor lotu strzaly wypuszczonej z punktu 'from' z predkoscia 'v': wpisuje kolejne polozenia grotu do 'path'
        /// i zwraca ich liczbe. Konczy sie tam, gdzie strzala w cos trafi. Wolane na prefabie (podglad przy naciaganiu).
        /// </summary>
        public int Predict(Vector3 from, Vector3 v, Vector3[] path)
        {
            float gMul = Heroes.Current.gravity;
            Vector3 p = from;
            path[0] = p;
            int count = 1;
            for (float t = 0f; t < life && count < path.Length; t += PredictStep)
            {
                Vector3 step = Advance(ref v, t, PredictStep, gMul);
                float dist = step.magnitude;
                if (dist < 1e-5f) break;
                Vector3 dir = step / dist;
                int n = Physics.SphereCastNonAlloc(p, radius, dir, PredictHits, dist, ~0, QueryTriggerInteraction.Ignore);
                float best = float.MaxValue;
                for (int i = 0; i < n; i++)
                    if (PredictHits[i].distance < best && !Ignore(PredictHits[i].collider)) best = PredictHits[i].distance;
                bool hit = best < float.MaxValue;
                p += hit ? dir * best : step;
                path[count++] = p;
                if (hit) break;
            }
            return count;
        }

        /// <summary>Wystrzal. velocity = predkosc grotu, power 0..1 = sila naciagniecia.</summary>
        public void Launch(Vector3 velocity, float power01, float damageMul = 1f)
        {
            transform.SetParent(null, true);
            vel = velocity;
            power = Mathf.Clamp01(power01);
            dmgMul = damageMul;
            flying = true;
            age = 0f;
            Fired++;
            var gm = GameManager.I;
            var up = gm ? gm.Up : null;
            hero = Heroes.Current;
            gravMul = hero.gravity;
            pierceLeft = (up != null ? up.Pierce : 0) + hero.pierce;
            if (vel.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(vel);

            Color c = PlainCol;
            if (up != null)
            {
                if (up.BurnDps > 0f) c = FireCol;
                else if (up.FrostSlow > 0f) c = IceCol;
                else if (up.ChainTargets > 0) c = BoltCol;
            }
            bool magic = c != PlainCol;
            if (trail)
            {
                // wyrazna smuga w kolorze postaci (albo magii z ulepszen): widac caly luk lotu
                Color tc = magic ? c : hero.trail;
                trail.Clear();
                trail.emitting = true;
                trail.time = magic ? 1.3f : 1.1f;   // dluga smuga: widac caly luk strzalu w niebo
                trail.minVertexDistance = 0.12f;
                trail.widthMultiplier = magic ? 0.13f : 0.1f;
                var grad = new Gradient();
                grad.SetKeys(
                    new[] { new GradientColorKey(Color.Lerp(tc, Color.white, 0.35f), 0f), new GradientColorKey(tc, 0.4f), new GradientColorKey(tc, 1f) },
                    new[] { new GradientAlphaKey(magic ? 1f : 0.85f, 0f), new GradientAlphaKey(magic ? 0.6f : 0.45f, 0.35f), new GradientAlphaKey(0f, 1f) });
                trail.colorGradient = grad;
            }
            if (glow)
            {
                glow.enabled = magic;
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

            Vector3 step = Advance(ref vel, age - dt, dt, gravMul);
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
            var shield = col.GetComponent<ShieldBlock>();
            if (shield && !shield.Broken)
            {
                // tarcza tarczownika: strzala wbija sie w drewno, goblin nic nie czuje
                shield.Hit(p, dir);
                Stick(p, dir, col.transform);
                return true;
            }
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
            var sb = col.GetComponentInParent<ShopButton>();   // VR: karta w sklepie albo postac w menu
            if (sb)
            {
                sb.Press();
                Finish();
                return true;
            }
            // ziemia, mur, drzewo...
            if (BlastRadius > 0f) Blast(p, BaseDamage() * BlastDamage);
            Sfx.Play(Sfx.Id.ArrowHit, p, 0.55f, Random.Range(0.9f, 1.15f));
            Stick(p, dir, col.attachedRigidbody ? col.transform : null);
            return true;
        }

        float BaseDamage()
        {
            var gm = GameManager.I;
            return (0.8f + 2.4f * power) * dmgMul * (gm ? gm.Up.DamageMul : 1f) * (hero != null ? hero.damage : 1f);
        }

        /// <summary>Wybuch przy trafieniu: ulepszenie "Wybuchowe Groty" albo luk krasnoluda (oba = wiekszy).</summary>
        float BlastRadius
        {
            get
            {
                var gm = GameManager.I;
                float up = gm ? gm.Up.BlastRadius : 0f, h = hero != null ? hero.blast : 0f;
                return up > 0f ? up + (h > 0f ? 0.5f : 0f) : h;
            }
        }

        float BlastDamage => GameManager.I && GameManager.I.Up.BlastRadius > 0f ? 0.6f : 0.4f;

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
            if (BlastRadius > 0f) Blast(p, BaseDamage() * BlastDamage);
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
            float r = BlastRadius;
            foreach (var c in Physics.OverlapSphere(p, r, ~0, QueryTriggerInteraction.Ignore))
            {
                var g = c.GetComponentInParent<Goblin>();
                if (g && !g.IsDead && hitSet.Add(g) && g.Hit(dmg, p)) kills++;
            }
            if (gm && gm.explosionPrefab)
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
