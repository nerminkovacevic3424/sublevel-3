namespace HorrorGame.Events
{
    public enum ScareTrigger
    {
        /// <summary>Fires as soon as the player walks into the trigger.</summary>
        OnEnter,
        /// <summary>Fires once the player, inside the trigger, looks at the look target.</summary>
        OnLookAt,
        /// <summary>Only fires when something calls Play() (a door, an InteractableEvent...).</summary>
        Manual
    }
}
