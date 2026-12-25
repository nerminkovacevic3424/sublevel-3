using HorrorGame.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>Short messages above the prompt ("It's locked.", "Picked up Keycard"), then fades.</summary>
    public class MessageUI : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text label;
        [SerializeField] private float holdTime = 2.2f;
        [SerializeField] private float fadeTime = 0.6f;

        private float hideAt = float.NegativeInfinity;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
        }

        private void OnEnable()
        {
            if (interactor != null) interactor.MessageShown += Show;
        }

        private void OnDisable()
        {
            if (interactor != null) interactor.MessageShown -= Show;
        }

        public void Show(string text)
        {
            label.text = text;
            hideAt = Time.unscaledTime + holdTime;
            group.alpha = 1f;
        }

        private void Update()
        {
            if (group.alpha <= 0f || Time.unscaledTime < hideAt) return;
            group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.unscaledDeltaTime / Mathf.Max(fadeTime, 0.01f));
        }
    }
}
