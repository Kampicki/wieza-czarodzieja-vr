using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WizardTower;

/// <summary>
/// 30 fal, rozni bossowie, krete sciezki, wynurzajace sie jaskinie i zachowania nowych wrogow.
/// </summary>
public class WavesAndEnemiesTest
{
    readonly List<string> errors = new List<string>();

    void OnLog(string msg, string stack, LogType type)
    {
        if ((type == LogType.Exception || type == LogType.Error) && (stack.Contains("WizardTower") || msg.Contains("WizardTower")))
            errors.Add(msg + "\n" + stack);
    }

    [Test]
    public void WavePlansCover30WavesWithDifferentBosses()
    {
        Random.InitState(42);
        var bosses = new List<EnemyKind>();
        var seen = new HashSet<EnemyKind>();
        int firstCount = 0, lastCount = 0;
        for (int w = 1; w <= WaveDefs.Total; w++)
        {
            var plan = WaveDefs.Make(w);
            Assert.AreEqual(w, plan.wave);
            Assert.IsNotEmpty(plan.queue, "Pusta fala " + w);
            if (plan.hasBoss) bosses.Add(plan.bossKind);
            Assert.AreEqual(System.Array.IndexOf(WaveDefs.BossWaves, w) >= 0, plan.hasBoss, "Boss w zlej fali " + w);
            foreach (var k in plan.queue)
            {
                Assert.LessOrEqual(WaveDefs.FirstWave(k), w, k + " za wczesnie (fala " + w + ")");
                seen.Add(k);
            }
            if (plan.newKind.HasValue) Assert.AreEqual(w, WaveDefs.FirstWave(plan.newKind.Value));
            if (w == 1) firstCount = plan.queue.Count;
            if (w == WaveDefs.Total) lastCount = plan.queue.Count;
        }
        Assert.AreEqual(30, WaveDefs.Total);
        CollectionAssert.AreEqual(new[] { EnemyKind.Boss, EnemyKind.BossShaman, EnemyKind.BossTroll, EnemyKind.BossKing }, bosses);
        foreach (var k in new[] { EnemyKind.Goblin, EnemyKind.Bomber, EnemyKind.Runner, EnemyKind.Brute, EnemyKind.Shield, EnemyKind.Shaman, EnemyKind.Climber, EnemyKind.Archer })
            Assert.IsTrue(seen.Contains(k), "Rodzaj " + k + " nigdy sie nie pojawia");
        Assert.Greater(lastCount, firstCount * 3, "Fale nie rosna");
    }

    [Test]
    public void EpicCardsAreRareButGetLessRareWithLevel()
    {
        Random.InitState(7);
        var up = new Upgrades();
        float EpicShare(int level)
        {
            int epic = 0, all = 0;
            for (int i = 0; i < 3000; i++)
                foreach (var d in up.Roll(3, level)) { all++; if (d.rarity == Rarity.Epic) epic++; }
            return (float)epic / all;
        }
        float early = EpicShare(1), late = EpicShare(15);
        Assert.Less(early, 0.2f, "Epickie karty za czeste na starcie: " + early);
        Assert.Greater(early, 0.03f, "Epickie karty prawie sie nie trafiaja: " + early);
        Assert.Greater(late, early * 1.4f, "Z poziomem epickie powinny byc czestsze");
    }

    [UnityTest]
    public IEnumerator XpLevelsGiveFreePicksAndExtraCardsGetExpensive()
    {
        LogAssert.ignoreFailingMessages = true;
        Heroes.Select(HeroId.Hunter, false);
        SceneManager.LoadScene("WizardTower");
        yield return null;
        yield return null;
        var gm = GameManager.I;
        gm.StartGame();
        if (gm.tutorial && gm.tutorial.Running) gm.tutorial.Cancel();
        gm.spawner.Stop();

        Assert.AreEqual(1, gm.Level);
        Assert.AreEqual(0, gm.Picks);
        Assert.Greater(GameManager.XpNeed(5), GameManager.XpNeed(1), "Kolejne poziomy powinny wymagac wiecej XP");

        // dwa poziomy naraz = dwa darmowe wybory po fali
        gm.AddXp(GameManager.XpNeed(1) + GameManager.XpNeed(2) + 5);
        Assert.AreEqual(3, gm.Level);
        Assert.AreEqual(2, gm.Picks);
        Assert.AreEqual(5, gm.Xp);

        gm.OpenShop();
        foreach (var s in gm.Shop) Assert.AreEqual(0, s.price, "Wybor za poziom powinien byc darmowy");
        int coins = gm.Coins;
        Assert.IsTrue(gm.Buy(0));
        Assert.AreEqual(coins, gm.Coins, "Darmowy wybor kosztowal monety");
        Assert.AreEqual(1, gm.Picks);
        foreach (var s in gm.Shop) Assert.IsFalse(s.sold, "Po pierwszym wyborze powinny byc nowe karty");
        Assert.IsTrue(gm.Buy(1));
        Assert.AreEqual(0, gm.Picks);
        Assert.AreEqual(2, gm.Up.Total);

        // bez wyboru: karty za monety, kazda kolejna 2x drozsza
        int p1 = gm.ExtraCardPrice;
        Assert.AreEqual(p1, gm.Shop[0].price);
        Assert.IsFalse(gm.Buy(0), "Kupiono bez monet");
        gm.AddCoins(p1 * 3);
        coins = gm.Coins;
        Assert.IsTrue(gm.Buy(0));
        Assert.AreEqual(coins - p1, gm.Coins);
        Assert.AreEqual(p1 * 2, gm.ExtraCardPrice);
        Assert.AreEqual(p1 * 2, gm.Shop[2].price);
        gm.CloseShop();

        // nowa gra: od poziomu 1
        gm.ReturnToMenu();
        gm.StartGame();
        Assert.AreEqual(1, gm.Level);
        Assert.AreEqual(0, gm.Xp);
        Assert.AreEqual(0, gm.Picks);
        Assert.AreEqual(200, gm.ExtraCardPrice);
    }

    [UnityTest]
    public IEnumerator PathsCavesAndNewEnemiesWork()
    {
        LogAssert.ignoreFailingMessages = true;   // brak gogli = bledy OpenXR, to normalne
        Application.logMessageReceived += OnLog;
        Heroes.Select(HeroId.Hunter, false);
        try
        {
            SceneManager.LoadScene("WizardTower");
            yield return null;
            yield return null;
            var gm = GameManager.I;
            Assert.IsNotNull(gm);
            Assert.IsNotNull(Caves.I, "Brak jaskin w scenie");
            Assert.IsNotNull(IslandTerrain.I, "Brak terenu w scenie");
            Assert.AreEqual(GoblinPaths.Count, Caves.I.gates.Length);

            gm.StartGame();
            if (gm.tutorial && gm.tutorial.Running)
            {
                gm.tutorial.Cancel();
                gm.BeginWaves(false);
            }

            // na starcie tylko jedna jaskinia, reszta pod ziemia, ich sciezek nie ma
            Assert.AreEqual(1, Caves.I.OpenCount);
            Assert.IsFalse(Caves.I.gates[1].rock.gameObject.activeSelf, "Zamknieta jaskinia widoczna");
            Assert.AreEqual(0f, IslandTerrain.I.Reveal(1), 1e-3f, "Sciezka zamknietej jaskini widoczna");

            // fala 1 rusza z pierwszej jaskini
            float t = 0f;
            while (gm.spawner.Plan == null && t < 6f) { t += Time.deltaTime; yield return null; }
            Assert.IsNotNull(gm.spawner.Plan, "Fala 1 nie ruszyla");
            Assert.AreEqual(1, gm.spawner.Plan.wave);
            CollectionAssert.AreEqual(new[] { 0 }, gm.spawner.ActivePaths);
            foreach (var g0 in gm.Goblins.ToArray()) if (g0) g0.Vanish();
            gm.spawner.Stop();

            // goblin idzie kreta sciezka (nie prosto do wiezy) i jej sie trzyma
            var walker = gm.spawner.SpawnOnPath(EnemyKind.Goblin, 0, 0f, 0f, 4f, 50f);
            float maxSide = 0f, maxOff = 0f;
            Vector3 start = walker.transform.position;
            for (t = 0f; t < 5f; t += Time.deltaTime)
            {
                Vector3 p = walker.transform.position;
                maxSide = Mathf.Max(maxSide, Mathf.Abs(p.x));
                maxOff = Mathf.Max(maxOff, GoblinPaths.DistanceTo(0, p, out _));
                yield return null;
            }
            Assert.Greater(Vector3.Distance(start, walker.transform.position), 20f, "Goblin nie idzie");
            Assert.Greater(maxSide, 3.5f, "Sciezka jest prosta");
            Assert.Less(maxOff, 2.5f, "Goblin zszedl ze sciezki");
            walker.Vanish();

            // po bossie z ziemi wynurza sie nowa jaskinia, a od niej do wiezy pojawia sie sciezka
            var open = gm.StartCoroutine(Caves.I.OpenNext());
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(2, Caves.I.OpenCount);
            Assert.IsTrue(Caves.I.gates[1].rock.gameObject.activeSelf, "Jaskinia sie nie wynurza");
            yield return open;
            Assert.AreEqual(1f, IslandTerrain.I.Reveal(1), 1e-3f, "Sciezka nowej jaskini nie odslonieta");
            Assert.AreEqual(Caves.I.gates[1].transform.position.y, Caves.I.gates[1].rock.position.y, 0.05f, "Jaskinia nie wyszla na powierzchnie");

            var bow = Object.FindAnyObjectByType<Bow>(FindObjectsInactive.Include);
            var from = new Vector3(0f, 10.6f, 0.5f);
            IEnumerator Shoot(Vector3 target)
            {
                var v = bow.arrowPrefab.SolveHit(from, target, Vector3.zero, 45f);
                var a = Object.Instantiate(bow.arrowPrefab, from, Quaternion.LookRotation(v));
                a.Launch(v, 1f, 1f);
                yield return new WaitForSeconds(1.2f);
            }

            // tarczownik: strzala w tarcze nic mu nie robi, w glowe nad tarcza - tak
            var sg = gm.spawner.SpawnOnPath(EnemyKind.Shield, 0, GoblinPaths.AlongAtRadius(0, 20f), 0f, 0f, 1f);
            yield return null;
            yield return null;
            var shield = sg.GetComponentInChildren<ShieldBlock>();
            Assert.IsNotNull(shield, "Tarczownik bez tarczy");
            yield return Shoot(shield.transform.position);
            Assert.AreEqual(1f, sg.HpFrac, 1e-3f, "Strzala przeszla przez tarcze. Trafila: " + Arrow.LastHit);
            Assert.AreEqual(2, shield.hits, "Tarcza nie zatrzymala strzaly. Trafila: " + Arrow.LastHit);
            yield return Shoot(sg.transform.position + Vector3.up * 1.08f * sg.transform.lossyScale.y);
            Assert.IsTrue(!sg || sg.IsDead, "Strzal w glowe nad tarcza nie zabil. Trafila: " + Arrow.LastHit);

            // szaman leczy rannych wokol siebie
            var sh = gm.spawner.SpawnOnPath(EnemyKind.Shaman, 0, GoblinPaths.AlongAtRadius(0, 30f), 0f, 0f, 1f);
            var hurt = gm.spawner.SpawnOnPath(EnemyKind.Brute, 0, GoblinPaths.AlongAtRadius(0, 27f), 1f, 0f, 1f);
            hurt.Hit(hurt.maxHp * 0.6f, hurt.transform.position);
            float hurtHp = hurt.HpFrac;
            for (t = 0f; t < 5f && hurt.HpFrac <= hurtHp + 1e-3f; t += Time.deltaTime) yield return null;
            Assert.Greater(hurt.HpFrac, hurtHp, "Szaman nie leczy");
            sh.Vanish();
            hurt.Vanish();

            // troll: kamienna skora (tulow 40%), glowa normalnie
            var troll = gm.spawner.Spawn(EnemyKind.BossTroll, 0f, 1f);
            Assert.AreEqual("Kamienny Troll", troll.displayName);
            troll.Hit(troll.maxHp * 0.1f, troll.transform.position, false);
            Assert.AreEqual(0.96f, troll.HpFrac, 0.005f, "Troll nie ma pancerza");
            troll.Vanish();

            // krol: przy 2/3 zycia tarcza (odporny) i posilki
            var king = gm.spawner.Spawn(EnemyKind.BossKing, 0f, 1f);
            Assert.AreEqual("Król Goblinów", king.displayName);
            int before = gm.Goblins.Count;
            king.Hit(king.maxHp * 0.4f, king.transform.position, true);
            yield return null;
            Assert.IsTrue(king.Invulnerable, "Krol nie wlaczyl tarczy");
            Assert.Greater(gm.Goblins.Count, before, "Krol nie wezwal posilkow");
            float kh = king.HpFrac;
            king.Hit(1000f, king.transform.position, true);
            Assert.AreEqual(kh, king.HpFrac, 1e-4f, "Tarcza krola nie chroni");
            foreach (var g0 in gm.Goblins.ToArray()) if (g0) g0.Vanish();

            // wspinacz: pod murem wchodzi po drabinie i rani wieze, gdy dojdzie na gore
            float hp0 = gm.TowerHp;
            var cl = gm.spawner.SpawnOnPath(EnemyKind.Climber, 0, GoblinPaths.AlongAtRadius(0, 6f), 0f, 1f, 1f);
            float topY = 0f;
            for (t = 0f; t < 12f && cl; t += Time.deltaTime)
            {
                topY = Mathf.Max(topY, cl.transform.position.y);
                yield return null;
            }
            Assert.Greater(topY, 6f, "Wspinacz nie wspina sie");
            Assert.IsTrue(!cl, "Wspinacz nie wszedl na gore");
            Assert.Less(gm.TowerHp, hp0, "Wspinacz na gorze nie zranil wiezy");

            Assert.IsEmpty(errors, "Bledy w trakcie gry:\n" + string.Join("\n---\n", errors));
        }
        finally
        {
            Application.logMessageReceived -= OnLog;
        }
    }
}
