using System.Collections;
using HorrorGame.AI;
using HorrorGame.Core;
using HorrorGame.Interaction;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Events
{
    /// <summary>
    /// A chase from one place to another: the hunters appear, always know where the player is, and are gone
    /// once the player reaches the end (its trigger calls End). Dying puts everything back to before it,
    /// because the checkpoint in front of it saved it as "not begun".
    /// </summary>
    public class ChaseRun : MonoBehaviour, ISaveable
    {
        [SerializeField] private EnemyBrain[] hunters = new EnemyBrain[0];
        [SerializeField] private Transform[] startPoints = new Transform[0];
        [Tooltip("Seconds between the start and the first hunter: time to turn round.")]
        [SerializeField] private float headStart = 1.2f;
        [SerializeField] private float between = 1.5f;
        [Tooltip("Shut and locked behind the player at the end.")]
        [SerializeField] private Door slam;
        [SerializeField] private AudioSource source;
        [SerializeField] private AudioClip startClip;
        [SerializeField] private AudioClip poundClip;
        [SerializeField] private ObjectiveData needs;
        [SerializeField] private string shout = "RUN";
        [SerializeField] private UnityEvent onBegin;
        [SerializeField] private UnityEvent onEnd;

        public bool IsRunning { get; private set; }
        public bool IsDone { get; private set; }
        public EnemyBrain[] Hunters => hunters;

        public void Begin()
        {
            if (IsRunning || IsDone || !isActiveAndEnabled) return;
            if (needs != null && GameManager.Instance != null && !GameManager.Instance.IsCompleted(needs)) return;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            IsRunning = true;
            if (source != null && startClip != null) source.PlayOneShot(startClip);
            var interactor = FindAnyObjectByType<PlayerInteractor>();
            if (interactor != null) interactor.ShowMessage(shout);
            if (PlayerTarget.Current != null && PlayerTarget.Current.TryGetComponent(out Player.PlayerLook look)) look.AddShake(0.5f);
            onBegin?.Invoke();
            yield return new WaitForSeconds(headStart);
            for (int i = 0; i < hunters.Length && IsRunning; i++)
            {
                EnemyBrain h = hunters[i];
                if (h == null || h.IsDead) continue;
                Transform at = startPoints[Mathf.Min(i, startPoints.Length - 1)];
                h.gameObject.SetActive(true);
                yield return null; // its Start finds the floor first
                h.Warp(at.position, at.eulerAngles.y);
                Pursue(h);
                yield return new WaitForSeconds(between);
            }
            while (IsRunning)
            {
                MusicDirector.ForceDanger(MusicDirector.Danger.Chase, 1.5f);
                foreach (EnemyBrain h in hunters) if (h != null && !h.IsDead && h.gameObject.activeSelf) Pursue(h);
                yield return new WaitForSeconds(0.5f);
            }
        }

        private static void Pursue(EnemyBrain h)
        {
            PlayerTarget player = PlayerTarget.Current;
            if (player == null || !player.IsAlive || h.CurrentState == null) return;
            if (h.TryGetComponent(out Hunter hunter)) { hunter.Relentless = true; return; }
            h.Perception.Alert(player.Position);
            h.LastKnownPlayerPosition = player.Position;
            if (h.CurrentState != h.Chase && h.CurrentState != h.Attack && h.CurrentState != h.Stagger) h.ChangeState(h.Chase);
        }

        public void End()
        {
            if (!IsRunning) return;
            IsRunning = false;
            IsDone = true;
            StopAllCoroutines();
            if (slam != null) slam.Lock();
            foreach (EnemyBrain h in hunters)
            {
                if (h == null || h.IsDead) continue;
                if (h.TryGetComponent(out Hunter hunter)) hunter.Relentless = false;
                h.gameObject.SetActive(false);
            }
            if (poundClip != null) StartCoroutine(Pound());
            onEnd?.Invoke();
        }

        private IEnumerator Pound()
        {
            Vector3 at = slam != null ? slam.transform.position + Vector3.up * 1.2f : transform.position;
            for (int i = 0; i < 4; i++)
            {
                AudioSource.PlayClipAtPoint(poundClip, at, 1f - i * 0.15f);
                yield return new WaitForSeconds(Random.Range(0.7f, 1.3f));
            }
        }

        public string CaptureState() => IsDone ? "1" : IsRunning ? "2" : "0";
        public void RestoreState(string state)
        {
            IsDone = state == "1";
            if (state == "2" && isActiveAndEnabled) StartCoroutine(Again()); // saved on the run: they start again behind the player
        }

        private IEnumerator Again()
        {
            foreach (EnemyBrain h in hunters) if (h != null) h.gameObject.SetActive(false);
            yield return new WaitForSeconds(1.5f);
            Begin();
        }
    }
}
