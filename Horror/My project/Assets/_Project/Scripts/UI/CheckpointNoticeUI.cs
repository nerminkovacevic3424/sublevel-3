using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>Briefly shows "Checkpoint reached" when a Checkpoint trigger saves.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class CheckpointNoticeUI : MonoBehaviour
    {
        [SerializeField] private Text label;
        [SerializeField] private string message = "Checkpoint reached";
        [SerializeField] private float visibleSeconds = 2.5f;
        [SerializeField] private float fadeSpeed = 1.5f;

        private CanvasGroup group;
        private float timer;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = 0f;
        }

        private void OnEnable() => CheckpointManager.CheckpointReached += OnReached;
        private void OnDisable() => CheckpointManager.CheckpointReached -= OnReached;

        private void OnReached(CheckpointData data)
        {
            if (label != null) label.text = message;
            timer = visibleSeconds;
            group.alpha = 1f;
        }

        private void Update()
        {
            if (group.alpha <= 0f) return;
            timer -= Time.deltaTime;
            if (timer <= 0f) group.alpha = Mathf.MoveTowards(group.alpha, 0f, fadeSpeed * Time.deltaTime);
        }
    }
}
