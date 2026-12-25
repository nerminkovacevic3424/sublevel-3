using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Global noise events. Anything can call NoiseSystem.Emit (footsteps, gunshots, a falling
    /// crate); every registered listener is told and decides for itself whether it heard it
    /// (distance, its own hearing, walls in between). No per-frame cost: work happens only
    /// when a noise is made.
    /// In the editor each noise is drawn as a yellow circle in the Scene view for a second.
    /// </summary>
    [NoAutoStaticsCleanup] // statics are reset by hand (RuntimeInitializeOnLoadMethod)
    public static class NoiseSystem
    {
        private static readonly List<INoiseListener> listeners = new List<INoiseListener>();

        /// <summary>Raised after listeners were told (for debug displays or future systems).</summary>
        public static event Action<NoiseEvent> Emitted;

        /// <summary>Draw noise circles in the Scene view (editor only).</summary>
        public static bool DrawInSceneView = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            listeners.Clear();
            Emitted = null;
        }

        public static void Register(INoiseListener listener)
        {
            if (listener != null && !listeners.Contains(listener)) listeners.Add(listener);
        }

        public static void Unregister(INoiseListener listener) => listeners.Remove(listener);

        public static void Emit(Vector3 position, float radius, NoiseKind kind, GameObject source = null)
        {
            if (radius <= 0f) return;
            var noise = new NoiseEvent(position, radius, kind, source);

            // Backwards, so a listener can safely unregister while being told.
            for (int i = listeners.Count - 1; i >= 0; i--)
                if (i < listeners.Count) listeners[i].OnNoise(noise);

            Emitted?.Invoke(noise);

#if UNITY_EDITOR
            if (DrawInSceneView) DrawCircle(position, radius, kind == NoiseKind.Gunshot ? Color.red : Color.yellow);
#endif
        }

#if UNITY_EDITOR
        private static void DrawCircle(Vector3 centre, float radius, Color color)
        {
            const int segments = 24;
            Vector3 previous = centre + new Vector3(radius, 0.05f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float a = i * Mathf.PI * 2f / segments;
                Vector3 next = centre + new Vector3(Mathf.Cos(a) * radius, 0.05f, Mathf.Sin(a) * radius);
                Debug.DrawLine(previous, next, color, 1f);
                previous = next;
            }
        }
#endif
    }
}
