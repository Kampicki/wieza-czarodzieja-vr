using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace WizardTower
{
    public static class Haptics
    {
        public static readonly List<HapticImpulsePlayer> Players = new List<HapticImpulsePlayer>();

        public static void Pulse(float amplitude, float duration)
        {
            foreach (var p in Players) if (p) p.SendHapticImpulse(amplitude, duration);
        }
    }

    /// <summary>
    /// Trzymaj spust = laduj kule ognia, pusc = rzut. Rzut ruchem reki nadaje kierunek i sile,
    /// slaby ruch = strzal w kierunku celowania. Lekkie wspomaganie celowania.
    /// </summary>
    public class SpellHand : MonoBehaviour
    {
        public InputActionProperty trigger;
        public Transform castPoint;
        public Fireball fireballPrefab;
        public GameObject chargeOrbPrefab;
        public float fullChargeTime = 1.0f;
        public float baseCost = 10f;
        public float chargeCost = 14f;

        [Header("Tryb PC")]
        [Tooltip("Jesli ustawione: celowanie z kamery (celownik na srodku ekranu) zamiast ruchu reki")]
        public Camera aimCamera;
        public bool inputEnabled = true;
        public System.Action<float> OnCast;

        HapticImpulsePlayer haptics;
        bool charging, waitRelease, wasEnabled = true;
        float holdTime, hapticTimer;
        GameObject orb;
        AudioSource hum;

        const int Hist = 12;
        readonly Vector3[] posHist = new Vector3[Hist];
        readonly float[] timeHist = new float[Hist];
        int histIdx;

        public float Charge => Mathf.Clamp01(holdTime / (fullChargeTime * (GameManager.I ? GameManager.I.Up.ChargeTimeMul : 1f)));
        static float CostMul => GameManager.I ? GameManager.I.Up.ManaCostMul : 1f;
        static int Shots => GameManager.I && GameManager.I.State == GameState.Playing ? GameManager.I.Up.Shots : 1;
        public bool IsCharging => charging;

        void Awake()
        {
            haptics = GetComponentInParent<HapticImpulsePlayer>();
            if (!haptics) haptics = GetComponentInChildren<HapticImpulsePlayer>();
            if (haptics && !Haptics.Players.Contains(haptics)) Haptics.Players.Add(haptics);
            hum = gameObject.AddComponent<AudioSource>();
            hum.clip = Sfx.Get(Sfx.Id.ChargeLoop);
            hum.loop = true;
            hum.spatialBlend = 1f;
            hum.volume = 0.25f;
            hum.minDistance = 1f;
            if (!castPoint) castPoint = transform;
        }

        void OnEnable()
        {
            if (trigger.action != null) trigger.action.Enable();
        }

        float ReadTrigger()
        {
            var a = trigger.action;
            if (a == null) return 0f;
            try { return a.ReadValue<float>(); }
            catch { return a.IsPressed() ? 1f : 0f; }
        }

        void Update()
        {
            posHist[histIdx] = castPoint.position;
            timeHist[histIdx] = Time.time;
            histIdx = (histIdx + 1) % Hist;

            bool raw = ReadTrigger() > 0.55f;
            if (inputEnabled && !wasEnabled && raw) waitRelease = true;   // klik w menu nie odpala czaru
            wasEnabled = inputEnabled;
            if (!inputEnabled)
            {
                if (charging) CancelCharge();
                return;
            }
            bool pressed = raw;

            if (waitRelease)
            {
                if (!pressed) waitRelease = false;
                return;
            }

            if (pressed && !charging) BeginCharge();
            if (!charging) return;

            holdTime += Time.deltaTime;
            float c = Charge;
            if (orb)
            {
                orb.transform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1.6f, c);
                var l = orb.GetComponentInChildren<Light>();
                if (l) l.intensity = Mathf.Lerp(1f, 4f, c);
            }
            hum.pitch = Mathf.Lerp(0.8f, 1.6f, c);
            hapticTimer -= Time.deltaTime;
            if (hapticTimer <= 0f && haptics)
            {
                haptics.SendHapticImpulse(0.08f + 0.3f * c, 0.06f);
                hapticTimer = 0.08f;
            }
            if (!pressed) Release();
        }

        void BeginCharge()
        {
            var gm = GameManager.I;
            if (gm && !gm.HasMana(baseCost * CostMul))
            {
                Sfx.Play(Sfx.Id.Fizzle, castPoint.position, 0.6f);
                if (haptics) haptics.SendHapticImpulse(0.5f, 0.05f);
                if (aimCamera) { if (gm && gm.screen) gm.screen.Toast("Brak many!  Wypij niebieską miksturę [E]"); }
                else FloatingText.Spawn(castPoint.position + Vector3.up * 0.15f, "Brak many!", new Color(0.4f, 0.7f, 1f), 0.06f);
                waitRelease = true;
                return;
            }
            charging = true;
            holdTime = 0f;
            if (chargeOrbPrefab)
            {
                orb = Instantiate(chargeOrbPrefab, castPoint);
                orb.transform.localPosition = Vector3.zero;
                orb.transform.localRotation = Quaternion.identity;
            }
            hum.Play();
        }

        void CancelCharge()
        {
            charging = false;
            hum.Stop();
            if (orb) Destroy(orb);
        }

        void Release()
        {
            charging = false;
            hum.Stop();
            if (orb) Destroy(orb);
            float c = Charge;
            var gm = GameManager.I;
            if (gm && !gm.TrySpendMana((baseCost + chargeCost * c) * CostMul))
            {
                Sfx.Play(Sfx.Id.Fizzle, castPoint.position, 0.6f);
                return;
            }

            if (aimCamera)
            {
                CastFromCamera(c);
                return;
            }

            Vector3 vel = HandVelocity();
            Vector3 aim = castPoint.forward;
            Vector3 dir;
            float speed;
            if (vel.magnitude > 1.6f)
            {
                dir = (vel.normalized * 0.7f + aim * 0.3f).normalized;
                speed = Mathf.Clamp(vel.magnitude * 4.5f, 18f, 34f);
            }
            else
            {
                dir = aim;
                speed = 22f;
            }

            Goblin target = FindTarget(castPoint.position, dir, 14f);
            if (target)
            {
                Vector3 to = (target.AimPoint - castPoint.position).normalized;
                dir = Vector3.Slerp(dir, to, 0.6f).normalized;
            }

            var fb = Instantiate(fireballPrefab, castPoint.position + dir * 0.05f, Quaternion.LookRotation(dir));
            fb.Launch(dir * speed, c, target);
            SideShots(castPoint.position, dir * speed, c);
            Sfx.Play(Sfx.Id.Cast, castPoint.position, 0.7f, 1.15f - 0.3f * c);
            if (haptics) haptics.SendHapticImpulse(0.5f + 0.5f * c, 0.12f);
            OnCast?.Invoke(c);
        }

        void CastFromCamera(float c)
        {
            var ct = aimCamera.transform;
            Vector3 point = CameraAimPoint(ct);
            Goblin target = FindTarget(ct.position, ct.forward, 6f);
            if (target) point = target.AimPoint;

            Vector3 from = castPoint.position;
            float speed = 28f + 12f * c;
            Vector3 delta = point - from;
            float t = Mathf.Max(0.05f, delta.magnitude / speed);
            // kompensacja lekkiej grawitacji kuli, zeby leciala tam, gdzie celownik
            Vector3 v = delta / t - 0.5f * Physics.gravity * fireballPrefab.gravityScale * t;

            var fb = Instantiate(fireballPrefab, from, Quaternion.LookRotation(v));
            fb.Launch(v, c, target);
            SideShots(from, v, c);
            Sfx.Play(Sfx.Id.Cast, from, 0.7f, 1.15f - 0.3f * c, 0.2f);
            OnCast?.Invoke(c);
        }

        /// <summary>Ulepszenie Deszcz Ognia: dodatkowe, slabsze kule rozchodzace sie wachlarzem.</summary>
        void SideShots(Vector3 from, Vector3 v, float c)
        {
            int n = Shots;
            for (int i = 1; i < n; i++)
            {
                int side = i % 2 == 1 ? 1 : -1;
                float ang = side * 9f * ((i + 1) / 2);
                Vector3 vv = Quaternion.AngleAxis(ang, Vector3.up) * v;
                var fb = Instantiate(fireballPrefab, from, Quaternion.LookRotation(vv));
                fb.Launch(vv, c * 0.7f, FindTarget(from, vv, 8f), 0.6f, 0.8f);
            }
        }

        static readonly RaycastHit[] AimHits = new RaycastHit[32];

        public static Vector3 CameraAimPoint(Transform ct)
        {
            int n = Physics.RaycastNonAlloc(ct.position, ct.forward, AimHits, 400f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 p = ct.position + ct.forward * 90f;
            for (int i = 0; i < n; i++)
            {
                var col = AimHits[i].collider;
                if (col.GetComponentInParent<PassThrough>() || col.GetComponentInParent<Potion>() ||
                    col.GetComponentInParent<Fireball>() || col.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>()) continue;
                if (AimHits[i].distance < best)
                {
                    best = AimHits[i].distance;
                    p = AimHits[i].point;
                }
            }
            return p;
        }

        Vector3 HandVelocity()
        {
            int newest = (histIdx - 1 + Hist) % Hist;
            float tNow = timeHist[newest];
            // probka sprzed ~0.07 s
            for (int k = 1; k < Hist; k++)
            {
                int i = (newest - k + Hist) % Hist;
                float dt = tNow - timeHist[i];
                if (dt >= 0.07f) return (posHist[newest] - posHist[i]) / dt;
            }
            return Vector3.zero;
        }

        static Goblin FindTarget(Vector3 from, Vector3 dir, float maxAngle)
        {
            var gm = GameManager.I;
            if (!gm) return null;
            Goblin best = null;
            float bestAng = maxAngle;
            foreach (var g in gm.Goblins)
            {
                if (!g || g.IsDead) continue;
                float ang = Vector3.Angle(dir, g.AimPoint - from);
                if (ang < bestAng)
                {
                    bestAng = ang;
                    best = g;
                }
            }
            return best;
        }
    }
}
