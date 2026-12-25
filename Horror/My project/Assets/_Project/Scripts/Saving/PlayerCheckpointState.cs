using System;
using System.Collections.Generic;
using HorrorGame.Combat;
using HorrorGame.Healing;
using HorrorGame.Lighting;
using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HorrorGame.Saving
{
    /// <summary>
    /// Captures the player's state into a CheckpointData and applies it again after a reload.
    /// Saves an automatic checkpoint at scene start, so dying before the first checkpoint
    /// restarts the level. Runs after the other player scripts have started.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class PlayerCheckpointState : MonoBehaviour
    {
        [SerializeField] private CharacterController characterController;
        [SerializeField] private PlayerLook look;
        [SerializeField] private Health health;
        [SerializeField] private PlayerMedkits medkits;
        [SerializeField] private Flashlight flashlight;
        [SerializeField] private AmmoInventory ammo;
        [SerializeField] private WeaponController weapons;

        public bool IsAlive => health == null || health.IsAlive;

        private void Start()
        {
            CheckpointData pending = CheckpointManager.ConsumePending();
            if (pending != null && pending.sceneName == SceneManager.GetActiveScene().name)
                Apply(pending);
            else
                SaveCheckpoint("level_start", transform.position, transform.eulerAngles.y, announce: false);
        }

        public void SaveCheckpoint(string id, Vector3 position, float yaw, bool announce)
        {
            CheckpointData data = Capture();
            data.checkpointId = id;
            data.position = position;
            data.yaw = yaw;
            data.pitch = 0f;
            CheckpointManager.Save(data, announce);
        }

        public CheckpointData Capture()
        {
            var data = new CheckpointData
            {
                sceneName = SceneManager.GetActiveScene().name,
                position = transform.position,
                yaw = transform.eulerAngles.y,
                pitch = look != null ? look.Pitch : 0f,
                health = health != null ? health.Current : 0f,
                medkits = medkits != null ? medkits.Count : 0,
                battery = flashlight != null ? flashlight.Charge : 0f,
                flashlightOn = flashlight != null && flashlight.IsOn,
                currentWeapon = weapons != null ? weapons.CurrentIndex : -1,
            };

            if (ammo != null)
            {
                var entries = new List<CheckpointData.AmmoEntry>();
                foreach (AmmoType type in Enum.GetValues(typeof(AmmoType)))
                {
                    if (type == AmmoType.None) continue;
                    entries.Add(new CheckpointData.AmmoEntry { type = (int)type, amount = ammo.Get(type) });
                }
                data.ammo = entries.ToArray();
            }

            if (weapons != null)
            {
                data.weapons = new CheckpointData.WeaponEntry[weapons.Weapons.Count];
                for (int i = 0; i < weapons.Weapons.Count; i++)
                {
                    Weapon w = weapons.Weapons[i];
                    if (w == null) continue;
                    data.weapons[i] = new CheckpointData.WeaponEntry { unlocked = w.IsUnlocked, loaded = w.LoadedAmmo };
                }
            }
            return data;
        }

        public void Apply(CheckpointData data)
        {
            // The CharacterController overrides transform moves unless it is disabled first.
            if (characterController != null) characterController.enabled = false;
            transform.position = data.position;
            if (characterController != null) characterController.enabled = true;
            if (look != null) look.SetView(data.yaw, data.pitch);
            else transform.rotation = Quaternion.Euler(0f, data.yaw, 0f);

            if (health != null) health.SetHealth(data.health);
            if (medkits != null) medkits.SetCount(data.medkits);
            if (flashlight != null) flashlight.SetCharge(data.battery, data.flashlightOn);

            if (ammo != null && data.ammo != null)
                foreach (CheckpointData.AmmoEntry entry in data.ammo)
                    ammo.Set((AmmoType)entry.type, entry.amount);

            if (weapons != null && data.weapons != null)
            {
                for (int i = 0; i < weapons.Weapons.Count && i < data.weapons.Length; i++)
                {
                    Weapon w = weapons.Weapons[i];
                    if (w == null) continue;
                    w.IsUnlocked = data.weapons[i].unlocked;
                    w.SetLoadedAmmo(data.weapons[i].loaded);
                }
                if (data.currentWeapon >= 0) weapons.TryEquip(data.currentWeapon);
                weapons.NotifyStateChanged();
            }
        }
    }
}
