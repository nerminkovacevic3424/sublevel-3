using HorrorGame.Interaction;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// "[E]  Open" under the crosshair while the player looks at something usable.
    /// The text is only rebuilt when the prompt actually changes.
    /// </summary>
    public class InteractPromptUI : MonoBehaviour
    {
        [SerializeField] private PlayerInteractor interactor;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text label;
        [SerializeField] private string keyHint = "[E]";
        [SerializeField] private float fadeSpeed = 10f;

        private string shownPrompt;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
        }

        private void Update()
        {
            Interactable focus = interactor != null ? interactor.Focus : null;
            if (focus != null)
            {
                string prompt = focus.GetPrompt(interactor);
                if (!ReferenceEquals(prompt, shownPrompt))
                {
                    shownPrompt = prompt;
                    label.text = keyHint + "  " + prompt;
                }
            }
            if (group != null)
                group.alpha = Mathf.MoveTowards(group.alpha, focus != null ? 1f : 0f, fadeSpeed * Time.unscaledDeltaTime);
        }
    }
}
