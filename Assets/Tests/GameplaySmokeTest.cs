using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WizardTower;

public class GameplaySmokeTest
{
    readonly List<string> errors = new List<string>();

    void OnLog(string msg, string stack, LogType type)
    {
        if ((type == LogType.Exception || type == LogType.Error) && (stack.Contains("WizardTower") || msg.Contains("WizardTower")))
            errors.Add(msg + "\n" + stack);
    }

    [UnityTest]
    public IEnumerator GameLoopWorks()
    {
        LogAssert.ignoreFailingMessages = true;   // brak gogli = bledy OpenXR, to normalne
        Application.logMessageReceived += OnLog;
        try
        {
            SceneManager.LoadScene("WizardTower");
            yield return null;
            yield return null;

            var gm = GameManager.I;
            Assert.IsNotNull(gm, "Brak GameManagera w scenie");
            Assert.AreEqual(GameState.Menu, gm.State);

            // start przez kule (tak jak gracz)
            GameManager.I.StartGame();
            Assert.AreEqual(GameState.Playing, gm.State);

            var g = gm.spawner.Spawn(false, 1f);
            Vector3 startPos = g.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.Greater(Vector3.Distance(startPos, g.transform.position), 1f, "Goblin nie idzie");
            Assert.Less(g.transform.position.magnitude, startPos.magnitude, "Goblin nie idzie w strone wiezy");

            // strzal z luku z wiezy
            var bow = Object.FindFirstObjectByType<Bow>(FindObjectsInactive.Include);
            Assert.IsNotNull(bow, "Brak luku w scenie");
            Assert.IsNotNull(bow.arrowPrefab, "Luk nie ma prefabu strzaly");
            var from = new Vector3(0f, 10.6f, 0.5f);
            var dir = (g.AimPoint - from).normalized;
            var arrow = Object.Instantiate(bow.arrowPrefab, from, Quaternion.LookRotation(dir));
            arrow.Launch(dir * 45f, 1f, 1f, g);
            float t = 0f;
            while (g && !g.IsDead && t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(!g || g.IsDead, "Strzala nie zabila goblina. Trafila: " + Arrow.LastHit + " goblin @ " + (g ? g.transform.position.ToString() : "-"));
            Assert.Greater(gm.Score, 0, "Brak punktow za zabicie");

            // goblin przy wiezy zadaje obrazenia
            var g2 = gm.spawner.Spawn(false, 1f);
            g2.transform.position = new Vector3(0f, 0f, 6f);
            yield return new WaitForSeconds(4f);
            Assert.Less(gm.TowerHp, gm.MaxHp, "Goblin nie atakuje wiezy");

            yield return new WaitForSeconds(0.5f);
            Assert.IsEmpty(errors, "Wyjatki w skryptach gry:\n" + string.Join("\n---\n", errors));
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
        }
    }
}
