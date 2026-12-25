using System.Collections;
using HorrorGame.Player;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// After death: waits a moment, fades the screen to black, then shows the title and a
    /// "Load last checkpoint" button (mouse, keyboard Enter or gamepad A).
    /// Uses unscaled time so it also works if something pauses the game.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class DeathScreenUI : MonoBehaviour
    {
        [SerializeField] private PlayerDeath playerDeath;
        [SerializeField] private VitalsSettings settings;
        [Tooltip("Black full-screen image; fades in first.")]
        [SerializeField] private CanvasGroup blackout;
        [Tooltip("Title and button; fade in after the blackout.")]
        [SerializeField] private CanvasGroup content;
        [SerializeField] private Button loadCheckpointButton;

        private CanvasGroup root;

        private void Awake()
        {
            root = GetComponent<CanvasGroup>();
            SetGroup(root, 0f, false);
            SetGroup(blackout, 0f, false);
            SetGroup(content, 0f, false);
            loadCheckpointButton.onClick.AddListener(OnLoadClicked);
        }

        private void OnDestroy() => loadCheckpointButton.onClick.RemoveListener(OnLoadClicked);

        private void OnEnable() => playerDeath.Died += OnDied;
        private void OnDisable() => playerDeath.Died -= OnDied;

        private void OnDied() => StartCoroutine(ShowRoutine());

        private IEnumerator ShowRoutine()
        {
            SetGroup(root, 1f, false);
            yield return new WaitForSecondsRealtime(settings.deathFadeDelay);

            yield return Fade(blackout, settings.deathFadeDuration);
            yield return new WaitForSecondsRealtime(0.4f);

            PlayerLook.SetCursorLocked(false);
            SetGroup(root, 1f, true);
            yield return Fade(content, 0.8f);
            SetGroup(content, 1f, true);

            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(loadCheckpointButton.gameObject);
        }

        private static IEnumerator Fade(CanvasGroup group, float duration)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(duration, 0.01f))
            {
                group.alpha = t * t * (3f - 2f * t); // smoothstep
                yield return null;
            }
            group.alpha = 1f;
        }

        private void OnLoadClicked()
        {
            loadCheckpointButton.interactable = false;
            PlayerLook.SetCursorLocked(true);
            CheckpointManager.LoadLastCheckpoint();
        }

        private static void SetGroup(CanvasGroup group, float alpha, bool interactive)
        {
            if (group == null) return;
            group.alpha = alpha;
            group.interactable = interactive;
            group.blocksRaycasts = interactive;
        }
    }
}
