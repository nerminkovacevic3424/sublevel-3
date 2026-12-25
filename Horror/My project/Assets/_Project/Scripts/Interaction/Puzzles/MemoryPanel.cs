using System.Collections;
using UnityEngine;

namespace HorrorGame.Interaction
{
    /// <summary>
    /// Watch and repeat: the start button (index -1) plays a pattern on the glowing pads, then
    /// the player presses them in the same order. Each round is longer than the last. The
    /// pattern is random, so it has to be done live, with your back to the room.
    /// </summary>
    public class MemoryPanel : PuzzlePanel
    {
        [SerializeField] private Renderer[] pads;
        [Tooltip("Lit material of each pad.")]
        [SerializeField] private Material[] padLit;
        [SerializeField] private Material padDark;
        [SerializeField] private Renderer[] roundLamps;
        [SerializeField] private Material lampOn;
        [SerializeField] private Material lampOff;
        [Tooltip("Pattern length of each round.")]
        [SerializeField] private int[] rounds = { 3, 4, 5 };
        [SerializeField] private float flashTime = 0.45f;
        [SerializeField] private float gapTime = 0.18f;

        private int[] pattern = new int[0];
        private int round, step;
        private bool showing;
        private Coroutine routine;

        private void OnDisable()
        {
            routine = null;
            showing = false;
        }

        protected override void OnPress(int index, PlayerInteractor who)
        {
            if (showing) return;
            if (index < 0)
            {
                Begin();
                return;
            }
            if (pattern.Length == 0)
            {
                if (who != null) who.ShowMessage("Dark. The start button is below the pads.");
                return;
            }

            if (pattern[step] != index)
            {
                pattern = new int[0];
                round = 0;
                Refresh();
                Mistake(who, "Pattern rejected. It starts over.");
                return;
            }

            PlayPress(Pitch(index));
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Flash(index));
            if (++step < pattern.Length) return;

            round++;
            if (round >= rounds.Length) Solve(who);
            else Begin();
        }

        private void Begin()
        {
            pattern = new int[rounds[Mathf.Min(round, rounds.Length - 1)]];
            for (int i = 0; i < pattern.Length; i++) pattern[i] = Random.Range(0, pads.Length);
            step = 0;
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Show());
        }

        private IEnumerator Show()
        {
            showing = true;
            Refresh();
            yield return new WaitForSeconds(0.7f);
            foreach (int pad in pattern)
            {
                pads[pad].sharedMaterial = padLit[pad];
                PlayPress(Pitch(pad));
                yield return new WaitForSeconds(flashTime);
                pads[pad].sharedMaterial = padDark;
                yield return new WaitForSeconds(gapTime);
            }
            showing = false;
            routine = null;
        }

        private IEnumerator Flash(int pad)
        {
            Refresh();
            pads[pad].sharedMaterial = padLit[pad];
            yield return new WaitForSeconds(0.2f);
            Refresh();
            routine = null;
        }

        private static float Pitch(int pad) => 0.7f + 0.16f * pad;

        protected override void Refresh()
        {
            for (int i = 0; i < pads.Length; i++) pads[i].sharedMaterial = IsSolved ? padLit[i] : padDark;
            for (int i = 0; i < roundLamps.Length; i++) roundLamps[i].sharedMaterial = IsSolved || i < round ? lampOn : lampOff;
        }
    }
}
