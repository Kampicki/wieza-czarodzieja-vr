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
            Object.FindFirstObjectByType<StartOrb>().Activate();
            Assert.AreEqual(GameState.Playing, gm.State);

            var g = gm.spawner.Spawn(false, 1f);
            Vector3 startPos = g.transform.position;
            yield return new WaitForSeconds(1f);
            Assert.Greater(Vector3.Distance(startPos, g.transform.position), 1f, "Goblin nie idzie");
            Assert.Less(g.transform.position.magnitude, startPos.magnitude, "Goblin nie idzie w strone wiezy");

            // rzut kula ognia z wiezy
            var hand = Object.FindFirstObjectByType<SpellHand>(FindObjectsInactive.Include);
            Assert.IsNotNull(hand.fireballPrefab);
            var from = new Vector3(0f, 10.6f, 0.5f);
            var dir = (g.AimPoint - from).normalized;
            var fb = Object.Instantiate(hand.fireballPrefab, from, Quaternion.LookRotation(dir));
            fb.Launch(dir * 25f, 1f, g);
            float t = 0f;
            while (g && !g.IsDead && t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(!g || g.IsDead, "Kula ognia nie zabila goblina. Trafila: " + Fireball.LastHit + " @ " + Fireball.ExplodedAt + " po " + Fireball.ExplodedAge + "s" + " goblin @ " + (g ? g.transform.position.ToString() : "-"));
            Assert.Greater(gm.Score, 0, "Brak punktow za zabicie");

            // goblin przy wiezy zadaje obrazenia
            var g2 = gm.spawner.Spawn(false, 1f);
            g2.transform.position = new Vector3(0f, 0f, 6f);
            yield return new WaitForSeconds(4f);
            Assert.Less(gm.TowerHp, gm.maxTowerHp, "Goblin nie atakuje wiezy");

            // mikstura leczy
            float before = gm.TowerHp;
            gm.DrinkPotion(Potion.Kind.Health, 35f);
            Assert.Greater(gm.TowerHp, before);

            yield return new WaitForSeconds(0.5f);
            Assert.IsEmpty(errors, "Wyjatki w skryptach gry:\n" + string.Join("\n---\n", errors));
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
        }
    }
}
