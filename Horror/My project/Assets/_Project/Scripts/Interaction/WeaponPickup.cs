using HorrorGame.Weapons;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// A weapon lying in the world. E unlocks it in the player's weapon slots, equips it and
    /// adds some spare ammo. Hidden (not destroyed) afterwards, so saves remember it was taken.
    /// If the player already has the weapon, it gives the ammo only.
    /// </summary>
    public class WeaponPickup : Interactable
    {
        [SerializeField] private WeaponData weapon;
        [Tooltip("Spare rounds added to the reserve on pickup (the gun also comes loaded).")]
        [SerializeField] private int bonusAmmo = 6;
        [SerializeField] private AudioClip pickupClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.8f;
        [Tooltip("Shown under the pickup message, e.g. how to use it.")]
        [SerializeField] private string hint = "";

        [SerializeField] private UnityEngine.Events.UnityEvent onTaken;

        private string cachedPrompt;

        public override string GetPrompt(PlayerInteractor who)
        {
            if (cachedPrompt == null) cachedPrompt = weapon != null ? "Take " + weapon.displayName : prompt;
            return cachedPrompt;
        }

        public override bool CanInteract(PlayerInteractor who) => weapon != null;

        public override void Interact(PlayerInteractor who)
        {
            WeaponController weapons = who.GetComponentInChildren<WeaponController>(true);
            if (weapons == null) weapons = who.transform.root.GetComponentInChildren<WeaponController>(true);
            if (weapons == null) return;

            bool alreadyOwned = false;
            foreach (Weapon w in weapons.Weapons)
                if (w != null && w.Data == weapon && w.IsUnlocked) alreadyOwned = true;

            if (!weapons.Unlock(weapon, equip: !alreadyOwned)) return;
            if (bonusAmmo > 0 && weapon.UsesAmmo) weapons.Ammo.Add(weapon.ammoType, HorrorGame.Core.Difficulty.Ammo(bonusAmmo));
            weapons.NotifyStateChanged();

            if (pickupClip != null) AudioSource.PlayClipAtPoint(pickupClip, transform.position, volume);
            string message = alreadyOwned ? "Took " + weapon.displayName + " ammo" : "Picked up the " + weapon.displayName;
            if (!alreadyOwned && !string.IsNullOrEmpty(hint)) message += "  -  " + hint;
            who.ShowMessage(message);
            gameObject.SetActive(false);
            onTaken?.Invoke();
        }
    }
}
