namespace HorrorGame.Combat
{
    /// <summary>
    /// Anything that can be hurt: enemies, the player (Phase 3's Health component),
    /// breakable props. Weapons find it with GetComponentInParent on the collider they hit.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }

        /// <summary>True for flesh (blood effects), false for objects (sparks/dust).</summary>
        bool Bleeds { get; }

        void TakeDamage(DamageInfo info);
    }
}
