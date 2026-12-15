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
    /// Luk.
    /// VR: luk trzymasz w jednej rece, druga reka lapiesz cieciwe spustem (blisko luku), naciagasz i puszczasz.
    ///     Kierunek strzalu = od reki przez majdan, sila = jak mocno naciagniesz.
    /// PC: przytrzymaj LPM = naciaganie, pusc = strzal w srodek ekranu.
    /// Celownika nie ma: przy naciaganiu widac tor lotu strzaly (<see cref="ArrowTrajectory"/>), w VR i na PC.
    /// Cieciwa to LineRenderer miedzy koncami ramion (NockTop / NockBottom z modelu).
    /// </summary>
    public class Bow : MonoBehaviour
    {
        [Header("Model")]
        public Transform nockTop;
        public Transform nockBottom;
        public Transform rest;
        public LineRenderer stringLine;
        public Arrow arrowPrefab;

        [Header("Sterowanie")]
        public InputActionProperty drawAction;
        [Tooltip("VR: druga akcja, ktora tez lapie cieciwe (grip) - gracze odruchowo uzywaja obu")]
        public InputActionProperty altDrawAction;
        [Tooltip("VR: punkt chwytu reki, ktora naciaga cieciwe")]
        public Transform drawHand;
        [Tooltip("PC: celowanie z kamery (w srodek ekranu)")]
        public Camera aimCamera;
        public float maxDraw = 0.45f;
        public float grabRadius = 0.24f;
        public float pcDrawTime = 0.7f;
        public float pcDrawDistance = 0.34f;
        public bool inputEnabled = true;
        public System.Action<float> OnShot;
        /// <summary>Kazdy strzal z dowolnego luku (samouczek).</summary>
        public static event System.Action<float> AnyShot;
        [System.NonSerialized] public float demoDraw = -1f;   // tryb zrzutow ekranu: trzymaj naciagniety
        [System.NonSerialized] public float testInput = -1f;  // testy: udawany spust (0..1)

        HapticImpulsePlayer bowHaptics, handHaptics;
        Arrow nocked;
        bool drawing, waitRelease, wasEnabled = true, prevPressed, inZone;
        Quaternion baseLocalRot;
        float draw01, holdT, lastTick, wobble, reloadT;
        Vector3 nockRestLocal, fwdLocal = Vector3.forward, upLocal = Vector3.up, stringPoint;
        AudioSource audioSrc;

        public bool IsDrawing => drawing;
        public float Draw => drawing ? draw01 : 0f;
        bool PcMode => aimCamera;
        static Upgrades Up => GameManager.I ? GameManager.I.Up : null;

        void Awake()
        {
            bowHaptics = GetComponentInParent<HapticImpulsePlayer>();
            if (drawHand) handHaptics = drawHand.GetComponentInParent<HapticImpulsePlayer>();
            foreach (var h in new[] { bowHaptics, handHaptics })
                if (h && !Haptics.Players.Contains(h)) Haptics.Players.Add(h);
            audioSrc = gameObject.AddComponent<AudioSource>();
            audioSrc.playOnAwake = false;
            audioSrc.spatialBlend = PcMode ? 0f : 1f;
            audioSrc.minDistance = 1f;
            Calibrate();
            baseLocalRot = transform.localRotation;
            ArrowTrajectory.Create(this);
        }

        /// <summary>
        /// Punkt nasadki na cieciwie w spoczynku: na wysokosci podporki, w plaszczyznie cieciwy.
        /// Osie liczone z modelu (cieciwa + podporka), niezalezne od tego, jak model wyszedl z Blendera.
        /// Liczone od nowa po zmianie ksztaltu luku (postac).
        /// </summary>
        void Calibrate()
        {
            Vector3 top = transform.InverseTransformPoint(nockTop.position), bottom = transform.InverseTransformPoint(nockBottom.position);
            Vector3 r = transform.InverseTransformPoint(rest.position);
            Vector3 mid = (top + bottom) * 0.5f;
            upLocal = (top - bottom).normalized;
            nockRestLocal = mid + upLocal * Vector3.Dot(r - mid, upLocal);
            fwdLocal = (r - nockRestLocal).normalized;
            stringPoint = transform.TransformPoint(nockRestLocal);
        }

        // ------------------------------------------------------------------ wyglad postaci

        Transform modelRoot;
        Vector3 modelScale;
        float stringWidth;
        readonly List<(Material mat, Color orig, int part)> bowMats = new List<(Material, Color, int)>();
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        /// <summary>
        /// Luk postaci: dluzsze albo krotsze ramiona, grubsze albo ciensze drewno i inne kolory
        /// (drewno, okucia, owijacz). Ten sam model z Blendera, zmieniany w locie.
        /// </summary>
        public void ApplyHero(HeroDef h)
        {
            if (!nockTop || !nockBottom || !rest || h == null) return;
            if (!modelRoot)
            {
                modelRoot = nockTop.parent;
                modelScale = modelRoot.localScale;
                stringWidth = stringLine ? stringLine.widthMultiplier : 0.005f;
                foreach (var r in modelRoot.GetComponentsInChildren<Renderer>(true))
                    foreach (var m in r.materials)   // kopie materialow tylko dla tego luku
                    {
                        string n = m.name;
                        int part = n.StartsWith("WoodDark") ? 1 : n.StartsWith("Wood") ? 0 : n.StartsWith("Gold") ? 2 : n.StartsWith("Leather") ? 3 : -1;
                        if (part >= 0 && m.HasProperty(BaseColorId)) bowMats.Add((m, m.GetColor(BaseColorId), part));
                    }
            }

            // os ramion luku w ukladzie modelu: wzdluz niej skala "limb", w poprzek "thick"
            Vector3 axis = modelRoot.InverseTransformDirection(nockTop.position - nockBottom.position);
            axis = new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z));
            int k = axis.x > axis.y && axis.x > axis.z ? 0 : axis.y > axis.z ? 1 : 2;
            Vector3 s = Vector3.one * h.thick;
            s[k] = h.limb;
            modelRoot.localScale = Vector3.Scale(modelScale, s);
            Calibrate();

            foreach (var (mat, orig, part) in bowMats)
            {
                Color? c = part == 0 ? h.wood : part == 1 ? h.woodDark : part == 2 ? h.metal : h.grip;
                mat.SetColor(BaseColorId, c ?? orig);
            }
            if (stringLine) stringLine.widthMultiplier = stringWidth * Mathf.Lerp(1f, h.thick, 0.7f);
        }

        void OnEnable()
        {
            if (drawAction.action != null) drawAction.action.Enable();
            if (altDrawAction.action != null) altDrawAction.action.Enable();
        }

        void OnDisable()
        {
            if (nocked) Destroy(nocked.gameObject);
            nocked = null;
            drawing = false;
        }

        float ReadAction()
        {
            if (testInput >= 0f) return testInput;
            return Mathf.Max(Read(drawAction.action), Read(altDrawAction.action));
        }

        static float Read(InputAction a)
        {
            if (a == null) return 0f;
            try { return a.ReadValue<float>(); }
            catch { return a.IsPressed() ? 1f : 0f; }
        }

        Vector3 RestWorld => rest.position;
        Vector3 Fwd => transform.TransformDirection(fwdLocal);
        Vector3 UpDir => transform.TransformDirection(upLocal);
        Vector3 NockRestWorld => transform.TransformPoint(nockRestLocal);
        /// <summary>Miejsce, gdzie reka lapie cieciwe (VR).</summary>
        public Vector3 NockPoint => NockRestWorld;

        void Update()
        {
            if (Time.timeScale == 0f) return;   // pauza
            if (demoDraw >= 0f)
            {
                if (!nocked) Nock(0f);
                drawing = true;
                draw01 = demoDraw;
                return;
            }
            bool pressed = ReadAction() > 0.5f;
            bool down = pressed && !prevPressed;
            prevPressed = pressed;
            if (inputEnabled && !wasEnabled && pressed) waitRelease = true;   // klik w menu nie strzela
            wasEnabled = inputEnabled;
            if (!inputEnabled)
            {
                if (drawing) Cancel();
                if (PcMode && nocked && GameManager.I && GameManager.I.State != GameState.Playing) { Destroy(nocked.gameObject); nocked = null; }
                return;
            }
            if (waitRelease)
            {
                if (!pressed) waitRelease = false;
                return;
            }

            if (PcMode) UpdatePc(pressed);
            else UpdateVr(pressed, down);
        }

        // ------------------------------------------------------------------ PC

        void UpdatePc(bool pressed)
        {
            if (!drawing)
            {
                if (!nocked)
                {
                    reloadT -= Time.deltaTime;
                    if (reloadT <= 0f) Nock(0.25f);
                }
                if (pressed && nocked)
                {
                    drawing = true;
                    holdT = 0f;
                    lastTick = 0f;
                    Play(Sfx.Id.BowDraw, 0.55f, 1.1f);
                }
                return;
            }
            if (!pressed)
            {
                ReleasePc();   // naciag z poprzedniej klatki = dokladnie ten tor, ktory gracz widzial
                return;
            }
            holdT += Time.deltaTime;
            draw01 = Mathf.Clamp01(holdT / (pcDrawTime * DrawTimeMul));
        }

        float PcPower => Mathf.Lerp(0.18f, 1f, draw01);

        void PcShot(out Vector3 from, out Vector3 v)
        {
            var ct = aimCamera.transform;
            from = rest.position + ct.forward * 0.05f;
            float speed = Mathf.Lerp(25f, 60f, PcPower) * SpeedMul;
            // strzala wylatuje prosto w strone srodka ekranu i opada (grawitacja) - gdzie spadnie, pokazuje tor lotu;
            // do idacych goblinow trzeba mierzyc z wyprzedzeniem
            v = (CameraAimPoint(ct) - from).normalized * speed;
        }

        void ReleasePc()
        {
            PcShot(out var from, out var v);
            Fire(from, v, PcPower);
        }

        // ------------------------------------------------------------------ VR

        void UpdateVr(bool pressed, bool down)
        {
            if (!drawHand) return;
            Vector3 hand = drawHand.position;
            if (!drawing)
            {
                bool near = Vector3.Distance(hand, NockRestWorld) < grabRadius;
                if (near && !inZone && handHaptics) handHaptics.SendHapticImpulse(0.15f, 0.03f);
                inZone = near;
                if (down && near)
                {
                    Nock(0f);
                    drawing = true;
                    lastTick = 0f;
                    Play(Sfx.Id.BowDraw, 0.5f, 1f);
                    if (handHaptics) handHaptics.SendHapticImpulse(0.4f, 0.05f);
                }
                return;
            }
            if (!pressed)
            {
                ReleaseVr();
                return;
            }
            float braceToHand = Vector3.Distance(hand, RestWorld);
            if (braceToHand > maxDraw + 0.75f)
            {
                Cancel();   // reka odjechala daleko - strzala spada
                return;
            }
            float full = maxDraw * Mathf.Sqrt(DrawTimeMul);
            float pull = Vector3.Dot(NockRestWorld - hand, Fwd);
            draw01 = Mathf.Clamp01(pull / full);
            if (draw01 - lastTick > 0.06f)
            {
                lastTick = draw01;
                if (handHaptics) handHaptics.SendHapticImpulse(0.08f + 0.3f * draw01, 0.03f);
                if (bowHaptics) bowHaptics.SendHapticImpulse(0.04f + 0.15f * draw01, 0.03f);
            }
            else if (draw01 < lastTick - 0.1f) lastTick = draw01;
        }

        /// <summary>VR: slabiej naciagniety luk nie strzela (puszczenie cieciwy = anulowanie).</summary>
        const float MinVrDraw = 0.12f;

        void VrShot(out Vector3 from, out Vector3 v)
        {
            Vector3 dir = (RestWorld - stringPoint).normalized;
            from = RestWorld + dir * 0.02f;
            v = dir * VrArrowSpeed;
        }

        void ReleaseVr()
        {
            if (draw01 < MinVrDraw)
            {
                Cancel();
                return;
            }
            VrShot(out var from, out var v);
            Fire(from, v, draw01);
            if (handHaptics) handHaptics.SendHapticImpulse(0.6f + 0.4f * draw01, 0.08f);
            if (bowHaptics) bowHaptics.SendHapticImpulse(0.4f + 0.4f * draw01, 0.12f);
        }

        // ------------------------------------------------------------------ wspolne

        /// <summary>Strzal, ktory padlby, gdyby puscic cieciwe teraz: skad wylatuje grot i z jaka predkoscia.
        /// false = luk nienaciagniety albo naciagniety za slabo. Te same liczby, z ktorych korzysta prawdziwy strzal.</summary>
        public bool TryGetShot(out Vector3 from, out Vector3 velocity)
        {
            from = velocity = Vector3.zero;
            if (!drawing || (!PcMode && draw01 < MinVrDraw)) return false;
            if (PcMode) PcShot(out from, out velocity);
            else VrShot(out from, out velocity);
            return true;
        }

        /// <summary>Predkosc strzaly w VR przy obecnym naciagu (strzala leci tam, gdzie wskazuje luk).</summary>
        public float VrArrowSpeed => Mathf.Lerp(16f, 60f, draw01) * SpeedMul;

        static float SpeedMul =>(1f + 0.08f * (Up != null ? Up.Level(UpgradeType.ChargeSpeed) : 0)) * Heroes.Current.speed;
        /// <summary>Czas naciagu: ulepszenie "Szybki Naciag" i luk postaci (krasnolud wolniej, elfka szybciej).</summary>
        static float DrawTimeMul => (Up != null ? Up.ChargeTimeMul : 1f) * Heroes.Current.drawTime;

        void Nock(float volume)
        {
            nocked = Instantiate(arrowPrefab, transform);
            nocked.transform.position = NockRestWorld;
            nocked.transform.rotation = Quaternion.LookRotation(Fwd, UpDir);
            if (volume > 0f) Play(Sfx.Id.Nock, volume, 1f);
        }

        void Cancel()
        {
            drawing = false;
            draw01 = 0f;
            if (nocked && !PcMode)
            {
                Destroy(nocked.gameObject);
                nocked = null;
            }
        }

        void Fire(Vector3 tipFrom, Vector3 v, float power)
        {
            drawing = false;
            var arrow = nocked ? nocked : Instantiate(arrowPrefab);
            nocked = null;
            Vector3 dir = v.normalized;
            arrow.transform.SetParent(null, true);
            arrow.transform.localScale = Vector3.one;
            arrow.transform.rotation = Quaternion.LookRotation(dir);
            arrow.transform.position = tipFrom - dir * arrow.length;
            arrow.Launch(v, power, 1f);

            // salwa (ulepszenie): dodatkowe strzaly ciasnym wachlarzem (1.2 st. - z 25 m ok. pol metra obok glownej),
            // zeby trafialy ten sam cel albo gobliny idace obok, a nie lecialy w pustke
            int extra = Up != null ? Up.Shots - 1 : 0;
            Vector3 axis = PcMode ? aimCamera.transform.up : UpDir;
            for (int i = 1; i <= extra; i++)
            {
                int side = i % 2 == 1 ? 1 : -1;
                float ang = side * 1.2f * ((i + 1) / 2);
                Vector3 vv = Quaternion.AngleAxis(ang, axis) * v;
                var a2 = Instantiate(arrowPrefab, tipFrom - vv.normalized * arrow.length, Quaternion.LookRotation(vv));
                a2.Launch(vv, power * 0.85f, 0.65f);
            }

            Play(Sfx.Id.BowShoot, 0.9f, Random.Range(0.95f, 1.08f));
            Sfx.Play(Sfx.Id.ArrowWhoosh, tipFrom + dir * 1.5f, 0.35f + 0.3f * power, Random.Range(0.9f, 1.2f), PcMode ? 0.3f : 1f);
            wobble = 1f;
            reloadT = 0.22f;
            OnShot?.Invoke(power);
            AnyShot?.Invoke(power);
            draw01 = 0f;
        }

        void Play(Sfx.Id id, float vol, float pitch)
        {
            var clip = Sfx.Get(id);
            if (!clip) return;
            audioSrc.pitch = pitch;
            audioSrc.PlayOneShot(clip, vol * Sfx.Volume);
        }

        void LateUpdate()
        {
            if (!PcMode && drawHand) AlignVr();
            // cieciwa i zalozona strzala
            Vector3 restN = NockRestWorld;
            if (drawing)
            {
                if (PcMode)
                    stringPoint = transform.TransformPoint(nockRestLocal - fwdLocal * pcDrawDistance * draw01);
                else
                {
                    Vector3 hand = drawHand.position;
                    Vector3 off = hand - RestWorld;
                    float maxLen = Vector3.Distance(restN, RestWorld) + maxDraw * 1.15f;
                    if (off.magnitude > maxLen) off = off.normalized * maxLen;
                    // reka przed cieciwa: cieciwa zostaje w spoczynku
                    stringPoint = Vector3.Dot(restN - hand, Fwd) > 0f ? RestWorld + off : restN;
                }
            }
            else
            {
                wobble = Mathf.MoveTowards(wobble, 0f, Time.deltaTime * 4f);
                stringPoint = restN + Fwd * Mathf.Sin(Time.time * 70f) * 0.02f * wobble;
            }

            if (stringLine)
            {
                stringLine.positionCount = 3;
                stringLine.SetPosition(0, nockTop.position);
                stringLine.SetPosition(1, stringPoint);
                stringLine.SetPosition(2, nockBottom.position);
            }
            if (nocked)
            {
                // PC: strzala celuje w srodek ekranu (jak w grach FPS), VR: od cieciwy przez majdan
                Vector3 dir = PcMode ? aimCamera.transform.position + aimCamera.transform.forward * 40f - stringPoint : RestWorld - stringPoint;
                if (dir.sqrMagnitude < 1e-4f) dir = Fwd;
                nocked.transform.SetPositionAndRotation(stringPoint, Quaternion.LookRotation(dir.normalized, UpDir));
            }
        }

        /// <summary>
        /// VR: w spoczynku luk siedzi w dloni tak, jak go zlozyl builder. Przy naciaganiu obraca sie
        /// tak, by strzala lezala na linii reka-majdan (jak prawdziwy luk) - wtedy celuje sie naturalnie,
        /// niezaleznie od tego, jak kontroler lezy w dloni.
        /// </summary>
        void AlignVr()
        {
            Quaternion baseRot = transform.parent ? transform.parent.rotation * baseLocalRot : baseLocalRot;
            Quaternion target = baseRot;
            if (drawing)
            {
                Vector3 dir = RestWorld - drawHand.position;   // linia strzaly: reka -> podporka
                Vector3 baseFwd = baseRot * fwdLocal;
                if (dir.sqrMagnitude > 0.0025f && Vector3.Dot(dir.normalized, baseFwd) > 0.2f)
                {
                    dir.Normalize();
                    Vector3 up = Vector3.ProjectOnPlane(baseRot * upLocal, dir);
                    if (up.sqrMagnitude < 1e-4f) up = Vector3.ProjectOnPlane(Vector3.up, dir);
                    target = Quaternion.LookRotation(dir, up.normalized) * Quaternion.Inverse(Quaternion.LookRotation(fwdLocal, upLocal));
                }
            }
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-22f * Time.deltaTime));
        }

        // ------------------------------------------------------------------ celowanie

        static readonly RaycastHit[] AimHits = new RaycastHit[32];

        public static Vector3 CameraAimPoint(Transform ct) => CameraAimPoint(ct, out _);

        public static Vector3 CameraAimPoint(Transform ct, out Goblin hitGoblin)
        {
            hitGoblin = null;
            int n = Physics.RaycastNonAlloc(ct.position, ct.forward, AimHits, 400f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 p = ct.position + ct.forward * 90f;
            for (int i = 0; i < n; i++)
            {
                var col = AimHits[i].collider;
                if (col.GetComponentInParent<PassThrough>() || col.GetComponentInParent<Arrow>() ||
                    col.GetComponentInParent<Fireball>() || col.GetComponentInParent<Unity.XR.CoreUtils.XROrigin>()) continue;
                var g = col.GetComponentInParent<Goblin>();
                if (g && g.IsDead) continue;
                if (AimHits[i].distance < best)
                {
                    best = AimHits[i].distance;
                    p = AimHits[i].point;
                    hitGoblin = g;
                }
            }
            return p;
        }
    }
}
