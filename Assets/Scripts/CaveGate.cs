using System.Collections;
using UnityEngine;

namespace WizardTower
{
    /// <summary>Jedna jaskinia: zamknieta = schowana gleboko pod ziemia, Emerge() wypycha ja z ziemi.</summary>
    public class CaveGate : MonoBehaviour
    {
        public int index;
        [Tooltip("Model jaskini z pochodniami i sztandarami - wynurza sie z ziemi")]
        public Transform rock;
        [Tooltip("Pochodnie wzdluz sciezki - pojawiaja sie, gdy dojdzie do nich udeptana ziemia")]
        public Transform decor;
        public GameObject dustPrefab;

        const float Depth = 17f;
        Vector3 home;
        bool homeSet;

        void SetHome()
        {
            if (homeSet || !rock) return;
            home = rock.localPosition;
            homeSet = true;
        }

        public void SetOpen(bool open)
        {
            SetHome();
            StopAllCoroutines();
            if (rock)
            {
                rock.localPosition = home + (open ? Vector3.zero : Vector3.down * Depth);
                rock.gameObject.SetActive(open);
            }
            if (decor)
            {
                decor.gameObject.SetActive(open);
                foreach (Transform t in decor) t.localScale = Vector3.one;
            }
            if (IslandTerrain.I) IslandTerrain.I.SetReveal(index, open ? 1f : 0f);
        }

        public IEnumerator Emerge()
        {
            SetHome();
            var gm = GameManager.I;
            Vector3 mouth = GoblinPaths.CaveMouth(index);
            if (gm) mouth.y = gm.GroundHeight(mouth);
            if (gm) gm.Msg("Ziemia drży...", "Coś wyłania się " + GoblinPaths.Names[index] + "!", 3f);
            if (PathMarkers.I) PathMarkers.I.Flash(index);

            GameObject dust = dustPrefab ? Instantiate(dustPrefab, mouth + Vector3.up * 0.5f, Quaternion.identity) : null;
            Sfx.Play(Sfx.Id.BigExplosion, mouth, 1f, 0.35f, 0.6f);
            if (rock)
            {
                rock.gameObject.SetActive(true);
                const float T = 4.2f;
                float nextRumble = 0f;
                for (float t = 0f; t < T; t += Time.deltaTime)
                {
                    float u = t / T;
                    float k = 1f - Mathf.Pow(1f - u, 3f);   // szybko na poczatku, powoli na koniec
                    Vector2 shake = Random.insideUnitCircle * 0.35f * (1f - u);
                    rock.localPosition = home + Vector3.down * Depth * (1f - k) + new Vector3(shake.x, 0f, shake.y);
                    if (t >= nextRumble)
                    {
                        nextRumble = t + 0.7f;
                        Sfx.Play(Sfx.Id.TowerHit, mouth, 0.7f, Random.Range(0.35f, 0.5f), 0.6f);
                        Haptics.Pulse(0.15f + 0.25f * (1f - u), 0.25f);
                    }
                    yield return null;
                }
                rock.localPosition = home;
            }
            Sfx.Play(Sfx.Id.BigExplosion, mouth, 1f, 0.55f, 0.6f);
            Sfx.Play(Sfx.Id.WarCry, mouth, 0.9f, 0.8f, 0.8f);
            Haptics.Pulse(0.6f, 0.2f);
            if (gm && gm.explosionPrefab)
            {
                var ex = Instantiate(gm.explosionPrefab, mouth + Vector3.up * 0.3f, Quaternion.identity);
                ex.Setup(2.5f);
            }
            if (dust) Destroy(dust, 6f);

            // sciezka udeptuje sie od jaskini do wiezy, pochodnie wyskakuja z ziemi, gdy ziemia do nich dojdzie
            int nd = decor ? decor.childCount : 0;
            var alongs = new float[nd];
            if (decor)
            {
                decor.gameObject.SetActive(true);
                for (int i = 0; i < nd; i++)
                {
                    var d = decor.GetChild(i);
                    d.localScale = Vector3.zero;
                    GoblinPaths.DistanceTo(index, d.position, out alongs[i]);
                }
            }
            float len = GoblinPaths.Length(index);
            const float Grow = 3f;
            for (float t = 0f; t <= Grow; t += Time.deltaTime)
            {
                float u = t / Grow;
                if (IslandTerrain.I) IslandTerrain.I.SetReveal(index, u);
                for (int i = 0; i < nd; i++)
                {
                    float reach = Mathf.Clamp01((u * len - alongs[i]) / 4f);
                    float s = reach <= 0f ? 0f : 1f + Mathf.Sin(reach * Mathf.PI) * 0.25f;
                    decor.GetChild(i).localScale = Vector3.one * (reach >= 1f ? 1f : s);
                }
                yield return null;
            }
            if (IslandTerrain.I) IslandTerrain.I.SetReveal(index, 1f);
            if (decor) foreach (Transform d in decor) d.localScale = Vector3.one;
            if (gm) gm.Msg("Nowa jaskinia!", "Od teraz gobliny wychodzą też " + GoblinPaths.Names[index], 3.5f);
            yield return new WaitForSeconds(1.5f);
        }
    }
}
