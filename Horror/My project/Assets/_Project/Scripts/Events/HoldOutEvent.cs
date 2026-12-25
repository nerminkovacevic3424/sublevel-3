using System.Collections;
using HorrorGame.AI;
using HorrorGame.Interaction;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.Events;

namespace HorrorGame.Events
{
    /// <summary>
    /// The finale: "survive until the elevator arrives". Begin() starts a timer; each entry in
    /// Spawns is switched on at its Spawn Time (pre-placed, inactive monsters), the console makes
    /// a loud noise every few seconds so they come straight for it, and the player gets a
    /// countdown. When the time is up the elevator door unlocks and opens and On Finished fires.
    /// Saved only once finished (checkpoints are not placed inside the arena).
    /// </summary>
    public class HoldOutEvent : MonoBehaviour, ISaveable
    {
        [SerializeField] private float duration = 75f;
        [SerializeField] private GameObject[] spawns;
        [SerializeField] private float[] spawnTimes;
        [SerializeField] private float noiseInterval = 6f;
        [SerializeField] private float noiseRadius = 60f;
        [SerializeField] private Door elevatorDoor;
        [SerializeField] private UnityEvent onBegin;
        [SerializeField] private UnityEvent onFinished;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip alarmLoop;
        [SerializeField] private AudioClip finishedClip;

        public bool IsRunning { get; private set; }
        public bool IsFinished { get; private set; }

        public void Begin()
        {
            if (IsRunning || IsFinished) return;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            IsRunning = true;
            MusicDirector.ForceDanger(MusicDirector.Danger.Chase, duration + 5f);
            onBegin?.Invoke();
            if (audioSource != null && alarmLoop != null)
            {
                audioSource.clip = alarmLoop;
                audioSource.loop = true;
                audioSource.Play();
            }
            Message($"Elevator called. Arrival in {Mathf.RoundToInt(duration)} seconds. Hold on.");

            bool[] spawned = new bool[spawns != null ? spawns.Length : 0];
            float nextNoise = 0f;
            int lastAnnounce = Mathf.CeilToInt(duration);
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                for (int i = 0; i < spawned.Length; i++)
                {
                    float at = spawnTimes != null && i < spawnTimes.Length ? spawnTimes[i] : 0f;
                    if (spawned[i] || t < at) continue;
                    spawned[i] = true;
                    if (spawns[i] != null) spawns[i].SetActive(true);
                }
                if (t >= nextNoise)
                {
                    nextNoise = t + noiseInterval;
                    NoiseSystem.Emit(transform.position, noiseRadius, NoiseKind.Gunshot, gameObject);
                }
                int left = Mathf.CeilToInt(duration - t);
                if (left != lastAnnounce && (left == 60 || left == 45 || left == 30 || left == 15 || left <= 5))
                    Message(left <= 5 ? left.ToString() : $"Elevator arriving in {left} seconds...");
                lastAnnounce = left;
                yield return null;
            }

            IsRunning = false;
            IsFinished = true;
            if (audioSource != null)
            {
                audioSource.Stop();
                if (finishedClip != null) audioSource.PlayOneShot(finishedClip);
            }
            if (elevatorDoor != null)
            {
                elevatorDoor.Unlock();
                elevatorDoor.SetOpen(true, elevatorDoor.transform.position - elevatorDoor.transform.forward);
            }
            Message("The elevator is here. GET IN!");
            onFinished?.Invoke();
        }

        private static void Message(string text)
        {
            var interactor = FindAnyObjectByType<PlayerInteractor>();
            if (interactor != null) interactor.ShowMessage(text);
        }

        public string CaptureState() => IsFinished ? "1" : IsRunning ? "2" : "0";

        public void RestoreState(string state)
        {
            IsFinished = state == "1";
            if (state == "2" && isActiveAndEnabled) StartCoroutine(Again()); // saved while waiting: the wait starts over
        }

        private IEnumerator Again()
        {
            yield return new WaitForSeconds(1.5f);
            Begin();
        }
    }
}
