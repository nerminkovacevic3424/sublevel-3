using HorrorGame.Core;
using HorrorGame.Player;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Esc / Start: freezes the game and shows Resume, Settings, Load Last Checkpoint and
    /// Main Menu, plus the current objective. Esc again resumes. Mouse, keyboard or gamepad.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour, IMenuScreen
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private MenuStack menus;
        [SerializeField] private SettingsUI settings;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text objectiveText;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button checkpointButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private string fallbackMainMenuScene = "MainMenu";

        [Header("Audio (2D)")]
        [SerializeField] private AudioSource uiAudio;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.6f;

        public bool IsOpen { get; private set; }
        public bool PausesGame => true;
        public bool UsesCursor => true;

        private void Awake()
        {
            resumeButton.onClick.AddListener(Close);
            settingsButton.onClick.AddListener(OpenSettings);
            checkpointButton.onClick.AddListener(LoadCheckpoint);
            mainMenuButton.onClick.AddListener(QuitToMenu);
            SetVisible(false);
        }

        private void OnEnable()
        {
            if (input != null) input.PausePressed += Open;
        }

        private void OnDisable()
        {
            if (input != null) input.PausePressed -= Open;
        }

        public void Open()
        {
            if (IsOpen || menus == null) return;
            if (Time.unscaledTime - menus.LastClosedTime < 0.2f) return; // the Esc that just closed a note
            GameManager gm = GameManager.Instance;
            if (gm != null && gm.IsEnding) return;
            if (!menus.Push(this)) return;
            IsOpen = true;
            ObjectiveData objective = gm != null ? gm.CurrentObjective : null;
            objectiveText.text = objective != null ? "Objective:  " + objective.text : "";
            checkpointButton.interactable = CheckpointManager.Last != null;
            SetVisible(true);
            Select(resumeButton);
            Play(openClip);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            SetVisible(false);
            Play(closeClip);
            menus.Pop(this);
        }

        public void OnNavigate(int direction) { } // the EventSystem moves between buttons
        public void OnSubmit() { }
        public void OnBack() => Close();

        private void OpenSettings()
        {
            if (settings == null) return;
            SetVisible(false);
            settings.Open(() =>
            {
                SetVisible(true);
                Select(settingsButton);
            });
        }

        private void LoadCheckpoint()
        {
            SetInteractable(false);
            CheckpointManager.LoadLastCheckpoint(); // also resets the time scale
        }

        private void QuitToMenu()
        {
            SetInteractable(false);
            Time.timeScale = 1f;
            GameManager gm = GameManager.Instance;
            HorrorGame.Core.SceneLoader.Load(gm != null ? gm.MainMenuScene : fallbackMainMenuScene);
        }

        private static void Select(Selectable s)
        {
            if (EventSystem.current != null && s != null) EventSystem.current.SetSelectedGameObject(s.gameObject);
        }

        private void SetInteractable(bool on)
        {
            if (group != null) group.interactable = on;
        }

        private void SetVisible(bool visible)
        {
            if (group == null) return;
            group.alpha = visible ? 1f : 0f;
            group.interactable = visible;
            group.blocksRaycasts = visible;
            if (group.gameObject != gameObject) group.gameObject.SetActive(visible);
        }

        private void Play(AudioClip clip)
        {
            if (uiAudio != null && clip != null) uiAudio.PlayOneShot(clip, volume);
        }
    }
}
