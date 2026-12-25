using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Pool;

namespace HorrorGame.Pooling
{
    /// <summary>
    /// One pool per effect prefab, created on demand. Nothing is Instantiated or
    /// Destroyed during combat once the pools are warm. Each prefab's MaxActive caps
    /// how many can exist at once (e.g. 40 bullet holes); the oldest is recycled.
    /// Access with EffectPool.Instance; it creates itself if missing.
    /// </summary>
    [NoAutoStaticsCleanup] // statics are reset by hand (RuntimeInitializeOnLoadMethod)
    public class EffectPool : MonoBehaviour
    {
        private static EffectPool instance;

        public static EffectPool Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[EffectPool]");
                    instance = go.AddComponent<EffectPool>();
                }
                return instance;
            }
        }

        private class Pool
        {
            public ObjectPool<PooledEffect> Objects;
            public System.Action<PooledEffect> Release; // cached so spawning allocates nothing
            public readonly Queue<(PooledEffect effect, int id)> SpawnOrder = new Queue<(PooledEffect, int)>();
            public int MaxActive;
        }

        private readonly Dictionary<PooledEffect, Pool> pools = new Dictionary<PooledEffect, Pool>();
        private int nextSpawnId;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        /// <summary>Spawns (or reuses) an effect. Returns null if the prefab is null.</summary>
        public PooledEffect Spawn(PooledEffect prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null) return null;

            Pool pool = GetPool(prefab);
            TrimStaleEntries(pool);

            // At the cap: recycle the oldest live instance first.
            if (pool.MaxActive > 0 && pool.Objects.CountActive >= pool.MaxActive && pool.SpawnOrder.Count > 0)
            {
                var (oldest, _) = pool.SpawnOrder.Dequeue();
                oldest.ReturnToPool();
            }

            PooledEffect effect = pool.Objects.Get();
            effect.transform.SetPositionAndRotation(position, rotation);
            effect.SpawnId = ++nextSpawnId;
            pool.SpawnOrder.Enqueue((effect, effect.SpawnId));
            effect.Activate(pool.Release);
            return effect;
        }

        private Pool GetPool(PooledEffect prefab)
        {
            if (pools.TryGetValue(prefab, out Pool pool)) return pool;

            pool = new Pool { MaxActive = prefab.MaxActive };
            pool.Objects = new ObjectPool<PooledEffect>(
                createFunc: () =>
                {
                    PooledEffect e = Instantiate(prefab, transform);
                    e.gameObject.SetActive(false);
                    return e;
                },
                actionOnGet: e => e.gameObject.SetActive(true),
                actionOnRelease: e => e.gameObject.SetActive(false),
                actionOnDestroy: e => { if (e != null) Destroy(e.gameObject); },
                collectionCheck: false,
                defaultCapacity: 8,
                maxSize: Mathf.Max(prefab.MaxActive, 32));
            Pool created = pool;
            pool.Release = e => created.Objects.Release(e);

            pools.Add(prefab, pool);
            return pool;
        }

        /// <summary>Drops queue entries for effects that already returned to the pool.</summary>
        private static void TrimStaleEntries(Pool pool)
        {
            while (pool.SpawnOrder.Count > 0)
            {
                var (effect, id) = pool.SpawnOrder.Peek();
                if (effect != null && effect.gameObject.activeSelf && effect.SpawnId == id) break;
                pool.SpawnOrder.Dequeue();
            }
        }
    }
}
