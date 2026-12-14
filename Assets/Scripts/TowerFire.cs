using System.Collections.Generic;
using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Stan wiezy widac na niej samej zamiast paska HP:
    /// ponizej 60% zaczyna sie palic, ponizej 30% plonie w kilku miejscach.
    /// Ogien gasnie, gdy wieza zostanie naprawiona (ulepszenia) albo zaczyna sie nowa gra.
    /// </summary>
    public class TowerFire : MonoBehaviour
    {
        // punkty na scianie wiezy: (kat od przodu w stopniach, wysokosc)
        static readonly Vector2[] Spots =
        {
            new Vector2(28f, 6.2f), new Vector2(-35f, 4.6f),
            new Vector2(-8f, 7.4f), new Vector2(55f, 3.4f), new Vector2(-62f, 6.8f),
        };

        readonly List<GameObject> fires = new List<GameObject>();
        readonly List<Vector3> points = new List<Vector3>();

        void Update()
        {
            var gm = GameManager.I;
            if (!gm || !(gm.towerFirePrefab || gm.burnFxPrefab)) return;
            int want = 0;
            if (gm.State == GameState.Playing || gm.State == GameState.GameOver)
            {
                float f = gm.TowerHp / gm.MaxHp;
                want = f <= 0f ? Spots.Length : f < 0.3f ? 5 : f < 0.6f ? 2 : 0;
            }
            while (fires.Count < want) Light(fires.Count);
            while (fires.Count > want)
            {
                var last = fires[fires.Count - 1];
                fires.RemoveAt(fires.Count - 1);
                if (last) Destroy(last);
            }
        }

        void Light(int i)
        {
            if (points.Count == 0) FindPoints();
            var gm = GameManager.I;
            var p = points[i % points.Count];
            var go = Instantiate(gm.towerFirePrefab ? gm.towerFirePrefab : gm.burnFxPrefab, p, Quaternion.identity, transform);
            if (!gm.towerFirePrefab) go.transform.localScale = Vector3.one * 2.4f;
            fires.Add(go);
            Sfx.Play(Sfx.Id.TowerHit, p, 0.5f, 0.7f);
        }

        void FindPoints()
        {
            foreach (var s in Spots)
            {
                Vector3 dir = Quaternion.Euler(0f, s.x, 0f) * Vector3.forward;
                Vector3 from = dir * 12f + Vector3.up * s.y;
                // trafienie w zewnetrzna sciane wiezy (pomijamy strzaly, gobliny i inne drobiazgi)
                Vector3 p = dir * 3.5f + Vector3.up * s.y;
                float best = float.MaxValue;
                foreach (var h in Physics.RaycastAll(from, -dir, 12f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (h.collider.GetComponentInParent<Goblin>() || h.collider.GetComponentInParent<Arrow>()) continue;
                    if (new Vector2(h.point.x, h.point.z).magnitude > 5f) continue;
                    if (h.distance < best) { best = h.distance; p = h.point; }
                }
                points.Add(p + dir * 0.1f);
            }
        }
    }
}
