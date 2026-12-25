namespace HorrorGame.Events
{
    /// <summary>Something that acts in a ScareEvent, or by itself when the ScareDirector picks it.</summary>
    public interface IScarePart
    {
        void PlayScare();

        /// <summary>It already happened (a loaded game): show the result, without the scare.</summary>
        void SkipScare();
    }
}
