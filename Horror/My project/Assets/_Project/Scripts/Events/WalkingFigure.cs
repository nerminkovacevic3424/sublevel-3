using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>A monster's shape without a mind, for the scenes: walks from where it is placed to a point whenever it is switched on.</summary>
    public class WalkingFigure : MonoBehaviour
    {
        [SerializeField] private Vector3 from, to;
        [SerializeField] private float speed = 1.3f;
        [SerializeField] private float wait;
        private float started;
        private Animator animator;

        private void OnEnable()
        {
            started = Time.time;
            transform.position = from;
            if ((to - from).sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(new Vector3(to.x - from.x, 0f, to.z - from.z));
            animator = GetComponentInChildren<Animator>();
        }

        private void Update()
        {
            float d = Mathf.Max(0f, Time.time - started - wait) * speed, all = Vector3.Distance(from, to);
            transform.position = Vector3.MoveTowards(from, to, d);
            if (animator != null) animator.SetFloat("Speed", d > 0f && d < all ? speed : 0f);
        }
    }
}
