namespace HorrorGame.Weapons
{
    /// <summary>
    /// Ammo calibres. None = weapon uses no ammo (melee). Add new types at the end:
    /// saves store the number, so never renumber an existing type.
    /// </summary>
    public enum AmmoType
    {
        None = 0,
        Pistol = 1,
        Shells = 2,
        Magnum = 3,
        Smg = 4,
        Flare = 5,
        Rifle = 6
    }
}
