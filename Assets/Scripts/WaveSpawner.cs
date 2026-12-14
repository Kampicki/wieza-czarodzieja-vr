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
        public float spawnRadius = 47f;
        public float stopRadius = 10.0f;   // gobliny rzucaja kamieniami z dystansu - widac je zza blanek
        public float[] pathAngles = { -50f, 0f, 50f };

        Coroutine routine;

        public void Begin()
        {
            Stop();
            routine = StartCoroutine(Run());
        }

        public void Stop()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
        }

        IEnumerator Run()
        {
            var gm = GameManager.I;
            yield return new WaitForSeconds(3f);
            int wave = 0;
            while (gm.State == GameState.Playing)
            {
                wave++;
                gm.OnWaveStarted(wave);
                yield return new WaitForSeconds(2f);

                int count = Mathf.Min(28, 3 + wave * 2);
                int brutes = wave >= 3 ? (wave - 1) / 2 : 0;
                int bombers = wave >= 2 ? Mathf.Min(6, 1 + (wave - 2) / 2) : 0;
                bool boss = wave % 5 == 0 && bossPrefab;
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
                gm.OnWaveCleared(wave);
                yield return new WaitForSeconds(1.8f);

                // wybor ulepszenia - gra czeka, az gracz wybierze
                gm.OfferUpgrades();
                while (gm.State == GameState.Playing && gm.ChoosingUpgrade) yield return null;
                if (gm.State != GameState.Playing) yield break;
                yield return new WaitForSeconds(2.2f);
            }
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
            float a = pathAngles[Random.Range(0, pathAngles.Length)] + Random.Range(-3f, 3f);
            if (kind == EnemyKind.Boss) a = pathAngles[pathAngles.Length / 2];
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            Vector3 pos = c + dir * spawnRadius + Vector3.Cross(Vector3.up, dir) * Random.Range(-1.6f, 1.6f);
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
