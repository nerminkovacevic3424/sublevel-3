using System;
using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.Weapons
{
    /// <summary>
    /// Reserve ammo the player carries (not what's loaded in each gun).
    /// Starting amounts and carry limits are set in the Inspector. Nothing refills
    /// automatically: ammo only comes from pickups. Phase 5's inventory will build on this.
    /// </summary>
    public class AmmoInventory : MonoBehaviour
    {
        [Serializable]
        public class AmmoSlot
        {
            public AmmoType type = AmmoType.Pistol;
            public int startAmount = 16;
            public int maxCarry = 40;
        }

        [SerializeField] private AmmoSlot[] slots =
        {
            new AmmoSlot { type = AmmoType.Pistol, startAmount = 16, maxCarry = 40 },
            new AmmoSlot { type = AmmoType.Shells, startAmount = 4, maxCarry = 16 }
        };

        /// <summary>Raised with the ammo type and its new reserve count.</summary>
        public event Action<AmmoType, int> AmmoChanged;

        private readonly Dictionary<AmmoType, int> counts = new Dictionary<AmmoType, int>();
        private readonly Dictionary<AmmoType, int> limits = new Dictionary<AmmoType, int>();

        private void Awake()
        {
            foreach (AmmoSlot slot in slots)
            {
                limits[slot.type] = Mathf.Max(0, slot.maxCarry);
                counts[slot.type] = Mathf.Clamp(slot.startAmount, 0, limits[slot.type]);
            }
        }

        public int Get(AmmoType type) => counts.TryGetValue(type, out int c) ? c : 0;
        public int GetMax(AmmoType type) => limits.TryGetValue(type, out int m) ? m : 0;

        /// <summary>Adds up to the carry limit. Returns how many were actually added.</summary>
        public int Add(AmmoType type, int amount)
        {
            if (type == AmmoType.None || amount <= 0) return 0;
            int current = Get(type);
            int added = Mathf.Min(amount, GetMax(type) - current);
            if (added <= 0) return 0;

            counts[type] = current + added;
            AmmoChanged?.Invoke(type, counts[type]);
            return added;
        }

        /// <summary>Removes up to the requested amount. Returns how many were actually taken.</summary>
        public int Take(AmmoType type, int amount)
        {
            if (type == AmmoType.None || amount <= 0) return 0;
            int current = Get(type);
            int taken = Mathf.Min(amount, current);
            if (taken <= 0) return 0;

            counts[type] = current - taken;
            AmmoChanged?.Invoke(type, counts[type]);
            return taken;
        }

        /// <summary>Sets a count directly (used by the save system in Phase 6).</summary>
        public void Set(AmmoType type, int amount)
        {
            counts[type] = Mathf.Clamp(amount, 0, GetMax(type));
            AmmoChanged?.Invoke(type, counts[type]);
        }
    }
}
