using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Menu button polish: when highlighted (mouse over or keyboard/gamepad selection) a red
    /// accent bar grows on the left, the label slides right and brightens, and a soft tick
    /// plays. Hovering also selects the button, so mouse and keyboard never disagree.
    /// Uses unscaled time (works while the game is paused).
    /// </summary>
    public class MenuButtonFX : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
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

        private Vector2 labelRest;
        private bool active;
        private float blend;
        private Selectable selectable;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            normalText=new Color(.72f,.83f,.81f);
            activeText=new Color(1,.73f,.34f);
            slide=22; accentWidth=7;
            if(accent && accent.TryGetComponent<Image>(out var stripe)) stripe.color=activeText;
            if(selectable && selectable.targetGraphic) {
                var colors=selectable.colors;
                colors.normalColor=new Color(.09f,.17f,.18f,.6f);
                colors.highlightedColor=colors.selectedColor=new Color(.19f,.32f,.32f,.82f);
                colors.pressedColor=new Color(.43f,.29f,.11f);
                selectable.colors=colors;
            }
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
