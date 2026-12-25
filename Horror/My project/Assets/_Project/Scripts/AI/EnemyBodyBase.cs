using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// What the AI asks of an enemy's body. Two implementations: EnemyBody (procedural, for
    /// placeholder primitives) and EnemyAnimatorBody (an Animator on a rigged model).
    /// Disabled on death, when the ragdoll takes over.
    /// </summary>
    public abstract class EnemyBodyBase : MonoBehaviour
    {
        /// <summary>The fastest it can walk calmly without its legs looking rushed (m/s).</summary>
        public virtual float CalmSpeed => float.MaxValue;

        /// <summary>Hunting / investigating (true) or calm (false).</summary>
        public abstract void SetAlert(bool on);

        /// <summary>Starts an attack whose damage lands after the windup (seconds).</summary>
        public abstract void PlayAttack(float windup);

        /// <summary>A hit hard enough to stagger it for the duration.</summary>
        public abstract void PlayStagger(Vector3 hitDirection, float duration);

        /// <summary>A small jolt for hits that don't stagger.</summary>
        public abstract void Flinch(Vector3 hitDirection);
    }
}
