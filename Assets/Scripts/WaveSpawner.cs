using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Prowadzi 30 fal (<see cref="WaveDefs"/>): gobliny wychodza z otwartych jaskin i ida kretymi sciezkami
    /// (<see cref="GoblinPaths"/>). Po bossie z ziemi wynurza sie nowa jaskinia, po kazdej fali jest sklep,
    /// a po 30. fali - zwyciestwo.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        public Goblin goblinPrefab;
        public Goblin brutePrefab;
        public Goblin bomberPrefab;
        public Goblin bossPrefab;
        public Goblin runnerPrefab;
        public Goblin shieldPrefab;
        public Goblin shamanPrefab;
        public Goblin climberPrefab;
        public Goblin archerPrefab;
        public Goblin bossShamanPrefab;
        public Goblin bossTrollPrefab;
        public Goblin bossKingPrefab;
        public Transform towerCenter;
        public float stopRadius = 10.0f;   // gobliny rzucaja kamieniami z dystansu - widac je zza blanek

        Coroutine routine;

        /// <summary>Jaskinie (indeksy GoblinPaths), z ktorych idzie biezaca fala.</summary>
        public readonly List<int> ActivePaths = new List<int>();
        /// <summary>Plan biezacej fali (null przed pierwsza fala).</summary>
        public WavePlan Plan { get; private set; }

        int OpenCount => Caves.I ? Caves.I.OpenCount : 1;

        void Start()
        {
            var gm = GameManager.I;
            if (gm && gm.fxMaterial && !GetComponent<PathMarkers>())
                gameObject.AddComponent<PathMarkers>().Build(this, gm.fxMaterial);
        }

        public string DescribePaths(List<int> list)
        {
            if (list.Count >= 2 && list.Count >= OpenCount) return "ze wszystkich jaskiń";
            var names = new List<string>();
            var sorted = new List<int>(list);
            sorted.Sort();
            foreach (int i in sorted) names.Add(GoblinPaths.Names[i]);
            return string.Join(" i ", names);
        }

        void PickPaths(bool boss)
        {
            ActivePaths.Clear();
            int open = Mathf.Min(OpenCount, GoblinPaths.Count);
            for (int i = 0; i < open; i++) ActivePaths.Add(i);
            // czasem jedna ze starszych jaskin odpoczywa (najnowsza zawsze atakuje)
            if (open >= 3 && !boss && Random.value < 0.35f) ActivePaths.RemoveAt(Random.Range(0, open - 1));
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
            Plan = null;
            if (PathMarkers.I) PathMarkers.I.SetActive(null);
        }

        IEnumerator Run()
        {
            var gm = GameManager.I;
            yield return new WaitForSeconds(3f);
            for (int wave = 1; wave <= WaveDefs.Total && gm.State == GameState.Playing; wave++)
            {
                var plan = WaveDefs.Make(wave);
                Plan = plan;
                PickPaths(plan.hasBoss);
                gm.OnWaveStarted(wave, plan, DescribePaths(ActivePaths));
                yield return new WaitForSeconds(3f);
                if (plan.newKind.HasValue)
                    gm.Msg("Nowy wróg: " + WaveDefs.Name(plan.newKind.Value), WaveDefs.Tip(plan.newKind.Value), 4.5f);

                int bossAt = plan.hasBoss ? plan.queue.Count * 2 / 5 : -1;
                for (int i = 0; i <= plan.queue.Count; i++)
                {
                    if (gm.State != GameState.Playing) yield break;
                    if (i == bossAt)
                    {
                        var boss = Spawn(plan.bossKind, plan.speedMul, plan.hpMul);
                        gm.OnBossSpawned(boss);
                        yield return new WaitForSeconds(plan.interval * 3f);
                    }
                    if (i == plan.queue.Count) break;
                    var kind = plan.queue[i];
                    Spawn(kind, plan.speedMul, plan.hpMul);
                    yield return new WaitForSeconds(plan.interval * Random.Range(0.6f, 1.4f) * (kind == EnemyKind.Brute ? 1.5f : 1f));
                }

                while (gm.State == GameState.Playing && gm.Goblins.Count > 0) yield return null;
                if (gm.State != GameState.Playing) yield break;
                ActivePaths.Clear();
                if (PathMarkers.I) PathMarkers.I.SetActive(null);
                gm.OnWaveCleared(wave);
                yield return new WaitForSeconds(1.8f);
                if (wave >= WaveDefs.Total)
                {
                    gm.Victory();
                    yield break;
                }

                // po bossie: z ziemi wynurza sie nowa jaskinia
                if (plan.hasBoss && Caves.I && Caves.I.CanOpenMore)
                {
                    yield return Caves.I.OpenNext();
                    if (gm.State != GameState.Playing) yield break;
                }

                // sklep - gra czeka, az gracz kliknie "Nastepna fala"
                gm.OpenShop();
                while (gm.State == GameState.Playing && gm.InShop) yield return null;
                if (gm.State != GameState.Playing) yield break;
                yield return new WaitForSeconds(2.2f);
            }
        }

        /// <summary>Samouczek: goblin-manekin stojacy w miejscu na pierwszej sciezce, ok. 'radius' m od wiezy.</summary>
        public Goblin SpawnDummy(float radius, float sideOffset)
        {
            Vector3 c = towerCenter ? towerCenter.position : Vector3.zero;
            float along = GoblinPaths.AlongAtRadius(0, radius);
            Vector3 dir = GoblinPaths.DirAt(0, along);
            Vector3 pos = GoblinPaths.PointAt(0, along) + Vector3.Cross(Vector3.up, dir) * sideOffset;
            pos.y = GameManager.I.GroundHeight(pos);
            var to = c - pos; to.y = 0f;
            var g = Instantiate(goblinPrefab, pos, Quaternion.LookRotation(to.normalized));
            g.Init(c, 1f, 0f, 1f);   // predkosc 0: stoi w miejscu i nie atakuje
            return g;
        }

        public Goblin Spawn(bool brute, float speedMul) => Spawn(brute ? EnemyKind.Brute : EnemyKind.Goblin, speedMul, 1f);

        public Goblin Prefab(EnemyKind kind)
        {
            Goblin p = kind switch
            {
                EnemyKind.Brute => brutePrefab,
                EnemyKind.Bomber => bomberPrefab,
                EnemyKind.Boss => bossPrefab,
                EnemyKind.Runner => runnerPrefab,
                EnemyKind.Shield => shieldPrefab,
                EnemyKind.Shaman => shamanPrefab,
                EnemyKind.Climber => climberPrefab,
                EnemyKind.Archer => archerPrefab,
                EnemyKind.BossShaman => bossShamanPrefab,
                EnemyKind.BossTroll => bossTrollPrefab,
                EnemyKind.BossKing => bossKingPrefab,
                _ => goblinPrefab
            };
            if (p) return p;
            return WaveDefs.IsBoss(kind) ? (bossPrefab ? bossPrefab : brutePrefab) : goblinPrefab;
        }

        float StopFor(EnemyKind kind) => kind switch
        {
            EnemyKind.Bomber => 5.3f,                         // biegnie pod sam mur i wybucha
            EnemyKind.Climber => 5.3f,                        // stawia drabine pod murem
            EnemyKind.Shaman => 19f + Random.Range(0f, 3f),   // leczy z tylu
            EnemyKind.Archer => 25f + Random.Range(0f, 4f),   // strzela z daleka
            EnemyKind.Boss => stopRadius + 4f,
            EnemyKind.BossShaman => 22f,
            EnemyKind.BossTroll => 16f,
            EnemyKind.BossKing => 14f,
            _ => stopRadius + Random.Range(0f, 2.5f)
        };

        /// <summary>Nowy wrog z losowej aktywnej jaskini (boss zawsze z pierwszej, na wprost wiezy).</summary>
        public Goblin Spawn(EnemyKind kind, float speedMul, float hpMul)
        {
            int open = Mathf.Max(1, Mathf.Min(OpenCount, GoblinPaths.Count));
            int pi = ActivePaths.Count > 0 ? ActivePaths[Random.Range(0, ActivePaths.Count)] : Random.Range(0, open);
            if (WaveDefs.IsBoss(kind)) pi = 0;
            // wychodza z glebi jaskini: rozrzut tylko na szerokosc wylotu
            float lateral = WaveDefs.IsBoss(kind) ? 0f : Random.Range(-1.3f, 1.3f);
            return SpawnOnPath(kind, pi, 0f, lateral, speedMul, hpMul);
        }

        /// <summary>Wrog w punkcie sciezki 'path' (along = metry od jaskini), np. posilki przywolane przez bossa.</summary>
        public Goblin SpawnOnPath(EnemyKind kind, int path, float along, float lateral, float speedMul, float hpMul)
        {
            var prefab = Prefab(kind);
            Vector3 c = towerCenter ? towerCenter.position : Vector3.zero;
            Vector3 dir = GoblinPaths.DirAt(path, along);
            Vector3 pos = GoblinPaths.PointAt(path, along) + Vector3.Cross(Vector3.up, dir) * lateral;
            pos.y = GameManager.I.GroundHeight(pos);
            var g = Instantiate(prefab, pos, Quaternion.LookRotation(dir));
            g.Init(c, StopFor(kind), speedMul, WaveDefs.IsBoss(kind) ? 1f + (hpMul - 1f) * 0.6f : hpMul, path, lateral);
            return g;
        }
    }
}
