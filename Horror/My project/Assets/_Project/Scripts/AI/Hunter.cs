using HorrorGame.Combat;
using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// The Warden: a monster that can't be killed. A heavy hit only makes him stumble. You hear his keys
    /// before you see him. "Relentless" (in a chase) he always knows where the player is.
    /// </summary>
    [RequireComponent(typeof(EnemyBrain), typeof(Health))]
    public class Hunter : MonoBehaviour
    {
        [Tooltip("The bunch of keys on his belt, once per step.")]
        [SerializeField] private AudioSource keys;
        [SerializeField] private AudioClip[] keyClips = new AudioClip[0];
        [SerializeField] private AudioClip knockClip;
        [SerializeField] private float stepLength = 1.5f;

        private EnemyBrain brain;
        private Health health;
        private Vector3 last;
        private float walked, nextAlert;

        public bool Relentless { get; set; }
        public AudioClip KnockClip => knockClip;

        private void Awake()
        {
            brain = GetComponent<EnemyBrain>();
            health = GetComponent<Health>();
        }

        private void OnEnable()
        {
            health.Damaged += OnDamaged;
            last = transform.position;
        }

        private void OnDisable() => health.Damaged -= OnDamaged;

        private void OnDamaged(DamageInfo _) => health.SetHealth(health.Max);

        private void Update()
        {
            Vector3 p = transform.position;
            walked += Mathf.Min(Vector3.Distance(p, last), 0.5f);
            last = p;
            if (walked >= stepLength && keyClips.Length > 0)
            {
                walked = 0f;
                keys.pitch = Random.Range(0.92f, 1.08f);
                keys.PlayOneShot(keyClips[Random.Range(0, keyClips.Length)], Relentless ? 1f : 0.8f);
            }
            if (!Relentless || Time.time < nextAlert || brain.CurrentState == null) return;
            nextAlert = Time.time + 0.3f;
            PlayerTarget player = PlayerTarget.Current;
            if (player == null || !player.IsAlive) return;
            brain.Perception.Alert(player.Position);
            if (player.IsHidden) brain.Perception.SawHiding = true;
            brain.LastKnownPlayerPosition = player.Position;
            if (brain.CurrentState != brain.Chase && brain.CurrentState != brain.Attack && brain.CurrentState != brain.Stagger) brain.ChangeState(brain.Chase);
        }
    }
}
