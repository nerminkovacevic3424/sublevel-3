using HorrorGame.AI;
using HorrorGame.Combat;
using HorrorGame.Events;
using HorrorGame.Interaction;
using HorrorGame.Player;
using HorrorGame.Saving;
using UnityEngine;

namespace HorrorGame.Story
{
    /// <summary>
    /// Krall doesn't want to kill his last patient. The first time his blow would be the end, the player wakes up in bed 17
    /// instead, tucked in, with the door locked again. The second time he isn't so careful.
    /// </summary>
    public class TuckedIn : MonoBehaviour, ISaveable
    {
        [SerializeField] private EnemyBrain warden;
        [SerializeField] private Cutscene scene;
        [SerializeField] private Transform bed;
        [Tooltip("Where he goes on with his round.")]
        [SerializeField] private Transform elsewhere;
        [SerializeField] private DialLock cell;
        [SerializeField] private ChaseRun[] chases = new ChaseRun[0];
        [SerializeField] private float healthAfter = 45f;

        private Health player;

        public bool Used { get; private set; }

        private void Start()
        {
            var motor = FindAnyObjectByType<PlayerMotor>();
            player = motor != null ? motor.GetComponent<Health>() : null;
            if (player != null) player.Spare += Spare;
        }

        private void OnDestroy() { if (player != null) player.Spare -= Spare; }

        private bool Spare(DamageInfo blow)
        {
            if (Used || warden == null || !warden.gameObject.activeInHierarchy || scene == null) return false;
            if (blow.Source == null || blow.Source.transform.root != warden.transform.root || !blow.Source.GetComponentInParent<EnemyBrain>()) return false;
            if (blow.Source.GetComponentInParent<EnemyBrain>() != warden) return false;
            foreach (ChaseRun c in chases) if (c != null && c.IsRunning) return false; // running from him is another matter
            Used = true;
            player.SetHealth(healthAfter);
            scene.Play(null, 0f);
            return true;
        }

        /// <summary>In the dark, before the player sees again (the scene's On Finished).</summary>
        public void PutToBed()
        {
            var motor = player.GetComponent<PlayerMotor>();
            var body = player.GetComponent<CharacterController>();
            body.enabled = false;
            player.transform.position = bed.position;
            body.enabled = true;
            motor.Halt();
            player.GetComponent<PlayerLook>().SetView(bed.eulerAngles.y, 0f);
            Physics.SyncTransforms();
            cell.Relock();
            warden.Warp(elsewhere.position, elsewhere.eulerAngles.y);
            warden.ChangeState(warden.Idle);
        }

        public string CaptureState() => Used ? "1" : "0";
        public void RestoreState(string state) => Used = state == "1";
    }
}
