using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>Picks clips in a shuffled order: each is heard once before any comes back, never twice in a row.</summary>
    public sealed class ClipBag
    {
        private AudioClip[] from;
        private int[] order = new int[0];
        private int at;

        public AudioClip Next(AudioClip[] clips)
        {
            if (clips == null || clips.Length == 0) return null;
            if (clips != from || order.Length != clips.Length)
            {
                from = clips;
                order = new int[clips.Length];
                for (int i = 0; i < order.Length; i++) order[i] = i;
                at = order.Length;
            }
            if (at >= order.Length)
            {
                int last = order[order.Length - 1];
                for (int i = order.Length - 1; i > 0; i--)
                {
                    int j = Random.Range(0, i + 1);
                    (order[i], order[j]) = (order[j], order[i]);
                }
                if (order.Length > 1 && order[0] == last) (order[0], order[1]) = (order[1], order[0]);
                at = 0;
            }
            return clips[order[at++]];
        }
    }
}
