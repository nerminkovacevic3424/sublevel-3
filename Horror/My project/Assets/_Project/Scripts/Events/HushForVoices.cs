using UnityEngine;
using HorrorGame.UI;

namespace HorrorGame.Events
{
    /// <summary>Turns this object's sound down while somebody speaks (the wind in the forest).</summary>
    [RequireComponent(typeof(AudioSource))]
    public class HushForVoices : MonoBehaviour
    {
        private AudioSource source;
        private float full;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            full = source.volume;
        }

        private void Update() => source.volume = full * SubtitleUI.Hush;
    }
}
