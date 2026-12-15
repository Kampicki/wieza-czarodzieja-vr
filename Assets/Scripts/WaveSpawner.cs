using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    public enum EnemyKind { Goblin, Brute, Bomber, Boss }

    public class WaveSpawner : MonoBehaviour
    {
        public Goblin goblinPrefab;
        public Goblin brutePrefab;
        public Goblin bomberPrefab;
        public Goblin bossPrefab;
        public Transform towerCenter;
        public float spawnRadius = 53f;    // 3 m w glebi jaskini (wylot na 50 m)
        public float stopRadius = 10.0f;   // gobliny rzucaja kamieniami z dystansu - widac je zza blanek
        public float[] pathAngles = { -50f, 0f, 50f };

        Coroutine routine;

        /// <summary>Sciezki, z ktorych idzie biezaca fala (indeksy pathAngles).</summary>
        public readonly List<int> ActivePaths = new List<int>();

        void Start()
        {
            var gm = GameManager.I;
            if (gm && gm.fxMaterial && !GetComponent<PathMarkers>())
                gameObject.AddComponent<PathMarkers>().Build(this, gm.fxMaterial);
        }

        /// <summary>Nazwa sciezki z punktu widzenia gracza stojacego na wiezy.</summary>
        public string PathName(int i)
        {
            float a = pathAngles[i];
            return a < -15f ? "lewej" : a > 15f ? "prawej" : "przodu";
        }

        public string DescribePaths(List<int> list)
        {
            if (list.Count >= pathAngles.Length) return "ze wszystkich stron";
            var names = new List<string>();
            var sorted = new List<int>(list);
            sorted.Sort((x, y) => pathAngles[x].CompareTo(pathAngles[y]));
            foreach (int i in sorted) names.Add(PathName(i));
            return "z " + string.Join(" i z ", names);
        }

        void PickPaths(int wave, bool boss)
        {
            ActivePaths.Clear();
            int n = pathAngles.Length;
            int mid = n / 2;
            int want = wave <= 1 ? 1 : wave <= 3 ? 2 : wave >= 6 ? n : Random.Range(2, n + 1);
            if (wave == 1) ActivePaths.Add(mid);
            else
            {
                var pool = new List<int>();
                for (int i = 0; i < n; i++) pool.Add(i);
                if (boss) { ActivePaths.Add(mid); pool.Remove(mid); }
                while (ActivePaths.Count < want && pool.Count > 0)
                {
                    int k = Random.Range(0, pool.Count);
                    ActivePaths.Add(pool[k]);
                    pool.RemoveAt(k);
                }
            }
            if (PathMarkers.I) PathMarkers.I.SetActive(ActivePaths);
        }

        public void Begin()
        {
            Stop();
            routine = StartCoroutine(Run());
        }

        public void Stop()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            ActivePaths.Clear();
            if (PathMarkers.I) PathMarkers.I.SetActive(null);
        }

        IEnumerator Run()
        {
            var gm = GameManager.I;
            yield return new WaitForSeconds(3f);
            int wave = 0;
            while (gm.State == GameState.Playing)
            {
                wave++;
                bool bossWave = wave % 5 == 0 && bossPrefab;
                PickPaths(wave, bossWave);
                gm.OnWaveStarted(wave);
                yield return new WaitForSeconds(3f);

                int count = Mathf.Min(28, 3 + wave * 2);
                int brutes = wave >= 3 ? (wave - 1) / 2 : 0;
                int bombers = wave >= 2 ? Mathf.Min(6, 1 + (wave - 2) / 2) : 0;
                bool boss = bossWave;
                float interval = Mathf.Max(0.4f, 2.3f - wave * 0.15f);
                float speedMul = 1f + Mathf.Min(0.6f, (wave - 1) * 0.05f);
                float hpMul = 1f + (wave - 1) * 0.13f;

                var queue = new List<EnemyKind>();
                for (int i = 0; i < count; i++) queue.Add(EnemyKind.Goblin);
                for (int i = 0; i < brutes; i++) queue.Insert(Random.Range(queue.Count / 2, queue.Count + 1), EnemyKind.Brute);
                for (int i = 0; i < bombers; i++) queue.Insert(Random.Range(2, queue.Count + 1), EnemyKind.Bomber);
                if (boss) queue.Insert(queue.Count / 2, EnemyKind.Boss);

                foreach (var kind in queue)
                {
                    if (gm.State != GameState.Playing) yield break;
                    var g = Spawn(kind, speedMul, hpMul);
                    if (kind == EnemyKind.Boss) gm.OnBossSpawned(g);
                    yield return new WaitForSeconds(interval * Random.Range(0.6f, 1.4f) * (kind == EnemyKind.Boss ? 2.5f : 1f));
                }

                while (gm.State == GameState.Playing && gm.Goblins.Count > 0) yield return null;
                if (gm.State != GameState.Playing) yield break;
                ActivePaths.Clear();
                if (PathMarkers.I) PathMarkers.I.SetActive(null);
                gm.OnWaveCleared(wave);
                yield return new WaitForSeconds(1.8f);

                // wybor ulepszenia - gra czeka, az gracz wybierze
                gm.OfferUpgrades();
                while (gm.State == GameState.Playing && gm.ChoosingUpgrade) yield return null;
                if (gm.State != GameState.Playing) yield break;
                yield return new WaitForSeconds(2.2f);
            }
        }

        /// <summary>Samouczek: goblin-manekin stojacy w miejscu na srodkowej sciezce.</summary>
        public Goblin SpawnDummy(float radius, float sideOffset)
        {
            Vector3 c = towerCenter ? towerCenter.position : Vector3.zero;
            Vector3 dir = Quaternion.Euler(0f, pathAngles[pathAngles.Length / 2], 0f) * Vector3.forward;
            Vector3 pos = c + dir * radius + Vector3.Cross(Vector3.up, dir) * sideOffset;
            pos.y = GameManager.I.GroundHeight(pos);
            var g = Instantiate(goblinPrefab, pos, Quaternion.LookRotation(-dir));
            g.Init(c, 1f, 0f, 1f);   // predkosc 0: stoi w miejscu i nie atakuje
            return g;
        }

        public Goblin Spawn(bool brute, float speedMul) => Spawn(brute ? EnemyKind.Brute : EnemyKind.Goblin, speedMul, 1f);

        public Goblin Spawn(EnemyKind kind, float speedMul, float hpMul)
        {
            Goblin prefab = kind switch
            {
                EnemyKind.Brute => brutePrefab,
                EnemyKind.Bomber => bomberPrefab ? bomberPrefab : goblinPrefab,
                EnemyKind.Boss => bossPrefab ? bossPrefab : brutePrefab,
                _ => goblinPrefab
            };
            Vector3 c = towerCenter ? towerCenter.position : Vector3.zero;
            int pi = ActivePaths.Count > 0 ? ActivePaths[Random.Range(0, ActivePaths.Count)] : Random.Range(0, pathAngles.Length);
            float a = pathAngles[pi];
            if (kind == EnemyKind.Boss) a = pathAngles[pathAngles.Length / 2];
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            // wychodza z jaskini: rozrzut tylko na szerokosc wylotu
            Vector3 pos = c + dir * spawnRadius + Vector3.Cross(Vector3.up, dir) * Random.Range(-1.5f, 1.5f);
            pos.y = GameManager.I.GroundHeight(pos);
            var g = Instantiate(prefab, pos, Quaternion.LookRotation(-dir));
            float stop = kind switch
            {
                EnemyKind.Bomber => 5.3f,                         // biegnie pod sam mur i wybucha
                EnemyKind.Boss => stopRadius + 4f,
                _ => stopRadius + Random.Range(0f, 2.5f)
            };
            g.Init(c, stop, speedMul, kind == EnemyKind.Boss ? 1f + (hpMul - 1f) * 0.6f : hpMul);
            return g;
        }
    }
}
