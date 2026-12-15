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

        /// <summary>Naprawa drozeje z kazda fala - monety maja sens do konca gry.</summary>
        public int RepairPrice => 25 + 3 * Wave;
        public const float RepairHp = 30f;
        const int FirstRerollPrice = 10;

        public float TowerHp { get; private set; }
        float hpWarned = 1f;   // ostatni prog ostrzezenia o stanie wiezy
        /// <summary>Monety do wydania w sklepie.</summary>
        public int Coins { get; private set; }
        /// <summary>Wszystkie monety zdobyte w tej grze (podsumowanie na koniec).</summary>
        public int CoinsEarned { get; private set; }
        public int Wave { get; private set; }
        /// <summary>Fale odparte w tej grze.</summary>
        public int WavesCleared { get; private set; }
        /// <summary>Rekord: najwiecej odpartych fal (odblokowuje postacie).</summary>
        public int BestWave => Heroes.BestWave;
        public int Kills { get; private set; }
        public float PlayTime { get; private set; }
        public int AliveGoblins { get { int n = 0; foreach (var g in Goblins) if (g && !g.IsDead) n++; return n; } }
        public GameState State { get; private set; } = GameState.Menu;

        public float MaxHp => maxTowerHp + Up.ExtraHp;
        public readonly Upgrades Up = new Upgrades();
        public Goblin Boss { get; private set; }

        // sklep miedzy falami
        public bool InShop { get; private set; }
        public readonly List<ShopSlot> Shop = new List<ShopSlot>();
        public int RerollPrice { get; private set; } = FirstRerollPrice;
        public bool CanRepair => TowerHp < MaxHp - 0.5f;

        // doswiadczenie: za zabite gobliny; kazdy nowy poziom = 1 darmowy wybor ulepszenia po fali
        public int Level { get; private set; } = 1;
        public int Xp { get; private set; }
        /// <summary>XP potrzebne do nastepnego poziomu (rosnie z kazdym poziomem).</summary>
        public int XpToNext => XpNeed(Level);
        public static int XpNeed(int level) => 120 + 140 * level;
        public float XpFrac => Mathf.Clamp01((float)Xp / XpToNext);
        /// <summary>Niewykorzystane wybory ulepszen (za nowe poziomy).</summary>
        public int Picks { get; private set; }
        /// <summary>Ile kart dokupiono za monety - kazda kolejna 2x drozsza.</summary>
        public int ExtraBought { get; private set; }
        public int ExtraCardPrice => 200 << Mathf.Min(ExtraBought, 8);
        /// <summary>Nowy poziom (numer) - HUD blyska paskiem.</summary>
        public event System.Action<int> LeveledUp;
        /// <summary>Cos sie zmienilo w sklepie (zakup, losowanie) - karty sie przebudowuja.</summary>
        public event System.Action ShopChanged;
        /// <summary>Monety przybyly (ile) - HUD pokazuje "+N".</summary>
        public event System.Action<int> CoinsGained;

        /// <summary>Postacie odblokowane w tej grze (ekran konca gry).</summary>
        public readonly List<HeroDef> NewHeroes = new List<HeroDef>();
        public bool NewRecord { get; private set; }
        int bestAtStart;

        public readonly List<Goblin> Goblins = new List<Goblin>();
        public Tutorial tutorial { get; private set; }
        /// <summary>"Jak grac" -> samouczek: wymus go przy nastepnym starcie.</summary>
        public static bool ForceTutorial;

        void Awake()
        {
            I = this;
            TowerHp = maxTowerHp;
            if (!GetComponent<UpgradeEffects>()) gameObject.AddComponent<UpgradeEffects>();
            tutorial = GetComponent<Tutorial>();
            if (!tutorial) tutorial = gameObject.AddComponent<Tutorial>();
            if (!GetComponent<TowerFire>()) gameObject.AddComponent<TowerFire>();
            if (!GetComponent<VrHeroPanel>()) gameObject.AddComponent<VrHeroPanel>();
        }

        void Start()
        {
            Music.Ensure(gameObject);
            Music.Play(Music.Track.Menu);
            Heroes.ApplyToBows();
            if (hud) hud.ShowMenu();
        }

        void Update()
        {
            if (State == GameState.Playing && !InShop) PlayTime += Time.deltaTime;
        }

        public void StartGame()
        {
            TimeScaleMul = 1f;
            if (State == GameState.Playing) return;
            if (tutorial) tutorial.Cancel();
            foreach (var g in Goblins.ToArray()) if (g) g.Vanish();
            Goblins.Clear();
            Up.Reset();
            CloseShopUi();
            InShop = false;
            Boss = null;
            ResetRun();
            Won = false;
            if (Caves.I) Caves.I.ResetAll();
            TowerHp = MaxHp;
            NewHeroes.Clear();
            NewRecord = false;
            bestAtStart = Heroes.BestWave;
            Heroes.ApplyToBows();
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

        void ResetRun()
        {
            Coins = 0;
            Level = 1;
            Xp = 0;
            Picks = 0;
            ExtraBought = 0;
            CoinsEarned = 0;
            Wave = 0;
            WavesCleared = 0;
            Kills = 0;
            PlayTime = 0f;
            hpWarned = 1f;
        }

        /// <summary>Po samouczku (albo od razu): czysty start i pierwsza fala.</summary>
        public void BeginWaves(bool skipped)
        {
            if (State != GameState.Playing) return;
            foreach (var g in Goblins.ToArray()) if (g) g.Vanish();
            Goblins.Clear();
            ResetRun();
            if (Caves.I) Caves.I.ResetAll();
            TowerHp = MaxHp;
            spawner.Begin();
        }

        public void OnWaveStarted(int wave, WavePlan plan, string from)
        {
            Wave = wave;
            Sfx.Play(Sfx.Id.WaveStart, Pos() + Vector3.forward * 30f, 0.8f, 1f, 0.3f);
            Sfx.Play(Sfx.Id.WarCry, (towerCenter ? towerCenter.position : Vector3.zero) + Vector3.forward * 40f, 0.9f, 1f, 0.8f);
            string big = "Fala " + wave + (wave == WaveDefs.Total ? " - ostatnia!" : "");
            string sub = plan == null ? "Nadchodzą " + from
                : plan.hasBoss ? "Boss: " + plan.title + "  ·  nadchodzi " + from
                : plan.title != "" ? plan.title + "  ·  nadchodzą " + from : "Nadchodzą " + from;
            Msg(big, sub, 3f);
        }

        public void OnWaveCleared(int wave)
        {
            WavesCleared = wave;
            int bonus = 8 + 2 * wave;
            AddCoins(bonus);
            Sfx.Play(Sfx.Id.WaveClear, Pos(), 0.8f, 1f, 0f);
            if (wave > bestAtStart) NewRecord = true;
            var fresh = Heroes.RecordWave(wave);
            NewHeroes.AddRange(fresh);
            string sub = "+" + bonus + " monet";
            if (fresh.Count > 0)
            {
                sub += "   ·   Nowa postać: " + fresh[0].name + "!";
                Sfx.Play(Sfx.Id.Upgrade, Pos(), 0.7f, 1.3f, 0f);
            }
            Msg("Fala odparta!", sub, fresh.Count > 0 ? 3f : 2f);
        }

        // ---------------------------------------------------------------- monety

        public void AddCoins(int n)
        {
            if (n <= 0) return;
            Coins += n;
            CoinsEarned += n;
            CoinsGained?.Invoke(n);
        }

        // ---------------------------------------------------------------- sklep

        /// <summary>Po fali: 3 losowe ulepszenia (za nowy poziom - wybor za darmo, inaczej drogo za monety) + naprawa wiezy.
        /// Gra czeka, az gracz kliknie "Nastepna fala".</summary>
        public void OpenShop()
        {
            if (State != GameState.Playing) return;
            RollShop();
            RerollPrice = FirstRerollPrice;
            InShop = true;
            Sfx.Play(Sfx.Id.UpgradeShow, Pos(), 0.8f, 1f, 0f);
            if (Platform.IsVR)
            {
                var cam = Camera.main;
                Vector3 head = cam ? cam.transform.position : Vector3.up * 10.6f;
                VrShop.Show(head, cam ? cam.transform.forward : Vector3.forward);
            }
            if (screen) screen.ShowShop();
        }

        void RollShop()
        {
            Shop.Clear();
            foreach (var d in Up.Roll(3, Level))
                Shop.Add(new ShopSlot { def = d });
            Reprice();
        }

        /// <summary>Ceny kart: darmowe, dopoki gracz ma wybory za poziomy; potem cena dokupienia za monety.</summary>
        void Reprice()
        {
            foreach (var s in Shop) if (!s.sold) s.price = Picks > 0 ? 0 : ExtraCardPrice;
        }

        /// <summary>Wybierz ulepszenie z miejsca i: za darmo (wybor za poziom) albo za monety. False = za malo monet albo juz wziete.</summary>
        public bool Buy(int i)
        {
            if (!InShop || i < 0 || i >= Shop.Count) return false;
            var s = Shop[i];
            if (s.sold) return false;
            bool free = Picks > 0;
            if (free) Picks--;
            else
            {
                if (Coins < ExtraCardPrice) return Deny();
                Coins -= ExtraCardPrice;
                ExtraBought++;
            }
            s.sold = true;
            Up.Add(s.def.type);
            if (s.def.type == UpgradeType.Walls) TowerHp = Mathf.Min(MaxHp, TowerHp + 25f);
            Sfx.Play(Sfx.Id.Coin, Pos(), 0.6f, 1f, 0f);
            Sfx.Play(Sfx.Id.Upgrade, Pos(), 0.8f, 1f, 0f);
            string lvl = s.def.max > 1 ? "Poziom " + Up.Level(s.def.type) + " / " + s.def.max : "";
            if (screen) screen.ShopNote((free ? "Wybrano: " : "Kupiono: ") + s.def.name + (lvl != "" ? "  (" + lvl + ")" : ""), false);
            // kolejny wybor za poziom: nowe 3 karty; inaczej reszta kart kosztuje juz monety
            if (free && Picks > 0) RollShop();
            else Reprice();
            ShopChanged?.Invoke();
            return true;
        }

        public bool BuyRepair()
        {
            if (!InShop || !CanRepair) return false;
            if (Coins < RepairPrice) return Deny();
            Coins -= RepairPrice;
            TowerHp = Mathf.Min(MaxHp, TowerHp + RepairHp);
            Sfx.Play(Sfx.Id.Coin, Pos(), 0.6f, 1f, 0f);
            Sfx.Play(Sfx.Id.TowerHit, Pos(), 0.25f, 1.6f, 0f);
            if (screen) screen.ShopNote("Mury naprawione: " + Mathf.RoundToInt(100f * TowerHp / MaxHp) + "%", false);
            ShopChanged?.Invoke();
            return true;
        }

        /// <summary>Nowe 3 ulepszenia za monety (kazde losowanie drozsze).</summary>
        public bool Reroll()
        {
            if (!InShop) return false;
            if (Coins < RerollPrice) return Deny();
            Coins -= RerollPrice;
            RerollPrice += 10;
            RollShop();
            Sfx.Play(Sfx.Id.UpgradeShow, Pos(), 0.6f, 1.2f, 0f);
            ShopChanged?.Invoke();
            return true;
        }

        bool Deny()
        {
            Sfx.Play(Sfx.Id.UiClick, Pos(), 0.7f, 0.55f, 0f);
            if (screen) screen.ShopNote("Za mało monet!", true);
            if (Platform.IsVR) Haptics.Pulse(0.15f, 0.05f);
            ShopChanged?.Invoke();
            return false;
        }

        /// <summary>"Nastepna fala" - zamyka sklep.</summary>
        public void CloseShop()
        {
            if (!InShop) return;
            InShop = false;
            CloseShopUi();
            Sfx.Play(Sfx.Id.UiClick, Pos(), 0.8f, 1f, 0f);
        }

        void CloseShopUi()
        {
            VrShop.Hide();
            if (screen) screen.HideShop();
        }

        // ---------------------------------------------------------------- boss

        public const int BossBonus = 40;

        public void OnBossSpawned(Goblin g)
        {
            Boss = g;
            Music.Play(Music.Track.Boss);
            Sfx.Play(Sfx.Id.WarCry, g.transform.position, 1f, 0.6f, 0.5f);
            Msg(g.displayName, WaveDefs.Tip(g.kind), 4f);
        }

        public void OnBossKilled(Goblin g)
        {
            if (Boss != g) return;
            Boss = null;
            AddCoins(BossBonus);
            Music.Play(Music.Track.Battle);
            bool cave = g.kind != EnemyKind.BossKing && Caves.I && Caves.I.CanOpenMore;
            Msg(g.displayName + " pokonany!", "+" + BossBonus + " monet" + (cave ? "   ·   ziemia zaczyna drżeć..." : ""), 3f);
        }

        /// <summary>Gra wygrana: przetrwane wszystkie fale.</summary>
        public bool Won { get; private set; }

        public void Victory()
        {
            if (State != GameState.Playing) return;
            Won = true;
            State = GameState.GameOver;
            InShop = false;
            CloseShopUi();
            spawner.Stop();
            Music.Play(Music.Track.None);
            Sfx.Play(Sfx.Id.WaveClear, Pos(), 1f, 0.8f, 0f);
            Sfx.Play(Sfx.Id.Upgrade, Pos(), 0.9f, 1.2f, 0f);
            if (hud) hud.ShowGameOver(NewRecord);
            if (screen) screen.ShowGameOver(NewRecord);
            if (Platform.IsVR) StartCoroutine(ShowOrbLater());
        }

        // ---------------------------------------------------------------- monety za gobliny i obrazenia

        /// <summary>Goblin pokonany: monety (polowa punktow goblina, lowca dostaje wiecej).</summary>
        public void AddKill(int points, Vector3 at)
        {
            Kills++;
            AddXp(points);
            int coins = Mathf.Max(1, Mathf.RoundToInt(points * 0.2f * Heroes.Current.coinMul));
            AddCoins(coins);
            if (Up.LeechHp > 0f && State == GameState.Playing) TowerHp = Mathf.Min(MaxHp, TowerHp + Up.LeechHp);
            if (screen) screen.HitMarker(at + Vector3.up, true);
            Sfx.Play(Sfx.Id.Coin, Pos(), 0.22f, Random.Range(1.1f, 1.3f), 0f);
            if (Platform.IsVR) FloatingText.Spawn(at + Vector3.up * 1.6f, "+" + coins, new Color(1f, 0.85f, 0.3f), 0.55f);
        }

        /// <summary>Doswiadczenie (za zabicie = punkty goblina). Pelny pasek = nowy poziom i wybor ulepszenia po fali.</summary>
        public void AddXp(int n)
        {
            if (n <= 0 || State != GameState.Playing) return;
            Xp += n;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                Picks++;
                Sfx.Play(Sfx.Id.Upgrade, Pos(), 0.7f, 1.25f, 0f);
                if (!InShop) Msg("Poziom " + Level + "!", "Po fali wybierzesz nowe ulepszenie", 2.2f);
                LeveledUp?.Invoke(Level);
            }
        }

        public void AddCombo(int kills, Vector3 at)
        {
            int bonus = kills * kills;
            AddCoins(bonus);
            if (screen) screen.Combo(kills, bonus);
            if (Platform.IsVR) FloatingText.Spawn(at + Vector3.up * 3f, "COMBO x" + kills + "!  +" + bonus, new Color(1f, 0.4f, 0.9f), 1.1f);
        }

        /// <summary>Kazde trafienie strzala: X w trafionym miejscu (PC), drgniecie kontrolerow (VR), krotkie zamrozenie przy zabiciu.</summary>
        public void OnArrowHit(Vector3 at, bool head, bool killed)
        {
            if (screen) screen.HitMarker(at, killed, head);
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
            if (screen) screen.HitMarker(at, false, headshot);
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
            InShop = false;
            CloseShopUi();
            spawner.Stop();
            foreach (var g in Goblins) if (g) g.Celebrate();
            Music.Play(Music.Track.None);
            Sfx.Play(Sfx.Id.GameOver, Pos(), 1f, 0.8f, 0f);
            if (hud) hud.ShowGameOver(NewRecord);
            if (screen) screen.ShowGameOver(NewRecord);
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
            InShop = false;
            CloseShopUi();
            Boss = null;
            Up.Reset();
            State = GameState.Menu;
            Won = false;
            if (Caves.I) Caves.I.ResetAll();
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
