using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// A small, pale name above a pickup ("Pistol ammo", "Battery", "Fuse"), only from close by.
    /// It fades in as you approach,
    /// always faces the camera, and the item model under it slowly turns and bobs.
    /// Distance is checked a few times a second; the label disappears with its pickup.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public class PickupLabel : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [Tooltip("Optional: the item's model, turned and bobbed so it catches the eye.")]
        [SerializeField] private Transform spinTarget;
        [SerializeField] private float showDistance = 2.8f;
        [SerializeField] private float fullDistance = 1.7f;
        [SerializeField] private float spinSpeed = 35f;
        [SerializeField] private float bobHeight = 0.025f;

        private static Transform cameraTransform;
        private float nextCheck;
        private float targetAlpha;
        private Vector3 spinRest;
        private float phase;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => cameraTransform = null;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
            if (spinTarget != null) spinRest = spinTarget.localPosition;
            phase = Random.value * 10f;
            nextCheck = Random.value * 0.25f;
        }

        private void LateUpdate()
        {
            if (cameraTransform == null)
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                cameraTransform = cam.transform;
            }

            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.25f;
                float d = Vector3.Distance(cameraTransform.position, transform.position);
                targetAlpha = Mathf.Clamp01(Mathf.InverseLerp(showDistance, fullDistance, d));
            }

            if (spinTarget != null && targetAlpha > 0f)
            {
                phase += Time.deltaTime;
                spinTarget.localRotation = Quaternion.Euler(0f, phase * spinSpeed, 0f);
                spinTarget.localPosition = spinRest + new Vector3(0f, Mathf.Sin(phase * 2f) * bobHeight, 0f);
            }

            if (group == null) return;
            if (!Mathf.Approximately(group.alpha, targetAlpha))
                group.alpha = Mathf.MoveTowards(group.alpha, targetAlpha, Time.deltaTime * 3f);
            if (group.alpha <= 0f) return;

            // Billboard: face the camera, upright.
            Vector3 away = group.transform.position - cameraTransform.position;
            away.y = 0f;
            if (away.sqrMagnitude > 0.0001f) group.transform.rotation = Quaternion.LookRotation(away);
        }

        /// <summary>Set by the builder.</summary>
        public void SetText(string text)
        {
            var label = GetComponentInChildren<Text>(true);
            if (label != null) label.text = text;
        }
    }
}
