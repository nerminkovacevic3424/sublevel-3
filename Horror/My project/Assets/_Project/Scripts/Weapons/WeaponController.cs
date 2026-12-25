using System;
using HorrorGame.Combat;
using HorrorGame.Player;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// The player's weapon hands. Owns the weapon slots (1/2/3 and scroll wheel), routes
    /// fire/aim/reload input to the current weapon, applies camera recoil, handles hits
    /// (damage + impact effects) and announces gunshot noise for the enemy AI (Phase 4).
    /// Lives on "WeaponHolder", a child of the player camera.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        [Header("Player references")]
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerLook look;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private AmmoInventory ammo;
        [SerializeField] private Camera playerCamera;

        [Header("Weapons")]
        [Tooltip("Slot order: element 0 = key 1, element 1 = key 2, element 2 = key 3.")]
        [SerializeField] private Weapon[] weapons;
        [SerializeField] private int startingSlot = 0;

        [Header("Hits and effects")]
        [SerializeField] private ImpactEffectLibrary impacts;
        [Tooltip("What bullets can hit. Exclude the Player layer.")]
        [SerializeField] private LayerMask hitMask = ~0;

        [Header("Audio and feel")]
        [SerializeField] private AudioSource audioSource;
        [Tooltip("How fast the camera zooms in/out when aiming.")]
        [SerializeField] private float aimZoomSpeed = 10f;
        [Tooltip("Recoil multiplier while aiming.")]
        [SerializeField, Range(0f, 1f)] private float aimRecoilMultiplier = 0.6f;

        /// <summary>Current weapon changed (switch).</summary>
        public event Action<Weapon> WeaponChanged;
        /// <summary>Loaded/reserve ammo or reload state changed. Used by the HUD.</summary>
        public event Action StateChanged;
        /// <summary>A weapon fired or swung.</summary>
        public event Action<Weapon> Fired;
        /// <summary>Noise at a position with a radius (gunshots). The Phase 4 hearing system listens to this.</summary>
        public event Action<Vector3, float> NoiseEmitted;
        /// <summary>A shot or swing damaged something; true if that killed it. Used by the hit marker.</summary>
        public event Action<bool> HitConfirmed;

        public Weapon Current { get; private set; }
        public bool IsAiming { get; private set; }
        public AmmoInventory Ammo => ammo;
        public LayerMask HitMask => hitMask;
        public Transform AimTransform => playerCamera.transform;
        public System.Collections.Generic.IReadOnlyList<Weapon> Weapons => weapons;
        public int CurrentIndex => currentIndex;
        /// <summary>True while weapons are put away (using a medkit, dead). No firing, aiming, reloading or switching.</summary>
        public bool IsBlocked { get; private set; }
        /// <summary>Hands are free, so an empty gun may reload itself.</summary>
        public bool CanAutoReload => !IsBlocked && !motor.IsSprinting;
        /// <summary>How far the weapons are lowered (local offset, applied by WeaponSway).</summary>
        public Vector3 LowerOffset => new Vector3(0f, -0.35f, -0.05f) * (lowerBlend * lowerBlend);
        public float CameraFov => playerCamera.fieldOfView;

        private int currentIndex = -1;
        private float baseFov;
        private float lowerBlend;

        private void Awake()
        {
            baseFov = playerCamera.fieldOfView;
            foreach (Weapon weapon in weapons)
            {
                if (weapon == null) continue;
                weapon.Initialise(this);
                weapon.gameObject.SetActive(false);
            }
        }

        private void Start()
        {
            // Equip the starting slot, or the first owned weapon.
            if (!TryEquip(startingSlot)) Cycle(1);
        }

        private void OnEnable()
        {
            input.ReloadPressed += OnReloadPressed;
            input.WeaponSlotPressed += OnWeaponSlotPressed;
            input.NextWeaponPressed += OnNextWeaponPressed;
            ammo.AmmoChanged += OnAmmoChanged;
        }

        private void OnDisable()
        {
            input.ReloadPressed -= OnReloadPressed;
            input.WeaponSlotPressed -= OnWeaponSlotPressed;
            input.NextWeaponPressed -= OnNextWeaponPressed;
            ammo.AmmoChanged -= OnAmmoChanged;
        }

        /// <summary>Lowers the weapons and blocks all weapon input (true), or raises them again (false).</summary>
        public void SetBlocked(bool blocked)
        {
            IsBlocked = blocked;
            if (blocked)
            {
                IsAiming = false;
                if (Current != null) Current.CancelReload();
            }
        }

        private void Update()
        {
            // Lower the whole weapon holder while blocked.
            lowerBlend = Mathf.MoveTowards(lowerBlend, IsBlocked ? 1f : 0f, Time.deltaTime * 3f);

            if (Current == null) return;
            if (IsBlocked)
            {
                motor.IsAiming = false;
                UpdateFov(baseFov);
                return;
            }

            // Raising the gun stops a sprint and slows the walk.
            bool wantsAim = input.AimHeld && Current.Data.kind != WeaponKind.Melee;
            motor.IsAiming = wantsAim;

            // Sprinting lowers the weapon and interrupts reloads.
            if (motor.IsSprinting && Current.IsReloading) Current.CancelReload();

            IsAiming = wantsAim && !motor.IsSprinting;

            if (input.FireHeld && !motor.IsSprinting)
                Current.TryFire(input.FirePressedThisFrame);

            float scroll = input.ScrollDelta;
            if (scroll > 0.01f) Cycle(-1);
            else if (scroll < -0.01f) Cycle(1);

            UpdateFov(IsAiming ? Current.Data.aimFov : baseFov);
        }

        /// <summary>Field of view when not aiming (the player's setting). The camera eases to it.</summary>
        public void SetBaseFov(float fov)
        {
            baseFov = fov;
            // Snap right away: the game is paused while the slider moves, so no easing happens.
            if (!IsAiming && playerCamera != null) playerCamera.fieldOfView = fov;
        }

        private void UpdateFov(float targetFov)
        {
            if (!Mathf.Approximately(playerCamera.fieldOfView, targetFov))
                playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFov, 1f - Mathf.Exp(-aimZoomSpeed * Time.deltaTime));
            // Zoomed in, the same hand movement must cover the same distance on screen.
            look.ZoomSensitivity = Mathf.Tan(playerCamera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Tan(baseFov * 0.5f * Mathf.Deg2Rad);
        }

        // ---------------------------------------------------------------- switching

        /// <summary>Equips a slot if it exists and is unlocked. Returns true on success.</summary>
        public bool TryEquip(int index)
        {
            if (index < 0 || index >= weapons.Length) return false;
            Weapon next = weapons[index];
            if (next == null || !next.IsUnlocked) return false;
            if (index == currentIndex) return true;

            if (Current != null)
            {
                Current.OnHolster();
                Current.gameObject.SetActive(false);
            }

            currentIndex = index;
            Current = next;
            Current.gameObject.SetActive(true);
            Current.OnEquip();

            WeaponChanged?.Invoke(Current);
            StateChanged?.Invoke();
            return true;
        }

        private void Cycle(int step)
        {
            int count = weapons.Length;
            if (count == 0) return;
            int start = currentIndex < 0 ? (step > 0 ? -1 : 0) : currentIndex;
            for (int i = 1; i <= count; i++)
            {
                int index = ((start + step * i) % count + count) % count;
                if (TryEquip(index)) return;
            }
        }

        /// <summary>Unlocks the weapon that uses this data (weapon pickups). False if the player has no slot for it.</summary>
        public bool Unlock(WeaponData data, bool equip)
        {
            for (int i = 0; i < weapons.Length; i++)
            {
                if (weapons[i] == null || weapons[i].Data != data) continue;
                weapons[i].IsUnlocked = true;
                if (equip) TryEquip(i);
                return true;
            }
            return false;
        }

        /// <summary>Takes every weapon away: nothing in the hands, nothing to switch to.</summary>
        public void Disarm()
        {
            if (Current != null)
            {
                Current.CancelReload();
                Current.OnHolster();
                Current.gameObject.SetActive(false);
            }
            foreach (Weapon w in weapons)
            {
                if (w == null) continue;
                w.IsUnlocked = false;
                w.SetLoadedAmmo(0);
            }
            Current = null;
            currentIndex = -1;
            IsAiming = motor.IsAiming = false;
            playerCamera.fieldOfView = baseFov;
            look.ZoomSensitivity = 1f;
            WeaponChanged?.Invoke(null);
            StateChanged?.Invoke();
        }

        private void OnWeaponSlotPressed(int slot) { if (!IsBlocked) TryEquip(slot); }
        private void OnNextWeaponPressed() { if (!IsBlocked) Cycle(1); }

        private void OnReloadPressed()
        {
            if (Current != null && !IsBlocked && !motor.IsSprinting) Current.TryReload();
        }

        private void OnAmmoChanged(AmmoType type, int amount) => StateChanged?.Invoke();

        // ---------------------------------------------------------------- called by weapons

        /// <summary>Current spread in degrees: tighter when aiming, wider when moving or airborne.</summary>
        public float CurrentSpread(WeaponData data)
        {
            float spread = IsAiming ? data.aimSpread : data.hipSpread;
            // Walking with raised sights costs far less accuracy than firing from the hip on the move.
            if (motor.IsMoving) spread *= IsAiming ? Mathf.Lerp(1f, data.moveSpreadMultiplier, 0.35f) : data.moveSpreadMultiplier;
            if (!motor.IsGrounded) spread *= 2f;
            return spread;
        }

        /// <summary>Applies damage and effects for one hit. Returns true if it hit something that bleeds.</summary>
        public bool ProcessHit(RaycastHit hit, Vector3 direction, float damage, float force, bool leaveDecal)
        {
            IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
            bool flesh = false;

            if (target != null && target.IsAlive)
            {
                target.TakeDamage(new DamageInfo(damage, hit.point, hit.normal, direction, force, transform.root.gameObject));
                flesh = target.Bleeds;
                HitConfirmed?.Invoke(!target.IsAlive);
            }

            if (impacts != null)
            {
                if (flesh) impacts.SpawnFleshImpact(hit, direction, hitMask);
                else impacts.SpawnSurfaceImpact(hit, leaveDecal);
            }

            if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForceAtPosition(direction * force, hit.point, ForceMode.Impulse);

            return flesh;
        }

        /// <summary>What a collider is made of (concrete if nothing says otherwise).</summary>
        public Surfaces.SurfaceType SurfaceOf(Collider hit) => impacts != null ? impacts.SurfaceOf(hit) : Surfaces.SurfaceType.Concrete;

        /// <summary>Recoil, gunshot sound, noise event and HUD update after a shot or swing.</summary>
        public void OnWeaponFired(Weapon weapon)
        {
            WeaponData data = weapon.Data;
            float recoilScale = IsAiming ? aimRecoilMultiplier : 1f;
            look.AddRecoil(data.recoilUp * recoilScale, UnityEngine.Random.Range(-data.recoilSide, data.recoilSide) * recoilScale);

            if (data.kind != WeaponKind.Melee && data.fireClips != null && data.fireClips.Length > 0)
                PlayClip(data.fireClips[UnityEngine.Random.Range(0, data.fireClips.Length)], data.volume);

            if (data.kind != WeaponKind.Melee) HorrorGame.Events.MusicDirector.Duck();

            NoiseEmitted?.Invoke(transform.position, data.noiseRadius);
            Fired?.Invoke(weapon);
            StateChanged?.Invoke();
        }

        public void NotifyStateChanged() => StateChanged?.Invoke();

        public void PlayClip(AudioClip clip, float volume = 1f)
        {
            if (clip == null || audioSource == null) return;
            audioSource.pitch = UnityEngine.Random.Range(0.95f, 1.05f);
            audioSource.PlayOneShot(clip, volume);
        }
    }
}
