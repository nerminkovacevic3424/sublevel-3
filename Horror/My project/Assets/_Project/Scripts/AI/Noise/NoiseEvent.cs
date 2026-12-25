using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>One noise in the world: where, how far it carries, and what made it.</summary>
    public readonly struct NoiseEvent
    {
        public readonly Vector3 Position;
        /// <summary>Distance (m) at which an enemy with normal hearing can just hear it.</summary>
        public readonly float Radius;
        public readonly NoiseKind Kind;
        public readonly GameObject Source;

        public NoiseEvent(Vector3 position, float radius, NoiseKind kind, GameObject source)
        {
            Position = position;
            Radius = radius;
            Kind = kind;
            Source = source;
        }
    }
}
