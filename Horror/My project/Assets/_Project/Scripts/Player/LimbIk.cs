using UnityEngine;

namespace HorrorGame.Player
{
    /// <summary>The bend of an arm or leg: two known bone lengths and where the ends are give the joint between.</summary>
    public static class LimbIk
    {
        /// <summary>
        /// Position of the elbow or knee. "bend" returns the direction it points. The end must be within reach.
        /// </summary>
        public static Vector3 Joint(Vector3 start, Vector3 end, float upper, float lower, Vector3 hint, out Vector3 bend)
        {
            Vector3 toEnd = end - start;
            float distance = Mathf.Max(toEnd.magnitude, 0.02f);
            Vector3 axis = toEnd / distance;
            float along = Mathf.Clamp((upper * upper - lower * lower + distance * distance) / (2f * distance), -upper, upper);
            float aside = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            bend = Vector3.ProjectOnPlane(hint, axis).normalized;
            return start + axis * along + bend * aside;
        }

        /// <summary>Pulls the end back so the limb can reach it (a hair short of straight).</summary>
        public static Vector3 Reach(Vector3 start, Vector3 end, float length) => start + Vector3.ClampMagnitude(end - start, length * 0.995f);
    }
}
