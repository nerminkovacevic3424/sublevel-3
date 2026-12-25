namespace HorrorGame.AI
{
    /// <summary>What made a noise. Enemies treat a gunshot as more alarming than a footstep.</summary>
    public enum NoiseKind
    {
        Footstep,
        Gunshot,
        Melee,
        Object
    }
}
