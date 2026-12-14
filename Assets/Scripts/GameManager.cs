using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    public enum GameState { Menu, Playing, GameOver }

    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        [Header("Odniesienia")]
        public WaveSpawner spawner;
        public HudBoard hud;
        public ScreenUI screen;
        public StartOrb startOrb;
        public Collider ground;
        public Transform towerCenter;
        public Transform[] hands;

        [Header("Efekty (ulepszenia, bomby)")]
        public Fireball fireballPrefab;
        public Explosion explosionPrefab;
        public Material fxMaterial;
        public GameObject burnFxPrefab;
        [Tooltip("Ogien z dymem na scianie uszkodzonej wiezy")]
        public GameObject towerFirePrefab;

        [Header("Balans")]
        public float maxTowerHp = 100f;

        public float TowerHp { get; private set; }
        float hpWarned = 1f;   // ostatni prog ostrzezenia o stanie wiezy
        public int Score { get; private set; }
        public int Wave { get; private set; }
        public int Best { get; private set; }
        public int Kills { get; private set; }
        public float PlayTime { get; private set; }
        public int AliveGoblins { get { int n = 0; foreach (var g in Goblins) if (g && !g.IsDead) n++; return n; } }
        public GameState State { get; private set; } = GameState.Menu;

        public float MaxHp => maxTowerHp + Up.ExtraHp;
        public readonly Upgrades Up = new Upgrades();
        public bool ChoosingUpgrade { get; private set; }
        public List<UpgradeDef> Offer { get; private set; } = new List<UpgradeDef>();
        public Goblin Boss { get; private set; }

        public readonly List<Goblin> Goblins = new List<Goblin>();
        public Tutorial tutorial { get; private set; }
        /// <summary>"Jak grac" -> samouczek: wymus go przy nastepnym starcie.</summary>
        public static bool ForceTutorial;

        void Awake()
        {
            I = this;
            Best = PlayerPrefs.GetInt("wieza_best", 0);
            TowerHp = maxTowerHp;
            if (!GetComponent<UpgradeEffects>()) gameObject.AddComponent<UpgradeEffects>();
            tutorial = GetComponent<Tutorial>();
            if (!tutorial) tutorial = gameObject.AddComponent<Tutorial>();
            if (!GetComponent<TowerFire>()) gameObject.AddComponent<TowerFire>();
        }

        void Start()
        {
            Music.Ensure(gameObject);
            Music.Play(Music.Track.Menu);
            if (hud) hud.ShowMenu();
        }

        void Update()
        {
            if (State == GameState.Playing && !ChoosingUpgrade) PlayTime += Time.deltaTime;
        }

        public void StartGame()
        {
            TimeScaleMul = 1f;
            if (State == GameState.Playing) return;
            if (tutorial) tutorial.Cancel();
            foreach (var g in Goblins.ToArray()) if (g) g.Vanish();
            Goblins.Clear();
            Up.Reset();
            UpgradeOrb.HideAll();
            ChoosingUpgrade = false;
            Boss = null;
            Score = 0;
            Wave = 0;
            Kills = 0;
            PlayTime = 0f;
            TowerHp = MaxHp;
            hpWarned = 1f;
            State = GameState.Playing;
            if (startOrb) startOrb.Hide();
            Sfx.Play(Sfx.Id.Start, Pos(), 0.8f, 1f, 0f);
            Music.Play(Music.Track.Battle);
            if (hud) hud.ShowPlaying();
            if (screen) screen.OnGameStarted();
            if (tutorial && (!Tutorial.Done || ForceTutorial))
            {
                ForceTutorial = false;
                tutorial.Begin();
            }
            else BeginWaves(false);
        }

        /// <summary>Po samouczku (albo od razu): czysty start i pierwsza fala.</summary>
        public void BeginWaves(bool skipped)
        {
            if (State != GameState.Playing) return;
            foreach (var g in Goblins.ToArray()) if (g) g.Vanish();
            Goblins.Clear();
            Score = 0;
            Kills = 0;
            PlayTime = 0f;
            hpWarned = 1f;
            TowerHp = MaxHp;
            spawner.Begin();
        }

        public void OnWaveStarted(int wave)
        {
            Wave = wave;
            Sfx.Play(Sfx.Id.WaveStart, Pos() + Vector3.forward * 30f, 0.8f, 1f, 0.3f);
            Sfx.Play(Sfx.Id.WarCry, (towerCenter ? towerCenter.position : Vector3.zero) + Vector3.forward * 40f, 0.9f, 1f, 0.8f);
            Msg("Fala " + wave, "Nadchodzą " + spawner.DescribePaths(spawner.ActivePaths), 3f);
        }

        public void OnWaveCleared(int wave)
        {
            int bonus = 25 * wave;
            Score += bonus;
            Sfx.Play(Sfx.Id.WaveClear, Pos(), 0.8f, 1f, 0f);
            Msg("Fala odparta!", "+" + bonus + " pkt", 2f);
        }

        // ---------------------------------------------------------------- ulepszenia

        public void OfferUpgrades()
        {
            if (State != GameState.Playing) return;
            Offer = Up.Roll(3);
            if (Offer.Count == 0) return;
            ChoosingUpgrade = true;
            Sfx.Play(Sfx.Id.UpgradeShow, Pos(), 0.8f, 1f, 0f);
            if (Platform.IsVR)
            {
                var cam = Camera.main;
                Vector3 head = cam ? cam.transform.position : Vector3.up * 10.6f;
                UpgradeOrb.ShowChoices(Offer, head, cam ? cam.transform.forward : Vector3.forward);
            }
            if (screen) screen.ShowUpgrades(Offer);
        }

        public void ChooseUpgrade(UpgradeType t)
        {
            if (!ChoosingUpgrade) return;
            ChoosingUpgrade = false;
            Up.Add(t);
            if (t == UpgradeType.Walls) TowerHp = Mathf.Min(MaxHp, TowerHp + 25f);
            UpgradeOrb.HideAll();
            var d = Upgrades.Def(t);
            Sfx.Play(Sfx.Id.Upgrade, Pos(), 0.9f, 1f, 0f);
            if (screen) screen.HideUpgrades();
            Msg(d.name, d.max > 1 ? "Poziom " + Up.Level(t) + " / " + d.max : "", 2f);
        }

        // ---------------------------------------------------------------- boss

        public void OnBossSpawned(Goblin g)
        {
            Boss = g;
            Music.Play(Music.Track.Boss);
            Sfx.Play(Sfx.Id.WarCry, g.transform.position, 1f, 0.6f, 0.5f);
        }

        public void OnBossKilled(Goblin g)
        {
            if (Boss != g) return;
            Boss = null;
            Score += 200;
            Music.Play(Music.Track.Battle);
            Msg("Wódz pokonany!", "+200 pkt", 2.5f);
        }

        // ---------------------------------------------------------------- punkty i obrazenia

        public void AddKill(int points, Vector3 at)
        {
            Kills++;
            Score += points;
            if (Up.LeechHp > 0f && State == GameState.Playing) TowerHp = Mathf.Min(MaxHp, TowerHp + Up.LeechHp);
            if (screen) screen.HitMarker(true);
            if (Platform.IsVR) FloatingText.Spawn(at + Vector3.up * 1.6f, "+" + points, new Color(1f, 0.85f, 0.3f), 0.55f);
        }

        public void AddCombo(int kills, Vector3 at)
        {
            int bonus = kills * kills * 5;
            Score += bonus;
            if (screen) screen.Combo(kills, bonus);
            if (Platform.IsVR) FloatingText.Spawn(at + Vector3.up * 3f, "COMBO x" + kills + "!", new Color(1f, 0.4f, 0.9f), 1.1f);
        }

        /// <summary>Kazde trafienie strzala: czerwony celownik (PC), drgniecie kontrolerow (VR), krotkie zamrozenie przy zabiciu.</summary>
        public void OnArrowHit(Vector3 at, bool head, bool killed)
        {
            if (screen) screen.HitMarker(killed, head);
            if (Platform.IsVR) Haptics.Pulse(killed ? 0.55f : head ? 0.5f : 0.3f, killed ? 0.09f : 0.05f);
            if (killed) HitStop(head ? 0.09f : 0.05f);
        }

        /// <summary>Mnoznik czasu gry poza pauza (hit stop). ScreenUI ustawia z niego Time.timeScale.</summary>
        public static float TimeScaleMul = 1f;
        Coroutine hitStopCo;

        public void HitStop(float dur)
        {
            if (Platform.IsVR || State != GameState.Playing || hitStopCo != null || Time.timeScale < 0.99f) return;
            hitStopCo = StartCoroutine(HitStopCo(dur));
        }

        IEnumerator HitStopCo(float dur)
        {
            TimeScaleMul = 0.06f;
            Time.timeScale = TimeScaleMul;
            yield return new WaitForSecondsRealtime(dur);
            TimeScaleMul = 1f;
            if (Time.timeScale > 0f) Time.timeScale = 1f;
            hitStopCo = null;
        }

        public void Crit(Vector3 at, bool headshot = false)
        {
            if (screen) screen.HitMarker(false, headshot);
            if (Platform.IsVR) FloatingText.Spawn(at + Vector3.up * 2.2f, headshot ? "W GŁOWĘ!" : "KRYTYK!", new Color(1f, 0.9f, 0.3f), 0.8f);
        }

        public void DamageTower(float dmg, Vector3 at)
        {
            if (State != GameState.Playing) return;
            TowerHp = Mathf.Max(0f, TowerHp - dmg);
            // bez paska HP: wieza "mowi" sama, kiedy jest zle (plus czerwona winieta na ekranie)
            float f = TowerHp / MaxHp;
            if (f > 0f && f <= 0.25f && hpWarned > 0.25f) { hpWarned = 0.25f; Msg("Wieża zaraz padnie!", "", 2.5f); }
            else if (f > 0f && f <= 0.5f && hpWarned > 0.5f) { hpWarned = 0.5f; Msg("Wieża słabnie!", "", 2f); }
            Sfx.Play(Sfx.Id.TowerHit, at, 0.9f);
            if (hud) hud.FlashDamage();
            if (screen) screen.FlashDamage();
            Haptics.Pulse(0.25f, 0.08f);
            if (TowerHp <= 0f) GameOver();
        }

        void GameOver()
        {
            State = GameState.GameOver;
            ChoosingUpgrade = false;
            UpgradeOrb.HideAll();
            spawner.Stop();
            foreach (var g in Goblins) if (g) g.Celebrate();
            bool record = Score > Best;
            if (record)
            {
                Best = Score;
                PlayerPrefs.SetInt("wieza_best", Best);
                PlayerPrefs.Save();
            }
            Music.Play(Music.Track.None);
            Sfx.Play(Sfx.Id.GameOver, Pos(), 1f, 0.8f, 0f);
            if (hud) hud.ShowGameOver(record);
            if (screen) screen.ShowGameOver(record);
            if (Platform.IsVR) StartCoroutine(ShowOrbLater());
        }

        IEnumerator ShowOrbLater()
        {
            yield return new WaitForSeconds(3f);
            if (startOrb && State == GameState.GameOver) startOrb.Show();
        }

        /// <summary>Komunikat na tablicy VR i na ekranie PC.</summary>
        public void Msg(string big, string sub, float duration)
        {
            if (hud) hud.Message(big, sub, duration);
            if (screen) screen.Message(big, sub, duration);
        }

        public void ReturnToMenu()
        {
            TimeScaleMul = 1f;
            if (tutorial) tutorial.Cancel();
            spawner.Stop();
            foreach (var g in Goblins.ToArray()) if (g) g.Vanish();
            Goblins.Clear();
            UpgradeOrb.HideAll();
            ChoosingUpgrade = false;
            Boss = null;
            Up.Reset();
            State = GameState.Menu;
            TowerHp = maxTowerHp;
            hpWarned = 1f;
            Music.Play(Music.Track.Menu);
            if (hud) hud.ShowMenu();
            if (startOrb && Platform.IsVR) startOrb.Show();
        }

        Vector3 Pos() => Camera.main ? Camera.main.transform.position : transform.position;

        public float GroundHeight(Vector3 p)
        {
            if (ground && ground.Raycast(new Ray(new Vector3(p.x, 60f, p.z), Vector3.down), out var hit, 120f))
                return hit.point.y;
            return 0f;
        }
    }
}
