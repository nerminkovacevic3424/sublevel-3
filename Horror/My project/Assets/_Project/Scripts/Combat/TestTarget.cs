using UnityEngine;

namespace HorrorGame.Combat
{
    /// <summary>
    /// Shooting dummy for testing weapons before enemies exist (Phase 4).
    /// Takes damage, topples over when killed, then stands back up after a delay.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class TestTarget : MonoBehaviour, IDamageable
    {
        [SerializeField] private float maxHealth = 60f;
        [SerializeField] private bool bleeds = true;
        [SerializeField] private float respawnDelay = 4f;

        public bool IsAlive => health > 0f;
        public bool Bleeds => bleeds;

        private float health;
        private Rigidbody body;
        private Vector3 startPosition;
        private Quaternion startRotation;
        private float respawnTimer;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            startPosition = transform.position;
            startRotation = transform.rotation;
            health = maxHealth;
        }

        public void TakeDamage(DamageInfo info)
        {
            if (!IsAlive) return;

            health -= info.Amount;
            Debug.Log($"{name} took {info.Amount:0.#} damage ({Mathf.Max(health, 0f):0} HP left)");

            if (health <= 0f)
            {
                body.isKinematic = false;
                body.AddForceAtPosition(info.Direction * Mathf.Max(info.Force, 2f), info.Point, ForceMode.Impulse);
                respawnTimer = respawnDelay;
            }
        }

        private void Update()
        {
            if (respawnTimer <= 0f) return;

            respawnTimer -= Time.deltaTime;
            if (respawnTimer <= 0f)
            {
                body.isKinematic = true;
                transform.SetPositionAndRotation(startPosition, startRotation);
                health = maxHealth;
            }
        }
    }
}
