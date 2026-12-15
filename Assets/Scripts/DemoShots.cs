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

            // po bossie z ziemi wynurza sie nowa jaskinia (tu: czwarta, z lewej flanki)
            if (Caves.I)
            {
                Caves.I.SetOpenCount(3);
                var emerge = StartCoroutine(Caves.I.OpenNext());
                // kamera z boku przy wylocie (bez luku), napisy zostaja
                pc.enabled = false;
                if (pc.bowRoot) pc.bowRoot.gameObject.SetActive(false);
                var cm = Camera.main.transform;
                Vector3 mouth = GoblinPaths.CaveMouth(3), cd = GoblinPaths.CaveDir(3);
                Vector3 eye3 = mouth - cd * 30f + Vector3.Cross(Vector3.up, cd) * 12f + Vector3.up * 8f;
                eye3.y += gm.GroundHeight(eye3);
                cm.SetPositionAndRotation(eye3, Quaternion.LookRotation(mouth + Vector3.up * 4f - eye3));
                yield return new WaitForSeconds(2.2f);
                yield return Shot("nowa_jaskinia");
                pc.enabled = true;
                if (pc.bowRoot) pc.bowRoot.gameObject.SetActive(true);
                yield return emerge;
                gm.Msg("", "", 0.01f);
            }
            pc.SetView(-6f, 17f);
            gm.DamageTower(28f, Vector3.zero);
            gm.Up.Add(UpgradeType.Damage);
            gm.Up.Add(UpgradeType.Chain);
            gm.Up.Add(UpgradeType.Burn);
            gm.AddXp(170);
            // boss i bombowiec, zeby bylo ich widac na zrzucie
            var boss = gm.spawner.SpawnOnPath(EnemyKind.Boss, 0, GoblinPaths.AlongAtRadius(0, 34f), 0f, 1f, 1f);
            gm.OnBossSpawned(boss);
            gm.Msg("", "", 0.01f);
            gm.spawner.SpawnOnPath(EnemyKind.Bomber, 2, GoblinPaths.AlongAtRadius(2, 20f), 0.5f, 1f, 1f);
            // goblin z boku, poza kadrem - strzalka przy krawedzi ekranu
            gm.spawner.SpawnOnPath(EnemyKind.Brute, 3, GoblinPaths.AlongAtRadius(3, 24f), 0f, 1f, 1f);
            // kilka goblinow blizej wiezy
            var gobs = new System.Collections.Generic.List<Goblin>();
            int[] pth = { 1, 0, 0, 2, 0 };
            float[] rad = { 22f, 19f, 26f, 24f, 31f };
            float[] lat = { 0f, -0.8f, 1f, 0f, 0.5f };
            for (int k = 0; k < pth.Length; k++)
                gobs.Add(gm.spawner.SpawnOnPath(k == 2 ? EnemyKind.Brute : EnemyKind.Goblin, pth[k], GoblinPaths.AlongAtRadius(pth[k], rad[k]), lat[k], 1f, 1f));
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
            // strzal w glowe: glowa odlatuje, czerwony X w miejscu trafienia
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
            gm.AddXp(GameManager.XpNeed(gm.Level));   // nowy poziom: w sklepie darmowy wybor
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
            View(new Vector3(0f, 8f, 38f), new Vector3(0f, 3f, 60f));
            yield return Shot("jaskinia");

            // nowi wrogowie i bossowie w jednym kadrze (stoja w miejscu, wspinacz wchodzi na mur)
            foreach (var g in gm.Goblins.ToArray()) if (g) g.Vanish();
            (EnemyKind kind, float r, float lat)[] roster =
            {
                (EnemyKind.Runner, 13f, 1.4f), (EnemyKind.Shield, 15f, -1.2f), (EnemyKind.Archer, 17.5f, 1.6f), (EnemyKind.Shaman, 19.5f, -1.4f),
                (EnemyKind.BossShaman, 25f, 2.6f), (EnemyKind.BossTroll, 27f, -3.2f), (EnemyKind.BossKing, 33f, 1f),
            };
            foreach (var e in roster)
                gm.spawner.SpawnOnPath(e.kind, 0, GoblinPaths.AlongAtRadius(0, e.r), e.lat, 0f, 1f);
            gm.spawner.SpawnOnPath(EnemyKind.Climber, 0, GoblinPaths.AlongAtRadius(0, 5.5f), 0.8f, 1f, 1f);
            yield return new WaitForSeconds(2.6f);
            View(new Vector3(7f, 5.5f, 7f), new Vector3(-1f, 2.5f, 20f));
            yield return Shot("wrogowie");
            View(new Vector3(4.5f, 3f, 15f), new Vector3(0.3f, 5f, 5f));
            yield return Shot("wspinacz");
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
            if (Caves.I) Caves.I.SetOpenCount(3);
            int[] pth = { 1, 0, 0, 2, 0 };
            float[] rad = { 22f, 19f, 26f, 24f, 31f };
            Goblin aim = null;
            for (int k = 0; k < pth.Length; k++)
            {
                var g = gm.spawner.SpawnOnPath(k == 2 ? EnemyKind.Brute : EnemyKind.Goblin, pth[k], GoblinPaths.AlongAtRadius(pth[k], rad[k]), k == 4 ? 1.2f : 0f, 1f, 1f);
                if (k == 4) aim = g;   // dalszy goblin: tor lotu idzie nad murkiem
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
            gm.AddXp(GameManager.XpNeed(gm.Level));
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
