using System.Collections.Generic;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>
    /// Sits on the scene's base ambience source (the facility hum). Audio zones ask it to duck
    /// (turn down) while the player is inside them; the quietest request wins, and the volume
    /// glides there instead of jumping.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class AmbienceMixer : MonoBehaviour
    {
        [SerializeField] private float fadeSpeed = 0.5f;

        private readonly Dictionary<Object, float> requests = new Dictionary<Object, float>();
        private AudioSource source;
        private float baseVolume;
        private float factor = 1f;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            baseVolume = source.volume;
        }

        public void Duck(Object requester, float multiplier) => requests[requester] = Mathf.Clamp01(multiplier);

        public void Release(Object requester) => requests.Remove(requester);

        private void Update()
        {
            float wanted = 1f;
            foreach (float m in requests.Values) wanted = Mathf.Min(wanted, m);
            float before = source.volume;
            factor = Mathf.MoveTowards(factor, wanted, fadeSpeed * Time.deltaTime);
            float volume = baseVolume * factor * UI.SubtitleUI.Hush;
            if (!Mathf.Approximately(before, volume)) source.volume = volume;
        }
    }
}
