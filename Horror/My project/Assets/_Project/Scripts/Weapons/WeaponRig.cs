using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>How a weapon is worked: decides which parts move when firing and reloading.</summary>
    public enum WeaponAction { Melee, SlidePistol, OpenBolt, Revolver, Pump, BreakOpen }

    /// <summary>
    /// Moves the parts of a first-person weapon (slide, magazine, hammer, cylinder, pump, barrel) and
    /// leads the hands along: on the grip, and during a reload to the magazine, the breech or the slide.
    /// Only looks: ammo and timing stay in RangedWeapon, which tells this script what is going on.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class WeaponRig : MonoBehaviour
    {
        [SerializeField] private WeaponAction action;
        [SerializeField] private ViewArms arms;

        [Header("Moving parts (empty if the weapon has none)")]
        [SerializeField] private Transform slide;     // slide, bolt or pump
        [SerializeField] private Transform magazine;  // magazine, or the loose round in the hand
        [SerializeField] private Transform hammer;
        [SerializeField] private Transform trigger;
        [SerializeField] private Transform swing;     // revolver cylinder or flare gun barrel
        [SerializeField] private float slideTravel = 0.03f;

        [Header("Hands")]
        [SerializeField] private HandPose rightGrip;
        [SerializeField] private HandPose leftGrip;
        [SerializeField] private HandPose leftReload; // on the magazine, breech or loading port
        [SerializeField] private HandPose leftRack;   // on the slide

        private Vector3 slideRest, magazineRest, swingRest;
        private Quaternion hammerRest, triggerRest, magazineTurn;
        private bool ready;
        private float sinceShot = 10f;
        private float cylinderTurn, cylinderShown;
        private bool racked = true;
        private float rackClock = 10f;

        // Reload state handed over by the weapon each frame.
        private bool reloading;
        private float reloadClock, reloadTime, startDelay;
        private bool oneAtATime, empty;

        public WeaponAction Action => action;
        public ViewArms Arms => arms;

        private void Awake() => SetUp();

        private void SetUp()
        {
            if (ready) return;
            ready = true;
            if (slide != null) slideRest = slide.localPosition;
            if (magazine != null) { magazineRest = magazine.localPosition; magazineTurn = magazine.localRotation; }
            if (swing != null) swingRest = swing.localPosition;
            if (hammer != null) hammerRest = hammer.localRotation;
            if (trigger != null) triggerRest = trigger.localRotation;
        }

        private void OnEnable()
        {
            sinceShot = rackClock = 10f;
            racked = true;
            reloading = false;
        }

        public void OnFired()
        {
            sinceShot = 0f;
            if (action == WeaponAction.Pump) { rackClock = -0.14f; racked = false; }
            if (action == WeaponAction.Revolver) cylinderTurn += 60f;
        }

        /// <summary>Called by the weapon every frame, before this script's LateUpdate.</summary>
        public void SetReload(bool active, float clock, float time, float delay, bool singles, bool isEmpty)
        {
            // A pump gun is racked once after loading.
            if (reloading && !active && action == WeaponAction.Pump) { rackClock = 0f; racked = false; }
            reloading = active;
            reloadClock = clock;
            reloadTime = Mathf.Max(time, 0.1f);
            startDelay = delay;
            oneAtATime = singles;
            empty = isEmpty;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            sinceShot += dt;
            rackClock += dt;
            Pose();
        }

        /// <summary>Shows a moment of the reload (0 to 1) without playing. For the editor's preview pictures.</summary>
        public void Preview(float reloadPhase)
        {
            SetUp();
            SetReload(reloadPhase >= 0f, Mathf.Max(0f, reloadPhase), 1f, 0f, action == WeaponAction.Pump, false);
            Pose();
            arms.Solve();
        }

        // ---------------------------------------------------------------- posing

        private void Pose()
        {
            if (arms == null || !rightGrip.IsSet) return;
            SetUp();

            float phase = 0f;
            if (reloading)
                phase = oneAtATime
                    ? (reloadClock < startDelay ? 0f : Mathf.Repeat(reloadClock - startDelay, reloadTime) / reloadTime)
                    : Mathf.Clamp01(reloadClock / reloadTime);

            // Fire: snap back, return a little slower.
            float back = sinceShot < 0.03f ? sinceShot / 0.03f : 1f - Mathf.Clamp01((sinceShot - 0.03f) / 0.07f);
            float pull = 1f - Mathf.Clamp01(sinceShot / 0.16f);
            if (trigger != null) trigger.localRotation = triggerRest * Quaternion.Euler(-14f * pull, 0f, 0f);

            // The left hand: which pose, how far towards it, and an offset (out of view to fetch something).
            HandPose other = leftReload;
            float toOther = 0f;
            Vector3 fetch = Vector3.zero;
            float slideBack = 0f;

            switch (action)
            {
                case WeaponAction.SlidePistol:
                case WeaponAction.OpenBolt:
                    slideBack = action == WeaponAction.SlidePistol ? Mathf.Max(back, empty && !reloading ? 1f : 0f) : back;
                    if (hammer != null) hammer.localRotation = hammerRest * Quaternion.Euler(-40f * Mathf.Max(back, 0.35f), 0f, 0f);
                    if (reloading)
                    {
                        // 0-.14 hand to the magazine, -.32 pulls it out and down, -.5 swaps, -.7 pushes a new one in, -.95 slide.
                        toOther = Ease(phase, 0f, 0.14f) * (1f - Ease(phase, 0.72f, 0.8f));
                        float away = Ease(phase, 0.14f, 0.32f) * (1f - Ease(phase, 0.48f, 0.68f));
                        fetch = new Vector3(-0.05f, -0.34f, -0.08f) * away;
                        if (leftRack.IsSet && phase > 0.72f)
                        {
                            other = leftRack;
                            toOther = Ease(phase, 0.72f, 0.82f) * (1f - Ease(phase, 0.92f, 1f));
                            slideBack = Ease(phase, 0.82f, 0.88f) * (1f - Ease(phase, 0.9f, 0.92f));
                        }
                        else if (empty && action == WeaponAction.SlidePistol) slideBack = 1f;
                    }
                    break;

                case WeaponAction.Revolver:
                {
                    if (hammer != null) hammer.localRotation = hammerRest * Quaternion.Euler(-30f * pull, 0f, 0f);
                    cylinderShown = Mathf.MoveTowards(cylinderShown, cylinderTurn, Time.deltaTime * 900f);
                    if (cylinderShown > 360f) { cylinderShown -= 360f; cylinderTurn -= 360f; }
                    float open = reloading ? Ease(phase, 0.06f, 0.18f) * (1f - Ease(phase, 0.84f, 0.92f)) : 0f;
                    if (swing != null)
                    {
                        // The crane turns around a line below the cylinder, out to the left.
                        Quaternion crane = Quaternion.Euler(0f, 0f, 82f * open);
                        Vector3 hinge = swingRest + new Vector3(0f, -0.024f, 0f);
                        swing.localPosition = hinge + crane * (swingRest - hinge);
                        swing.localRotation = crane * Quaternion.Euler(0f, 0f, cylinderShown);
                    }
                    if (reloading)
                    {
                        toOther = Ease(phase, 0.02f, 0.14f) * (1f - Ease(phase, 0.9f, 1f));
                        float away = Ease(phase, 0.26f, 0.42f) * (1f - Ease(phase, 0.56f, 0.72f));
                        fetch = new Vector3(-0.05f, -0.34f, -0.08f) * away;
                    }
                    break;
                }

                case WeaponAction.Pump:
                {
                    float rack = rackClock < 0f || racked ? 0f : Ease(rackClock, 0f, 0.13f) * (1f - Ease(rackClock, 0.17f, 0.32f));
                    if (rackClock > 0.32f) racked = true;
                    slideBack = rack;
                    if (reloading && oneAtATime)
                    {
                        float reached = Mathf.Clamp01(reloadClock / Mathf.Max(startDelay, 0.12f));
                        toOther = Mathf.SmoothStep(0f, 1f, reached);
                        float away = 1f - Ease(phase, 0.1f, 0.6f) + Ease(phase, 0.88f, 1f);
                        fetch = new Vector3(-0.04f, -0.2f, -0.06f) * Mathf.Clamp01(away);
                    }
                    break;
                }

                case WeaponAction.BreakOpen:
                {
                    if (hammer != null) hammer.localRotation = hammerRest * Quaternion.Euler(-35f * (1f - pull), 0f, 0f);
                    float open = reloading ? Ease(phase, 0.04f, 0.18f) * (1f - Ease(phase, 0.84f, 0.93f)) : 0f;
                    if (swing != null) swing.localRotation = Quaternion.Euler(48f * open, 0f, 0f);
                    if (reloading)
                    {
                        toOther = Ease(phase, 0.1f, 0.24f) * (1f - Ease(phase, 0.86f, 1f));
                        float away = Ease(phase, 0.1f, 0.3f) * (1f - Ease(phase, 0.45f, 0.7f));
                        fetch = new Vector3(-0.05f, -0.34f, -0.08f) * away;
                    }
                    break;
                }
            }

            if (slide != null) slide.localPosition = slideRest + new Vector3(0f, 0f, -slideTravel * slideBack);
            PoseMagazine(phase, fetch);

            arms.RightPosition = rightGrip.target.position;
            arms.RightRotation = rightGrip.target.rotation;
            ViewArms.ApplyFingers(arms.Right, rightGrip.fingers, null, 0f);

            if (!leftGrip.IsSet) return;
            Vector3 position = leftGrip.target.position;
            Quaternion rotation = leftGrip.target.rotation;
            if (other.IsSet && toOther > 0f)
            {
                // The magazine carries its own offset (the pose is its child); other targets stay put, so add it here.
                bool carried = magazine != null && other.target.IsChildOf(magazine);
                Vector3 target = other.target.position + (carried ? Vector3.zero : transform.TransformVector(fetch));
                position = Vector3.Lerp(position, target, toOther);
                rotation = Quaternion.Slerp(rotation, other.target.rotation, toOther);
            }
            arms.LeftPosition = position;
            arms.LeftRotation = rotation;
            ViewArms.ApplyFingers(arms.Left, leftGrip.fingers, other.fingers, toOther);
        }

        /// <summary>The magazine (or loose shell) travels with the hand while it is out of the gun.</summary>
        private void PoseMagazine(float phase, Vector3 fetch)
        {
            if (magazine == null) return;
            bool loose = action == WeaponAction.Pump || action == WeaponAction.BreakOpen || action == WeaponAction.Revolver;
            if (loose)
            {
                // Seen only while it is being brought to the gun.
                bool visible = reloading && (action == WeaponAction.Pump ? phase < 0.72f : phase > 0.36f && phase < 0.8f);
                if (magazine.gameObject.activeSelf != visible) magazine.gameObject.SetActive(visible);
            }
            // Straight down out of the well first, then away with the hand.
            magazine.localPosition = magazineRest + fetch;
            magazine.localRotation = magazineTurn;
        }

        private static float Ease(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));
    }
}
