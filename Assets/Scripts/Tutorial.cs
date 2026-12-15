using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WizardTower
{
    /// <summary>
    /// Samouczek przed pierwsza fala: strzal z luku, zestrzelenie manekinow,
    /// skad nadchodza wrogowie. Odpala sie przy pierwszej grze (albo z "Jak grac"), TAB / B = pomin.
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        const string Pref = "tut_done";
        public const int Steps = 4;

        public static bool Done
        {
            get => PlayerPrefs.GetInt(Pref, 0) == 1;
            set { PlayerPrefs.SetInt(Pref, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public bool Running { get; private set; }
        public int Step { get; private set; }

        Coroutine routine;
        int shots;
        readonly List<Goblin> dummies = new List<Goblin>();

        static string K(string key) => "<color=#FFD27A><b>" + key + "</b></color>";

        public void Begin()
        {
            Cancel();
            Running = true;
            Bow.AnyShot += OnShot;
            routine = StartCoroutine(Run());
        }

        public void Cancel()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            if (Running) Bow.AnyShot -= OnShot;
            Running = false;
            foreach (var d in dummies) if (d && !d.IsDead) d.Vanish();
            dummies.Clear();
            var gm = GameManager.I;
            if (gm && gm.screen) gm.screen.HideTutorial();
            VrTutorialPanel.Hide();
            Step = 0;
        }

        void OnShot(float power) => shots++;

        void Update()
        {
            if (!Running) return;
            var gm = GameManager.I;
            if (!gm || gm.State != GameState.Playing) { Cancel(); return; }
            var kb = Keyboard.current;
            if (kb != null && kb.tabKey.wasPressedThisFrame && !(gm.screen && gm.screen.IsPaused)) Finish(true);
            if (Platform.IsVR && !VrControls.Paused && VrControls.SkipPressed) Finish(true);
        }

        void Show(int step, string title, string pc, string vr, string progress = "")
        {
            Step = step;
            var gm = GameManager.I;
            if (gm.screen && !Platform.IsVR) gm.screen.ShowTutorial(step, Steps, title, pc, progress);
            if (Platform.IsVR) VrTutorialPanel.Show(step, Steps, title, vr, progress);
        }

        static string StripTags(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<.*?>", "");

        IEnumerator Run()
        {
            var gm = GameManager.I;
            yield return new WaitForSeconds(0.6f);

            // 1. strzal
            shots = 0;
            Show(1, "Napnij łuk",
                "Przytrzymaj " + K("LPM") + " i puść, żeby strzelić.",
                "Prawą ręką złap " + K("cięciwę") + " (spust),\nodciągnij i puść.");
            while (shots < 1) yield return null;
            Sfx.Play(Sfx.Id.UiClick, Pos(), 0.6f, 1.2f, 0f);
            yield return new WaitForSeconds(0.8f);

            // 2. manekiny
            dummies.Clear();
            dummies.Add(gm.spawner.SpawnDummy(17f, -2.2f));
            dummies.Add(gm.spawner.SpawnDummy(21f, 2.4f));
            dummies.Add(gm.spawner.SpawnDummy(25f, -0.4f));
            int dead = 0;
            while (dead < dummies.Count)
            {
                dead = 0;
                foreach (var d in dummies) if (!d || d.IsDead) dead++;
                Show(2, "Zestrzel gobliny",
                    "Strzał w " + K("głowę") + " zadaje podwójne obrażenia.\nPrzy naciąganiu " + K("linia") + " pokazuje, gdzie poleci strzała.",
                    "Strzał w " + K("głowę") + " zadaje podwójne obrażenia.\nPrzy naciąganiu " + K("linia") + " pokazuje, gdzie poleci strzała.",
                    dead + " / " + dummies.Count);
                yield return new WaitForSeconds(0.15f);
            }
            dummies.Clear();
            Sfx.Play(Sfx.Id.WaveClear, Pos(), 0.5f, 1.2f, 0f);
            yield return new WaitForSeconds(1f);

            // 3. skad nadchodza wrogowie
            ShowPaths();
            yield return new WaitForSeconds(6f);

            // 4. gotowy
            Show(4, "Powodzenia!",
                "Za gobliny dostajesz " + K("monety") + " - wydasz je w sklepie po fali.",
                "Za gobliny dostajesz " + K("monety") + " - wydasz je w sklepie po fali.");
            yield return new WaitForSeconds(3f);
            Finish(false);
        }

        void ShowPaths()
        {
            var gm = GameManager.I;
            if (PathMarkers.I) PathMarkers.I.ShowAll(9f);
            Show(3, "Skąd idą gobliny",
                "Z jaskini przy " + K("czerwonym słupie") + ".\nPo każdym bossie z ziemi wyłania się nowa.",
                "Z jaskini przy " + K("czerwonym słupie") + ".\nPo każdym bossie z ziemi wyłania się nowa.");
        }

        public void Skip() => Finish(true);

        /// <summary>Tryb zrzutow ekranu: od razu krok o sciezkach.</summary>
        public void DemoPaths()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            foreach (var d in dummies) if (d && !d.IsDead) d.Vanish();
            dummies.Clear();
            ShowPaths();
        }

        void Finish(bool skipped)
        {
            var gm = GameManager.I;
            Cancel();
            Done = true;
            if (gm && gm.State == GameState.Playing) gm.BeginWaves(skipped);
        }

        Vector3 Pos() => Camera.main ? Camera.main.transform.position : transform.position;
    }
}
