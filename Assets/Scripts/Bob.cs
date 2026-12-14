using UnityEngine;

namespace WizardTower
{

    public class Bob : MonoBehaviour
    {
        public float height = 0.05f;
        public float speed = 1.5f;
        public float spin = 40f;
        Vector3 basePos;

        void Start() => basePos = transform.localPosition;

        void Update()
        {
            transform.localPosition = basePos + Vector3.up * Mathf.Sin(Time.time * speed) * height;
            transform.Rotate(0f, spin * Time.deltaTime, 0f, Space.Self);
        }
    }
}
