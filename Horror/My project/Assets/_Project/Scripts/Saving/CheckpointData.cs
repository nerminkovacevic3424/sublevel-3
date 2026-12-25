using System;
using UnityEngine;

namespace HorrorGame.Saving
{
    /// <summary>
    /// A snapshot of the player at a checkpoint. Plain serializable data so Phase 6 can
    /// write it to a JSON save file with JsonUtility.
    /// </summary>
    [Serializable]
    public class CheckpointData
    {
        public string sceneName;
        public string checkpointId;

        public Vector3 position;
        public float yaw;
        public float pitch;

        public float health;
        public int medkits;
        public float battery;
        public bool flashlightOn;

        public AmmoEntry[] ammo;
        public WeaponEntry[] weapons;
        public int currentWeapon;

        [Serializable]
        public struct AmmoEntry
        {
            public int type;   // HorrorGame.Weapons.AmmoType as int
            public int amount;
        }

        [Serializable]
        public struct WeaponEntry
        {
            public bool unlocked;
            public int loaded;
        }
    }
}
