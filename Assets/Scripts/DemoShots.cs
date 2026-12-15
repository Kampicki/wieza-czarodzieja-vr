using System.Collections;
using System.IO;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Uruchom gre z argumentem "-shots &lt;folder&gt;": gra sama przejdzie przez menu, rozgrywke, pauze
    /// i ekran porazki, zapisze zrzuty ekranu i sie zamknie. Sluzy do screenshotow w README.
    /// </summary>
    public class DemoShots : MonoBehaviour
    {
        string dir;

        void Start()
        {
            var args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-shots");
            if (i < 0 || i + 1 >= args.Length) { enabled = false; return; }
            dir = args[i + 1];
            Directory.CreateDirectory(dir);
            StartCoroutine(Run());
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
            Destroy(tex);
            Debug.Log("[DemoShots] " + name);
            yield return new WaitForSecondsRealtime(0.4f);
        }

        IEnumerator Run()
        {
            while (!Platform.Ready) yield return null;
            if (Platform.IsVR) { yield return RunVr(); yield break; }
            var gm = GameManager.I;
            var ui = gm.screen;
            var pc = FindAnyObjectByType<PcPlayer>();

            yield return new WaitForSecondsRealtime(3.2f);
            yield return Shot("menu");
            ui.Demo("howto");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("jak_grac");
            ui.Demo("main");
            yield return new WaitForSecondsRealtime(0.3f);
            ui.Demo("settings");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("ustawienia");
            ui.Demo("main");
            yield return new WaitForSecondsRealtime(0.3f);
            ui.Demo("heroes");
            yield return new WaitForSecondsRealtime(1.0f);
            yield return Shot("postacie");
            ui.Demo("main");
            yield return new WaitForSecondsRealtime(0.6f);

            GameManager.ForceTutorial = true;
            ui.Demo("play");
            yield return new WaitForSecondsRealtime(2.9f);
            yield return Shot("samouczek");
            gm.tutorial.DemoPaths();
            pc.SetView(0f, 13f);
            yield return new WaitForSecondsRealtime(1.6f);
            yield return Shot("samouczek_sciezki");
            gm.tutorial.Skip();
            yield return new WaitForSecondsRealtime(3.4f);   // fala 1 rusza, sciezki swieca
            pc.SetView(-6f, 17f);
            gm.DamageTower(28f, Vector3.zero);
            gm.Up.Add(UpgradeType.Damage);
            gm.Up.Add(UpgradeType.Chain);
            gm.Up.Add(UpgradeType.Burn);
            // boss i bombowiec, zeby bylo ich widac na zrzucie
            var boss = gm.spawner.Spawn(EnemyKind.Boss, 1f, 1f);
            var bp = Quaternion.Euler(0f, 22f, 0f) * Vector3.forward * 34f;
            bp.y = gm.GroundHeight(bp);
            boss.transform.position = bp;
            gm.OnBossSpawned(boss);
            var bomber = gm.spawner.Spawn(EnemyKind.Bomber, 1f, 1f);
            var bbp = Quaternion.Euler(0f, -22f, 0f) * Vector3.forward * 20f;
            bbp.y = gm.GroundHeight(bbp);
            // goblin z boku, poza kadrem - strzalka przy krawedzi ekranu
            var side = gm.spawner.Spawn(EnemyKind.Brute, 1f, 1f);
            var sdp = Quaternion.Euler(0f, -95f, 0f) * Vector3.forward * 24f;
            sdp.y = gm.GroundHeight(sdp);
            side.transform.position = sdp;
            bomber.transform.position = bbp;
            // kilka goblinow blizej wiezy
            var gobs = new System.Collections.Generic.List<Goblin>();
            float[] ang = { -50f, 0f, 0f, 50f, 0f };
            float[] rad = { 22f, 19f, 26f, 24f, 31f };
            for (int k = 0; k < ang.Length; k++)
            {
                var g = gm.spawner.Spawn(k == 2, 1f);
                var p = Quaternion.Euler(0f, ang[k], 0f) * Vector3.forward * rad[k];
                p.y = gm.GroundHeight(p);
                g.transform.position = p;
                gobs.Add(g);
            }
            yield return new WaitForSeconds(1.2f);
            var bow = pc.bow;
            var from = bow.rest.position;
            foreach (var target in new[] { gobs[0], gobs[3], gobs[1] })
            {
                var v2 = bow.arrowPrefab.SolveHit(from, target.AimPoint, target.Velocity, 40f);
                var ar = Instantiate(bow.arrowPrefab, from, Quaternion.LookRotation(v2));
                ar.Launch(v2, 0.9f, 1f);
            }
            var ar2 = Instantiate(bow.arrowPrefab, from, Quaternion.identity);
            var d4 = (gobs[4].AimPoint + Vector3.up * 3f - from).normalized;
            ar2.transform.rotation = Quaternion.LookRotation(d4);
            ar2.Launch(d4 * 26f, 1f, 1f);
            bow.demoDraw = 0.9f;
            yield return new WaitForSeconds(0.8f);
            yield return Shot("gra");
            // strzal w glowe: glowa odlatuje, celownik na czerwono
            var hs = gobs[4];
            if (hs && !hs.IsDead)
            {
                hs.Hit(999f, new Vector3(0f, hs.AimPoint.y, 0f), true);
                gm.OnArrowHit(hs.AimPoint, true, true);
            }
            yield return new WaitForSeconds(0.1f);
            yield return Shot("gra2");
            bow.demoDraw = -1f;

            gm.AddCoins(150);
            ui.Demo("upgrade");
            yield return new WaitForSecondsRealtime(1.4f);
            yield return Shot("sklep");
            ui.Demo("pick");
            yield return new WaitForSecondsRealtime(0.4f);

            ui.Demo("pause");
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("pauza");
            ui.Demo("resume");
            yield return new WaitForSecondsRealtime(0.3f);

            gm.DamageTower(1000f, Vector3.zero);
            yield return new WaitForSecondsRealtime(3f);
            yield return Shot("koniec");

            // otoczenie bez interfejsu: zamek, jaskinia, oboz oblezniczy
            pc.enabled = false;
            ui.enabled = false;   // nie wlacza z powrotem rozmycia z ekranu konca gry
            if (ui.volume && ui.volume.profile.TryGet(out UnityEngine.Rendering.Universal.DepthOfField dofx)) dofx.active = false;
            if (pc.bowRoot) pc.bowRoot.gameObject.SetActive(false);
            foreach (var cv in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) cv.enabled = false;
            var c = Camera.main.transform;
            void View(Vector3 from, Vector3 to) => c.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
            View(new Vector3(24f, 19f, 20f), new Vector3(0f, 5f, -8f));
            yield return Shot("zamek");
            View(new Vector3(8f, 17f, -1f), new Vector3(-3f, 1f, -12f));
            yield return Shot("zamek_dziedziniec");
            View(new Vector3(0f, 7f, 30f), new Vector3(0f, 3f, 50f));
            yield return Shot("jaskinia");
            var d = Quaternion.Euler(0f, 25f, 0f) * Vector3.forward;
            View(d * 20f + Vector3.up * 8f, d * 38f + Vector3.up * 1.5f);
            yield return Shot("oboz");
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }

        // ------------------------------------------------------------------ VR (-vrshots)

        Transform cam, leftHand, rightHand;
        Bow vrBow;
        Vector3 eye;

        /// <summary>Ustawia glowe i obie rece jak gracz w goglach (bez gogli - recznie).</summary>
        void Pose(float pitch, float yaw)
        {
            var yr = Quaternion.Euler(0f, yaw, 0f);
            cam.SetPositionAndRotation(eye, Quaternion.Euler(pitch, yaw, 0f));
            leftHand.SetPositionAndRotation(eye + yr * new Vector3(-0.16f, -0.24f, 0.46f), yr * Quaternion.Euler(-4f, 2f, 0f));
            rightHand.SetPositionAndRotation(eye + yr * new Vector3(0.2f, -0.36f, 0.3f), yr * Quaternion.Euler(12f, -25f, 0f));
        }

        IEnumerator RunVr()
        {
            var gm = GameManager.I;
            var origin = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            foreach (var b in FindObjectsByType<Bow>(FindObjectsSortMode.None)) if (b.drawHand) vrBow = b;
            VrControls.ManualPoses();
            cam = origin.Camera.transform;
            leftHand = vrBow.transform.parent;
            rightHand = vrBow.drawHand.parent;
            eye = origin.transform.position + Vector3.up * 1.62f;

            Pose(24f, 8f);
            yield return new WaitForSecondsRealtime(3f);
            yield return Shot("vr_menu");
            Pose(4f, 38f);
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Shot("vr_tablica");
            Pose(22f, -62f);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("vr_postacie");

            GameManager.ForceTutorial = true;
            gm.StartGame();
            Pose(2f, -14f);
            yield return new WaitForSecondsRealtime(2.5f);
            yield return Shot("vr_samouczek");
            gm.tutorial.Skip();
            yield return new WaitForSecondsRealtime(3.5f);

            // gobliny na sciezkach, luk naciagniety
            float[] ang = { -50f, 0f, 0f, 50f, 8f };
            float[] rad = { 22f, 19f, 26f, 24f, 31f };
            Goblin aim = null;
            for (int k = 0; k < ang.Length; k++)
            {
                var g = gm.spawner.Spawn(k == 2, 1f);
                var p = Quaternion.Euler(0f, ang[k], 0f) * Vector3.forward * rad[k];
                p.y = gm.GroundHeight(p);
                g.transform.position = p;
                if (k == 1) aim = g;
            }
            Pose(6f, 0f);
            yield return null;
            Vector3 dir = (aim.AimPoint - leftHand.position).normalized;
            leftHand.rotation = Quaternion.LookRotation(dir, Vector3.up);
            vrBow.demoDraw = 0.85f;
            for (int i = 0; i < 20; i++)
            {
                rightHand.position += (vrBow.NockPoint - dir * 0.36f) - vrBow.drawHand.position;
                yield return null;
            }
            yield return Shot("vr_luk");
            vrBow.demoDraw = -1f;

            // wieza plonie (widok z boku)
            gm.DamageTower(gm.MaxHp * 0.75f, Vector3.zero);

            cam.SetPositionAndRotation(new Vector3(9f, 7.5f, 15f), Quaternion.LookRotation(new Vector3(0f, 6f, 0f) - new Vector3(9f, 7.5f, 15f)));
            yield return new WaitForSeconds(1.5f);
            yield return Shot("vr_wieza_plonie");

            foreach (var g in gm.Goblins.ToArray()) if (g) g.Vanish();
            Pose(20f, 0f);
            yield return null;
            gm.AddCoins(150);
            gm.OpenShop();
            Pose(24f, 0f);
            leftHand.position += Vector3.down * 0.45f + Vector3.left * 0.15f;   // luk opuszczony
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Shot("vr_sklep");
            gm.Buy(0);
            gm.CloseShop();

            var vc = FindAnyObjectByType<VrControls>();
            vc.SetPaused(true);
            Pose(-12f, 0f);
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Shot("vr_pauza");
            vc.SetPaused(false);
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }
    }
}
