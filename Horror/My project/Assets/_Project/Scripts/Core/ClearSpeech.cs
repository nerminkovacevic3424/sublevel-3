using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// Speech and menu sounds are heard straight, not through the room: the reverb zones made Dan sound as if he spoke
    /// inside a pipe, and the muffling of a badly hurt player covered his own voice.
    /// </summary>
    public static class ClearSpeech
    {
        /// <summary>Automatic tests record at the listener, which a clear source doesn't pass.</summary>
        public static bool ThroughListener;

        public static void Set(AudioSource source)
        {
            if (source == null) return;
            source.reverbZoneMix = 0f;
            source.bypassReverbZones = true;
            source.bypassEffects = true;
            source.bypassListenerEffects = !ThroughListener;
        }
    }
}
