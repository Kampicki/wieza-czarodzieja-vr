using System.Collections;
using UnityEngine;
using UnityEngine.XR;

namespace WizardTower
{
    /// <summary>
    /// Po starcie sprawdza, czy sa podlaczone gogle VR.
    /// Tak  -> tryb VR (kontrolery, kula startowa, tablica na wiezy).
    /// Nie  -> tryb PC (mysz + klawiatura, menu glowne i HUD na ekranie).
    /// Argumenty: -pc (wymus PC), -xrsim (symulator XR zamiast trybu PC).
    /// </summary>
    public class Platform : MonoBehaviour
    {
        public static bool IsVR { get; private set; }
        public static bool Ready { get; private set; }

        [Tooltip("Obiekty tylko dla VR (kontrolery, kula startowa, napisy w swiecie)")]
        public GameObject[] vrOnly;
        public PcPlayer pcPlayer;
        public ScreenUI screenUI;
        public GameObject simulatorPrefab;
        public float detectTime = 1.0f;

        void Awake()
        {
            IsVR = false;
            Ready = false;
        }

        IEnumerator Start()
        {
            yield return null;
            float t = 0f;
            while (t < detectTime && !XRSettings.isDeviceActive)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            bool sim = HasArg("-xrsim");
            bool forcePc = HasArg("-pc");
            IsVR = !forcePc && (XRSettings.isDeviceActive || sim);
            if (sim && simulatorPrefab) Instantiate(simulatorPrefab);

            foreach (var g in vrOnly) if (g) g.SetActive(IsVR);
            if (pcPlayer)
            {
                if (IsVR && pcPlayer.staffRoot) pcPlayer.staffRoot.gameObject.SetActive(false);
                pcPlayer.gameObject.SetActive(!IsVR);
                if (!IsVR) pcPlayer.Activate();
            }
            if (screenUI)
            {
                if (IsVR) screenUI.gameObject.SetActive(false);
                else screenUI.Activate();
            }
            Ready = true;
            Debug.Log("[WizardTower] Tryb: " + (IsVR ? "VR (" + XRSettings.loadedDeviceName + ")" : "PC (mysz + klawiatura)"));
        }

        public static bool HasArg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;
    }
}
