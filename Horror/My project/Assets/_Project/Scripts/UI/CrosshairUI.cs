using HorrorGame.Weapons;
using UnityEngine;

namespace HorrorGame.UI
{
    /// <summary>
    /// A small centre dot (faint at the hip, bright while aiming) and four ticks that show how
    /// far shots can stray right now: they spread when you walk or jump and vanish when you aim.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class CrosshairUI : MonoBehaviour
    {
        [SerializeField] private WeaponController weapons;
        [Range(0f, 1f)] [SerializeField] private float hipAlpha = 0.35f;
        [SerializeField] private float fadeSpeed = 8f;
        [Tooltip("Optional ticks: right, left, up, down.")]
        [SerializeField] private RectTransform[] ticks;
        [SerializeField] private CanvasGroup tickGroup;
        [SerializeField] private float minGap = 5f;

        private static readonly Vector2[] Directions = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
        private RectTransform canvasRect;
        private float gap;

        private CanvasGroup group;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            group.alpha = hipAlpha;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null) canvasRect = canvas.rootCanvas.transform as RectTransform;
        }

        private void Update()
        {
            float target = weapons.IsAiming ? 1f : hipAlpha;
            if (!Mathf.Approximately(group.alpha, target))
                group.alpha = Mathf.MoveTowards(group.alpha, target, fadeSpeed * Time.deltaTime);
            UpdateTicks();
        }

        private void UpdateTicks()
        {
            if (ticks == null || ticks.Length < 4 || tickGroup == null || canvasRect == null) return;
            bool gun = weapons.Current != null && weapons.Current.Data.kind != WeaponKind.Melee;
            float alpha = gun && !weapons.IsAiming && !weapons.IsBlocked ? 1f : 0f;
            tickGroup.alpha = Mathf.MoveTowards(tickGroup.alpha, alpha, fadeSpeed * Time.deltaTime);
            if (!gun) return;

            // Degrees of spread to screen units at the current field of view.
            float spread = Mathf.Tan(weapons.CurrentSpread(weapons.Current.Data) * Mathf.Deg2Rad);
            float wanted = minGap + spread / Mathf.Tan(weapons.CameraFov * 0.5f * Mathf.Deg2Rad) * canvasRect.rect.height * 0.5f;
            gap = Mathf.Lerp(gap, wanted, 1f - Mathf.Exp(-14f * Time.deltaTime));
            for (int i = 0; i < 4; i++) ticks[i].anchoredPosition = Directions[i] * gap;
        }
    }
}
