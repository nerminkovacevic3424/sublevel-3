namespace HorrorGame.Interaction
{
    public enum DoorLock
    {
        Unlocked,
        /// <summary>Needs the door's required item (keycard) in the inventory.</summary>
        Keycard,
        /// <summary>Can't be opened by the player (scripted doors: call Unlock() from an event).</summary>
        Jammed
    }
}
