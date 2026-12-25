using UnityEngine;

namespace HorrorGame.Core
{
    /// <summary>
    /// The shaft you see from a moving lift. It is one long strip of wall, beams and lamps that waits
    /// under the cab's floor. Sliding it up hides the floor you leave, runs past the cab and finally
    /// uncovers the floor you arrive at, so there is never a cut. The object stands on the cab's door
    /// anchor (blue axis into the cab) and is moved to the other cab halfway, where it looks the same.
    /// </summary>
    public class LiftShaft : MonoBehaviour
    {
        [SerializeField] private Transform strip;
        [Tooltip("The strip's pieces, from the top down. Only those near the cab are switched on.")]
        [SerializeField] private Transform[] sections;
        [SerializeField] private float sectionHeight = 3f;
        [Tooltip("Height of the doorway the strip has to clear.")]
        [SerializeField] private float opening = 2.75f;

        private const float Below = -0.16f;

        /// <summary>How far the strip travels in one ride, in metres.</summary>
        public float Distance => sections.Length * sectionHeight + opening - Below;

        /// <summary>True while the strip hides everything outside the cab.</summary>
        public bool Covers(float travelled) => travelled >= opening - Below && travelled <= Distance - (opening - Below);

        public void Show(Transform anchor)
        {
            transform.SetPositionAndRotation(anchor.position, anchor.rotation);
            gameObject.SetActive(true);
        }

        public void Hide() => gameObject.SetActive(false);

        public void Move(float travelled)
        {
            float top = Below + travelled;
            strip.localPosition = new Vector3(0f, top, 0f);
            for (int i = 0; i < sections.Length; i++)
            {
                float upper = top - i * sectionHeight;
                bool near = upper > -1.5f && upper - sectionHeight < opening + 1.5f;
                if (sections[i].gameObject.activeSelf != near) sections[i].gameObject.SetActive(near);
            }
        }
    }
}
