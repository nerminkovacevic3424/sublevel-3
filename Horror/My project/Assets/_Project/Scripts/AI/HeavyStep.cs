using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// For a giant: a run made for a person leaves the ground far too high once it is scaled up.
    /// Holds the body down in mid-stride, so it runs like something heavy. Works on top of whatever the Animator plays.
    /// </summary>
    [DefaultExecutionOrder(-10)] // before DoorDuck, which measures where the head ends up
    public class HeavyStep : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("Ankles and toes.")]
        [SerializeField] private Transform[] feet = new Transform[0];
        [Tooltip("The lowest foot may be this high before the body is held down (metres).")]
        [SerializeField] private float free = 0.1f;
        [Tooltip("How much of a higher leap is left (0-1).")]
        [Range(0f, 1f)] [SerializeField] private float keep = 0.35f;

        private float rest, offset;

        private void Awake()
        {
            if (animator != null) rest = animator.transform.localPosition.y;
        }

        private void LateUpdate()
        {
            if (animator == null || !animator.isActiveAndEnabled || feet.Length == 0) return;
            float lowest = float.MaxValue;
            foreach (Transform foot in feet) lowest = Mathf.Min(lowest, foot.position.y);
            float leap = lowest - offset - transform.position.y; // as the clip has it
            offset = -Mathf.Max(0f, leap - free) * (1f - keep);
            Transform model = animator.transform;
            Vector3 p = model.localPosition;
            p.y = rest + offset;
            model.localPosition = p;
        }
    }
}
