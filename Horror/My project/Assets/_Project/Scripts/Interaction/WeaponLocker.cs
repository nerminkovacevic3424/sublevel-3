using System;
using System.Collections.Generic;
using HorrorGame.Saving;
using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>Where the guns go when they are taken away. What was taken is part of the save, so it can't be lost.</summary>
    public class WeaponLocker : Interactable, ISaveable
    {
        [Serializable] private class Content { public List<int> weapons = new List<int>(), loaded = new List<int>(), types = new List<int>(), amounts = new List<int>(); public int current = -1; public bool full; }

        [SerializeField] private GameObject shownWhileFull;
        [SerializeField] private AudioClip takeClip;
        [SerializeField] private UnityEvent onTaken;

        private Content held = new Content();

        public bool IsFull => held.full;

        private void Start() => Refresh();

        public void Confiscate(WeaponController from)
        {
            if (held.full) return;
            held = new Content { full = true, current = from.CurrentIndex };
            for (int i = 0; i < from.Weapons.Count; i++)
            {
                Weapon w = from.Weapons[i];
                if (w == null || !w.IsUnlocked) continue;
                held.weapons.Add(i);
                held.loaded.Add(w.LoadedAmmo);
            }
            foreach (AmmoType type in Enum.GetValues(typeof(AmmoType)))
            {
                if (type == AmmoType.None || from.Ammo.Get(type) == 0) continue;
                held.types.Add((int)type);
                held.amounts.Add(from.Ammo.Get(type));
                from.Ammo.Set(type, 0);
            }
            from.Disarm();
            Refresh();
        }

        public override bool CanInteract(PlayerInteractor who) => held.full;

        public override void Interact(PlayerInteractor who)
        {
            if (!held.full) return;
            var to = who.transform.root.GetComponentInChildren<WeaponController>(true);
            held.full = false;
            for (int i = 0; i < held.weapons.Count; i++)
            {
                Weapon w = to.Weapons[held.weapons[i]];
                w.IsUnlocked = true;
                w.SetLoadedAmmo(held.loaded[i]);
            }
            for (int i = 0; i < held.types.Count; i++) to.Ammo.Add((AmmoType)held.types[i], held.amounts[i]);
            if (held.weapons.Count > 0) to.TryEquip(held.weapons.Contains(held.current) ? held.current : held.weapons[0]);
            to.NotifyStateChanged();
            if (takeClip != null) AudioSource.PlayClipAtPoint(takeClip, transform.position);
            who.ShowMessage("You have your guns back");
            Refresh();
            onTaken?.Invoke();
        }

        private void Refresh() { if (shownWhileFull != null) shownWhileFull.SetActive(held.full); }

        public string CaptureState() => JsonUtility.ToJson(held);

        public void RestoreState(string state)
        {
            if (!string.IsNullOrEmpty(state)) held = JsonUtility.FromJson<Content>(state) ?? new Content();
            Refresh();
        }
    }
}
