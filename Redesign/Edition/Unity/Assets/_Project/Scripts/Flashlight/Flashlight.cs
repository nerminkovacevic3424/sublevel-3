using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Lighting
{
    /// <summary>
    /// Handheld flashlight on a Spot Light. F toggles it. The battery drains while on,
    /// the beam dims as it runs low and flickers below the threshold (20% by default),
    /// then cuts out at zero. Batteries are added with AddCharge.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class Flashlight : MonoBehaviour
    {
        [SerializeField] private FlashlightSettings settings;
        [SerializeField] private PlayerInputHandler input;
        [Tooltip("Plays the click sounds. Can be on this object.")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private bool startOn = false;

        [Tooltip("Called with battery as 0-1 when it changes. Hook a MeterBarUI.SetValue here.")]
        [SerializeField] private UnityEvent<float> onBatteryChanged;
        [Tooltip("Called with true/false when the light switches on/off.")]
        [SerializeField] private UnityEvent<bool> onToggled;

        public bool IsOn { get; private set; }
        public float Charge { get; private set; }
        public float Normalized => settings.maxCharge > 0f ? Charge / settings.maxCharge : 0f;
        public bool IsFull => Charge >= settings.maxCharge - 0.01f;

        private Light spotLight;
        private float flickerMultiplier = 1f;
        private float flickerTimer;
        private float lastReported = -1f;
        private float blackoutUntil;

        private void Awake()
        {
            spotLight = GetComponent<Light>();
            spotLight.type = LightType.Spot;
            spotLight.range = settings.range;
            spotLight.spotAngle = settings.outerSpotAngle;
            spotLight.innerSpotAngle = Mathf.Min(settings.innerSpotAngle, settings.outerSpotAngle);
            spotLight.color = new Color(1f,.91f,.75f);

            Charge = Mathf.Clamp(settings.startCharge, 0f, settings.maxCharge);
            SetOn(startOn && Charge > 0f, playSound: false);
        }

        private void Start() => ReportBattery(force: true);

        private void OnEnable()
        {
            if (input != null) input.FlashlightToggled += Toggle;
        }

        private void OnDisable()
        {
            if (input != null) input.FlashlightToggled -= Toggle;
        }

        public void Toggle()
        {
            if (!IsOn && Charge <= 0f)
            {
                PlayClip(settings.emptyClickClip);
                return;
            }
            SetOn(!IsOn, playSound: true);
        }

        /// <summary>The bulb fails for this long (scares).</summary>
        public void Blackout(float seconds) => blackoutUntil = Mathf.Max(blackoutUntil, Time.time + seconds);

        /// <summary>Adds battery charge. Returns false if already full (so the pickup stays in the world).</summary>
        public bool AddCharge(float amount)
        {
            if (IsFull || amount <= 0f) return false;
            Charge = Mathf.Min(Charge + amount, settings.maxCharge);
            ReportBattery(force: true);
            return true;
        }

        /// <summary>Sets the battery directly (checkpoint restore).</summary>
        public void SetCharge(float charge, bool on)
        {
            Charge = Mathf.Clamp(charge, 0f, settings.maxCharge);
            SetOn(on && Charge > 0f, playSound: false);
            ReportBattery(force: true);
        }

        /// <summary>Something else (the night vision goggles) runs on the same battery.</summary>
        public void Drain(float amount)
        {
            if (Charge <= 0f || amount <= 0f) return;
            Charge = Mathf.Max(0f, Charge - amount);
            ReportBattery(force: Charge <= 0f);
        }

        /// <summary>Off, with its click, whoever switched it on.</summary>
        public void SwitchOff() { if (IsOn) SetOn(false, playSound: false); }

        private void Update()
        {
            if (!IsOn) return;

            Charge -= settings.drainPerSecond * Time.deltaTime;
            if (Charge <= 0f)
            {
                Charge = 0f;
                ReportBattery(force: true);
                PlayClip(settings.batteryDeadClip);
                SetOn(false, playSound: false);
                return;
            }

            UpdateFlicker();
            float lampPower=Mathf.SmoothStep(0f,1f,Normalized*2);
            spotLight.color = Color.Lerp(new Color(1f,.58f,.28f),new Color(.96f,.98f,.91f),lampPower);
            spotLight.innerSpotAngle=settings.innerSpotAngle*(.69f+.28f*lampPower+.03f*Mathf.Sin(Time.time*1.6f));
            spotLight.spotAngle=settings.outerSpotAngle*(.82f+.18f*lampPower);
            // A scare can choke it for a moment; it stutters as it comes back.
            float choke = Time.time < blackoutUntil ? 0f : Time.time < blackoutUntil + 0.35f && Random.value > 0.5f ? 0.15f : 1f;
            spotLight.intensity = settings.intensity * BatteryDimming() * flickerMultiplier * choke * CloseUp();
            ReportBattery(force: false);
        }

        /// <summary>
        /// Eyes adjust: held close to a wall or a page the beam would be a white hole, so it is
        /// turned down with the distance to whatever it hits.
        /// </summary>
        private float CloseUp()
        {
            if (Time.time >= nextProbe)
            {
                nextProbe = Time.time + 0.08f;
                Transform t = transform;
                float distance = Physics.Raycast(t.position, t.forward, out RaycastHit hit, FullDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : FullDistance;
                closeTarget = Mathf.Lerp(0.16f, 1f, Mathf.Pow(distance / FullDistance, 1.3f));
            }
            closeUp = Mathf.MoveTowards(closeUp, closeTarget, 4f * Time.deltaTime);
            return closeUp;
        }

        private const float FullDistance = 4.5f;
        private float nextProbe, closeTarget = 1f, closeUp = 1f;

        private float BatteryDimming()
        {
            if (Normalized >= settings.dimBelow) return 1f;
            float t = Normalized / Mathf.Max(settings.dimBelow, 0.001f);
            return Mathf.Lerp(settings.minBrightness, 1f, t);
        }

        private void UpdateFlicker()
        {
            if (Normalized >= settings.flickerThreshold)
            {
                flickerMultiplier = 1f;
                return;
            }

            flickerTimer -= Time.deltaTime;
            if (flickerTimer > 0f) return;

            // Severity 0 at the threshold, 1 at an empty battery.
            float severity = 1f - Normalized / Mathf.Max(settings.flickerThreshold, 0.001f);

            if (Random.value < settings.blackoutChance * severity)
                flickerMultiplier = Random.Range(0f, 0.15f);       // brief near-blackout
            else
                flickerMultiplier = Random.Range(1f - settings.flickerStrength * severity, 1f);

            flickerTimer = Random.Range(settings.flickerInterval.x, settings.flickerInterval.y);
        }

        private void SetOn(bool on, bool playSound)
        {
            IsOn = on;
            spotLight.enabled = on;
            if (on)
            {
                flickerMultiplier = 1f;
                spotLight.intensity = settings.intensity * BatteryDimming();
            }
            if (playSound) PlayClip(on ? settings.toggleOnClip : settings.toggleOffClip);
            onToggled?.Invoke(on);
        }

        private void ReportBattery(bool force)
        {
            float value = Normalized;
            // Only notify the UI when the change is visible (0.5%), not every frame.
            if (!force && Mathf.Abs(value - lastReported) < 0.005f) return;
            lastReported = value;
            onBatteryChanged?.Invoke(value);
        }

        private void PlayClip(AudioClip clip)
        {
            if (clip != null && audioSource != null)
                audioSource.PlayOneShot(clip, settings.clickVolume);
        }
    }
}
