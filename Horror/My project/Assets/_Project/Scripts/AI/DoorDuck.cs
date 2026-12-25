using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// For a monster taller than the doors: bends at the waist under anything low, and straightens again behind it.
    /// Works on top of whatever the Animator plays.
    /// </summary>
    public class DoorDuck : MonoBehaviour
    {
        [Tooltip("Hips to neck; they share the bend.")]
        [SerializeField] private Transform[] spine = new Transform[0];
        [SerializeField] private Transform head;
        [Tooltip("From the head bone to the top of the helmet (metres).")]
        [SerializeField] private float headTop = 0.3f;
        [Tooltip("Space it leaves under the frame (metres).")]
        [SerializeField] private float gap = 0.06f;
        [Tooltip("The most it bends (degrees).")]
        [SerializeField] private float maxBend = 75f;
        [Tooltip("How far ahead it notices the frame (metres).")]
        [SerializeField] private float ahead = 1.1f;
        [SerializeField] private float bendSpeed = 150f;
        [SerializeField] private LayerMask ceilingMask = 1;

        /// <summary>How far it is bent now (degrees), and where the top of its head is above the floor (used by the tests).</summary>
        public float Bend { get; private set; }
        public float Top { get; private set; }

        private const float CheckEvery = 0.05f, Clear = 10f;
        private Quaternion[] applied;
        private float ceiling = Clear, timer;

        private void OnEnable()
        {
            applied = new Quaternion[spine.Length + 1];
            Bend = 0f;
        }

        private void LateUpdate()
        {
            if (spine.Length == 0 || head == null || Time.deltaTime <= 0f) return;
            // An Animator that is out of view leaves the bones as they were: don't bend them twice.
            if (Bend > 0f && spine[0].localRotation == applied[0]) return;

            timer -= Time.deltaTime;
            if (timer <= 0f) { timer = CheckEvery; ceiling = LowestCeiling(); }

            Turn(Bend);
            Top = head.position.y + headTop - transform.position.y;
            float over = Top - (ceiling - gap);
            float want = ceiling >= Clear ? 0f : Mathf.Clamp(Bend + over * 160f, 0f, maxBend);
            float next = Mathf.MoveTowards(Bend, want, bendSpeed * (want > Bend ? 1f : 0.6f) * Time.deltaTime);
            Turn(next - Bend);
            Bend = next;
            for (int i = 0; i < spine.Length; i++) applied[i] = spine[i].localRotation;
            Top = head.position.y + headTop - transform.position.y;
        }

        /// <summary>Forward at every joint of the back; the head keeps looking ahead.</summary>
        private void Turn(float degrees)
        {
            if (Mathf.Abs(degrees) < 0.01f) return;
            Vector3 axis = transform.right;
            Quaternion part = Quaternion.AngleAxis(degrees / spine.Length, axis);
            foreach (Transform joint in spine) joint.rotation = part * joint.rotation;
            head.rotation = Quaternion.AngleAxis(-degrees * 0.7f, axis) * head.rotation;
        }

        private float LowestCeiling()
        {
            float lowest = Clear;
            for (int i = -1; i <= 2; i++)
            {
                Vector3 from = transform.position + Vector3.up * 1.2f + transform.forward * (ahead * i * 0.5f);
                if (Physics.SphereCast(from, 0.12f, Vector3.up, out RaycastHit hit, 1.9f, ceilingMask, QueryTriggerInteraction.Ignore))
                    lowest = Mathf.Min(lowest, hit.point.y - transform.position.y);
            }
            return lowest;
        }
    }
}
