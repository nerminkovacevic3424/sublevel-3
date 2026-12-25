namespace HorrorGame.Saving
{
    /// <summary>
    /// A component whose state survives checkpoints and save files (door unlocked, scare
    /// already played...). Needs a SaveableEntity on the same GameObject, which gives the
    /// object its unique id and collects every ISaveable on it.
    /// </summary>
    public interface ISaveable
    {
        /// <summary>A short string describing the current state.</summary>
        string CaptureState();
        /// <summary>Put the component back into a captured state (no sounds, no events).</summary>
        void RestoreState(string state);
    }
}
