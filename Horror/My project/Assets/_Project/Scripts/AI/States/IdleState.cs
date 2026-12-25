using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Stands still, now and then turning to look around. Wandering enemies move on after a
    /// random pause; dormant ones (Wanders off) stay until something disturbs them.
    /// </summary>
    public sealed class IdleState : EnemyState
    {
        private float timer;
        private float lookTimer;
        private Quaternion lookRotation;

        public IdleState(EnemyBrain brain) : base(brain) { }

        public override string Name => "Idle";

        public override void Enter()
        {
            brain.Stop();
            timer = Random.Range(Data.idleTime.x, Data.idleTime.y);
            lookTimer = Random.Range(1f, 3f);
            lookRotation = Transform.rotation;
        }

        public override void Tick(float deltaTime)
        {
            if (ReactToSenses()) return;
            if (!brain.Wanders) return;

            lookTimer -= deltaTime;
            if (lookTimer <= 0f)
            {
                lookTimer = Random.Range(1.5f, 4f);
                lookRotation = Quaternion.Euler(0f, Transform.eulerAngles.y + Random.Range(-80f, 80f), 0f);
            }
            Transform.rotation = Quaternion.RotateTowards(Transform.rotation, lookRotation, Data.angularSpeed * 0.25f * deltaTime);

            timer -= deltaTime;
            if (timer <= 0f) brain.ChangeState(brain.Wander);
        }
    }
}
