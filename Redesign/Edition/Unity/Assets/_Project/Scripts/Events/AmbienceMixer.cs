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
        private AudioLowPassFilter chamber;
        private float baseVolume;
        private float factor = 1f;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            baseVolume = source.volume;
            var filter=gameObject.GetComponent<AudioLowPassFilter>();
            if(!filter) filter=gameObject.AddComponent<AudioLowPassFilter>();
            chamber=filter;
            chamber.lowpassResonanceQ=1.05f;
        }

        public void Duck(Object requester, float multiplier) => requests[requester] = Mathf.Clamp01(multiplier);

        public void Release(Object requester) => requests.Remove(requester);

        private void Update()
        {
            float wanted = 1f;
            foreach (float m in requests.Values) wanted = Mathf.Min(wanted, m);
            float before = source.volume;
            factor = Mathf.MoveTowards(factor, wanted, fadeSpeed * Time.deltaTime);
            // Slow mechanical resonance opens and recedes independently of the voice bus.
            float cycle = Mathf.Sin(Time.time*.29f+.7f*Mathf.Sin(Time.time*.43f));
            chamber.cutoffFrequency=Mathf.Lerp(920f,5900f,.5f+.5f*cycle);
            source.pitch=.93f+.015f*Mathf.Sin(Time.time*.39f);
            float volume = baseVolume * factor * UI.SubtitleUI.Hush;
            if (!Mathf.Approximately(before, volume)) source.volume = volume;
        }
    }
}
