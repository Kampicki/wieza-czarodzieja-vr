using System.Collections;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Jaskinie goblinow. Na poczatku gry otwarta jest tylko pierwsza; po kazdym pokonanym bossie
    /// z ziemi wynurza sie kolejna (z pylem, drzeniem i hukiem), a od niej do wiezy "udeptuje sie" nowa sciezka.
    /// </summary>
    public class Caves : MonoBehaviour
    {
        public static Caves I { get; private set; }

        /// <summary>Indeksy jak w <see cref="GoblinPaths"/>.</summary>
        public CaveGate[] gates;

        public int OpenCount { get; private set; } = 1;
        public bool CanOpenMore => gates != null && OpenCount < gates.Length;
        public bool IsOpen(int i) => i < OpenCount;

        void Awake() => I = this;

        void Start() => ResetAll();

        /// <summary>Nowa gra / menu: tylko pierwsza jaskinia, reszta pod ziemia.</summary>
        public void ResetAll()
        {
            StopAllCoroutines();
            OpenCount = 1;
            if (gates == null) return;
            for (int i = 0; i < gates.Length; i++) if (gates[i]) gates[i].SetOpen(i < OpenCount);
        }

        /// <summary>Od razu (bez animacji) ustawia liczbe otwartych jaskin - zrzuty ekranu i testy.</summary>
        public void SetOpenCount(int n)
        {
            StopAllCoroutines();
            OpenCount = Mathf.Clamp(n, 1, gates != null ? Mathf.Max(1, gates.Length) : 1);
            if (gates == null) return;
            for (int i = 0; i < gates.Length; i++) if (gates[i]) gates[i].SetOpen(i < OpenCount);
        }

        /// <summary>Wypycha z ziemi nastepna jaskinie (trwa kilka sekund).</summary>
        public IEnumerator OpenNext()
        {
            if (!CanOpenMore) yield break;
            var g = gates[OpenCount];
            OpenCount++;
            if (g) yield return g.Emerge();
        }
    }
}
