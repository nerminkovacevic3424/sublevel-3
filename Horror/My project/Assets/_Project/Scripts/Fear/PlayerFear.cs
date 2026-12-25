using HorrorGame.Combat;
using HorrorGame.Lighting;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Fear
{
    /// <summary>
    /// The fear / sanity meter (0 = calm, max = terrified).
    /// Rises in darkness and near FearSources, falls in light. Light is measured a few times
    /// a second: every enabled point/spot light in range is attenuated like URP does and
    /// line-of-sight checked with a single Linecast. Ambient light and your own flashlight
    /// count a little. Getting hurt adds a spike (via AddFear).
    /// </summary>
    public class PlayerFear : MonoBehaviour
    {
        [SerializeField] private FearSettings settings;
        [SerializeField] private Health health;
        [Tooltip("Your flashlight: counts as a little light when on, and is never sampled as a scene light.")]
        [SerializeField] private Flashlight flashlight;
        [Tooltip("Where light is measured. Use the player camera.")]
        [SerializeField] private Transform head;
        [Tooltip("What blocks light. Exclude the Player layer.")]
        [SerializeField] private LayerMask occlusionMask = ~0;

        [Tooltip("Called with fear as 0-1 when it changes. Hook a MeterBarUI.SetValue here.")]
        [SerializeField] private UnityEvent<float> onFearChanged;

        public float Fear { get; private set; }
        public float Normalized => settings.maxFear > 0f ? Fear / settings.maxFear : 0f;
        /// <summary>Last measured light level, 0-1 (for debugging and later systems).</summary>
        public float LightLevel { get; private set; }
        /// <summary>Last measured fear per second from nearby sources.</summary>
        public float ThreatRate { get; private set; }

        private Light[] sceneLights = new Light[0];
        private Light ownLight;
        private Lighting.NightVision goggles;
        private float rate;          // fear per second, from the last sample
        private float sampleTimer;
        private float rescanTimer;
        private float lastReported = -1f;

        private void Awake()
        {
            if (flashlight != null) ownLight = flashlight.GetComponent<Light>();
            goggles = GetComponentInChildren<Lighting.NightVision>(true);
        }

        private void Start()
        {
            RescanLights();
            Sample();
            Report(true);
        }

        /// <summary>Adds (or with a negative value removes) fear instantly.</summary>
        public void AddFear(float amount)
        {
            Fear = Mathf.Clamp(Fear + amount, 0f, settings.maxFear);
            Report(false);
        }

        public void SetFear(float value)
        {
            Fear = Mathf.Clamp(value, 0f, settings.maxFear);
            Report(true);
        }

        private void Update()
        {
            if (health != null && !health.IsAlive) return;
            float dt = Time.deltaTime;

            rescanTimer -= dt;
            if (rescanTimer <= 0f) RescanLights();

            sampleTimer -= dt;
            if (sampleTimer <= 0f) Sample();

            if (!Mathf.Approximately(rate, 0f))
            {
                Fear = Mathf.Clamp(Fear + rate * dt, 0f, settings.maxFear);
                Report(false);
            }
        }

        private void RescanLights()
        {
            rescanTimer = settings.lightRescanInterval;
            sceneLights = FindObjectsByType<Light>();
        }

        private void Sample()
        {
            sampleTimer = settings.sampleInterval;
            Vector3 eye = head != null ? head.position : transform.position + Vector3.up * 1.6f;

            // --- Light level
            float energy = RenderSettings.ambientLight.grayscale * settings.ambientWeight;
            foreach (Light light in sceneLights)
                energy += LightEnergyAt(light, eye);

            float lit = Mathf.Clamp01(energy / Mathf.Max(settings.fullyLitLevel, 0.001f));
            if (flashlight != null && flashlight.IsOn) lit = Mathf.Clamp01(lit + settings.flashlightComfort);
            LightLevel = lit;

            // Goggles calm like a lamp does, but nothing else can see by them.
            if (goggles != null && goggles.IsOn) lit = Mathf.Max(lit, Mathf.Lerp(settings.darkLevel, settings.safeLevel, 0.8f));

            // --- Threats
            float threat = 0f;
            var sources = FearSource.Active;
            for (int i = 0; i < sources.Count; i++)
            {
                FearSource source = sources[i];
                float f = source.FearAt(eye);
                if (f <= 0f) continue;
                if (source.RequireLineOfSight &&
                    Physics.Linecast(source.transform.position + Vector3.up, eye, occlusionMask, QueryTriggerInteraction.Ignore))
                    continue;
                threat += f;
            }
            ThreatRate = threat;

            // --- Rate
            float lightRate;
            if (lit <= settings.darkLevel)
                lightRate = settings.darknessRise;
            else if (lit >= settings.safeLevel)
                lightRate = -settings.lightFall * Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(settings.safeLevel, 1f, lit));
            else
                lightRate = Mathf.Lerp(settings.darknessRise, -settings.dimFall, Mathf.InverseLerp(settings.darkLevel, settings.safeLevel, lit));

            // Light calms you much less while something is close.
            if (threat > 0f && lightRate < 0f) lightRate *= 0.25f;
            rate = lightRate + threat;
        }

        /// <summary>Approximate light energy a point/spot light delivers at a position (0 if blocked).</summary>
        private float LightEnergyAt(Light light, Vector3 point)
        {
            if (light == null || light == ownLight || light.transform.IsChildOf(transform) || !light.isActiveAndEnabled || light.intensity <= 0f) return 0f;
            if (light.type != LightType.Point && light.type != LightType.Spot) return 0f;

            Vector3 toPoint = point - light.transform.position;
            float sqrDistance = toPoint.sqrMagnitude;
            float sqrRange = light.range * light.range;
            if (sqrDistance >= sqrRange) return 0f;

            if (light.type == LightType.Spot &&
                Vector3.Angle(light.transform.forward, toPoint) > light.spotAngle * 0.5f)
                return 0f;

            // URP-style: inverse square with a smooth window that reaches zero at the range.
            float window = 1f - (sqrDistance / sqrRange) * (sqrDistance / sqrRange);
            float energy = light.intensity * light.color.grayscale / Mathf.Max(sqrDistance, 0.25f) * window * window;
            if (energy < 0.005f) return 0f; // not worth a raycast

            if (Physics.Linecast(light.transform.position, point, occlusionMask, QueryTriggerInteraction.Ignore))
                return 0f;
            return energy;
        }

        private void Report(bool force)
        {
            float value = Normalized;
            if (!force && Mathf.Abs(value - lastReported) < 0.005f) return;
            lastReported = value;
            onFearChanged?.Invoke(value);
        }
    }
}
