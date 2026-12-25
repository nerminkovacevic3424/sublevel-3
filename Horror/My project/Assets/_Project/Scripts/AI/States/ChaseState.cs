using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Runs at the player, updating the path a few times a second. Keeps tracking you for a
    /// moment after losing sight (so it follows you round corners), then heads for the last
    /// place it knew you were; after loseSightTime without seeing you it starts searching.
    /// Attacks when in range.
    /// </summary>
    public sealed class ChaseState : EnemyState
    {
        private float repathTimer;
        private float lostTimer;
        private float nextCall;

        public ChaseState(EnemyBrain brain) : base(brain) { }

        public override string Name => "Chase";
        public override bool IsCalm => false;

        public override void Enter()
        {
            repathTimer = 0f;
            lostTimer = 0f;
            brain.Audio?.PlayAlert();
            brain.Body?.SetAlert(true);
            if (Data.callForHelpRadius > 0f && Time.time >= nextCall)
            {
                nextCall = Time.time + 15f;
                NoiseSystem.Emit(Transform.position, Data.callForHelpRadius, NoiseKind.Gunshot, brain.gameObject);
            }
        }

        public override void Tick(float deltaTime)
        {
            PlayerTarget target = PlayerTarget.Current;
            if (target == null || !target.IsAlive)
            {
                brain.ChangeState(CalmState);
                return;
            }

            if (Senses.CanSeePlayer) lostTimer = 0f;
            else lostTimer += deltaTime;

            if (lostTimer <= Data.trackingGrace) brain.LastKnownPlayerPosition = target.Position;

            if (lostTimer >= Data.loseSightTime)
            {
                brain.Search.Begin(brain.LastKnownPlayerPosition);
                brain.ChangeState(brain.Search);
                return;
            }

            Vector3 toTarget = target.Position - Transform.position;
            toTarget.y = 0f;
            float distance = toTarget.magnitude;

            // It knows which locker: straight there, and out you come.
            if (target.IsHidden && Senses.SawHiding)
            {
                Vector3 door = target.Hiding.Spot.Exit.position;
                brain.LastKnownPlayerPosition = door;
                Vector3 toDoor = door - Transform.position;
                toDoor.y = 0f;
                if (toDoor.magnitude < Data.attackRange + 0.6f)
                {
                    brain.Audio?.PlayAttack();
                    brain.Body?.PlayAttack(Data.attackWindup);
                    brain.NextAttackTime = Time.time + Data.attackCooldown + 1f; // a moment to get away
                    target.Hiding.DragOut(brain.gameObject);
                    return;
                }
            }

            if (distance <= Data.attackRange && lostTimer <= Data.trackingGrace && Time.time >= brain.NextAttackTime &&
                Senses.HasClearReach(target.Center)) // never through a door or a wall
            {
                brain.ChangeState(brain.Attack);
                return;
            }

            repathTimer -= deltaTime;
            if (repathTimer <= 0f)
            {
                repathTimer = Data.repathInterval;
                brain.MoveTo(brain.LastKnownPlayerPosition, run: true);
            }

            if (distance < Data.attackRange * 2f) brain.FaceTowards(target.Position, deltaTime);
        }

        public override void Exit() => brain.Body?.SetAlert(false);
    }
}
