using UnityEngine;

namespace HorrorGame.Lighting
{
    /// <summary>
    /// Remembers a lamp's original brightness and reach, so a builder can brighten the level any
    /// number of times without the changes piling up. Does nothing in the game.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LampBase : MonoBehaviour
    {
        [SerializeField] private float intensity;
        [SerializeField] private float range;

        public void Remember(Light lamp)
        {
            intensity = lamp.intensity;
            range = lamp.range;
        }

        public void Apply(Light lamp, float brightness, float reach)
        {
            lamp.intensity = intensity * brightness;
            lamp.range = range * reach;
        }
    }
}
