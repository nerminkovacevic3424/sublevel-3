using System;
using UnityEngine;

namespace HorrorGame.Pooling
{
    /// <summary>
    /// Put on any pooled prefab (impact particles, bullet holes, blood decals).
    /// On spawn it restarts its particle systems and audio, then returns itself to
    /// the pool after its lifetime.
    /// </summary>
    public class PooledEffect : MonoBehaviour
    {
        [Tooltip("Seconds before returning to the pool.")]
        [SerializeField] private float lifetime = 2f;

        [Tooltip("Max of this effect alive at once. When exceeded the oldest is recycled. 0 = no limit.")]
        [SerializeField] private int maxActive = 30;

        public float Lifetime => lifetime;
        public int MaxActive => maxActive;

        /// <summary>Changes every spawn so the pool can tell stale queue entries apart.</summary>
        public int SpawnId { get; internal set; }

        private ParticleSystem[] particleSystems;
        private AudioSource audioSource;
        private Action<PooledEffect> releaseToPool;
        private float timer;

        private void Awake()
        {
            particleSystems = GetComponentsInChildren<ParticleSystem>(true);
            TryGetComponent(out audioSource);
        }

        internal void Activate(Action<PooledEffect> release)
        {
            releaseToPool = release;
            timer = lifetime;

            foreach (ParticleSystem ps in particleSystems)
            {
                ps.Clear(true);
                ps.Play(true);
            }

            if (audioSource != null && audioSource.clip != null)
            {
                audioSource.pitch = UnityEngine.Random.Range(0.9f, 1.1f);
                audioSource.Play();
            }
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) ReturnToPool();
        }

        public void ReturnToPool()
        {
            Action<PooledEffect> release = releaseToPool;
            releaseToPool = null;
            if (release != null) release(this);
            else gameObject.SetActive(false);
        }
    }
}
