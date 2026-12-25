using System.Collections;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// Pipe and fire axe. Uses no ammo. A swing is wound up, lands after meleeHitDelay with a short
    /// sphere cast from the camera, and either stops against what it hit or swings through.
    /// The poses live in MeleeMotion.
    /// </summary>
    public class MeleeWeapon : Weapon
    {
        [Header("Holding")]
        [SerializeField] private MeleeStyle style;
        [Tooltip("Where the main hand holds the weapon, in the model's own space. Set by the builder.")]
        [SerializeField] private Vector3 grip;

        private WaitForSeconds hitDelay;
        private float clock = float.MaxValue;
        private int swing;
        private bool stopped;

        protected override void SetUp()
        {
            base.SetUp();
            hitDelay = new WaitForSeconds(data.meleeHitDelay);
        }

        public override void OnEquip()
        {
            base.OnEquip();
            clock = float.MaxValue;
        }

        public override void TryFire(bool pressedThisFrame)
        {
            if (!data.automatic && !pressedThisFrame) return;
            if (Time.time < nextFireTime) return;

            // Swings follow each other in turn; after a pause it starts with the first again.
            swing = Time.time < nextFireTime + 0.6f ? swing + 1 : 0;
            nextFireTime = Time.time + data.TimeBetweenShots;
            StartCoroutine(Swing());
        }

        private IEnumerator Swing()
        {
            clock = 0f;
            stopped = false;
            yield return hitDelay;

            if (data.fireClips != null && data.fireClips.Length > 0)
                owner.PlayClip(data.fireClips[Random.Range(0, data.fireClips.Length)]);
            owner.OnWeaponFired(this);

            Transform aim = owner.AimTransform;
            if (Physics.SphereCast(aim.position, data.meleeRadius, aim.forward, out RaycastHit hit,
                    data.range, owner.HitMask, QueryTriggerInteraction.Ignore))
            {
                bool flesh = owner.ProcessHit(hit, aim.forward, data.damage, data.impactForce, leaveDecal: false);
                owner.PlayClip(flesh ? data.meleeHitFleshClip : data.MeleeClip(owner.SurfaceOf(hit.collider)));
                stopped = !flesh; // it bites into flesh and carries on, but a wall stops it
            }
        }

        protected override void LateUpdate()
        {
            if (clock < 10f) clock += Time.deltaTime;
            base.LateUpdate();
        }

        protected override void BasePose(out Vector3 position, out Quaternion rotation)
        {
            float total = data.TimeBetweenShots * 0.95f;
            if (clock >= total) base.BasePose(out position, out rotation);
            else MeleeMotion.Evaluate(style, swing, clock, data.meleeHitDelay, total, stopped, grip, out position, out rotation);
        }
    }
}
