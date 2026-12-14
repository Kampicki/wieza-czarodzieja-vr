using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WizardTower
{
    /// <summary>
    /// Rozsiewa trawe, kwiaty i krzaki po wyspie przy starcie (deterministycznie, z ziarna)
    /// i laczy kopie w kilkadziesiat duzych meshy. Dzieki temu repo nie trzyma 100+ MB siatek.
    /// Dziala tez w edytorze (ExecuteAlways) - nic nie jest zapisywane do sceny.
    /// </summary>
    [ExecuteAlways]
    public class Vegetation : MonoBehaviour
    {
        [System.Serializable]
        public class Layer
        {
            public GameObject model;
            public int count = 1000;
            public float rMin = 5f, rMax = 70f;
            public float pathHalfWidth = 2f;
            public float scaleMin = 1f, scaleMax = 1.5f;
            public bool castShadows;
        }

        public Collider ground;
        public Layer[] layers;
        public float[] pathAngles = { -50f, 0f, 50f };
        public Vector3[] avoid;
        public float avoidRadius = 8.5f;
        public int seed = 777;
        public int sectors = 8;

        Transform generated;

        void OnEnable() => Build();

        void OnDisable() => Clear();

        void Clear()
        {
            if (!generated) return;
            foreach (var mf in generated.GetComponentsInChildren<MeshFilter>())
                if (mf.sharedMesh) DestroyImmediate(mf.sharedMesh);
            DestroyImmediate(generated.gameObject);
            generated = null;
        }

        public void Build()
        {
            Clear();
            if (!ground || layers == null) return;
            var go = new GameObject("_Generated") { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
            generated = go.transform;
            generated.SetParent(transform, false);
            var rnd = new System.Random(seed);
            int total = 0;
            foreach (var layer in layers) total += BuildLayer(layer, rnd);
            if (Application.isPlaying) Debug.Log("[WizardTower] Roslinnosc: " + total);
        }

        int BuildLayer(Layer layer, System.Random rnd)
        {
            if (!layer.model) return 0;
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var mf = layer.model.GetComponentInChildren<MeshFilter>();
            var mr = mf ? mf.GetComponent<MeshRenderer>() : null;
            if (!mf || !mr || !mf.sharedMesh) return 0;
            var mesh = mf.sharedMesh;
            var mats = mr.sharedMaterials;
            var local = layer.model.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            int subs = mesh.subMeshCount;
            var lists = new List<CombineInstance>[sectors * subs];
            for (int i = 0; i < lists.Length; i++) lists[i] = new List<CombineInstance>();

            int placed = 0;
            for (int tries = 0; tries < layer.count * 4 && placed < layer.count; tries++)
            {
                float a = R(-180f, 180f);
                float r = Mathf.Sqrt(R(layer.rMin * layer.rMin, layer.rMax * layer.rMax));
                if (NearPath(a, r, layer.pathHalfWidth)) continue;
                var p = Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                if (NearAvoid(p)) continue;
                if (!ground.Raycast(new Ray(new Vector3(p.x, 80f, p.z), Vector3.down), out var hit, 200f)) continue;
                if (hit.point.y < -0.25f || hit.normal.y < 0.8f) continue;
                p.y = hit.point.y;
                var rot = Quaternion.FromToRotation(Vector3.up, Vector3.Slerp(Vector3.up, hit.normal, 0.6f)) * Quaternion.Euler(0f, R(0f, 360f), 0f);
                float sc = R(layer.scaleMin, layer.scaleMax);
                var m = Matrix4x4.TRS(p + Vector3.down * 0.02f, rot, new Vector3(sc, sc * R(0.85f, 1.2f), sc)) * local;
                int sector = Mathf.Clamp(Mathf.FloorToInt((a + 180f) / 360f * sectors), 0, sectors - 1);
                for (int j = 0; j < subs; j++)
                    lists[sector * subs + j].Add(new CombineInstance { mesh = mesh, subMeshIndex = j, transform = m });
                placed++;
            }

            for (int i = 0; i < sectors; i++)
            for (int j = 0; j < subs; j++)
            {
                var list = lists[i * subs + j];
                if (list.Count == 0) continue;
                var combined = new Mesh { name = layer.model.name + "_" + i + "_" + j, indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
                combined.CombineMeshes(list.ToArray(), true, true);
                combined.RecalculateBounds();
                var part = new GameObject(combined.name) { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
                part.transform.SetParent(generated, false);
                part.AddComponent<MeshFilter>().sharedMesh = combined;
                var pr = part.AddComponent<MeshRenderer>();
                pr.sharedMaterial = mats[Mathf.Min(j, mats.Length - 1)];
                pr.shadowCastingMode = layer.castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
            return placed;
        }

        bool NearPath(float angle, float r, float halfWidth)
        {
            if (r > 60f) return false;
            foreach (var p in pathAngles)
                if (Mathf.Abs(Mathf.DeltaAngle(angle, p)) * Mathf.Deg2Rad * r < halfWidth) return true;
            return false;
        }

        bool NearAvoid(Vector3 p)
        {
            if (avoid == null) return false;
            foreach (var c in avoid)
                if (new Vector2(p.x - c.x, p.z - c.z).magnitude < avoidRadius) return true;
            return false;
        }
    }
}
