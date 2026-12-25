using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Base for one behaviour of the enemy state machine. States are plain C# objects owned
    /// by EnemyBrain: Enter when switched to, Tick every frame, Exit when left.
    /// </summary>
    public abstract class EnemyState
    {
        protected readonly EnemyBrain brain;

        protected EnemyState(EnemyBrain brain) => this.brain = brain;

        public abstract string Name { get; }
        /// <summary>Calm states play idle sounds at the normal rate; others twice as often.</summary>
        public virtual bool IsCalm => true;

        protected EnemyData Data => brain.Data;
        protected EnemyPerception Senses => brain.Perception;
        protected Transform Transform => brain.transform;

        public virtual void Enter() { }
        public virtual void Tick(float deltaTime) { }
        public virtual void Exit() { }

        /// <summary>
        /// Shared reactions for the calm states. Sure it saw you: chase. Heard something:
        /// investigate (running if it was loud). Glimpsed you: come and look.
        /// Returns true if it changed state.
        /// </summary>
        protected bool ReactToSenses()
        {
            if (Senses.Awareness >= 1f)
            {
                brain.LastKnownPlayerPosition = Senses.LastSeenPosition;
                brain.ChangeState(brain.Chase);
                return true;
            }
            if (Senses.TryConsumeNoise(out Vector3 position, out float loudness))
            {
                brain.Investigate.SetTarget(position, loudness >= Data.urgentNoiseLoudness);
                brain.ChangeState(brain.Investigate);
                return true;
            }
            if (Senses.CanSeePlayer && Senses.Awareness >= Data.suspiciousAwareness)
            {
                brain.Investigate.SetTarget(Senses.LastSeenPosition, false);
                brain.ChangeState(brain.Investigate);
                return true;
            }
            return false;
        }

        /// <summary>Where to go when it calms down.</summary>
        protected EnemyState CalmState => brain.Wanders ? (EnemyState)brain.Wander : brain.Idle;
    }
}
