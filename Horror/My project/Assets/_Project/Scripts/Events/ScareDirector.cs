using System.Collections;
using System.Collections.Generic;
using HorrorGame.AI;
using HorrorGame.Fear;
using HorrorGame.Interaction;
using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>
    /// Small, unplanned scares while nothing else is going on: steps that follow and stop when you
    /// do, a knock on the door you just passed, a locker that shakes, a lamp that dies overhead, a
    /// breath behind you. At irregular, long intervals, never in a fight, soon after another scare
    /// or during a radio call, and never the same one twice in a row. Different in every game.
    /// </summary>
    public class ScareDirector : MonoBehaviour
    {
        [Tooltip("Random seconds of quiet before the next one.")]
        [SerializeField] private Vector2 interval = new Vector2(80f, 190f);
        [Tooltip("Not within this many seconds of a scripted scare.")]
        [SerializeField] private float afterScare = 45f;
        [SerializeField] private AudioSource source; // 3D, moved around
        [SerializeField] private AudioClip[] steps;
        [SerializeField] private AudioClip[] knocks;
        [SerializeField] private AudioClip[] rattles;
        [SerializeField] private AudioClip[] lampClips;
        [SerializeField] private BehindYou behind;
        [Tooltip("The breath behind you can happen this many times in one game.")]
        [SerializeField] private int behindLimit = 2;

        private float next;
        private int last = -1, behindCount;
        private readonly Blackout blackout = new Blackout();
        private readonly List<int> order = new List<int>();

        private void Start() => next = Time.time + Random.Range(interval.x, interval.y);

        private void OnDisable() => blackout.Off();

        private void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 5f;
            PlayerTarget player = PlayerTarget.Current;
            if (player == null || !player.IsAlive || player.IsHidden || SubtitleUI.IsBusy) return;
            if (MusicDirector.Level != MusicDirector.Danger.Calm || Time.time < ScareEvent.LastTime + afterScare) return;
            if (Any(player)) next = Time.time + Random.Range(interval.x, interval.y);
        }

        /// <summary>Plays one that is possible here and now. False if none is.</summary>
        public bool Any(PlayerTarget player)
        {
            order.Clear();
            for (int i = 0; i < 5; i++) order.Insert(Random.Range(0, order.Count + 1), i);
            foreach (int i in order)
                if (i != last && Try(i, player)) { last = i; SoundGate.Hush(15f); return true; }
            return false;
        }

        public bool Try(int which, PlayerTarget player)
        {
            switch (which)
            {
                case 0: if (player.Velocity.magnitude < 1f || steps.Length == 0) return false; StartCoroutine(Steps(player)); return true;
                case 1: return Knock(player);
                case 2: return Rattle(player);
                case 3: return Lamp(player);
                default:
                    if (behind == null || behindCount >= behindLimit) return false;
                    behindCount++;
                    behind.PlayScare();
                    return true;
            }
        }

        /// <summary>In step with the player, a little late, a little further on after they stop.</summary>
        private IEnumerator Steps(PlayerTarget player)
        {
            float moved = 0f;
            int left = Random.Range(7, 12);
            for (float end = Time.time + 14f; Time.time < end && left > 0;)
            {
                float speed = player.Velocity.magnitude;
                moved += speed * Time.deltaTime;
                if (speed < 0.3f)
                {
                    yield return new WaitForSeconds(0.35f);
                    Step(player, 0.55f); // the one that gives it away
                    break;
                }
                if (moved > 1.7f)
                {
                    moved = 0f;
                    left--;
                    yield return new WaitForSeconds(0.17f);
                    Step(player, 0.4f);
                }
                yield return null;
            }
        }

        private void Step(PlayerTarget player, float volume)
        {
            Vector3 back = -player.EyeForward;
            back.y = 0f;
            At(player.Position + back.normalized * 3.2f, steps[Random.Range(0, steps.Length)], volume, 0.85f);
        }

        private bool Knock(PlayerTarget player)
        {
            Door nearest = null;
            float best = 7f * 7f;
            foreach (Door d in FindObjectsByType<Door>())
            {
                float distance = (d.transform.position - player.Position).sqrMagnitude;
                // Best on a door behind them.
                if (distance < 4f || distance > best || d.IsOpen || Vector3.Dot(d.transform.position - player.Position, player.EyeForward) > 0.5f) continue;
                best = distance;
                nearest = d;
            }
            if (nearest == null || knocks.Length == 0) return false;
            At(nearest.transform.position + Vector3.up * 1.2f, knocks[Random.Range(0, knocks.Length)], 0.9f, 1f);
            Fear(player, 12f);
            return true;
        }

        private bool Rattle(PlayerTarget player)
        {
            HidingSpot nearest = null;
            float best = 7f * 7f;
            foreach (HidingSpot h in FindObjectsByType<HidingSpot>())
            {
                float distance = (h.transform.position - player.Position).sqrMagnitude;
                if (!h.Slats || distance > best || Physics.Linecast(player.EyePosition, h.Exit.position + Vector3.up * 1.4f, 1, QueryTriggerInteraction.Ignore)) continue;
                best = distance;
                nearest = h;
            }
            if (nearest == null || rattles.Length == 0) return false;
            nearest.Rattle(rattles[Random.Range(0, rattles.Length)]);
            Fear(player, 18f);
            return true;
        }

        private bool Lamp(PlayerTarget player)
        {
            StartCoroutine(Dark(player));
            return true;
        }

        private IEnumerator Dark(PlayerTarget player)
        {
            for (int i = 0; i < 2; i++)
            {
                blackout.On(player.Position, 9f, 0.12f);
                At(player.EyePosition + Vector3.up, lampClips.Length > 0 ? lampClips[Random.Range(0, lampClips.Length)] : null, 0.5f, 1f);
                yield return new WaitForSeconds(0.12f);
                blackout.Off();
                yield return new WaitForSeconds(0.2f);
            }
            blackout.On(player.Position, 9f, 2.6f);
            Fear(player, 15f);
            yield return new WaitForSeconds(2.6f);
            blackout.Off();
        }

        private void At(Vector3 place, AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            source.transform.position = place;
            source.pitch = pitch * Random.Range(0.95f, 1.05f);
            source.PlayOneShot(clip, volume);
        }

        private static void Fear(PlayerTarget player, float amount)
        {
            if (player.TryGetComponent(out PlayerFear fear)) fear.AddFear(amount);
        }
    }
}
