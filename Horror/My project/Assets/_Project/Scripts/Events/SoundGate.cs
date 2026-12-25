using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>
    /// Keeps the facility quiet. Whoever wants to make an unprompted noise (a calm monster, a far-off
    /// bang, a creak) asks first; after one has sounded, the others wait. Silence is what makes the
    /// next sound frightening.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SoundGate
    {
        public enum Kind { Ambient, Hunt }

        private static readonly float[] next = new float[2];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => next[0] = next[1] = 0f;

        /// <summary>May a sound of this kind play now? If so, the next has to wait this long.</summary>
        public static bool TryTake(Kind kind, float seconds)
        {
            // Time.time keeps running across scene loads, so nothing gets stuck.
            if (Time.time < next[(int)kind]) return false;
            next[(int)kind] = Time.time + seconds;
            return true;
        }

        /// <summary>Hold back all ambient noises for a while (after a scare, during a radio call).</summary>
        public static void Hush(float seconds) => next[0] = Mathf.Max(next[0], Time.time + seconds);
    }
}
