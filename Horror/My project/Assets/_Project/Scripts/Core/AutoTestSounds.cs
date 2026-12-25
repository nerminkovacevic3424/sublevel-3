using System.Collections;
using System.Linq;
using System.Reflection;
using HorrorGame.Combat;
using HorrorGame.Interaction;
using HorrorGame.Player;
using HorrorGame.Story;
using HorrorGame.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HorrorGame.Core
{
    /// <summary>Doors, menu buttons and voices: the right recordings, really played, and speech without any filter.</summary>
    internal static class AutoTestSounds
    {
        private static T Field<T>(object o, string name) where T : class => o.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(o) as T;

        /// <summary>In the main menu, with the difficulty buttons open.</summary>
        internal static IEnumerator Menu()
        {
            MenuButtonFX[] all = Object.FindObjectsByType<MenuButtonFX>(FindObjectsInactive.Include);
            int silent = all.Count(b => Field<AudioSource>(b, "audioSource") == null || Field<AudioClip>(b, "clickClip") == null || Field<AudioClip>(b, "hoverClip") == null);
            MenuButtonFX any = all.First(b => b.isActiveAndEnabled && b.GetComponentInParent<CanvasGroup>().interactable);
            int before = MenuButtonFX.Clicks;
            any.OnPointerDown(new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left });
            yield return null;
            AudioSource source = Field<AudioSource>(any, "audioSource");
            AutoTestChecks.Result(silent == 0 && MenuButtonFX.Clicks == before + 1 && source.isPlaying && source.isActiveAndEnabled,
                $"Menu sounds: {all.Length} buttons, {silent} without a sound; pressing {any.name} plays {Field<AudioClip>(any, "clickClip").name}: {source.isPlaying}");
        }

        internal static IEnumerator Doors(PlayerMotor motor)
        {
            Door[] doors = Object.FindObjectsByType<Door>(FindObjectsInactive.Include);
            int old = doors.Count(d => { AudioClip o = Field<AudioClip>(d, "openClip"), c = Field<AudioClip>(d, "closeClip"); return o == null || c == null || Field<AudioSource>(d, "audioSource") == null; });
            string kinds = string.Join(", ", doors.GroupBy(d => Field<AudioClip>(d, "openClip").name).OrderBy(g => g.Key).Select(g => $"{g.Key} x{g.Count()}"));
            AutoTestChecks.Result(old == 0 && doors.Select(d => Field<AudioClip>(d, "closeClip")).Distinct().Count() >= 8, $"Door sounds: {doors.Length} doors, {old} without a sound: {kinds}");
            Door door = doors.First(d => d.isActiveAndEnabled && !d.IsLocked && !d.IsOpen && Field<AudioClip>(d, "openClip").name.StartsWith("Hinge"));
            AudioSource source = Field<AudioSource>(door, "audioSource");
            door.SetOpen(true, motor.transform.position);
            yield return new WaitForSeconds(0.1f);
            bool open = source.isPlaying;
            yield return new WaitForSeconds(1.5f);
            door.SetOpen(false, motor.transform.position);
            float t = 0f;
            Transform panel = Field<Transform>(door, "panel");
            Quaternion last = panel.localRotation;
            float still = 0f;
            yield return null;
            for (; t < 2f; t += Time.deltaTime) { if (Quaternion.Angle(last, panel.localRotation) > 0.02f) still = t; last = panel.localRotation; yield return null; }
            AutoTestChecks.Result(open && still > 0.7f && still < 1.05f, $"Door sounds: {door.name} plays when it opens={open}, shuts after {still:0.00} s (the slam is at 0.84 s)");
        }

        /// <summary>In a room with an echo, nearly dead: the voices must not pass through either.</summary>
        internal static IEnumerator Voices(PlayerMotor motor)
        {
            bool Clear(AudioSource s) => s != null && s.bypassReverbZones && s.bypassListenerEffects && s.reverbZoneMix <= 0f && s.GetComponent<AudioLowPassFilter>() == null;
            AudioSource bark = Field<AudioSource>(motor.GetComponentInChildren<PlayerVoice>(true), "source"), story = Field<AudioSource>(Object.FindAnyObjectByType<SubtitleUI>(FindObjectsInactive.Include), "source");
            IntroSequence[] films = Object.FindObjectsByType<IntroSequence>(FindObjectsInactive.Include).Where(f => f.isActiveAndEnabled).ToArray();
            int muddy = films.Count(f => !Clear(Field<AudioSource>(f, "voice")));
            var health = motor.GetComponent<Health>();
            health.Invulnerable = false;
            health.TakeDamage(new DamageInfo { Amount = health.Max * 0.9f });
            yield return new WaitForSeconds(1.2f);
            var ear = Object.FindAnyObjectByType<AudioListener>().GetComponent<AudioLowPassFilter>();
            AutoTestChecks.Result(Clear(bark) && Clear(story) && muddy == 0 && ear.cutoffFrequency < 8000f,
                $"Voices are clear: shouts={Clear(bark)}, story={Clear(story)}, cutscenes {films.Length - muddy}/{films.Length}, while the world is muffled at {ear.cutoffFrequency:0} Hz");
            health.Heal(health.Max);
            health.Invulnerable = true;
        }
    }
}
