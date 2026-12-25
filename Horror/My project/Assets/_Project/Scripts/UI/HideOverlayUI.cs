using HorrorGame.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>The view from a hiding place: through the slats of a locker door, or from under a bed.</summary>
    public class HideOverlayUI : MonoBehaviour
    {
        [SerializeField] private PlayerHiding hiding;
        [SerializeField] private CanvasGroup slats;
        [SerializeField] private CanvasGroup low;

        private void Update()
        {
            bool inside = hiding.Spot != null;
            float shut = inside ? Mathf.InverseLerp(0.55f, 1f, hiding.Blend) : 0f;
            slats.alpha = inside && hiding.Spot.Slats ? shut : 0f;
            low.alpha = inside && !hiding.Spot.Slats ? shut : 0f;
            // Breathing: the view rises and falls a little.
            float breath = Mathf.Sin(Time.time * 1.9f) * 7f;
            if (slats.alpha > 0f) ((RectTransform)slats.transform).anchoredPosition = new Vector2(0f, breath);
            if (low.alpha > 0f) ((RectTransform)low.transform).anchoredPosition = new Vector2(0f, breath);
        }
    }
}
