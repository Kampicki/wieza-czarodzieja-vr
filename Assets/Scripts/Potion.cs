using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace WizardTower
{
    /// <summary>
    /// Zlap miksture (grip) i przyloz do ust. Czerwona leczy wieze, niebieska odnawia mane.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public class Potion : MonoBehaviour
    {
        public enum Kind { Health, Mana }

        public Kind kind;
        public float amount = 35f;
        public float respawnTime = 14f;
        public ParticleSystem sparklePrefab;
        public Vector3 neckLocal = new Vector3(0f, 0.17f, 0f);

        XRGrabInteractable grab;
        Rigidbody rb;
        Renderer[] rends;
        Collider[] cols;
        Vector3 homePos;
        Quaternion homeRot;
        bool hidden;
        float awayTimer, respawnAt;

        void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
            rends = GetComponentsInChildren<Renderer>();
            cols = GetComponentsInChildren<Collider>();
        }

        void Start()
        {
            homePos = transform.position;
            homeRot = transform.rotation;
        }

        void Update()
        {
            if (hidden)
            {
                if (Time.time >= respawnAt) Respawn();
                return;
            }

            var cam = Camera.main;
            if (grab.isSelected && cam)
            {
                Vector3 mouth = cam.transform.position - cam.transform.up * 0.09f + cam.transform.forward * 0.04f;
                if (Vector3.Distance(transform.TransformPoint(neckLocal), mouth) < 0.17f)
                {
                    Drink(mouth);
                    return;
                }
            }

            if (!grab.isSelected)
            {
                bool fell = transform.position.y < homePos.y - 2.5f;
                bool away = (transform.position - homePos).sqrMagnitude > 0.05f;
                awayTimer = away ? awayTimer + Time.deltaTime : 0f;
                if (fell || awayTimer > 6f) ReturnHome();
            }
        }

        void Drink(Vector3 mouth)
        {
            if (GameManager.I) GameManager.I.DrinkPotion(kind, amount);
            Sfx.Play(Sfx.Id.Drink, mouth, 0.9f, 1f, 0.5f);
            Burst(mouth);
            Haptics.Pulse(0.3f, 0.15f);
            if (grab.interactionManager)
                grab.interactionManager.CancelInteractableSelection((UnityEngine.XR.Interaction.Toolkit.Interactables.IXRSelectInteractable)grab);
            SetVisible(false);
            respawnAt = Time.time + respawnTime;
        }

        void ReturnHome()
        {
            awayTimer = 0f;
            Burst(transform.position);
            PlaceHome();
            Burst(homePos);
        }

        void Respawn()
        {
            PlaceHome();
            SetVisible(true);
            Burst(homePos);
        }

        void PlaceHome()
        {
            if (rb)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            transform.SetPositionAndRotation(homePos, homeRot);
            if (rb)
            {
                rb.position = homePos;
                rb.rotation = homeRot;
            }
        }

        void SetVisible(bool v)
        {
            hidden = !v;
            foreach (var r in rends) r.enabled = v;
            foreach (var c in cols) c.enabled = v;
            if (rb) rb.isKinematic = !v;
        }

        void Burst(Vector3 at)
        {
            if (!sparklePrefab) return;
            var ps = Instantiate(sparklePrefab, at, Quaternion.identity);
            var main = ps.main;
            main.startColor = kind == Kind.Health ? new Color(1f, 0.25f, 0.3f) : new Color(0.3f, 0.6f, 1f);
            ps.Play();
            Destroy(ps.gameObject, 2.5f);
        }
    }
}
