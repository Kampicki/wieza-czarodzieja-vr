using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WizardTower
{
    /// <summary>
    /// Przyciski w goglach (dodawane przez Platform tylko w trybie VR):
    ///   MENU (lewy kontroler)  = pauza / powrot do gry,
    ///   B / Y                  = pomin samouczek, a w pauzie: wyjscie do menu glownego.
    /// Do tego automatyczna wysokosc: kto gra na siedzaco, dostaje widok podniesiony ponad mur wiezy.
    /// </summary>
    public class VrControls : MonoBehaviour
    {
        static InputAction menu, secondary;

        public static bool Paused { get; private set; }

        /// <summary>B albo Y wcisniete w tej klatce (pomin samouczek).</summary>
        public static bool SkipPressed => secondary != null && secondary.enabled && secondary.WasPressedThisFrame();

        [Tooltip("Ponizej tej wysokosci oczu (nad podloga wiezy) gracz uznawany jest za siedzacego")]
        public float seatedBelow = 1.2f;
        [Tooltip("Wysokosc oczu po podniesieniu widoku")]
        public float seatedEye = 1.5f;

        XROrigin origin;
        bool heightChecked;

        void OnEnable()
        {
            menu = new InputAction("VrMenu", InputActionType.Button);
            menu.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            menu.AddBinding("<XRController>{LeftHand}/menu");
            menu.Enable();
            secondary = new InputAction("VrSecondary", InputActionType.Button);
            secondary.AddBinding("<XRController>{LeftHand}/{SecondaryButton}");
            secondary.AddBinding("<XRController>{RightHand}/{SecondaryButton}");
            secondary.Enable();
        }

        void OnDisable()
        {
            if (Paused) SetPaused(false);
            menu?.Dispose();
            secondary?.Dispose();
            menu = secondary = null;
        }

        void Start() => origin = FindFirstObjectByType<XROrigin>();

        void Update()
        {
            var gm = GameManager.I;
            if (!gm) return;

            if (gm.State != GameState.Playing)
            {
                if (Paused) SetPaused(false);
                heightChecked = false;   // nowa gra = sprawdz jeszcze raz (podniesiony widok juz nie spelni warunku)
                return;
            }

            if (!heightChecked)
            {
                heightChecked = true;
                FitHeight();
            }

            if (menu.WasPressedThisFrame()) SetPaused(!Paused);
            else if (Paused && secondary.WasPressedThisFrame())
            {
                SetPaused(false);
                gm.ReturnToMenu();
            }
        }

        public void SetPaused(bool p)
        {
            if (Paused == p) return;
            Paused = p;
            Time.timeScale = p ? 0f : 1f;
            AudioListener.pause = p;
            Haptics.Pulse(0.3f, 0.05f);
            var gm = GameManager.I;
            if (gm && gm.hud)
            {
                if (p) gm.hud.Message("Pauza", "MENU - wróć do gry     B - menu główne", 1e6f);
                else gm.hud.Message("", "", 0.01f);
            }
        }

        /// <summary>Zrzuty ekranu i testy bez gogli: glowa i rece nie sa sledzone, ustawia sie je recznie.</summary>
        public static void ManualPoses()
        {
            var o = FindFirstObjectByType<XROrigin>();
            if (!o) return;
            foreach (var t in o.GetComponentsInChildren<UnityEngine.InputSystem.XR.TrackedPoseDriver>(true)) t.enabled = false;
        }

        /// <summary>Gracz na siedzaco widzi tylko mur - podnies widok tak, jakby stal.</summary>
        void FitHeight()
        {
            if (!origin || !origin.Camera || !origin.CameraFloorOffsetObject) return;
            float eye = origin.CameraInOriginSpaceHeight;
            if (eye < 0.2f || eye >= seatedBelow) return;
            origin.CameraFloorOffsetObject.transform.localPosition += Vector3.up * (seatedEye - eye);
            Debug.Log("[WizardTower] VR: oczy na " + eye.ToString("F2") + " m - podnosze widok do " + seatedEye + " m");
        }
    }
}
