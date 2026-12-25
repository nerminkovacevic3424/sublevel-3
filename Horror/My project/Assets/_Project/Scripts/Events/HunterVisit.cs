using System.Collections;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Player;
using HorrorGame.Saving;
using UnityEngine;

namespace HorrorGame.Events
{
    /// <summary>The Warden comes to a level once, looks round for a while, and goes when nobody is looking.</summary>
    [RequireComponent(typeof(Collider))]
    public class HunterVisit : MonoBehaviour, ISaveable
    {
        [SerializeField] private EnemyBrain hunter;
        [SerializeField] private Transform appearAt;
        [Tooltip("Only after this step.")]
        [SerializeField] private ObjectiveData after;
        [Tooltip("Not any more after this step.")]
        [SerializeField] private ObjectiveData before;
        [SerializeField] private float stays = 70f;
        [SerializeField] private float unseen = 7f;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip arrives;

        public bool Fired { get; private set; }
        public bool IsHere { get; private set; }

        private void Reset() => GetComponent<Collider>().isTrigger = true;

        private void OnTriggerStay(Collider other)
        {
            if (Fired || other.GetComponentInParent<PlayerMotor>() == null) return;
            GameManager gm = GameManager.Instance;
            if (gm == null || (after != null && !gm.IsCompleted(after)) || (before != null && gm.IsCompleted(before))) return;
            Begin();
        }

        public void Begin()
        {
            if (Fired) return;
            Fired = true;
            StartCoroutine(Visit());
        }

        private IEnumerator Visit()
        {
            IsHere = true;
            if (source != null && arrives != null) source.PlayOneShot(arrives);
            yield return new WaitForSeconds(2.5f);
            hunter.gameObject.SetActive(true);
            yield return null;
            hunter.Warp(appearAt.position, appearAt.eulerAngles.y);
            // Not straight to the player: to where they were.
            if (PlayerTarget.Current != null) NoiseSystem.Emit(PlayerTarget.Current.Position, 45f, NoiseKind.Object, gameObject);
            float here = 0f, lost = 0f;
            while (here < stays || lost < unseen)
            {
                here += Time.deltaTime;
                PlayerTarget p = PlayerTarget.Current;
                bool close = p == null || hunter.Perception.CanSeePlayer || (p.Position - hunter.transform.position).sqrMagnitude < 81f
                             || hunter.Perception.HasLineOfSight(p.EyePosition);
                lost = close ? 0f : lost + Time.deltaTime;
                yield return null;
            }
            hunter.gameObject.SetActive(false);
            IsHere = false;
        }

        public string CaptureState() => Fired ? "1" : "0";

        public void RestoreState(string state)
        {
            Fired = state == "1";
            if (Fired && isActiveAndEnabled) StartCoroutine(Gone()); // saved while he was here: he has left
        }

        private IEnumerator Gone()
        {
            yield return null;
            if (hunter != null && !IsHere) hunter.gameObject.SetActive(false);
        }
    }
}
