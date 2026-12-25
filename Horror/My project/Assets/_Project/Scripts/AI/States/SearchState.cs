using System.Collections.Generic;
using HorrorGame.Interaction;
using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Lost you: runs to where you were last known to be, then walks to random spots nearby,
    /// pausing to look around. While hunting a glimpse is enough to resume the chase, and noises
    /// pull it towards them. Gives up after searchDuration and goes back to wandering (or
    /// settles where it is, if it doesn't wander).
    /// </summary>
    public sealed class SearchState : EnemyState
    {
        private Vector3 origin;
        private float timer;
        private float pause;
        private bool moving;
        private bool checkedSpot;
        private HidingSpot checking;
        private int locksLeft;
        private readonly List<HidingSpot> done = new List<HidingSpot>();

        public SearchState(EnemyBrain brain) : base(brain) { }

        public override string Name => "Search";

        public void Begin(Vector3 lastKnownPosition) => origin = lastKnownPosition;

        public override void Enter()
        {
            timer = Data.searchDuration;
            moving = true;
            checkedSpot = false;
            checking = null;
            locksLeft = 3;
            done.Clear();
            brain.Body?.SetAlert(true);
            brain.MoveTo(origin, run: true);
        }

        public override void Tick(float deltaTime)
        {
            if (Senses.Awareness >= 1f || (Senses.CanSeePlayer && Senses.Awareness >= Data.suspiciousAwareness))
            {
                brain.LastKnownPlayerPosition = Senses.LastSeenPosition;
                brain.ChangeState(brain.Chase);
                return;
            }

            if (Senses.TryConsumeNoise(out Vector3 noise, out _))
            {
                origin = noise;
                moving = true;
                timer = Mathf.Max(timer, Data.searchDuration * 0.5f);
                brain.MoveTo(noise, run: true);
            }

            timer -= deltaTime;
            if (timer <= 0f)
            {
                brain.ChangeState(CalmState);
                return;
            }

            if (moving)
            {
                if (brain.HasArrived || brain.PathFailed)
                {
                    moving = false;
                    pause = Random.Range(0.8f, 2f);
                    brain.Stop();
                    if (checking != null) Open(checking);
                }
                return;
            }

            Transform.Rotate(0f, Mathf.Sin(Time.time * 1.7f) * 120f * deltaTime, 0f);
            pause -= deltaTime;
            if (pause > 0f) return;

            if (Data.checksLockers)
            {
                if (locksLeft > 0 && NextLocker(out HidingSpot next1))
                {
                    locksLeft--;
                    checking = next1;
                    done.Add(next1);
                    timer = Mathf.Max(timer, 9f);
                    moving = true;
                    brain.MoveTo(next1.Exit.position, run: false);
                    return;
                }
            }
            // Sometimes it comes right up to where you are hiding, listens, and goes away again.
            PlayerTarget player = PlayerTarget.Current;
            if (!Data.checksLockers && !checkedSpot && player != null && player.IsHidden && (player.Position - Transform.position).sqrMagnitude < 100f)
            {
                checkedSpot = true;
                if (Random.value < 0.6f)
                {
                    brain.MoveTo(player.Hiding.Spot.Exit.position, run: false);
                    timer = Mathf.Max(timer, 5f);
                    moving = true;
                    return;
                }
            }

            if (brain.TryRandomPoint(origin, Data.searchRadius, out Vector3 next))
            {
                brain.MoveTo(next, run: false);
                moving = true;
            }
            else pause = 1f;
        }

        /// <summary>The nearest hiding place it has not looked at yet, within reach of where it lost the player.</summary>
        private bool NextLocker(out HidingSpot best)
        {
            best = null;
            float nearest = 100f;
            foreach (HidingSpot h in HidingSpot.All)
            {
                float d = (h.Exit.position - Transform.position).sqrMagnitude;
                if (d < nearest && !done.Contains(h) && (h.Exit.position - origin).sqrMagnitude < 144f) { nearest = d; best = h; }
            }
            return best != null;
        }

        /// <summary>A knock on the door. Now and then it does not stop at a knock.</summary>
        private void Open(HidingSpot spot)
        {
            checking = null;
            if ((spot.Exit.position - Transform.position).sqrMagnitude > 4f) return;
            pause = 2.2f;
            AudioClip[] bangs = Data.attackClips;
            var hunter = brain.GetComponent<Hunter>();
            spot.Knock(hunter != null ? hunter.KnockClip : bangs != null && bangs.Length > 0 ? bangs[0] : null);
            PlayerTarget player = PlayerTarget.Current;
            if (!spot.Occupied || player == null || !player.IsHidden) return;
            if (player.TryGetComponent(out Player.PlayerLook look)) look.AddShake(0.45f);
            if (player.TryGetComponent(out Fear.PlayerFear fear)) fear.AddFear(25f);
            if (Random.value >= Core.Difficulty.FindChance) return;
            Senses.SawHiding = true;
            Senses.Alert(player.Position);
        }

        public override void Exit() => brain.Body?.SetAlert(false);
    }
}
