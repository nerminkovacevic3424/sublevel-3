using UnityEngine;

namespace HorrorGame.Combat
{
    /// <summary>Everything a damageable thing needs to know about one hit.</summary>
    public struct DamageInfo
    {
        public float Amount;
        public Vector3 Point;
        public Vector3 Normal;
        public Vector3 Direction;
        public float Force;
        public GameObject Source;

        public DamageInfo(float amount, Vector3 point, Vector3 normal, Vector3 direction, float force, GameObject source)
        {
            Amount = amount;
            Point = point;
            Normal = normal;
            Direction = direction;
            Force = force;
            Source = source;
        }
    }
}
