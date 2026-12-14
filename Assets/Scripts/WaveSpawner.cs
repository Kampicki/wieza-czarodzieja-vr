using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    public class WaveSpawner : MonoBehaviour
    {
        public Goblin goblinPrefab;
        public Goblin brutePrefab;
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

                int count = 3 + wave * 2;
                int brutes = wave >= 3 ? (wave - 1) / 2 : 0;
                float interval = Mathf.Max(0.45f, 2.3f - wave * 0.17f);
                float speedMul = 1f + (wave - 1) * 0.06f;

                var queue = new List<bool>();
                for (int i = 0; i < count; i++) queue.Add(false);
                for (int i = 0; i < brutes; i++) queue.Insert(Random.Range(queue.Count / 2, queue.Count + 1), true);

                foreach (bool brute in queue)
                {
                    if (gm.State != GameState.Playing) yield break;
                    Spawn(brute, speedMul);
                    yield return new WaitForSeconds(interval * Random.Range(0.6f, 1.4f));
                }

                while (gm.State == GameState.Playing && gm.Goblins.Count > 0) yield return null;
                if (gm.State != GameState.Playing) yield break;
                gm.OnWaveCleared(wave);
                yield return new WaitForSeconds(4f);
            }
        }

        public Goblin Spawn(bool brute, float speedMul)
        {
            Vector3 c = towerCenter ? towerCenter.position : Vector3.zero;
            float a = pathAngles[Random.Range(0, pathAngles.Length)] + Random.Range(-3f, 3f);
            Vector3 dir = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
            Vector3 pos = c + dir * spawnRadius + Vector3.Cross(Vector3.up, dir) * Random.Range(-1.6f, 1.6f);
            pos.y = GameManager.I.GroundHeight(pos);
            var g = Instantiate(brute ? brutePrefab : goblinPrefab, pos, Quaternion.LookRotation(-dir));
            g.Init(c, stopRadius + Random.Range(0f, 2.5f), speedMul);
            return g;
        }
    }
}
