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
        Heroes.Select(HeroId.Hunter, false);   // test zawsze lowca (nie zapisuje wyboru gracza)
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
            // bez pomocy w celowaniu - test mierzy jak dobry gracz: wyzej i z wyprzedzeniem
            var v = bow.arrowPrefab.SolveHit(from, g.AimPoint, g.Velocity, 45f);
            var arrow = Object.Instantiate(bow.arrowPrefab, from, Quaternion.LookRotation(v));
            arrow.Launch(v, 1f, 1f);
            float t = 0f;
            while (g && !g.IsDead && t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(!g || g.IsDead, "Strzala nie zabila goblina. Trafila: " + Arrow.LastHit + " goblin @ " + (g ? g.transform.position.ToString() : "-"));
            Assert.Greater(gm.Coins, 0, "Brak monet za zabicie");

            // sklep: kupno, drugi raz to samo nie, naprawa, losowanie, nastepna fala
            gm.AddCoins(1000);
            gm.OpenShop();
            Assert.IsTrue(gm.InShop, "Sklep sie nie otworzyl");
            Assert.AreEqual(3, gm.Shop.Count, "W sklepie powinny byc 3 ulepszenia");
            var slot = gm.Shop[0];
            int coins = gm.Coins;
            Assert.IsTrue(gm.Buy(0), "Nie da sie kupic ulepszenia");
            Assert.AreEqual(coins - slot.price, gm.Coins, "Zla cena");
            Assert.AreEqual(1, gm.Up.Level(slot.def.type));
            Assert.IsFalse(gm.Buy(0), "To samo miejsce w sklepie kupione dwa razy");
            gm.DamageTower(40f, Vector3.zero);
            float hp = gm.TowerHp;
            Assert.IsTrue(gm.BuyRepair(), "Naprawa nie zadzialala");
            Assert.Greater(gm.TowerHp, hp);
            int reroll = gm.RerollPrice;
            coins = gm.Coins;
            Assert.IsTrue(gm.Reroll());
            Assert.AreEqual(coins - reroll, gm.Coins);
            Assert.IsFalse(gm.Shop[0].sold, "Po losowaniu karty powinny byc nowe");
            gm.CloseShop();
            Assert.IsFalse(gm.InShop);
            yield return null;
            Assert.Greater(Time.timeScale, 0f, "Gra stoi po zamknieciu sklepu");

            // postac: luk elfki ma dluzsze ramiona niz luk lowcy
            float Span() => Vector3.Distance(bow.nockTop.position, bow.nockBottom.position);
            float hunter = Span();
            bow.ApplyHero(Heroes.Get(HeroId.Elf));
            Assert.Greater(Span(), hunter * 1.1f, "Luk elfki powinien byc dluzszy");
            bow.ApplyHero(Heroes.Get(HeroId.Dwarf));
            Assert.Less(Span(), hunter * 0.95f, "Luk krasnoluda powinien byc krotszy");
            bow.ApplyHero(Heroes.Current);
            Assert.AreEqual(hunter, Span(), 0.001f);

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
