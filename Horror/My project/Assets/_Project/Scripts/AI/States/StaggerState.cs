using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Hit hard: knocked back a little and stunned for staggerDuration, then chases.
    /// </summary>
    public sealed class StaggerState : EnemyState
    {
        private Vector3 hitDirection;
        private float timer;
        private float knockbackLeft;

        public StaggerState(EnemyBrain brain) : base(brain) { }

        public override string Name => "Stagger";
        public override bool IsCalm => false;

        public void SetHit(Vector3 direction)
        {
            hitDirection = new Vector3(direction.x, 0f, direction.z).normalized;
        }

        public override void Enter()
        {
            timer = Data.staggerDuration;
            knockbackLeft = Data.staggerKnockback;
            brain.Stop();
            brain.Body?.PlayStagger(hitDirection, Data.staggerDuration);
        }

        public override void Tick(float deltaTime)
        {
            if (knockbackLeft > 0f)
            {
                // Most of the push happens in the first 0.15 s.
                float step = Mathf.Min(knockbackLeft, Data.staggerKnockback / 0.15f * deltaTime);
                knockbackLeft -= step;
                brain.Nudge(hitDirection * step);
            }

            timer -= deltaTime;
            if (timer <= 0f) brain.ChangeState(brain.Chase);
        }
    }
}
