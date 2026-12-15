using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WizardTower;

/// <summary>
/// Tryb PC: zamiast celownika przy naciaganiu widac tor lotu, a strzala wbija sie tam, gdzie konczy sie linia -
/// przy plaskim strzale, slabym naciagu, strzale wysokim lukiem i dla kazdej postaci.
/// </summary>
public class TrajectoryTest
{
    [UnityTest]
    public IEnumerator ArrowLandsWhereLineEnds()
    {
        LogAssert.ignoreFailingMessages = true;   // brak gogli = bledy OpenXR, to normalne
        Tutorial.Done = true;
        Heroes.Select(HeroId.Hunter, false);
        try
        {
            SceneManager.LoadScene("WizardTower");
            yield return null;
            yield return null;
            float t = 0f;
            while (!Platform.Ready && t < 5f) { t += Time.unscaledDeltaTime; yield return null; }
            Assume.That(Platform.IsVR, Is.False, "Test trybu PC - odlacz gogle");
            var gm = GameManager.I;
            var pc = Object.FindAnyObjectByType<PcPlayer>();
            var bow = pc.bow;
            gm.StartGame();
            gm.spawner.Stop();   // bez goblinow: strzala ma trafic w ziemie albo mur
            bow.testInput = 0f;
            yield return new WaitForSeconds(0.5f);

            foreach (var tr in gm.screen.GetComponentsInChildren<Transform>(true))
                Assert.AreNotEqual("Crosshair", tr.name, "Celownik nadal jest na ekranie");
            var line = bow.GetComponentInChildren<ArrowTrajectory>();
            Assert.IsNotNull(line, "Luk nie ma toru lotu strzaly");
            Assert.IsFalse(line.Visible, "Tor lotu widoczny bez naciagania luku");

            (HeroId hero, float yaw, float pitch, float hold)[] shots =
            {
                (HeroId.Hunter, 0f, 12f, 1f), (HeroId.Hunter, 25f, 5f, 0.2f), (HeroId.Hunter, -10f, -30f, 1f),
                (HeroId.Elf, 10f, 9f, 1f), (HeroId.Dwarf, 5f, -12f, 1.4f),
            };
            foreach (var s in shots)
            {
                string what = s.hero + " yaw " + s.yaw + " pitch " + s.pitch + " naciag " + s.hold + " s";
                SelectForTest(s.hero);
                pc.SetView(s.yaw, s.pitch);
                bow.testInput = 1f;
                yield return new WaitForSeconds(s.hold);
                Assert.IsTrue(line.Visible, "Przy naciaganiu nie widac toru lotu: " + what);
                bow.testInput = 0f;
                yield return null;
                Vector3 end = line.End;   // ostatnia linia pokazana przed strzalem
                Arrow arrow = null;
                foreach (var a in Object.FindObjectsByType<Arrow>()) if (a.Flying) arrow = a;
                Assert.IsNotNull(arrow, "Strzala nie wyleciala: " + what);
                yield return null;
                Assert.IsFalse(line.Visible, "Tor lotu zostal po strzale: " + what);
                t = 0f;
                while (arrow && arrow.Flying && t < 8f) { t += Time.deltaTime; yield return null; }
                Assert.IsTrue(arrow && !arrow.Flying, "Strzala nigdzie sie nie wbila: " + what);
                float miss = Vector3.Distance(arrow.Tip, end), dist = Vector3.Distance(bow.rest.position, end);
                Debug.Log("[TrajectoryTest] " + what + ": " + dist.ToString("F1") + " m, roznica " + miss.ToString("F2") + " m");
                Assert.Less(miss, 0.3f + dist * 0.015f, "Strzala nie trafila tam, gdzie konczyla sie linia: " + what);
                yield return new WaitForSeconds(0.4f);
            }
        }
        finally
        {
            Heroes.Select(HeroId.Hunter, false);
            Time.timeScale = 1f;
        }
    }

    /// <summary>Postac na czas testu, takze jeszcze nieodblokowana (bez zmiany zapisu gracza).</summary>
    static void SelectForTest(HeroId id)
    {
        typeof(Heroes).GetField("current", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).SetValue(null, id);
        Heroes.ApplyToBows();
    }
}
