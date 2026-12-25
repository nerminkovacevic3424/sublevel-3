using HorrorGame.Healing;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Medkit count ("MEDKITS  1 / 3  [H]") plus a progress bar that only shows while one
    /// is being used. Text updates on events; only the bar is touched per frame, and only while healing.
    /// </summary>
    public class MedkitHUD : MonoBehaviour
    {
        [SerializeField] private PlayerMedkits medkits;
        [SerializeField] private Text countText;
        [Tooltip("{0} = carried, {1} = most you can carry.")]
        [SerializeField] private string format = "MEDKITS  {0} / {1}   [H]";
        [Tooltip("Filled image (horizontal) inside a CanvasGroup; visible only while healing.")]
        [SerializeField] private Image progressFill;
        [SerializeField] private CanvasGroup progressGroup;
        [SerializeField] private Color normalColor = new Color(0.7f, 0.7f, 0.65f, 0.9f);
        [SerializeField] private Color emptyColor = new Color(0.45f, 0.45f, 0.42f, 0.6f);

        private void OnEnable()
        {
            medkits.CountChanged += OnCountChanged;
            medkits.UsingChanged += OnUsingChanged;
        }

        private void OnDisable()
        {
            medkits.CountChanged -= OnCountChanged;
            medkits.UsingChanged -= OnUsingChanged;
        }

        private void Start()
        {
            OnCountChanged(medkits.Count);
            OnUsingChanged(false);
        }

        private void OnCountChanged(int count)
        {
            countText.text = string.Format(format, count, medkits.Max);
            countText.color = count > 0 ? normalColor : emptyColor;
        }

        private void OnUsingChanged(bool usingKit)
        {
            if (progressGroup != null) progressGroup.alpha = usingKit ? 1f : 0f;
            if (progressFill != null) progressFill.fillAmount = 0f;
        }

        private void Update()
        {
            if (medkits.IsUsing && progressFill != null)
                progressFill.fillAmount = medkits.UseProgress;
        }
    }
}
