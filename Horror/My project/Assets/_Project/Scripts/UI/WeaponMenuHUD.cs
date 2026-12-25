using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// The weapon selector: a row of cards above the ammo counter, one per weapon you own,
    /// each with its slot key, a silhouette of the weapon and its ammo (loaded / reserve).
    /// The equipped card is lifted, brighter and underlined in red; weapons with no ammo at
    /// all turn red. The row is fully visible for a few seconds after you switch, reload or
    /// pick something up, then dims (it never disappears).
    /// Updates only on weapon events; the fade is the only per-frame work.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class WeaponMenuHUD : MonoBehaviour
    {
        [SerializeField] private WeaponController weapons;
        [Tooltip("One card per weapon slot, in slot order. Its first child (the body) is what lifts.")]
        [SerializeField] private RectTransform[] cards;
        [SerializeField] private Image[] backgrounds;
        [SerializeField] private Image[] icons;
        [SerializeField] private Image[] accents;
        [SerializeField] private Text[] keys;
        [SerializeField] private Text[] ammoTexts;

        [SerializeField] private Color currentIcon = new Color(1f, 0.96f, 0.88f, 1f);
        [SerializeField] private Color ownedIcon = new Color(0.7f, 0.68f, 0.64f, 0.8f);
        [SerializeField] private Color emptyIcon = new Color(0.85f, 0.25f, 0.2f, 0.85f);
        [SerializeField] private Color currentBackground = new Color(0.25f, 0.04f, 0.03f, 0.85f);
        [SerializeField] private Color ownedBackground = new Color(0.03f, 0.03f, 0.03f, 0.6f);
        [SerializeField] private float lift = 8f;
        [SerializeField] private float visibleSeconds = 3f;
        [SerializeField, Range(0f, 1f)] private float idleAlpha = 0.4f;
        [SerializeField] private float fadeSpeed = 2.5f;

        private CanvasGroup group;
        private float holdTimer;
        private Vector2[] restPositions;
        private RectTransform[] bodies;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            int n = cards != null ? cards.Length : 0;
            restPositions = new Vector2[n];
            bodies = new RectTransform[n];
            for (int i = 0; i < n; i++)
            {
                if (cards[i] == null) continue;
                bodies[i] = cards[i].childCount > 0 ? (RectTransform)cards[i].GetChild(0) : cards[i];
                restPositions[i] = bodies[i].anchoredPosition;
            }
        }

        private void OnEnable()
        {
            if (weapons == null) return;
            weapons.StateChanged += OnStateChanged;
            weapons.WeaponChanged += OnWeaponChanged;
        }

        private void OnDisable()
        {
            if (weapons == null) return;
            weapons.StateChanged -= OnStateChanged;
            weapons.WeaponChanged -= OnWeaponChanged;
        }

        private void Start()
        {
            Refresh();
            holdTimer = visibleSeconds;
        }

        private void OnWeaponChanged(Weapon _)
        {
            holdTimer = visibleSeconds;
            Refresh();
        }

        private void OnStateChanged() => Refresh();

        private void Refresh()
        {
            if (weapons == null || cards == null) return;
            var list = weapons.Weapons;
            int shown = 0;
            for (int i = 0; i < cards.Length; i++)
            {
                if (cards[i] == null) continue;
                Weapon w = i < list.Count ? list[i] : null;
                bool owned = w != null && w.IsUnlocked;
                if (cards[i].gameObject.activeSelf != owned) cards[i].gameObject.SetActive(owned);
                if (!owned) continue;

                bool current = i == weapons.CurrentIndex;
                int reserve = w.Data.UsesAmmo ? weapons.Ammo.Get(w.Data.ammoType) : 0;
                bool empty = w.Data.UsesAmmo && w.LoadedAmmo == 0 && reserve == 0;

                bodies[i].anchoredPosition = restPositions[i] + new Vector2(0f, current ? lift : 0f);
                if (Has(icons, i)) icons[i].color = empty ? emptyIcon : current ? currentIcon : ownedIcon;
                if (Has(backgrounds, i)) backgrounds[i].color = current ? currentBackground : ownedBackground;
                if (Has(accents, i)) accents[i].enabled = current;
                if (Has(keys, i)) keys[i].color = current ? currentIcon : ownedIcon;
                if (Has(ammoTexts, i))
                {
                    string text = w.Data.UsesAmmo ? w.LoadedAmmo + " | " + reserve : "--";
                    if (ammoTexts[i].text != text) ammoTexts[i].text = text;
                    ammoTexts[i].color = empty ? emptyIcon : current ? currentIcon : ownedIcon;
                }
                shown++;
            }
        }

        private static bool Has<T>(T[] array, int i) where T : Object => array != null && i < array.Length && array[i] != null;

        private void Update()
        {
            if (holdTimer > 0f) holdTimer -= Time.deltaTime;
            bool full = holdTimer > 0f || (weapons != null && weapons.Current != null && weapons.Current.IsReloading);
            float target = full ? 1f : idleAlpha;
            if (!Mathf.Approximately(group.alpha, target))
                group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.deltaTime);
        }
    }
}
