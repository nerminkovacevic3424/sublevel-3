namespace HorrorGame.Surfaces
{
    /// <summary>
    /// Floor materials that sound different underfoot. The names double as Unity tags:
    /// a collider tagged "Metal" is treated as Metal. Add new types at the end so
    /// existing serialized values keep their meaning.
    /// </summary>
    public enum SurfaceType
    {
        Concrete = 0,
        Metal = 1,
        Water = 2
    }
}
