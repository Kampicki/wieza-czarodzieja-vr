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
        public StartOrb startOrb;
        public Collider ground;
        public Transform towerCenter;
        public Transform[] hands;

        [Header("Balans")]
        public float maxTowerHp = 100f;
        public float maxMana = 100f;
        public float manaRegen = 9f;

        public float TowerHp { get; private set; }
        public float Mana { get; private set; }
        public int Score { get; private set; }
        public int Wave { get; private set; }
        public int Best { get; private set; }
        public int Kills { get; private set; }
        public GameState State { get; private set; } = GameState.Menu;

        public readonly List<Goblin> Goblins = new List<Goblin>();

        void Awake()
        {
            I = this;
            Best = PlayerPrefs.GetInt("wieza_best", 0);
            TowerHp = maxTowerHp;
            Mana = maxMana;
        }

        void Start()
        {
            var amb = gameObject.AddComponent<AudioSource>();
            amb.clip = Sfx.Get(Sfx.Id.WindLoop);
            amb.loop = true;
            amb.volume = 0.18f;
            amb.spatialBlend = 0f;
            amb.Play();
            if (hud) hud.ShowMenu();
        }

        void Update()
        {
            if (State == GameState.Playing)
                Mana = Mathf.Min(maxMana, Mana + manaRegen * Time.deltaTime);
            else
                Mana = maxMana;
        }

        public bool TrySpendMana(float amount)
        {
            if (State != GameState.Playing) return true;      // w menu czaruj do woli
            if (Mana < amount) return false;
            Mana -= amount;
            return true;
        }

        public bool HasMana(float amount) => State != GameState.Playing || Mana >= amount;

        public void StartGame()
        {
            if (State == GameState.Playing) return;
            foreach (var g in Goblins.ToArray()) if (g) g.Vanish();
            Goblins.Clear();
            Score = 0;
            Wave = 0;
            Kills = 0;
            TowerHp = maxTowerHp;
            Mana = maxMana;
            State = GameState.Playing;
            if (startOrb) startOrb.Hide();
            Sfx.Play(Sfx.Id.Start, Pos(), 0.9f, 1f, 0f);
            if (hud) hud.ShowPlaying();
            if (hud) hud.Message("Broń wieży!", "Gobliny nadchodzą...", 3f);
            spawner.Begin();
        }

        public void OnWaveStarted(int wave)
        {
            Wave = wave;
            Sfx.Play(Sfx.Id.WaveStart, Pos() + Vector3.forward * 30f, 0.8f, 1f, 0.3f);
            if (hud) hud.Message("Fala " + wave, wave % 3 == 0 ? "Uwaga, brutale!" : "", 2.5f);
        }

        public void OnWaveCleared(int wave)
        {
            int bonus = 25 * wave;
            Score += bonus;
            Sfx.Play(Sfx.Id.WaveClear, Pos(), 0.8f, 1f, 0f);
            if (hud) hud.Message("Fala odparta!", "+" + bonus + " pkt", 2.5f);
        }

        public void AddKill(int points, Vector3 at)
        {
            Kills++;
            Score += points;
            FloatingText.Spawn(at + Vector3.up * 1.6f, "+" + points, new Color(1f, 0.85f, 0.3f), 0.55f);
        }

        public void AddCombo(int kills, Vector3 at)
        {
            int bonus = kills * kills * 5;
            Score += bonus;
            FloatingText.Spawn(at + Vector3.up * 3f, "COMBO x" + kills + "!", new Color(1f, 0.4f, 0.9f), 1.1f);
        }

        public void DamageTower(float dmg, Vector3 at)
        {
            if (State != GameState.Playing) return;
            TowerHp = Mathf.Max(0f, TowerHp - dmg);
            Sfx.Play(Sfx.Id.TowerHit, at, 0.8f);
            if (hud) hud.FlashDamage();
            Haptics.Pulse(0.25f, 0.08f);
            if (TowerHp <= 0f) GameOver();
        }

        public void DrinkPotion(Potion.Kind kind, float amount)
        {
            if (kind == Potion.Kind.Health)
            {
                TowerHp = Mathf.Min(maxTowerHp, TowerHp + amount);
                if (hud) hud.Message("Wieża uleczona!", "+" + Mathf.RoundToInt(amount) + " HP", 1.5f);
            }
            else
            {
                Mana = maxMana;
                if (hud) hud.Message("Pełna mana!", "", 1.5f);
            }
        }

        void GameOver()
        {
            State = GameState.GameOver;
            spawner.Stop();
            foreach (var g in Goblins) if (g) g.Celebrate();
            bool record = Score > Best;
            if (record)
            {
                Best = Score;
                PlayerPrefs.SetInt("wieza_best", Best);
                PlayerPrefs.Save();
            }
            Sfx.Play(Sfx.Id.GameOver, Pos(), 1f, 1f, 0f);
            if (hud) hud.ShowGameOver(record);
            StartCoroutine(ShowOrbLater());
        }

        IEnumerator ShowOrbLater()
        {
            yield return new WaitForSeconds(3f);
            if (startOrb && State == GameState.GameOver) startOrb.Show();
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
