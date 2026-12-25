using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// Base for anything a weapon launches (the flare). The weapon instantiates the prefab at
    /// the muzzle and calls Launch; the projectile handles its own flight and impact.
    /// </summary>
    public abstract class Projectile : MonoBehaviour
    {
        /// <param name="velocity">Initial velocity (m/s).</param>
        /// <param name="shooter">Root of whoever fired it: never collides with or damages them.</param>
        /// <param name="damage">Direct-hit damage from the weapon's data.</param>
        /// <param name="force">Push on a direct hit.</param>
        public abstract void Launch(Vector3 velocity, GameObject shooter, float damage, float force);
    }
}
