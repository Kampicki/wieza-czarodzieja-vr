using UnityEngine;

namespace WizardTower
{

    public class Flicker : MonoBehaviour
    {
        public float amount = 0.25f;
        public float speed = 9f;
        Light l;
        float baseI, seed;

        void Awake()
        {
            l = GetComponent<Light>();
            baseI = l ? l.intensity : 1f;
            seed = Random.value * 100f;
        }

        void Update()
        {
            if (!l) return;
            float n = Mathf.PerlinNoise(seed, Time.time * speed);
            l.intensity = baseI * (1f - amount + 2f * amount * n);
        }
    }
}
