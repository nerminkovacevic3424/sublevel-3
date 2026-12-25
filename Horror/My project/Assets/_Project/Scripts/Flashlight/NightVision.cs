using HorrorGame.Combat;
using HorrorGame.Items;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace HorrorGame.Lighting
{
    /// <summary>
    /// Goggles taken from a dead soldier. They light the way with infrared that nothing down here can see,
    /// in a grainy green picture, and run on the flashlight's battery. Flat, they still show a little: the
    /// dark tunnels must always be passable.
    /// </summary>
    public class NightVision : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private Flashlight flashlight;
        [SerializeField] private Health health;
        [Tooltip("The goggles: without them the key does nothing.")]
        [SerializeField] private ItemData goggles;

        [Header("Picture")]
        [SerializeField] private Volume volume;
        [SerializeField] private Light infrared;
        [SerializeField] private CanvasGroup overlay;
        [SerializeField] private float drainPerSecond = 0.4f;
        [SerializeField, Range(0f, 1f)] private float flatBrightness = 0.3f;

        [Header("Sound")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip onClip;
        [SerializeField] private AudioClip offClip;
        [SerializeField] private AudioSource hum;

        [Tooltip("A faint lamp of its own for the hands and the gun: so close to the infrared lamp they would burn out.")]
        [SerializeField] private Light handLight;
        private const uint HandLayer = 2; // rendering layer 1; everything else is on layer 0
        private Renderer[] own;
        private uint[] ownLayers;
        private float brightness, blend;

        public bool IsOn { get; private set; }
        public bool Owned => inventory != null && inventory.Has(goggles);

        private void Awake()
        {
            brightness = infrared.intensity;
            Show(false);
        }

        private void OnEnable()
        {
            input.NightVisionPressed += Toggle;
            input.FlashlightToggled += OnFlashlight;
            health.Died += Off;
        }

        private void OnDisable()
        {
            input.NightVisionPressed -= Toggle;
            input.FlashlightToggled -= OnFlashlight;
            health.Died -= Off;
        }

        public void Toggle()
        {
            if (!IsOn && !Owned) return;
            Set(!IsOn);
        }

        private void OnFlashlight() { if (IsOn && flashlight.IsOn) Set(false); }
        public void SwitchOff() => Off();
        private void Off() { if (IsOn) Set(false); }

        private void Set(bool on)
        {
            if (on) flashlight.SwitchOff();
            Show(on);
            AudioClip clip = on ? onClip : offClip;
            if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
        }

        private void Show(bool on)
        {
            IsOn = on;
            blend = 0f;
            infrared.enabled = on;
            KeepHandsDark(on);
            volume.enabled = on;
            volume.weight = 0f;
            overlay.alpha = 0f;
            overlay.gameObject.SetActive(on);
            if (hum != null) { if (on) hum.Play(); else hum.Stop(); }
        }

        private void KeepHandsDark(bool on)
        {
            if (handLight == null) return;
            handLight.enabled = on;
            if (on)
            {
                own = transform.root.GetComponentsInChildren<Renderer>(true);
                ownLayers = new uint[own.Length];
                for (int i = 0; i < own.Length; i++) { ownLayers[i] = own[i].renderingLayerMask; own[i].renderingLayerMask = HandLayer; }
            }
            else if (own != null)
            {
                for (int i = 0; i < own.Length; i++) if (own[i] != null) own[i].renderingLayerMask = ownLayers[i];
                own = null;
            }
        }

        private void Update()
        {
            if (!IsOn) return;
            flashlight.Drain(drainPerSecond * Time.deltaTime);
            blend = Mathf.MoveTowards(blend, 1f, Time.deltaTime * 3f); // the tube warms up
            volume.weight = Mathf.Min(1f, blend * 2f);
            overlay.alpha = blend;
            float charge = flashlight.Normalized;
            float power = charge > 0.15f ? 1f : Mathf.Lerp(flatBrightness, 1f, charge / 0.15f) * (Random.value < 0.06f ? 0.6f : 1f);
            infrared.intensity = brightness * blend * power;
        }
    }
}
