using System.Collections;
using HorrorGame.Combat;
using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Interaction
{
    /// <summary>A gap in a wall that a thin man fits through sideways, and nothing that hunts him does.</summary>
    public class Squeeze : Interactable
    {
        [SerializeField] private Transform sideA, sideB;
        [SerializeField] private float seconds = 2.6f;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip[] scrapes = new AudioClip[0];
        [Tooltip("Optional: no reason to go in there before this step.")]
        [SerializeField] private Core.ObjectiveData needs;
        [SerializeField] private string notYet = "A gap in the wall. I'd have to be desperate.";
        [SerializeField] private UnityEvent onThrough;

        public bool Busy { get; private set; }

        public override bool CanInteract(PlayerInteractor who) => !Busy;

        public override void Interact(PlayerInteractor who)
        {
            if (Busy) return;
            if (needs != null && Core.GameManager.Instance != null && !Core.GameManager.Instance.IsCompleted(needs)) { who.ShowMessage(notYet); return; }
            StartCoroutine(Go(who));
        }

        private IEnumerator Go(PlayerInteractor who)
        {
            Busy = true;
            Transform player = who.GetComponentInParent<PlayerMotor>().transform;
            var motor = player.GetComponent<PlayerMotor>();
            var look = player.GetComponent<PlayerLook>();
            var body = player.GetComponent<CharacterController>();
            var health = player.GetComponent<Health>();
            var weapons = player.GetComponentInChildren<WeaponController>(true);
            bool toB = (player.position - sideA.position).sqrMagnitude < (player.position - sideB.position).sqrMagnitude;
            Transform start = toB ? sideA : sideB, end = toB ? sideB : sideA;
            bool before = health.Invulnerable;
            health.Invulnerable = true; // out of reach from the first step
            motor.Halt();
            motor.enabled = false;
            body.enabled = false;
            weapons.SetBlocked(true);
            Vector3 from = player.position, way = end.position - start.position;
            float yaw = player.eulerAngles.y, through = Quaternion.LookRotation(way).eulerAngles.y, pitch = look.Pitch;
            for (float t = 0f; t < 0.35f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.35f);
                player.position = Vector3.Lerp(from, start.position, k);
                look.SetView(Mathf.LerpAngle(yaw, through + 55f, k), Mathf.Lerp(pitch, 0f, k)); // shoulder first, looking back
                yield return null;
            }
            float scrape = 0f;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                // Pushes and rests, not a glide.
                float k = Mathf.Clamp01(t + Mathf.Sin(t * Mathf.PI * 8f) * 0.022f);
                player.position = Vector3.Lerp(start.position, end.position, k);
                look.SetView(through + Mathf.Lerp(55f, -10f, Mathf.SmoothStep(0f, 1f, t)), Mathf.Sin(t * 12f) * 2f);
                if (t >= scrape && scrapes.Length > 0 && source != null)
                {
                    source.PlayOneShot(scrapes[Random.Range(0, scrapes.Length)]);
                    look.AddShake(0.16f);
                    scrape += 0.3f;
                }
                yield return null;
            }
            player.position = end.position;
            look.SetView(through, 0f);
            Physics.SyncTransforms();
            body.enabled = true;
            motor.enabled = true;
            weapons.SetBlocked(false);
            health.Invulnerable = before;
            Busy = false;
            onThrough?.Invoke();
        }
    }
}
