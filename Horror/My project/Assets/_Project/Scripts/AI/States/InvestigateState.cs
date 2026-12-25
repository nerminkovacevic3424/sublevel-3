using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Goes to where it heard a noise or glimpsed something (running if it was loud),
    /// then looks around. New noises redirect it. Becoming sure it saw you starts a chase.
    /// </summary>
    public sealed class InvestigateState : EnemyState
    {
        private const float GiveUpAfter = 25f;

        private Vector3 target;
        private bool urgent;
        private bool arrived;
        private float lookTimer;
        private float retargetTimer;
        private float timeout;

        public InvestigateState(EnemyBrain brain) : base(brain) { }

        public override string Name => urgent ? "Investigate!" : "Investigate";

        public void SetTarget(Vector3 position, bool runThere)
        {
            target = position;
            urgent = runThere;
        }

        public override void Enter()
        {
            arrived = false;
            timeout = GiveUpAfter;
            brain.Body?.SetAlert(true);
            brain.MoveTo(target, urgent);
        }

        public override void Tick(float deltaTime)
        {
            if (Senses.Awareness >= 1f)
            {
                brain.LastKnownPlayerPosition = Senses.LastSeenPosition;
                brain.ChangeState(brain.Chase);
                return;
            }

            retargetTimer -= deltaTime;
            if (Senses.TryConsumeNoise(out Vector3 noise, out float loudness))
            {
                target = noise;
                urgent |= loudness >= Data.urgentNoiseLoudness;
                arrived = false;
                brain.MoveTo(target, urgent);
            }
            else if (Senses.CanSeePlayer && retargetTimer <= 0f)
            {
                retargetTimer = 0.5f;
                target = Senses.LastSeenPosition;
                arrived = false;
                brain.MoveTo(target, urgent);
            }

            timeout -= deltaTime;
            if (!arrived)
            {
                if (brain.HasArrived || brain.PathFailed || timeout <= 0f)
                {
                    arrived = true;
                    lookTimer = Data.investigateLookTime;
                    brain.Stop();
                }
                return;
            }

            // Look left and right.
            Transform.Rotate(0f, Mathf.Sin(lookTimer * 2.2f) * 100f * deltaTime, 0f);
            lookTimer -= deltaTime;
            if (lookTimer <= 0f) brain.ChangeState(brain.Idle);
        }

        public override void Exit() => brain.Body?.SetAlert(false);
    }
}
