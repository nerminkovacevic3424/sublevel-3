using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// Base class for every weapon. Holds the stats, loaded ammo and the procedural
    /// view-model animation (kick, reload dip, raise on equip). Subclasses decide what
    /// "fire" means: RangedWeapon (hitscan) or MeleeWeapon (sphere cast).
    /// The WeaponController owns weapons and calls into them.
    /// </summary>
    public abstract class Weapon : MonoBehaviour
    {
        [SerializeField] protected WeaponData data;

        [Tooltip("The visible model. Moved and rotated for kick/reload/equip animation.")]
        [SerializeField] protected Transform model;
        [Tooltip("Height of the sights above the model origin (aim-down-sights lines them up with the crosshair).")]
        [SerializeField] private float sightHeight = 0.04f;
        [Tooltip("How far the gun comes towards the eye when aiming (metres).")]
        [SerializeField] private float aimPull = 0.05f;
        [Tooltip("Moves the slide, magazine and hands. Optional.")]
        [SerializeField] protected WeaponRig rig;

        [Tooltip("Owned from the start. Locked weapons can be unlocked by pickups later.")]
        [SerializeField] private bool startUnlocked = true;

        public WeaponData Data => data;
        /// <summary>The hands holding this weapon (null if it has none).</summary>
        public ViewArms Arms => rig != null ? rig.Arms : null;
        public bool IsUnlocked { get; set; }
        public int LoadedAmmo { get; protected set; }
        public bool IsReloading { get; protected set; }

        protected WeaponController owner;
        protected float nextFireTime;

        private Vector3 modelRestPosition;
        private float reloadClock;
        private Quaternion modelRestRotation;
        private Vector3 kickPosition;
        private Vector3 kickRotation;
        private float reloadBlend;
        private float equipBlend;

        private bool isSetUp;

        // The WeaponController deactivates weapons in its own Awake, which can run before
        // ours (Unity doesn't guarantee the order) - and Awake never runs on an inactive object.
        // So setup happens in whichever comes first: our Awake or the controller's Initialise.
        protected virtual void Awake() => EnsureSetUp();

        private void EnsureSetUp()
        {
            if (isSetUp) return;
            isSetUp = true;
            SetUp();
        }

        /// <summary>One-time setup. Override to cache things; always call base.SetUp().</summary>
        protected virtual void SetUp()
        {
            IsUnlocked = startUnlocked;
            LoadedAmmo = data.UsesAmmo ? Mathf.Clamp(data.startLoaded, 0, data.magazineSize) : 0;

            if (model != null)
            {
                modelRestPosition = model.localPosition;
                modelRestRotation = model.localRotation;
            }
        }

        public void Initialise(WeaponController controller)
        {
            owner = controller;
            EnsureSetUp();
        }

        /// <summary>Called when switched to. The weapon raises into view and can't fire until equipTime passes.</summary>
        public virtual void OnEquip()
        {
            nextFireTime = Time.time + data.equipTime;
            equipBlend = 1f;
            owner.PlayClip(data.equipClip);
        }

        /// <summary>Called when switched away from. Interrupts any reload.</summary>
        public virtual void OnHolster() => CancelReload();

        /// <summary>Fire input is held. pressedThisFrame is true only on the first frame of the press.</summary>
        public abstract void TryFire(bool pressedThisFrame);

        public virtual void TryReload() { }
        public virtual void CancelReload() { }

        /// <summary>Sets loaded ammo directly (save system).</summary>
        public void SetLoadedAmmo(int amount) => LoadedAmmo = Mathf.Clamp(amount, 0, data.magazineSize);

        /// <summary>
        /// How far the weapon holder must move so this weapon's sights sit in the centre of the
        /// screen (aiming down sights). Zero for melee weapons.
        /// </summary>
        public Vector3 AimPoseOffset => model == null || data == null || data.kind == WeaponKind.Melee
            ? Vector3.zero
            : new Vector3(-modelRestPosition.x, -modelRestPosition.y - sightHeight, -aimPull);

        /// <summary>0 = at the hip, 1 = sights up. Set by WeaponSway; straightens the model so the barrel points at the crosshair.</summary>
        public float AimBlend { get; set; }

        /// <summary>Adds a procedural kick to the model (position in metres, rotation in degrees).</summary>
        protected void AddViewKick(Vector3 position, Vector3 rotation)
        {
            kickPosition += position;
            kickRotation += rotation;
        }

        /// <summary>Where the model is before kick, reload and equip are added. Melee weapons swing here.</summary>
        protected virtual void BasePose(out Vector3 position, out Quaternion rotation)
        {
            position = modelRestPosition;
            rotation = modelRestRotation;
        }

        protected virtual void LateUpdate()
        {
            if (model == null) return;

            float dt = Time.deltaTime;
            float settle = 1f - Mathf.Exp(-14f * dt);
            kickPosition = Vector3.Lerp(kickPosition, Vector3.zero, settle);
            kickRotation = Vector3.Lerp(kickRotation, Vector3.zero, settle);

            reloadBlend = Mathf.MoveTowards(reloadBlend, IsReloading ? 1f : 0f, dt * 6f);
            reloadClock = IsReloading ? reloadClock + dt : 0f;
            equipBlend = Mathf.MoveTowards(equipBlend, 0f, dt / Mathf.Max(data.equipTime, 0.01f));
            float equipEase = equipBlend * equipBlend;
            float draw = Mathf.Sin(equipBlend * Mathf.PI);
            float seat = Mathf.Sin(phaseSafe(reloadClock, data.reloadTime) * Mathf.PI);
            static float phaseSafe(float time, float total) => Mathf.Clamp01(time / Mathf.Max(.2f,total)); // ease-out raise
            float r = Mathf.SmoothStep(0f, 1f, reloadBlend);

            // Reload: tilt the gun over and drop it a little, with a jolt at the moment the
            // new magazine is slapped in (about 60% through) and a gentle wobble while working.
            float cycle = data.reloadOneAtATime ? 0.45f : Mathf.Max(data.reloadTime, 0.2f);
            float phase = (reloadClock % cycle) / cycle;
            float slap = Mathf.Exp(-Mathf.Pow((phase - 0.6f) * 9f, 2f)) * r;
            float wobble = Mathf.Sin(reloadClock * 9f) * 0.6f * r;

            float kick = Mathf.Lerp(1f, 0.45f, AimBlend);
            Vector3 offset = kickPosition * kick
                             + new Vector3(-.045f,.016f,-.04f)*draw
                             + new Vector3(-.018f,.008f,-.027f)*r*seat
                             + new Vector3(-0.02f, -0.07f, -0.02f) * r
                             + new Vector3(0f, 0.018f, 0f) * slap
                             + new Vector3(0.04f, -0.25f, -0.05f) * equipEase;
            // With real hands doing the work, the gun only turns its magazine well into view.
            Vector3 reloadTurn = rig != null ? new Vector3(-14f + wobble * 0.5f, 6f, -20f) : new Vector3(28f + wobble, -12f, 32f);
            if (rig != null)
            {
                if (rig.Arms != null) rig.Arms.AimBlend = AimBlend;
                offset += new Vector3(-0.03f, 0.105f, 0.05f) * r; // held up, in front of the face
                rig.SetReload(IsReloading, reloadClock, data.reloadTime, data.reloadStartDelay, data.reloadOneAtATime, data.UsesAmmo && LoadedAmmo <= 0);
            }
            Vector3 euler = kickRotation * kick
                            + reloadTurn * r
                            + new Vector3(-7f, 8f, -14f)*draw
                            + new Vector3(5f, -4f, -8f)*seat*r
                            + new Vector3(-6f, 0f, 3f) * slap
                            + new Vector3(35f, -10f, 12f) * equipEase;

            BasePose(out Vector3 basePosition, out Quaternion baseRotation);
            model.localPosition = basePosition + offset;
            // Aiming: the gun's angle at the hip is cancelled, and the kick stays small enough to keep the target in view.
            Quaternion rest = Quaternion.Slerp(baseRotation, Quaternion.identity, AimBlend);
            model.localRotation = rest * Quaternion.Euler(euler);
        }
    }
}
