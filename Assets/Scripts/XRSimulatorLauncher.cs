using System.Collections;
using UnityEngine;
using UnityEngine.XR;

namespace WizardTower
{
    /// <summary>
    /// Jesli gogle nie sa podlaczone, odpala XR Interaction Simulator (sterowanie mysza + klawiatura),
    /// zeby dalo sie testowac gre na zwyklym komputerze.
    /// </summary>
    public class XRSimulatorLauncher : MonoBehaviour
    {
        public GameObject simulatorPrefab;
        public bool forceSimulator;

        IEnumerator Start()
        {
            yield return null;
            yield return new WaitForSeconds(0.5f);
            bool hmd = XRSettings.isDeviceActive;
            if ((forceSimulator || !hmd) && simulatorPrefab)
            {
                Debug.Log("[WizardTower] Brak gogli VR - uruchamiam symulator XR.");
                Instantiate(simulatorPrefab);
            }
            else
            {
                Debug.Log("[WizardTower] Gogle VR aktywne: " + XRSettings.loadedDeviceName);
            }
        }
    }
}
