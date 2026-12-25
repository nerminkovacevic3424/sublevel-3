using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Menu button polish: when highlighted (mouse over or keyboard/gamepad selection) a red
    /// accent bar grows on the left, the label slides right and brightens, and a soft tick
    /// plays, and a switch when it is pressed. Hovering also selects the button, so mouse and keyboard never disagree.
    /// Uses unscaled time (works while the game is paused).
    /// </summary>
    public class MenuButtonFX : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, ISubmitHandler
    {
        [SerializeField] private RectTransform accent;
        [SerializeField] private RectTransform label;
        [SerializeField] private Text labelText;
        [SerializeField] private Color normalText = new Color(0.72f, 0.7f, 0.66f);
        [SerializeField] private Color activeText = new Color(1f, 0.95f, 0.88f);
        [SerializeField] private float slide = 14f;
        [SerializeField] private float accentWidth = 5f;
        [SerializeField] private float speed = 14f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip hoverClip;
        [Tooltip("When the button is pressed.")]
        [SerializeField] private AudioClip clickClip;

        private Vector2 labelRest;
        private bool active;
        private float blend;
        private Selectable selectable;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            if (label != null) labelRest = label.anchoredPosition;
            Apply(0f);
        }

        private void OnDisable()
        {
            active = false;
            blend = 0f;
            Apply(0f);
        }

        public void OnSelect(BaseEventData e) => SetActive(true);
        public void OnDeselect(BaseEventData e) => SetActive(false);

        public void OnPointerEnter(PointerEventData e)
        {
            if (selectable != null && selectable.interactable && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnPointerExit(PointerEventData e) { }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && selectable != null && selectable.IsInteractable()) Click();
        }

        public void OnSubmit(BaseEventData e) => Click();

        /// <summary>How many presses were heard (for the automatic test).</summary>
        public static int Clicks { get; private set; }

        private void Click()
        {
            if (audioSource == null || clickClip == null) return;
            audioSource.PlayOneShot(clickClip, 0.8f);
            Clicks++;
        }

        private void SetActive(bool value)
        {
            if (value == active) return;
            active = value;
            if (active && audioSource != null && hoverClip != null && isActiveAndEnabled) audioSource.PlayOneShot(hoverClip, 0.35f);
        }

        private void Update()
        {
            float target = active ? 1f : 0f;
            if (Mathf.Approximately(blend, target)) return;
            blend = Mathf.MoveTowards(blend, target, Time.unscaledDeltaTime * speed * 0.5f);
            Apply(Mathf.SmoothStep(0f, 1f, blend));
        }

        private void Apply(float k)
        {
            if (accent != null) accent.sizeDelta = new Vector2(accentWidth * k, accent.sizeDelta.y);
            if (label != null) label.anchoredPosition = labelRest + new Vector2(slide * k, 0f);
            if (labelText != null) labelText.color = Color.Lerp(normalText, activeText, k);
        }
    }
}
