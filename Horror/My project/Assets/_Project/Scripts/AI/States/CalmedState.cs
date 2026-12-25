namespace HorrorGame.AI
{
    /// <summary>One of those who listened, listening: it stands still and turns its head to the tune, until it is over.</summary>
    public sealed class CalmedState : EnemyState
    {
        private float left;

        public CalmedState(EnemyBrain brain) : base(brain) { }

        public override string Name => "Calmed";

        public float Seconds { set => left = value; }

        public override void Enter()
        {
            brain.Stop();
            brain.Body?.SetAlert(false);
        }

        public override void Tick(float deltaTime)
        {
            left -= deltaTime;
            PlayerTarget player = PlayerTarget.Current;
            if (player != null) brain.FaceTowards(player.Position, deltaTime, 0.15f);
            if (left > 0f) return;
            Senses.TryConsumeNoise(out _, out _); // what it heard meanwhile was the tune
            brain.ChangeState(CalmState);
        }
    }
}
