using HorrorGame.Combat;
using HorrorGame.Fear;
using HorrorGame.Lighting;
using HorrorGame.Player;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// What enemies need to know about the player, in one place: where they are, where they
    /// look, whether they are alive, crouching, lit, or using the flashlight.
    /// Put it on the Player root. Enemies find it through PlayerTarget.Current (no searching).
    /// </summary>
    [DisallowMultipleComponent]
    [NoAutoStaticsCleanup] // statics are reset by hand (RuntimeInitializeOnLoadMethod)
    public class PlayerTarget : MonoBehaviour
    {
        public static PlayerTarget Current { get; private set; }

        [Tooltip("The player camera.")]
        [SerializeField] private Transform eye;
        [SerializeField] private CharacterController body;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Health health;
        [SerializeField] private PlayerDeath death;
        [SerializeField] private Flashlight flashlight;
        [Tooltip("Supplies the measured light level (how visible the player is).")]
        [SerializeField] private PlayerFear fear;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        /// <summary>Feet position.</summary>
        public Vector3 Position => transform.position;
        /// <summary>Middle of the body: what enemies aim their eyes at.</summary>
        public Vector3 Center => body != null ? transform.TransformPoint(body.center) : transform.position + Vector3.up;
        public Vector3 EyePosition => eye != null ? eye.position : transform.position + Vector3.up * 1.6f;
        public Vector3 EyeForward => eye != null ? eye.forward : transform.forward;
        public Vector3 Velocity => motor != null ? motor.HorizontalVelocity : Vector3.zero;
        public bool IsAlive => (health == null || health.IsAlive) && (death == null || !death.IsDead);
        public bool IsCrouching => motor != null && motor.IsCrouching;
        public bool FlashlightOn => flashlight != null && flashlight.IsOn;
        /// <summary>0 = pitch dark, 1 = well lit (from PlayerFear's light sampling).</summary>
        public float LightLevel => fear != null ? fear.LightLevel : 0.5f;
        public Health Health => health;

        private PlayerHiding hiding;
        private bool lookedForHiding;
        /// <summary>For locker and bed hiding; null if the player can't hide.</summary>
        public PlayerHiding Hiding
        {
            get
            {
                if (!lookedForHiding) { lookedForHiding = true; hiding = GetComponent<PlayerHiding>(); }
                return hiding;
            }
        }
        public bool IsHidden => Hiding != null && Hiding.IsHidden;
    }
}
