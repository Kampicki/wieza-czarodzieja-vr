using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

namespace WizardTower
{
    /// <summary>
    /// Po starcie sprawdza, czy sa podlaczone gogle VR.
    /// Tak  -> tryb VR (kontrolery, kula startowa, tablica na wiezy).
    /// Nie  -> tryb PC (mysz + klawiatura, menu glowne i HUD na ekranie).
    /// Argumenty: -pc (wymus PC), -xrsim (symulator XR zamiast trybu PC), -vrshots (zrzuty z widoku VR).
    /// </summary>
    public class Platform : MonoBehaviour
    {
        public static bool IsVR { get; private set; }
        public static bool Ready { get; private set; }
        /// <summary>Testy: wymus tryb VR bez gogli.</summary>
        public static bool ForceVR;

        [Tooltip("Obiekty tylko dla VR (kontrolery, kula startowa, napisy w swiecie)")]
        public GameObject[] vrOnly;
        public PcPlayer pcPlayer;
        public ScreenUI screenUI;
        public GameObject simulatorPrefab;
        public float detectTime = 1.0f;

        /// <summary>
        /// Gogle renderuja dwa obrazy w wysokiej rozdzielczosci - na slabszym PC trzeba odpuscic
        /// najdrozsze efekty, inaczej klatkuje (a w VR to od razu mdlosci).
        /// </summary>
        static void VrQuality()
        {
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.msaaSampleCount = 2;
                urp.shadowDistance = 70f;
            }
            foreach (var f in Resources.FindObjectsOfTypeAll<ScriptableRendererFeature>())
                if (f && f.GetType().Name.Contains("AmbientOcclusion")) f.SetActive(false);
            Debug.Log("[WizardTower] VR: MSAA 2x, cienie 70 m, bez SSAO");
        }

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
            bool vrShots = HasArg("-vrshots");   // zrzuty ekranu z widoku gogli (bez gogli)
            bool forcePc = HasArg("-pc") && !vrShots;
            IsVR = ForceVR || vrShots || (!forcePc && (XRSettings.isDeviceActive || sim));
            if (sim && simulatorPrefab) Instantiate(simulatorPrefab);

            foreach (var g in vrOnly) if (g) g.SetActive(IsVR);
            if (IsVR && !GetComponent<VrControls>()) gameObject.AddComponent<VrControls>();
            if (IsVR && XRSettings.isDeviceActive && !Application.isEditor) VrQuality();
            if (pcPlayer)
            {
                if (IsVR && pcPlayer.bowRoot) pcPlayer.bowRoot.gameObject.SetActive(false);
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
