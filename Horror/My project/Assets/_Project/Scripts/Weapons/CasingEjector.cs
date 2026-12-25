using HorrorGame.Pooling;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>When a gun gets rid of its empty shells.</summary>
    public enum CasingMoment { OnShot, OnPump, OnReload }

    /// <summary>
    /// Throws empty shells out of a gun: at once (pistol, SMG), when the pump comes back (shotgun)
    /// or all of them when it is opened to reload (revolver, flare gun). RangedWeapon tells it what happens.
    /// </summary>
    public class CasingEjector : MonoBehaviour
    {
        [SerializeField] private PooledEffect casing;
        [Tooltip("Where shells come out. They lie along its z axis.")]
        [SerializeField] private Transform port;
        [SerializeField] private CasingMoment moment;
        [Tooltip("Seconds after the shot (pump), or part of the reload time (reload).")]
        [SerializeField] private float delay = 0.25f;
        [Tooltip("Throwing speed relative to the gun: right, up, forward.")]
        [SerializeField] private Vector3 throwSpeed = new Vector3(1.7f, 1.5f, -0.3f);

        private CharacterController player;
        private int spent;      // fired and still in the gun
        private float timer = -1f; // counts down to the ejection, below zero = nothing planned

        private void Awake() => player = GetComponentInParent<CharacterController>();
        private void OnDisable() => timer = -1f;

        public void OnFired()
        {
            spent = moment == CasingMoment.OnReload ? spent + 1 : 1;
            if (moment == CasingMoment.OnShot) Eject();
            else if (moment == CasingMoment.OnPump) timer = delay;
        }

        public void OnReloadStarted(float reloadTime)
        {
            if (moment == CasingMoment.OnReload && spent > 0) timer = delay * reloadTime;
        }

        public void OnReloadCancelled()
        {
            if (moment == CasingMoment.OnReload) timer = -1f;
        }

        // After WeaponRig has posed the gun for this frame, the port is where it is drawn.
        private void LateUpdate()
        {
            if (timer < 0f) return;
            timer -= Time.deltaTime;
            if (timer < 0f) Eject();
        }

        private void Eject()
        {
            Vector3 carried = player != null ? player.velocity : Vector3.zero;
            for (int i = 0; i < spent; i++)
            {
                PooledEffect effect = EffectPool.Instance.Spawn(casing, port.position + port.right * (0.006f * (i % 3)), port.rotation);
                if (effect == null || !effect.TryGetComponent(out Casing shell)) break;
                Vector3 local = Vector3.Scale(throwSpeed, new Vector3(Random.Range(0.75f, 1.25f), Random.Range(0.75f, 1.25f), Random.Range(0.4f, 1.6f)));
                if (spent > 1) local += Random.insideUnitSphere * 0.35f;
                shell.Launch(port.TransformDirection(local) + carried, Random.insideUnitSphere * 1400f);
            }
            spent = 0;
        }
    }
}
