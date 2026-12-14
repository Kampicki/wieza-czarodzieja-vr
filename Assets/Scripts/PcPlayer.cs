using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WizardTower
{
    /// <summary>
    /// Sterowanie na PC: mysz = rozgladanie, LPM = laduj/rzucaj kule ognia, WASD = chodzenie po szczycie wiezy,
    /// Q/E = mikstury. W menu kamera kraży wokol wiezy, po "Graj" przelatuje na szczyt.
    /// </summary>
    public class PcPlayer : MonoBehaviour
    {
        public Camera cam;
        public Transform staffRoot;
        public SpellHand spell;
        public Vector3 standPos = new Vector3(0f, 9f, 1.6f);
        public float eyeHeight = 1.65f;
        public float walkRadius = 3.3f;
        public float walkSpeed = 2.8f;
        [Tooltip("Przeszkody na szczycie: x, z = srodek, y = promien")]
        public Vector3[] obstacles;
        public Vector3 orbitCenter = new Vector3(0f, 7f, 0f);

        public static float Sensitivity = 1f;
        public bool Paused { get; set; }
        public bool Flying => flyT >= 0f;

        float yaw, pitch = 8f, orbitAngle = 205f, bobT, bob, flyT = -1f, recoil, swayX, swayY, chargeLift;
        Vector3 feet, flyFromPos;
        Quaternion flyFromRot;
        Vector3 staffPos;
        Quaternion staffRot;
        GameState lastState = GameState.Menu;
        bool active;
        System.Action onArrive;

        public void Activate()
        {
            Sensitivity = PlayerPrefs.GetFloat("pc_sens", 1f);
            cam.fieldOfView = PlayerPrefs.GetFloat("pc_fov", 72f);
            // bez gogli kamera nie moze byc sterowana przez sledzenie glowy
            foreach (var b in cam.GetComponents<Behaviour>())
                if (b.GetType().Name.Contains("TrackedPoseDriver")) b.enabled = false;
            if (staffRoot)
            {
                staffPos = staffRoot.localPosition;
                staffRot = staffRoot.localRotation;
            }
            if (spell) spell.OnCast += c => recoil = 0.6f + 0.6f * c;
            feet = standPos;
            active = true;
            PlaceOrbit(0f);
        }

        /// <summary>Z menu: przelot kamery na szczyt wiezy, potem start gry.</summary>
        public void FlyIn(System.Action arrive)
        {
            feet = standPos;
            yaw = 0f;
            pitch = 10f;
            flyFromPos = cam.transform.position;
            flyFromRot = cam.transform.rotation;
            flyT = 0f;
            onArrive = arrive;
        }

        public void SetView(float yawDeg, float pitchDeg)
        {
            yaw = yawDeg;
            pitch = pitchDeg;
        }

        /// <summary>Restart po przegranej: bez przelotu.</summary>
        public void ResetOnTower()
        {
            feet = standPos;
            yaw = 0f;
            pitch = 10f;
        }

        void LateUpdate()
        {
            if (!active) return;
            var gm = GameManager.I;
            if (!gm) return;

            var st = gm.State;
            if (st != lastState)
            {
                if (st == GameState.Playing && lastState == GameState.Menu && flyT < 0f) ResetOnTower();
                lastState = st;
            }

            float udt = Time.unscaledDeltaTime;
            bool control = st == GameState.Playing && !Paused && flyT < 0f;
            if (spell) spell.inputEnabled = control;
            if (staffRoot) staffRoot.gameObject.SetActive(st != GameState.Menu && flyT < 0f);

            if (flyT >= 0f)
            {
                flyT += udt / 1.7f;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(flyT));
                var toPos = feet + Vector3.up * eyeHeight;
                var toRot = Quaternion.Euler(pitch, yaw, 0f);
                // luk w gore, zeby nie przeleciec przez blanki
                var p = Vector3.Lerp(flyFromPos, toPos, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 4f;
                cam.transform.SetPositionAndRotation(p, Quaternion.Slerp(flyFromRot, toRot, Mathf.SmoothStep(0f, 1f, k)));
                if (flyT >= 1f)
                {
                    flyT = -1f;
                    var a = onArrive;
                    onArrive = null;
                    a?.Invoke();
                }
                return;
            }

            if (st == GameState.Menu)
            {
                PlaceOrbit(udt);
                return;
            }

            float dt = Time.deltaTime;
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            Vector2 look = Vector2.zero;
            bool moving = false;

            if (control)
            {
                if (mouse != null) look = mouse.delta.ReadValue() * 0.065f * Sensitivity;
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -75f, 82f);

                if (kb != null)
                {
                    Vector2 mv = Vector2.zero;
                    if (kb.wKey.isPressed || kb.upArrowKey.isPressed) mv.y += 1f;
                    if (kb.sKey.isPressed || kb.downArrowKey.isPressed) mv.y -= 1f;
                    if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) mv.x += 1f;
                    if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) mv.x -= 1f;
                    if (mv.sqrMagnitude > 0f)
                    {
                        moving = true;
                        var dir = Quaternion.Euler(0f, yaw, 0f) * new Vector3(mv.x, 0f, mv.y).normalized;
                        feet += dir * walkSpeed * dt;
                        Constrain();
                    }

                    if (kb.qKey.wasPressedThisFrame || kb.digit1Key.wasPressedThisFrame) Drink(Potion.Kind.Health);
                    if (kb.eKey.wasPressedThisFrame || kb.digit2Key.wasPressedThisFrame) Drink(Potion.Kind.Mana);
                }
            }

            bobT += dt * (moving ? 9f : 0f);
            bob = Mathf.Lerp(bob, moving ? Mathf.Sin(bobT) * 0.035f : 0f, dt * 10f);
            cam.transform.SetPositionAndRotation(feet + Vector3.up * (eyeHeight + bob), Quaternion.Euler(pitch, yaw, 0f));

            // rozdzka w kadrze: kolysanie, uniesienie przy ladowaniu, odrzut przy rzucie
            if (staffRoot)
            {
                swayX = Mathf.Lerp(swayX, Mathf.Clamp(-look.x * 0.004f, -0.05f, 0.05f), dt * 8f);
                swayY = Mathf.Lerp(swayY, Mathf.Clamp(-look.y * 0.004f, -0.05f, 0.05f), dt * 8f);
                float charge = spell && spell.IsCharging ? spell.Charge : 0f;
                chargeLift = Mathf.Lerp(chargeLift, charge, dt * 10f);
                recoil = Mathf.MoveTowards(recoil, 0f, dt * 4f);
                float walk = moving ? Mathf.Sin(bobT * 0.5f) * 0.012f : 0f;
                staffRoot.localPosition = staffPos + new Vector3(swayX - chargeLift * 0.06f + walk, swayY + chargeLift * 0.05f + Mathf.Abs(walk), -recoil * 0.09f);
                staffRoot.localRotation = staffRot * Quaternion.Euler(-recoil * 14f - chargeLift * 6f, chargeLift * -5f, swayX * 120f);
            }
        }

        void PlaceOrbit(float udt)
        {
            orbitAngle += udt * 4.5f;
            var rot = Quaternion.Euler(0f, orbitAngle, 0f);
            var pos = orbitCenter + rot * new Vector3(0f, 9f, -27f);
            var look = orbitCenter + Vector3.up * 3.5f + rot * new Vector3(-7f, 0f, 0f);   // wieza po prawej, menu po lewej
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(look - pos));
        }

        void Constrain()
        {
            var flat = new Vector2(feet.x, feet.z);
            if (flat.magnitude > walkRadius) flat = flat.normalized * walkRadius;
            if (obstacles != null)
                foreach (var o in obstacles)
                {
                    var c = new Vector2(o.x, o.z);
                    var d = flat - c;
                    if (d.magnitude < o.y) flat = c + (d.sqrMagnitude > 1e-6f ? d.normalized : Vector2.up) * o.y;
                }
            feet = new Vector3(flat.x, standPos.y, flat.y);
        }

        void Drink(Potion.Kind k)
        {
            var mouth = cam.transform.position - cam.transform.up * 0.1f + cam.transform.forward * 0.2f;
            if (!Potion.DrinkFirst(k, mouth))
            {
                Sfx.Play(Sfx.Id.Fizzle, mouth, 0.5f, 1f, 0f);
                var gm = GameManager.I;
                if (gm && gm.screen) gm.screen.Toast(k == Potion.Kind.Health ? "Czerwona mikstura jeszcze się warzy..." : "Niebieska mikstura jeszcze się warzy...");
            }
        }
    }
}
