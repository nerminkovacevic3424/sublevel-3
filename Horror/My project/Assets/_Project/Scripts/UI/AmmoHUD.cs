using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Weapon name and "loaded / reserve" ammo. Always on screen by default;
    /// tick Fade When Idle to hide it a few seconds after the last change. Only updates on events, never per frame.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class AmmoHUD : MonoBehaviour
    {
        [SerializeField] private WeaponController weapons;
        [SerializeField] private Text weaponNameText;
        [SerializeField] private Text ammoText;
        [Tooltip("Optional: shows the reserve separately (then Ammo Text shows only the loaded rounds).")]
        [SerializeField] private Text reserveText;
        [Tooltip("Optional: an icon of the current ammo type.")]
        [SerializeField] private Image ammoIcon;
        [Tooltip("Icon per AmmoType, indexed by the enum value (0 = melee).")]
        [SerializeField] private Sprite[] ammoIcons;
        [Tooltip("Off: always on screen. On: fades out a few seconds after the last change.")]
        [SerializeField] private bool fadeWhenIdle = false;
        [SerializeField] private float visibleSeconds = 3f;
        [SerializeField] private float fadeSpeed = 2f;
        [SerializeField] private Color normalColor = new Color(0.85f, 0.85f, 0.8f, 1f);
        [SerializeField] private Color lowColor = new Color(0.9f, 0.3f, 0.25f, 1f);

        private CanvasGroup group;
        private float holdTimer;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = fadeWhenIdle ? 0f : 1f;
        }

        // Fill the text even if the first weapon was equipped before we subscribed.
        private void Start() => Refresh();

        private void OnEnable()
        {
            weapons.StateChanged += Refresh;
            weapons.WeaponChanged += OnWeaponChanged;
        }

        private void OnDisable()
        {
            weapons.StateChanged -= Refresh;
            weapons.WeaponChanged -= OnWeaponChanged;
        }

        private void OnWeaponChanged(Weapon _) => Refresh();

        private void Refresh()
        {
            Weapon weapon = weapons.Current;
            if (weapon == null) // empty hands: nothing to show
            {
                weaponNameText.text = ammoText.text = string.Empty;
                if (reserveText != null) reserveText.text = string.Empty;
                if (ammoIcon != null) ammoIcon.enabled = false;
                return;
            }

            WeaponData data = weapon.Data;
            weaponNameText.text = weapon.IsReloading ? data.displayName.ToUpperInvariant() + "  ·  reloading" : data.displayName.ToUpperInvariant();

            if (data.UsesAmmo)
            {
                int reserve = weapons.Ammo.Get(data.ammoType);
                if (reserveText != null)
                {
                    ammoText.text = weapon.LoadedAmmo.ToString();
                    reserveText.text = "/ " + reserve;
                }
                else ammoText.text = weapon.LoadedAmmo + " / " + reserve;
                // Small magazines (flare gun, 1 round) only turn red when empty.
                bool low = data.magazineSize >= 4 ? weapon.LoadedAmmo <= data.magazineSize / 4 : weapon.LoadedAmmo == 0;
                ammoText.color = low ? lowColor : normalColor;
            }
            else
            {
                ammoText.text = string.Empty;
                if (reserveText != null) reserveText.text = string.Empty;
            }
            if (ammoIcon != null)
            {
                int t = (int)data.ammoType;
                Sprite icon = ammoIcons != null && t < ammoIcons.Length ? ammoIcons[t] : null;
                ammoIcon.sprite = icon;
                ammoIcon.enabled = icon != null;
            }

            holdTimer = visibleSeconds;
        }

        private void Update()
        {
            if (holdTimer > 0f) holdTimer -= Time.deltaTime;

            bool keepVisible = weapons.Current != null && (!fadeWhenIdle || holdTimer > 0f || weapons.IsAiming || weapons.Current.IsReloading);
            float target = keepVisible ? 1f : 0f;
            if (!Mathf.Approximately(group.alpha, target))
                group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.deltaTime);
        }
    }
}
