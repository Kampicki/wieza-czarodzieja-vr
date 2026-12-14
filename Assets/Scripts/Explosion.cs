using UnityEngine;

namespace WizardTower
{

    public class Explosion : MonoBehaviour
    {
        public Light flash;
        public float lifetime = 3f;
        float t, baseIntensity;

        void Awake()
        {
            if (flash) baseIntensity = flash.intensity;
            Destroy(gameObject, lifetime);
        }

        public void Setup(float scale)
        {
            transform.localScale = Vector3.one * scale;
            if (flash) flash.range *= scale;
        }

        void Update()
        {
            t += Time.deltaTime;
            if (flash) flash.intensity = baseIntensity * Mathf.Clamp01(1f - t / 0.6f);
        }
    }
}
