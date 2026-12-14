using UnityEngine;

namespace WizardTower
{
    /// <summary>Kamien rzucony przez goblina: leci lukiem w mur wiezy i zadaje obrazenia przy trafieniu.</summary>
    public class ThrownRock : MonoBehaviour
    {
        Vector3 from, to;
        float t, duration, arc, damage;
        Vector3 spinAxis;
        GameObject poof;

        public static void Throw(Mesh mesh, Material mat, Vector3 from, Vector3 to, float size, float damage, GameObject poofPrefab)
        {
            var go = new GameObject("Rock");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            go.transform.position = from;
            go.transform.localScale = Vector3.one * size;
            var r = go.AddComponent<ThrownRock>();
            r.from = from;
            r.to = to;
            float dist = Vector3.Distance(from, to);
            r.duration = Mathf.Clamp(dist / 11f, 0.5f, 1.6f);
            r.arc = 1.5f + dist * 0.18f;
            r.damage = damage;
            r.spinAxis = Random.onUnitSphere;
            r.poof = poofPrefab;
        }

        void Update()
        {
            t += Time.deltaTime / duration;
            float u = Mathf.Clamp01(t);
            transform.position = Vector3.Lerp(from, to, u) + Vector3.up * arc * 4f * u * (1f - u);
            transform.Rotate(spinAxis, 540f * Time.deltaTime, Space.World);
            if (u >= 1f)
            {
                if (GameManager.I) GameManager.I.DamageTower(damage, to);
                if (poof)
                {
                    var p = Instantiate(poof, to, Quaternion.identity);
                    p.transform.localScale = Vector3.one * 0.6f;
                    Destroy(p, 2f);
                }
                Destroy(gameObject);
            }
        }
    }
}
