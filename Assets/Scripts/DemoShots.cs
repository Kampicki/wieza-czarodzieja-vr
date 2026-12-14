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
            yield return new WaitForSecondsRealtime(0.6f);

            ui.Demo("play");
            yield return new WaitForSecondsRealtime(2.4f);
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
            var spell = pc.spell;
            var from = spell.castPoint.position;
            foreach (var target in new[] { gobs[0], gobs[3] })
            {
                var dir2 = (target.AimPoint - from).normalized;
                var fb = Instantiate(spell.fireballPrefab, from, Quaternion.LookRotation(dir2));
                fb.Launch(dir2 * 30f, 0.8f, target);
            }
            var fb2 = Instantiate(spell.fireballPrefab, from, Quaternion.identity);
            fb2.Launch((gobs[4].AimPoint - from).normalized * 9f, 1f, null);
            gm.Msg("Fala 1", "Gobliny nadchodzą...", 3f);
            yield return new WaitForSeconds(0.8f);
            yield return Shot("gra");
            yield return new WaitForSeconds(0.45f);
            yield return Shot("gra2");

            ui.Demo("upgrade");
            yield return new WaitForSecondsRealtime(1.4f);
            yield return Shot("ulepszenia");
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
            yield return new WaitForSecondsRealtime(0.5f);
            Application.Quit();
        }
    }
}
