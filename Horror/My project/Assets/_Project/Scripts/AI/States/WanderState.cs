using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Walks to the next patrol point, or to a random spot near home, then idles.
    /// </summary>
    public sealed class WanderState : EnemyState
    {
        private const float GiveUpAfter = 20f;
        private float timeout;

        public WanderState(EnemyBrain brain) : base(brain) { }

        public override string Name => "Wander";

        public override void Enter()
        {
            timeout = GiveUpAfter;
            Vector3 destination;

            var points = brain.PatrolPoints;
            if (points.Count > 0 && points[brain.NextPatrolIndex % points.Count] != null)
            {
                destination = points[brain.NextPatrolIndex % points.Count].position;
                brain.NextPatrolIndex = (brain.NextPatrolIndex + 1) % points.Count;
            }
            else if (!brain.TryRandomPoint(brain.Home, Data.wanderRadius, out destination))
            {
                brain.ChangeState(brain.Idle);
                return;
            }
            brain.MoveTo(destination, run: false);
        }

        public override void Tick(float deltaTime)
        {
            if (ReactToSenses()) return;
            timeout -= deltaTime;
            if (brain.HasArrived || brain.PathFailed || timeout <= 0f)
                brain.ChangeState(brain.Idle);
        }
    }
}
