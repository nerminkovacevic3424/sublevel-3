using HorrorGame.UI;
using UnityEngine;

namespace HorrorGame.AI
{
    /// <summary>
    /// Krall counts his beds on his round, out loud, to seventeen, and waits. And the four who are part of him talk when he
    /// comes close: Ilse warns, Peter begs for concrete, Ana knows the codes, and Marko gives the player away.
    /// </summary>
    [RequireComponent(typeof(EnemyBrain))]
    public class WardenVoices : MonoBehaviour
    {
        [SerializeField] private AudioSource mouth;
        [SerializeField] private AudioSource others;
        [Tooltip("One to seventeen.")]
        [SerializeField] private AudioClip[] numbers = new AudioClip[0];
        [SerializeField] private float betweenBeds = 5.5f;
        [Tooltip("How long he waits at the empty bed.")]
        [SerializeField] private float atTheLast = 14f;
        [SerializeField] private Story.StoryLine[] warnings, pleas, codes, betrayals;
        [SerializeField] private float hearing = 11f;
        [SerializeField] private Vector2 pause = new Vector2(14f, 26f);

        private EnemyBrain brain;
        private float nextNumber, nextWhisper;
        private int bed, turn;

        /// <summary>The bed he counted last.</summary>
        public int Bed => bed;
        public int Whispers { get; private set; }

        private void Awake() => brain = GetComponent<EnemyBrain>();

        private void OnEnable()
        {
            nextNumber = Time.time + 2f;
            nextWhisper = Time.time + Random.Range(6f, 12f);
        }

        private void Update()
        {
            if (brain.CurrentState == null) return;
            bool calm = brain.CurrentState == brain.Wander || brain.CurrentState == brain.Idle;
            if (calm && numbers.Length > 0 && Time.time >= nextNumber)
            {
                bed = bed % numbers.Length + 1;
                if (numbers[bed - 1] != null) mouth.PlayOneShot(numbers[bed - 1]);
                nextNumber = Time.time + (bed == numbers.Length ? atTheLast : betweenBeds);
            }
            if (Time.time < nextWhisper) return;
            PlayerTarget player = PlayerTarget.Current;
            if (player == null || !player.IsAlive || (player.Position - transform.position).sqrMagnitude > hearing * hearing) return;
            nextWhisper = Time.time + Random.Range(pause.x, pause.y);
            Speak(calm, player);
        }

        private void Speak(bool calm, PlayerTarget player)
        {
            // Marko only sees somebody who is there to be seen, and only while Krall doesn't know yet.
            float distance = Vector3.Distance(player.Position, transform.position);
            bool seen = calm && !player.IsHidden && distance < 7f && brain.Perception.HasLineOfSight(player.EyePosition);
            Story.StoryLine[] who = seen && turn % 2 == 1 ? betrayals : !calm ? warnings : turn % 3 == 0 ? warnings : turn % 3 == 1 ? pleas : codes;
            turn++;
            if (who == null || who.Length == 0) return;
            Story.StoryLine line = who[turn / 2 % who.Length];
            Whispers++;
            if (line.clip != null) others.PlayOneShot(line.clip);
            SubtitleUI.Say(line.speaker, line.text, line.seconds);
            if (who == betrayals) NoiseSystem.Emit(player.Position, 14f, NoiseKind.Object, gameObject);
        }
    }
}
