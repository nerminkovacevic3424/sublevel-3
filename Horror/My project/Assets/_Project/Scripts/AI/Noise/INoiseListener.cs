namespace HorrorGame.AI
{
    /// <summary>Anything that wants to hear noises (enemy ears). Register with NoiseSystem.</summary>
    public interface INoiseListener
    {
        void OnNoise(in NoiseEvent noise);
    }
}
