using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using WizardTower;

/// <summary>
/// Tryb VR bez gogli: rece przesuwane recznie, spust udawany.
/// Sprawdza start dotknieciem kuli, zlapanie cieciwy, naciagniecie, strzal i trafienie goblina,
/// anulowanie slabego naciagu oraz wybor ulepszenia dotknieciem kuli.
/// </summary>
public class VrControlsTest
{
    readonly List<string> errors = new List<string>();

    void OnLog(string msg, string stack, LogType type)
    {
        if ((type == LogType.Exception || type == LogType.Error) && (stack.Contains("WizardTower") || msg.Contains("WizardTower")))
            errors.Add(msg + "\n" + stack);
    }

    Bow bow;
    Transform leftHand, rightHand, cam;

    /// <summary>Lewa reka (luk) celuje w punkt, prawa przy cieciwie.</summary>
    void AimAt(Vector3 target)
    {
        Vector3 eye = cam.position;
        Vector3 dir = (target - eye).normalized;
        leftHand.SetPositionAndRotation(eye + dir * 0.5f + Vector3.down * 0.15f, Quaternion.LookRotation(dir, Vector3.up));
    }

    void HandTo(Vector3 p) => rightHand.position += p - bow.drawHand.position;

    /// <summary>Punkt, w ktory trzeba wycelowac luk, zeby trafic goblina: bez pomocy w celowaniu
    /// strzala opada i goblin idzie, wiec trzeba mierzyc wyzej i z wyprzedzeniem.</summary>
    Vector3 Lead(Goblin g)
    {
        Vector3 from = bow.rest.position;
        return from + bow.arrowPrefab.SolveHit(from, g.AimPoint, g.Velocity, bow.VrArrowSpeed).normalized * 10f;
    }

    IEnumerator Pull(Vector3 target, float distance, int frames)
    {
        for (int i = 1; i <= frames; i++)
        {
            Vector3 dir = (target - bow.rest.position).normalized;
            HandTo(bow.NockPoint - dir * (distance * i / frames));
            yield return null;
        }
    }

    [UnityTest]
    public IEnumerator BowWorksWithHands()
    {
        LogAssert.ignoreFailingMessages = true;   // brak gogli = bledy OpenXR, to normalne
        Application.logMessageReceived += OnLog;
        Platform.ForceVR = true;
        Tutorial.Done = true;
        Heroes.Select(HeroId.Hunter, false);   // test zawsze lowca (nie zapisuje wyboru gracza)
        try
        {
            SceneManager.LoadScene("WizardTower");
            yield return null;   // scena laduje sie na koncu klatki - Platform.Ready z poprzedniej sceny
            yield return null;
            float t = 0f;
            while (!Platform.Ready && t < 5f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.IsTrue(Platform.IsVR, "Gra nie przeszla w tryb VR");
            var gm = GameManager.I;

            foreach (var b in Object.FindObjectsByType<Bow>(FindObjectsSortMode.None)) if (b.drawHand) bow = b;
            Assert.IsNotNull(bow, "Brak luku VR (z reka naciagajaca)");
            Assert.IsTrue(bow.isActiveAndEnabled, "Luk VR nieaktywny");
            Assert.IsNotNull(Object.FindAnyObjectByType<VrControls>(), "Brak VrControls w trybie VR");
            VrControls.ManualPoses();
            leftHand = bow.transform.parent;
            rightHand = bow.drawHand.parent;
            cam = Camera.main.transform;
            bow.testInput = 0f;

            // 1. start: dotknij kuli prawa reka
            var orb = Object.FindAnyObjectByType<StartOrb>();
            Assert.IsNotNull(orb, "Brak kuli startowej");
            HandTo(orb.transform.position);
            yield return null;
            yield return null;
            Assert.AreEqual(GameState.Playing, gm.State, "Dotkniecie kuli nie zaczelo gry");
            gm.spawner.Stop();   // bez fal - test steruje goblinami sam
            HandTo(cam.position + cam.forward * 0.2f + Vector3.right * 0.3f);
            yield return new WaitForSeconds(0.3f);

            // 2. goblin przed wieza
            var g = gm.spawner.Spawn(false, 1f);
            var gp = Quaternion.Euler(0f, 6f, 0f) * Vector3.forward * 18f;
            gp.y = gm.GroundHeight(gp);
            g.transform.position = gp;
            yield return null;

            // 3. slaby naciag = strzala spada / nic nie leci
            int shots = 0;
            bow.OnShot += _ => shots++;
            AimAt(g.AimPoint);
            yield return null;
            HandTo(bow.NockPoint);
            yield return null;
            bow.testInput = 1f;
            yield return null;
            yield return null;
            Assert.IsTrue(bow.IsDrawing, "Spust przy cieciwie nie zlapal cieciwy");
            yield return Pull(g.AimPoint, 0.03f, 4);
            bow.testInput = 0f;
            yield return null;
            Assert.AreEqual(0, shots, "Ledwo naciagniety luk nie powinien strzelac");
            Assert.IsFalse(bow.IsDrawing);
            var line = bow.GetComponentInChildren<ArrowTrajectory>();
            Assert.IsNotNull(line, "Luk VR nie ma toru lotu strzaly");
            Assert.IsFalse(line.Visible, "Tor lotu widoczny bez naciagania luku");

            // 4. pelny naciag i strzal
            AimAt(g.AimPoint);
            yield return null;
            HandTo(bow.NockPoint);
            yield return null;
            bow.testInput = 1f;
            yield return null;
            yield return Pull(Lead(g), 0.5f, 18);
            for (int i = 0; i < 10; i++)   // luk ustawia sie w linii strzaly
            {
                Vector3 aim = Lead(g);
                AimAt(aim);
                Vector3 dir = (aim - bow.rest.position).normalized;
                HandTo(bow.NockPoint - dir * 0.5f);
                yield return null;
            }
            Assert.Greater(bow.Draw, 0.85f, "Odciagniecie reki o 50 cm powinno naciagnac luk prawie do konca");
            Assert.IsTrue(line.Visible, "Przy naciaganiu nie widac toru lotu strzaly");
            bow.testInput = 0f;
            yield return null;
            Assert.AreEqual(1, shots, "Puszczenie cieciwy nie wystrzelilo strzaly");
            yield return null;
            Assert.IsFalse(line.Visible, "Tor lotu zostal po strzale");
            t = 0f;
            while (g && !g.IsDead && t < 4f) { t += Time.deltaTime; yield return null; }
            Assert.IsTrue(!g || g.IsDead, "Strzala z luku VR nie trafila goblina. Trafila: " + Arrow.LastHit);

            // 5. reka odjezdza daleko w trakcie naciagania = anulowanie
            HandTo(bow.NockPoint);
            yield return null;
            bow.testInput = 1f;
            yield return null;
            Assert.IsTrue(bow.IsDrawing);
            HandTo(bow.rest.position + Vector3.right * 2f);
            yield return null;
            Assert.IsFalse(bow.IsDrawing, "Reka 2 m od luku powinna puscic cieciwe bez strzalu");
            bow.testInput = 0f;
            yield return null;
            Assert.AreEqual(1, shots);

            // 6. sklep: dotknij karty = kupno, dotknij plytki "Nastepna fala" = koniec zakupow
            HandTo(cam.position + Vector3.up * 1f);
            leftHand.position = cam.position + Vector3.up * 1f + Vector3.left;
            gm.AddCoins(1000);
            int coins = gm.Coins;
            gm.OpenShop();
            Assert.IsTrue(gm.InShop);
            yield return new WaitForSeconds(0.8f);
            ShopButton Find(string n)
            {
                foreach (var b in Object.FindObjectsByType<ShopButton>()) if (b.name == n) return b;
                return null;
            }
            Assert.IsNotNull(Find("ShopCard_3"), "W VR powinny pojawic sie 3 karty ulepszen i naprawa");
            var picked = gm.Shop[0].def.type;
            HandTo(Find("ShopCard_0").transform.position);
            yield return null;
            yield return null;
            Assert.AreEqual(1, gm.Up.Level(picked), "Dotkniecie karty nie kupilo ulepszenia");
            Assert.Less(gm.Coins, coins, "Zakup nie kosztowal monet");
            Assert.IsTrue(gm.InShop, "Po zakupie sklep powinien zostac otwarty");
            HandTo(cam.position + Vector3.up * 1f);
            yield return null;
            HandTo(Find("Next").transform.position);
            t = 0f;
            while (gm.InShop && t < 1f) { t += Time.deltaTime; yield return null; }
            Assert.IsFalse(gm.InShop, "Dotkniecie 'Nastepna fala' nie zamknelo sklepu");

            // 7. pauza (przycisk MENU)
            var vc = Object.FindAnyObjectByType<VrControls>();
            vc.SetPaused(true);
            Assert.AreEqual(0f, Time.timeScale);
            vc.SetPaused(false);
            Assert.AreEqual(1f, Time.timeScale);

            yield return new WaitForSeconds(0.3f);
            Assert.IsEmpty(errors, "Wyjatki w skryptach gry:\n" + string.Join("\n---\n", errors));
        }
        finally
        {
            Platform.ForceVR = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Application.logMessageReceived -= OnLog;
        }
    }
}
