using HorrorGame.Combat;
using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Stops, turns to face you and winds up (optionally lunging forward). When the windup
    /// ends the hit lands only if you are still in reach, in front of it and not behind cover:
    /// backing off in time dodges it. Then it recovers and goes back to chasing.
    /// </summary>
    public sealed class AttackState : EnemyState
    {
        private float timer;
        private bool struck;
        private float lungeLeft;

        public AttackState(EnemyBrain brain) : base(brain) { }

        public override string Name => "Attack";
        public override bool IsCalm => false;

        public override void Enter()
        {
            timer = 0f;
            struck = false;
            lungeLeft = Data.lungeDistance;
            brain.Stop();
            brain.Agent.updateRotation = false;
            brain.Audio?.PlayAttack();
            brain.Body?.PlayAttack(Data.attackWindup);
        }

        public override void Tick(float deltaTime)
        {
            PlayerTarget target = PlayerTarget.Current;
            if (target == null || !target.IsAlive)
            {
                brain.ChangeState(CalmState);
                return;
            }

            timer += deltaTime;
            if (!struck)
            {
                brain.FaceTowards(target.Position, deltaTime, 1.5f);

                // Lunge during the second half of the windup.
                if (lungeLeft > 0f && timer >= Data.attackWindup * 0.5f)
                {
                    Vector3 toTarget = target.Position - Transform.position;
                    toTarget.y = 0f;
                    float step = Mathf.Min(lungeLeft, Data.lungeDistance / Mathf.Max(Data.attackWindup * 0.5f, 0.01f) * deltaTime);
                    lungeLeft -= step;
                    if (toTarget.magnitude > 0.7f) brain.Nudge(toTarget.normalized * step);
                }

                if (timer >= Data.attackWindup)
                {
                    struck = true;
                    TryHit(target);
                }
            }
            else if (timer >= Data.attackWindup + Data.attackRecovery)
            {
                brain.NextAttackTime = Time.time + Data.attackCooldown;
                brain.ChangeState(brain.Chase);
            }
        }

        public override void Exit() => brain.Agent.updateRotation = true;

        private void TryHit(PlayerTarget target)
        {
            Vector3 toTarget = target.Center - Transform.position;
            Vector3 flat = new Vector3(toTarget.x, 0f, toTarget.z);
            if (flat.magnitude > Data.attackRange + Data.attackReach) return;
            if (Vector3.Angle(Transform.forward, flat) > Data.attackAngle * 0.5f) return;
            if (!Senses.HasClearReach(target.Center)) return;
            if (target.Health == null) return;

            Vector3 direction = flat.normalized;
            target.Health.TakeDamage(new DamageInfo(Data.attackDamage * Core.Difficulty.Damage, target.Center, -direction, direction,
                Data.attackForce, brain.gameObject));
        }
    }
}
