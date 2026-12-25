using System.Collections;
using HorrorGame.Interaction;
using HorrorGame.Player;
using HorrorGame.Saving;
using HorrorGame.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.Core
{
    /// <summary>
    /// A lift between two levels in the same scene. Step into the cab (once the required
    /// objective is done): the door shuts, the view turns to it, and the shaft slides past its
    /// window (see LiftShaft). While the shaft hides everything outside, the player is moved to the
    /// matching spot in the identical arrival cab. Then the next floor comes into view, the door
    /// opens and a checkpoint is saved. The two anchors mark each cab's door (blue axis into the
    /// cab), so where you stand and which way you look carry over.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class LiftRide : MonoBehaviour, ISaveable
    {
        [SerializeField] private ObjectiveData requiredObjective;
        [Tooltip("Completed when the ride starts.")]
        [SerializeField] private ObjectiveData completesObjective;

        [Tooltip("Optional: the ride only begins once this scene has been shown.")]
        [SerializeField] private HorrorGame.Story.Cutscene waitFor;

        [Header("Cabs")]
        [SerializeField] private Door departDoor;
        [SerializeField] private Transform departAnchor;
        [SerializeField] private Door arriveDoor;
        [SerializeField] private Transform arriveAnchor;

        [Header("Ride")]
        [SerializeField] private LiftShaft shaft;
        [SerializeField] private float closeTime = 1.7f;
        [Tooltip("Metres per second.")]
        [SerializeField] private float speed = 3.1f;
        [SerializeField] private float acceleration = 1.6f;
        [SerializeField] private float shake = 0.25f;
        [SerializeField] private string checkpointId = "lift_arrival";

        [Header("Stuck on the way (optional)")]
        [Tooltip("Seconds the lift hangs still in the dark, halfway down. 0 = it doesn't.")]
        [SerializeField] private float stuckTime;
        [SerializeField] private AudioClip stuckClip;
        [Tooltip("The arrival cab's lamp and display: dark while it hangs.")]
        [SerializeField] private GameObject[] cabLights;
        [Tooltip("The lights stay off after the ride: this lift will never go up again.")]
        [SerializeField] private bool diesOnArrival;

        [Header("Never arrives (optional)")]
        [Tooltip("The cab falls after three quarters of the way, and this is shown instead of the arrival.")]
        [SerializeField] private HorrorGame.Story.Cutscene crash;
        [SerializeField] private AudioClip crashClip;

        [Header("Display")]
        [SerializeField] private Text departDisplay;
        [SerializeField] private Text arriveDisplay;
        [SerializeField] private string fromFloor = "3";
        [SerializeField] private string toFloor = "4";

        [Header("Sound")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip departClip;
        [SerializeField] private AudioClip travelClip;
        [SerializeField] private AudioClip arriveClip;

        private bool used, riding;

        /// <summary>True from the moment the door shuts until the arrival door opens (for tests).</summary>
        public bool IsRiding => riding;
        public ObjectiveData Needs => requiredObjective;
        public Transform DepartAnchor => departAnchor;

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerEnter(Collider other)
        {
            if (used || riding) return;
            var motor = other.GetComponentInParent<PlayerMotor>();
            if (motor == null) return;
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.IsEnding) return;
            if (requiredObjective != null && !gm.IsCompleted(requiredObjective)) return;
            if (waitFor != null)
            {
                if (!waitFor.Played) waitFor.PlayNow(); // whoever got here another way sees it now
                if (waitFor.IsPlaying) return;
            }
            StartCoroutine(Ride(motor));
        }

        // Whoever is inside already when the last condition is met does not have to step out and in again.
        private void OnTriggerStay(Collider other) { if (!used && !riding) OnTriggerEnter(other); }

        private IEnumerator Ride(PlayerMotor motor)
        {
            riding = true;
            used = true;
            GameObject player = motor.gameObject;
            var input = player.GetComponentInChildren<PlayerInputHandler>();
            var look = player.GetComponentInChildren<PlayerLook>();
            var body = player.GetComponent<CharacterController>();
            var checkpoint = player.GetComponentInChildren<PlayerCheckpointState>();

            var hands = player.GetComponentInChildren<Interaction.PlayerInteractor>();

            if (input != null) input.SetInputEnabled(false);
            if (hands != null) hands.enabled = false; // the lift's doors are not for him to open now
            GameManager.Instance.CompleteObjective(completesObjective);
            if (departDoor != null) departDoor.Lock(); // shuts it, for good
            yield return TurnToDoor(player.transform, look);
            if (input != null) input.SetInputEnabled(true); // free to look about and walk in the cab

            // ---- down
            Play(departClip);
            if (look != null) look.AddShake(shake * 2f);
            shaft.Show(departAnchor);
            float travelled = 0f, velocity = 0f, nextRumble = 0.6f, clock = 0f;
            bool moved = false, stuck = stuckTime <= 0f;
            while (travelled < shaft.Distance)
            {
                float dt = Time.deltaTime;
                clock += dt;
                float left = shaft.Distance - travelled;
                velocity = Mathf.Min(velocity + acceleration * dt, speed, Mathf.Sqrt(2f * acceleration * left) + 0.08f);
                travelled = Mathf.Min(travelled + velocity * dt, shaft.Distance);
                shaft.Move(travelled);
                if (look != null) look.HoldShake(shake * 1.1f * velocity / speed);
                if (clock >= nextRumble && left > speed && travelClip != null) { Play(travelClip); nextRumble = clock + travelClip.length * 0.75f; }
                Show(moved ? arriveDisplay : departDisplay, travelled / shaft.Distance);

                if (!moved && shaft.Covers(travelled))
                {
                    moved = true;
                    Carry(player.transform, body, look);
                    shaft.Show(arriveAnchor);
                    shaft.Move(travelled);
                    Show(arriveDisplay, travelled / shaft.Distance);
                }
                if (crash != null && moved && travelled > shaft.Distance * 0.72f)
                {
                    yield return Fall(look);
                    shaft.Hide();
                    if (hands != null) hands.enabled = true;
                    riding = false;
                    crash.Play(null, 0f);
                    yield break;
                }
                if (!stuck && moved && travelled > shaft.Distance * 0.5f)
                {
                    stuck = true;
                    velocity = 0f;
                    yield return Hang(look);
                    Play(departClip);
                    if (look != null) look.AddShake(shake * 2f);
                }
                yield return null;
            }

            // ---- there
            shaft.Hide();
            if (audioSource != null) audioSource.Stop();
            Play(arriveClip);
            if (look != null) look.AddShake(shake * 2f);
            yield return new WaitForSeconds(0.7f);
            if (diesOnArrival) SetCabLights(false);
            OpenArrivalDoor();
            // After the door: the save must remember it as open, or Continue leaves you shut in the cab.
            if (checkpoint != null)
                checkpoint.SaveCheckpoint(checkpointId, player.transform.position, player.transform.eulerAngles.y, announce: true);
            if (hands != null) hands.enabled = true;
            riding = false;
        }

        /// <summary>While the door shuts, the view swings round to it: that is where the ride can be seen.</summary>
        private IEnumerator TurnToDoor(Transform player, PlayerLook look)
        {
            float yaw = player.eulerAngles.y, pitch = look != null ? look.Pitch : 0f;
            float turn = Mathf.DeltaAngle(yaw, departAnchor.eulerAngles.y + 180f);
            for (float t = 0f; t < closeTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / (closeTime * 0.85f));
                if (look != null) look.SetView(yaw + turn * k, Mathf.Lerp(pitch, 0f, k));
                yield return null;
            }
        }

        /// <summary>To the same spot in the other cab, looking the same way.</summary>
        private void Carry(Transform player, CharacterController body, PlayerLook look)
        {
            Vector3 local = departAnchor.InverseTransformPoint(player.position);
            float yaw = player.eulerAngles.y + arriveAnchor.eulerAngles.y - departAnchor.eulerAngles.y;
            if (body != null) body.enabled = false;
            player.position = arriveAnchor.TransformPoint(local);
            if (body != null) body.enabled = true;
            if (look != null) look.SetView(yaw, look.Pitch);
            else player.rotation = Quaternion.Euler(0f, yaw, 0f);
            Physics.SyncTransforms();
        }

        /// <summary>A bang, darkness, nothing. Then it goes on.</summary>
        private IEnumerator Fall(PlayerLook look)
        {
            if (audioSource != null) audioSource.Stop();
            Play(stuckClip);
            if (look != null) look.AddShake(0.8f);
            SetCabLights(false);
            yield return new WaitForSeconds(1.5f);
            Play(crashClip);
            float drop = shaft.Distance * 0.72f, v = 0f;
            for (float t = 0f; t < 1.1f; t += Time.deltaTime)
            {
                v += 14f * Time.deltaTime;
                drop = Mathf.Min(drop + v * Time.deltaTime, shaft.Distance);
                shaft.Move(drop);
                if (look != null) look.HoldShake(0.5f + t * 0.45f);
                yield return null;
            }
        }

        private IEnumerator Hang(PlayerLook look)
        {
            if (audioSource != null) audioSource.Stop();
            Play(stuckClip);
            if (look != null) look.AddShake(shake * 5f);
            SetCabLights(false);
            yield return new WaitForSeconds(stuckTime);
            for (int i = 0; i < 3; i++)
            {
                SetCabLights(true);
                yield return new WaitForSeconds(0.07f);
                SetCabLights(false);
                yield return new WaitForSeconds(0.12f);
            }
            SetCabLights(true);
        }

        private void SetCabLights(bool on)
        {
            if (cabLights == null) return;
            foreach (GameObject go in cabLights) if (go != null) go.SetActive(on);
        }

        private void Show(Text display, float progress)
        {
            if (display == null) return;
            string text = progress < 0.35f ? fromFloor : progress > 0.75f ? toFloor : Mathf.Repeat(Time.time, 0.6f) < 0.3f ? "- - -" : "";
            if (display.text != text) display.text = text;
        }

        private void Play(AudioClip clip)
        {
            if (clip != null && audioSource != null) audioSource.PlayOneShot(clip);
        }

        public string CaptureState() => used ? "1" : "0";

        public void RestoreState(string state)
        {
            used = state == "1";
            // Saves made before the door opened: open it once everything else has been restored.
            if (used && isActiveAndEnabled && crash == null) StartCoroutine(OpenAfterLoad());
            if (!used) return;
            if (diesOnArrival) SetCabLights(false);
            if (arriveDisplay != null) arriveDisplay.text = toFloor;
        }

        private IEnumerator OpenAfterLoad()
        {
            yield return null;
            if (arriveDoor != null && arriveDoor.IsLocked) OpenArrivalDoor();
        }

        private void OpenArrivalDoor()
        {
            if (arriveDoor == null) return;
            arriveDoor.Unlock();
            arriveDoor.SetOpen(true, arriveAnchor != null ? arriveAnchor.position : arriveDoor.transform.position);
        }
    }
}
