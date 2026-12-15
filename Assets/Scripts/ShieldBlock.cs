using UnityEngine;

namespace WizardTower
{
    /// <summary>
    /// Tarcza tarczownika: zatrzymuje strzaly (wbijaja sie w nia, goblin nic nie czuje).
    /// Po kilku trafieniach peka i spada - albo trzeba trafic w glowe nad tarcza.
    /// </summary>
    public class ShieldBlock : MonoBehaviour
    {
        public int hits = 3;
        public bool Broken { get; private set; }

        public void Hit(Vector3 p, Vector3 dir)
        {
            if (Broken) return;
            hits--;
            Sfx.Play(Sfx.Id.ArrowHit, p, 1f, 0.7f);
            if (hits > 0) return;
            Broken = true;
            transform.SetParent(null, true);
            var rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 2f;
            rb.linearVelocity = dir * 2f + Vector3.up * 3f;
            rb.angularVelocity = Random.insideUnitSphere * 6f;
            Sfx.Play(Sfx.Id.KillThump, p, 1f, 0.8f);
            Destroy(gameObject, 3f);
        }
    }
}
