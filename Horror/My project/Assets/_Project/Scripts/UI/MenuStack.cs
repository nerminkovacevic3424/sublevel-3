using System;
using System.Collections.Generic;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace HorrorGame.UI
{
    /// <summary>
    /// Keeps track of open screens (note reader, inventory; later the pause menu). While any is
    /// open, gameplay input is off and menu keys go to the top screen; screens that ask for it
    /// pause the game. Presses on the frame a screen opens or closes are ignored, so the same
    /// key (E, Tab) can open one thing without instantly closing it.
    /// </summary>
    public class MenuStack : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerDeath death;
        [Header("Audio (2D)")]
        [SerializeField] private AudioSource uiAudio;
        [SerializeField] private AudioClip navigateClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.5f;

        private readonly List<IMenuScreen> stack = new List<IMenuScreen>();
        private int changedFrame = -1;
        private bool paused;
        private bool audioPaused;

        public bool IsOpen => stack.Count > 0;
        public IMenuScreen Top => stack.Count > 0 ? stack[stack.Count - 1] : null;
        /// <summary>Unscaled time when the last screen closed (to ignore the closing key press elsewhere).</summary>
        public float LastClosedTime { get; private set; } = float.NegativeInfinity;

        public event Action Changed;

        private void OnEnable()
        {
            if (input == null) return;
            input.UIBackPressed += OnBack;
            input.UISubmitPressed += OnSubmit;
            input.UINavigatePressed += OnNavigate;
        }

        private void OnDisable()
        {
            if (input == null) return;
            input.UIBackPressed -= OnBack;
            input.UISubmitPressed -= OnSubmit;
            input.UINavigatePressed -= OnNavigate;
        }

        private void Awake()
        {
            // Menu clicks must still play while the rest of the game's audio is paused.
            if (uiAudio != null) uiAudio.ignoreListenerPause = true;
        }

        private void OnDestroy()
        {
            // Never leave the game frozen or silent (e.g. quitting to the menu from the pause menu).
            if (paused) Time.timeScale = 1f;
            if (audioPaused) AudioListener.pause = false;
        }

        /// <summary>Opens a screen on top. Returns false if it can't (already open, player dead).</summary>
        public bool Push(IMenuScreen screen)
        {
            if (screen == null || stack.Contains(screen)) return false;
            if (death != null && death.IsDead) return false;
            stack.Add(screen);
            Apply();
            return true;
        }

        public void Pop(IMenuScreen screen)
        {
            if (!stack.Remove(screen)) return;
            LastClosedTime = Time.unscaledTime;
            Apply();
        }

        public void PlayNavigate()
        {
            if (uiAudio != null && navigateClip != null) uiAudio.PlayOneShot(navigateClip, volume);
        }

        private void Apply()
        {
            changedFrame = Time.frameCount;

            bool dead = death != null && death.IsDead;
            if (input != null && !dead) input.SetInputEnabled(stack.Count == 0);

            bool wantPause = false;
            foreach (IMenuScreen s in stack) wantPause |= s.PausesGame;
            bool wantCursor = Top != null && Top.UsesCursor;
            PlayerLook.SetCursorLocked(!wantCursor);
            if (!wantCursor && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (wantPause != paused)
            {
                paused = wantPause;
                Time.timeScale = paused ? 0f : 1f;
            }
            // The pause menu (and settings opened from it) silences the world; reading a note doesn't.
            bool wantAudioPause = false;
            foreach (IMenuScreen s in stack) wantAudioPause |= s is PauseMenuUI;
            if (wantAudioPause != audioPaused)
            {
                audioPaused = wantAudioPause;
                AudioListener.pause = audioPaused;
            }
            Changed?.Invoke();
        }

        private bool Ready => stack.Count > 0 && Time.frameCount != changedFrame;

        private void OnBack()
        {
            if (Ready) Top.OnBack();
        }

        private void OnSubmit()
        {
            if (Ready) Top.OnSubmit();
        }

        private void OnNavigate(int direction)
        {
            if (Ready) Top.OnNavigate(direction);
        }
    }
}
