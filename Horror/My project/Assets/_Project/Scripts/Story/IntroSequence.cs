using System;
using System.Collections;
using HorrorGame.Core;
using HorrorGame.Player;
using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace HorrorGame.Story
{
    /// <summary>
    /// The opening of a new game: a tape from 1987, the title, and the player waking up on the ground in the
    /// forest. It also shows every other scene of the game (see Cutscene): camera shots of the real levels, a
    /// black screen with voices, the counter of a tape, a written page, or a question that waits for a button.
    /// Any key asks, a second press skips. Continuing a save doesn't play the opening.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class IntroSequence : MonoBehaviour
    {
        [Serializable]
        public struct Shot
        {
            [Tooltip("Off = a black screen.")]
            public bool showWorld;
            public Vector3 from, to, lookFrom, lookTo;
            public float seconds;
            [TextArea(1, 4)] public string caption;
            public AudioClip clip;
            [Tooltip("Whoever says the caption.")]
            public AudioClip voice;
            [Range(0f, 1f)] public float shake;
            [Tooltip("Switched on only while this shot is on screen.")]
            public GameObject[] show;
            [Tooltip("Cut to and from this shot, instead of fading to black.")]
            public bool cut;
            [Tooltip("Seconds before the voice starts. 0 = 0.8.")]
            public float voiceDelay;
            [Tooltip("Further sounds and voices during the shot.")]
            public Cue[] cues;
            [Tooltip("The counter of a tape recorder runs from x to y. Both 0 = no counter.")]
            public Vector2Int counter;
            [Tooltip("Written on a sheet of paper in the middle of the picture.")]
            [TextArea(1, 8)] public string page;
            [Tooltip("The scene waits for the interact button under these words.")]
            public string ask;
            [Tooltip("Every sound in the game stops while this shot is shown.")]
            public bool silence;
            public float roll;
            [Tooltip("0 = the usual 55 degrees.")]
            public float fieldOfView;
        }

        [Serializable]
        public struct Cue
        {
            public float at;
            public AudioClip clip;
            [Range(0f, 1f)] public float volume;
            [Tooltip("-1 left, 1 right, 0 everywhere.")]
            [Range(-1f, 1f)] public float side;
            public string caption;
        }

        /// <summary>Set by the main menu's New Game.</summary>
        public static bool Requested;

        [SerializeField] private Shot[] shots;
        [SerializeField] private Camera view;
        [SerializeField] private Canvas canvas;
        [SerializeField] private CanvasGroup black;
        [SerializeField] private CanvasGroup captionGroup;
        [SerializeField] private Text caption;
        [SerializeField] private CanvasGroup titleGroup;
        [SerializeField] private Text skipHint;
        [SerializeField] private RectTransform upperLid;
        [SerializeField] private RectTransform lowerLid;
        [SerializeField] private AudioSource voice;
        [SerializeField] private AudioSource drone;
        [SerializeField] private float fade = 0.9f;
        [Header("Tape, page and question")]
        [SerializeField] private Text counterText;
        [SerializeField] private CanvasGroup pageGroup;
        [SerializeField] private Text pageText;
        [SerializeField] private Text askText;
        [SerializeField] private AudioClip titleClip;
        [Header("Waking up")]
        [Tooltip("Between the first blinks and getting up.")]
        [SerializeField] private Shot[] waking = new Shot[0];
        [SerializeField] private Vector3 lyingAt = new Vector3(0.35f, 0.22f, 0.7f);
        [SerializeField] private Vector3 lyingLook = new Vector3(-0.2f, 0.5f, -0.9f);
        [SerializeField] private StoryDirector story;

        private PlayerInputHandler input;
        private WeaponController weapons;
        private Camera playerCamera;
        private Canvas hud;
        private Renderer[] hidden = new Renderer[0];
        private Light[] lights = new Light[0];
        private AI.EnemyBrain[] monsters = new AI.EnemyBrain[0];
        private bool skip;
        private float asked = float.NegativeInfinity;

        /// <summary>The camera that shows the picture while it plays.</summary>
        public Camera View => view;
        public bool IsPlaying { get; private set; }
        public int ShotIndex { get; private set; } = -1;
        public int ShotCount => shots.Length;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Requested = false;

        private AudioSource left, right;

        private AudioSource Side(float pan)
        {
            var s = voice.gameObject.AddComponent<AudioSource>();
            s.outputAudioMixerGroup = voice.outputAudioMixerGroup;
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.priority = 0;
            s.panStereo = pan;
            HorrorGame.Core.ClearSpeech.Set(s);
            return s;
        }

        private void Awake()
        {
            HorrorGame.Core.ClearSpeech.Set(voice);
            left = Side(-0.75f);
            right = Side(0.75f);
            view.enabled = false;
            canvas.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (!Requested) return;
            Requested = false;
            StartCoroutine(Run());
        }

        /// <summary>Straight to the start of the game.</summary>
        public void Skip() => skip = true;

        private void Update()
        {
            if (!IsPlaying || SceneLoader.IsLoading) return;
            bool pressed = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame
                           || Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame
                           || Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame);
            if (pressed)
            {
                if (Time.unscaledTime < asked + 3f && Time.unscaledTime > asked + 0.15f) skip = true;
                else asked = Time.unscaledTime;
            }
            Color c = skipHint.color;
            c.a = Mathf.MoveTowards(c.a, Time.unscaledTime < asked + 3f && !skip ? 0.8f : 0f, 3f * Time.unscaledDeltaTime);
            skipHint.color = c;
        }

        private IEnumerator Run()
        {
            Take();
            while (SceneLoader.IsLoading) yield return null;
            skip = false;
            for (int i = 0; i < shots.Length && !skip; i++)
            {
                ShotIndex = i;
                yield return Play(shots[i], i + 1 < shots.Length && shots[i + 1].cut);
            }
            ShotIndex = shots.Length;
            HushAll();
            yield return Title();
            yield return Blink();
            for (int i = 0; i < waking.Length && !skip; i++) yield return Play(waking[i], true);
            Clean();
            yield return Rise();
            Give();
            if (drone != null) drone.Stop();
            skipHint.color = Color.clear;
            canvas.gameObject.SetActive(false);
            if (story != null) story.Begin();
        }

        private void HushAll() { voice.Stop(); left.Stop(); right.Stop(); }

        /// <summary>nextCuts = the next shot follows without a fade.</summary>
        private IEnumerator Play(Shot shot, bool nextCuts)
        {
            Show(shot, true);
            view.fieldOfView = shot.fieldOfView > 0f ? shot.fieldOfView : 55f;
            if (caption.text != shot.caption) { caption.text = shot.caption; captionGroup.alpha = 0f; }
            pageText.text = shot.page;
            if (shot.silence) AudioListener.pause = true;
            if (shot.clip != null) voice.PlayOneShot(shot.clip);
            float delay = shot.voiceDelay > 0f ? shot.voiceDelay : 0.8f, shown = 0f;
            bool spoken = shot.voice == null, tape = shot.counter != Vector2Int.zero, page = !string.IsNullOrEmpty(shot.page);
            int next = 0;
            Cue[] cues = shot.cues ?? Array.Empty<Cue>();
            for (float t = 0f; t < shot.seconds && !skip; t += Time.deltaTime)
            {
                float k = t / shot.seconds, end = shot.seconds - t;
                if (!spoken && t > delay) { spoken = true; voice.PlayOneShot(shot.voice, 1f); }
                while (next < cues.Length && t >= cues[next].at)
                {
                    Cue c = cues[next++];
                    if (c.clip != null) (c.side < -0.1f ? left : c.side > 0.1f ? right : voice).PlayOneShot(c.clip, c.volume);
                    if (!string.IsNullOrEmpty(c.caption)) { caption.text = c.caption; shown = t; }
                }
                if (shot.showWorld) Look(Vector3.Lerp(shot.from, shot.to, k), Vector3.Lerp(shot.lookFrom, shot.lookTo, k), shot.roll, shot.shake);
                float edge = Mathf.Min(shot.cut ? 1f : t / fade, nextCuts ? 1f : end / fade);
                black.alpha = shot.showWorld ? 1f - Mathf.Clamp01(edge) : 1f;
                captionGroup.alpha = caption.text == "" ? 0f : Mathf.Clamp01(Mathf.Min(t - shown - (shown > 0f ? 0f : 0.4f), end - 0.2f) / 0.4f);
                pageGroup.alpha = page ? Mathf.Clamp01(Mathf.Min(t - 0.3f, end) / 0.5f) : 0f;
                counterText.text = tape ? Counter(Mathf.RoundToInt(Mathf.Lerp(shot.counter.x, shot.counter.y, k))) : "";
                yield return null;
            }
            if (!string.IsNullOrEmpty(shot.ask) && !skip) yield return Question(shot);
            if (shot.silence) AudioListener.pause = false;
            if (!nextCuts || skip) { captionGroup.alpha = 0f; black.alpha = 1f; }
            Show(shot, false);
        }

        private static string Counter(int seconds) => $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";

        /// <summary>The picture holds until the player presses the button. Nothing else goes on without them.</summary>
        private IEnumerator Question(Shot shot)
        {
            Answered = false;
            askText.text = "[E]   " + shot.ask;
            black.alpha = shot.showWorld ? 0f : 1f;
            for (float t = 0f; !Answered && !skip; t += Time.deltaTime)
            {
                Color c = askText.color;
                c.a = Mathf.Clamp01(t / 0.6f) * (0.75f + 0.25f * Mathf.Sin(t * 3f));
                askText.color = c;
                if (shot.showWorld) Look(shot.to, shot.lookTo, shot.roll, shot.shake);
                if (t > 0.4f && (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame
                                 || Gamepad.current != null && Gamepad.current.rightShoulder.wasPressedThisFrame)) Answered = true;
                yield return null;
            }
            askText.text = "";
        }

        /// <summary>A question in a scene has been answered. (Settable for the automatic test.)</summary>
        public bool Answered { get; set; }
        public bool IsAsking => askText.text != "";

        private void Clean()
        {
            AudioListener.pause = false;
            counterText.text = askText.text = pageText.text = "";
            pageGroup.alpha = captionGroup.alpha = 0f;
            view.fieldOfView = 55f;
        }

        private static void Show(Shot shot, bool on)
        {
            if (shot.show != null) foreach (GameObject go in shot.show) if (go != null) go.SetActive(on);
        }

        /// <summary>
        /// Any scene later in the game: the same camera, black bars and skipping as the intro. "between" runs in
        /// the dark after the last picture, before the player has their eyes back.
        /// </summary>
        public Coroutine PlayScene(Shot[] scene, Action between, bool stayDark) => StartCoroutine(Scene(scene, between, stayDark));

        private IEnumerator Scene(Shot[] scene, Action between, bool stayDark)
        {
            while (IsPlaying) yield return null;
            Take();
            var body = playerCamera.GetComponentInParent<Combat.Health>();
            bool before = body.Invulnerable;
            body.Invulnerable = true;
            skip = false;
            asked = float.NegativeInfinity;
            for (int i = 0; i < scene.Length && !skip; i++) { ShotIndex = i; yield return Play(scene[i], i + 1 < scene.Length && scene[i + 1].cut); }
            HushAll();
            Clean();
            black.alpha = 1f;
            between?.Invoke();
            body.Invulnerable = before;
            if (stayDark)
            {
                // The credits take over: they are part of the HUD, so the dark goes behind it.
                canvas.sortingOrder = -10;
                skipHint.color = Color.clear;
                hud.enabled = true;
                IsPlaying = false;
                yield break;
            }
            yield return null;
            Give();
            if (drone != null) drone.Stop();
            skipHint.color = Color.clear;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.8f) { black.alpha = 1f - t; yield return null; }
            black.alpha = 0f;
            canvas.gameObject.SetActive(false);
        }

        private float Speed => skip ? 2.2f : 1f;

        /// <summary>Two slow blinks.</summary>
        private IEnumerator Blink()
        {
            Lids(0f);
            Look(lyingAt, lyingLook, 62f, 0f);
            black.alpha = 0f;
            foreach ((float open, float seconds) in new[] { (0.35f, 1.1f), (0f, 0.7f), (0.7f, 1.2f), (0f, 0.4f), (1f, 1.3f) })
            {
                float from = lid;
                for (float t = 0f; t < 1f; t += Time.deltaTime * Speed / seconds)
                {
                    Lids(Mathf.Lerp(from, open, Mathf.SmoothStep(0f, 1f, t)));
                    yield return null;
                }
            }
        }

        /// <summary>From the ground up on their feet, into the player's own eyes.</summary>
        private IEnumerator Rise()
        {
            Transform eye = playerCamera.transform;
            Look(lyingAt, lyingLook, 62f, 0f);
            Lids(1f);
            black.alpha = 0f;
            Quaternion lying = view.transform.rotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime * Speed / 3.4f)
            {
                float s = Mathf.SmoothStep(0f, 1f, t), rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.5f - 0.5f));
                Vector3 p = Vector3.Lerp(lyingAt, eye.position, s);
                p.y = Mathf.Lerp(lyingAt.y, eye.position.y, rise);
                view.transform.SetPositionAndRotation(p, Quaternion.Slerp(lying, eye.rotation, s));
                yield return null;
            }
        }

        private float lid;

        private void Lids(float open)
        {
            lid = open;
            upperLid.anchorMin = new Vector2(0f, 0.5f + 0.5f * open);
            lowerLid.anchorMax = new Vector2(1f, 0.5f - 0.5f * open);
        }

        private void Look(Vector3 at, Vector3 target, float roll, float shake)
        {
            float t = Time.time;
            Vector3 sway = new Vector3(Mathf.PerlinNoise(t * 0.4f, 1f) - 0.5f, Mathf.PerlinNoise(t * 0.4f, 5f) - 0.5f, 0f) * 1.2f;
            Vector3 jolt = new Vector3(Mathf.PerlinNoise(t * 19f, 9f) - 0.5f, Mathf.PerlinNoise(t * 23f, 3f) - 0.5f, Mathf.PerlinNoise(t * 17f, 7f) - 0.5f) * (shake * 14f);
            view.transform.SetPositionAndRotation(at, Quaternion.LookRotation(target - at) * Quaternion.Euler(sway + jolt) * Quaternion.Euler(0f, 0f, roll));
        }

        /// <summary>Takes the game away from the player...</summary>
        private void Take()
        {
            IsPlaying = true;
            var motor = FindAnyObjectByType<PlayerMotor>();
            input = motor.GetComponent<PlayerInputHandler>();
            weapons = motor.GetComponentInChildren<WeaponController>();
            if (Camera.main != null) playerCamera = Camera.main; // after an ending it is still off, from the scene before the credits
            hud = motor.transform.Find("HUD").GetComponent<Canvas>();
            input.SetInputEnabled(false);
            var goggles = motor.GetComponentInChildren<Lighting.NightVision>(true);
            if (goggles != null) goggles.SwitchOff();
            if (weapons != null) weapons.SetBlocked(true);
            hud.enabled = false;
            hidden = Array.FindAll(motor.GetComponentsInChildren<Renderer>(), r => r.enabled);
            foreach (Renderer r in hidden) r.enabled = false;
            lights = Array.FindAll(motor.GetComponentsInChildren<Light>(), l => l.enabled);
            foreach (Light l in lights) l.enabled = false;
            // Nothing hunts, or walks through a shot, until the player can move.
            monsters = Array.FindAll(FindObjectsByType<AI.EnemyBrain>(), m => m.enabled);
            foreach (AI.EnemyBrain m in monsters) m.enabled = false;
            canvas.gameObject.SetActive(true);
            canvas.sortingOrder = 500;
            Lids(1f);
            black.alpha = 1f;
            captionGroup.alpha = titleGroup.alpha = 0f;
            Clean();
            skipHint.color = Color.clear;
            playerCamera.enabled = false;
            view.enabled = true;
            if (drone != null) drone.Play();
        }

        /// <summary>...and gives it back.</summary>
        private void Give()
        {
            view.enabled = false;
            playerCamera.enabled = true;
            foreach (Renderer r in hidden) if (r != null) r.enabled = true;
            foreach (Light l in lights) if (l != null) l.enabled = true;
            foreach (AI.EnemyBrain m in monsters) if (m != null) m.enabled = true;
            hud.enabled = true;
            if (weapons != null) weapons.SetBlocked(false);
            input.SetInputEnabled(true);
            IsPlaying = false;
        }

        /// <summary>The name of the game, on black, after the tape.</summary>
        private IEnumerator Title()
        {
            skipHint.color = Color.clear;
            black.alpha = 1f;
            captionGroup.alpha = 0f;
            counterText.text = "";
            if (titleClip != null) voice.PlayOneShot(titleClip);
            float all = skip ? 2.5f : 5.5f;
            for (float t = 0f; t < all; t += Time.deltaTime)
            {
                titleGroup.alpha = Mathf.Clamp01(Mathf.Min(t * 4f, (all - t) / 1.2f));
                yield return null;
            }
            titleGroup.alpha = 0f;
        }
    }
}
