using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.Combat
{
    /// <summary>
    /// A trigger that hurts whatever stands in it: steam leaks, live wires, fire.
    /// Deals damage on entry and then every tick while inside. Needs a trigger collider.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class DamageZone : MonoBehaviour
    {
        [SerializeField] private float damagePerTick = 8f;
        [SerializeField] private float tickInterval = 0.5f;
        [Tooltip("Push applied with each tick (for feedback direction).")]
        [SerializeField] private float force = 0f;
        [SerializeField] private AudioSource tickSound;
        [Tooltip("Off: monsters can cross it. They walk where they are told and would only kill themselves.")]
        [SerializeField] private bool hurtsMonsters = true;

        private readonly List<IDamageable> inside = new List<IDamageable>();
        private readonly List<Component> insideComponents = new List<Component>();
        private float nextTick;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target == null || inside.Contains(target)) return;
            if (!hurtsMonsters && other.GetComponentInParent<AI.EnemyBrain>() != null) return;
            inside.Add(target);
            insideComponents.Add(target as Component);
            Hit(target, target as Component);
        }

        private void OnTriggerExit(Collider other)
        {
            IDamageable target = other.GetComponentInParent<IDamageable>();
            int index = target != null ? inside.IndexOf(target) : -1;
            if (index < 0) return;
            inside.RemoveAt(index);
            insideComponents.RemoveAt(index);
        }

        private void Update()
        {
            if (inside.Count == 0 || Time.time < nextTick) return;
            nextTick = Time.time + tickInterval;

            for (int i = inside.Count - 1; i >= 0; i--)
            {
                // Destroyed or dead targets drop out.
                if (insideComponents[i] == null || !inside[i].IsAlive)
                {
                    inside.RemoveAt(i);
                    insideComponents.RemoveAt(i);
                    continue;
                }
                Hit(inside[i], insideComponents[i]);
            }
        }

        private void Hit(IDamageable target, Component targetComponent)
        {
            if (!target.IsAlive) return;
            Vector3 point = targetComponent != null ? targetComponent.transform.position : transform.position;
            Vector3 direction = (point - transform.position).normalized;
            target.TakeDamage(new DamageInfo(damagePerTick, point, -direction, direction, force, gameObject));
            if (tickSound != null) tickSound.Play();
            nextTick = Time.time + tickInterval;
        }
    }
}
