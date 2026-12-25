using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// A row of weapon slots above the ammo counter: "1 PISTOL  2 SHOTGUN ...". Owned weapons
    /// show their key and name, the equipped one is highlighted, and slots not found yet are
    /// hidden. Updates only when the weapon or ammo state changes.
    /// </summary>
    public class WeaponSlotsHUD : MonoBehaviour
    {
        [SerializeField] private WeaponController weapons;
        [Tooltip("One label per weapon slot, in slot order.")]
        [SerializeField] private Text[] labels;
        [SerializeField] private Color currentColor = new Color(0.95f, 0.9f, 0.75f, 1f);
        [SerializeField] private Color ownedColor = new Color(0.6f, 0.6f, 0.58f, 0.75f);
        [SerializeField] private Color emptyColor = new Color(0.75f, 0.3f, 0.25f, 0.75f);

        private void OnEnable()
        {
            if (weapons == null) return;
            weapons.StateChanged += Refresh;
            weapons.WeaponChanged += OnWeaponChanged;
        }

        private void OnDisable()
        {
            if (weapons == null) return;
            weapons.StateChanged -= Refresh;
            weapons.WeaponChanged -= OnWeaponChanged;
        }

        private void Start() => Refresh();

        private void OnWeaponChanged(Weapon _) => Refresh();

        private void Refresh()
        {
            if (weapons == null || labels == null) return;
            var list = weapons.Weapons;
            for (int i = 0; i < labels.Length; i++)
            {
                Text label = labels[i];
                if (label == null) continue;
                Weapon w = i < list.Count ? list[i] : null;
                bool owned = w != null && w.IsUnlocked;
                if (label.gameObject.activeSelf != owned) label.gameObject.SetActive(owned);
                if (!owned) continue;

                bool current = i == weapons.CurrentIndex;
                bool empty = w.Data.UsesAmmo && w.LoadedAmmo == 0 && weapons.Ammo.Get(w.Data.ammoType) == 0;
                string text = (i + 1) + " " + w.Data.displayName.ToUpperInvariant();
                if (label.text != text) label.text = text;
                label.color = current ? currentColor : empty ? emptyColor : ownedColor;
                label.fontStyle = current ? FontStyle.Bold : FontStyle.Normal;
            }
        }
    }
}
