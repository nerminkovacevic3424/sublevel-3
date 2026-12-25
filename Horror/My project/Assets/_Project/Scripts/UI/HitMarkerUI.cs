using HorrorGame.Weapons;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// A small cross around the crosshair that flashes when a shot or swing lands, with a dry
    /// tick; bigger and red on a kill. Only runs (Update) while it is fading.
    /// </summary>
    public class HitMarkerUI : MonoBehaviour
    {
        [SerializeField] private WeaponController weapons;
        [SerializeField] private CanvasGroup group;
        [Tooltip("The marker's lines (tinted on a kill).")]
        [SerializeField] private Graphic[] lines;
        [SerializeField] private Color hitColor = new Color(0.92f, 0.88f, 0.8f, 0.9f);
        [SerializeField] private Color killColor = new Color(0.85f, 0.12f, 0.08f, 1f);
        [SerializeField] private float holdTime = 0.08f;
        [SerializeField] private float fadeTime = 0.2f;
        [SerializeField] private float killScale = 1.35f;

        [Header("Audio (2D)")]
        [SerializeField] private AudioSource uiAudio;
        [SerializeField] private AudioClip hitClip;
        [SerializeField] private AudioClip killClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.45f;

        private float timer;
        private int soundFrame = -1;

        private void Awake()
        {
            if (group != null) group.alpha = 0f;
            if (weapons != null) weapons.HitConfirmed += OnHit;
            enabled = false;
        }

        private void OnDestroy()
        {
            if (weapons != null) weapons.HitConfirmed -= OnHit;
        }

        private void OnHit(bool killed)
        {
            if (group == null) return;
            bool upgrade = killed || timer <= 0f; // a pellet hit never downgrades a kill marker
            if (upgrade)
            {
                Color c = killed ? killColor : hitColor;
                foreach (Graphic g in lines) if (g != null) g.color = c;
                transform.localScale = Vector3.one * (killed ? killScale : 1f);
            }
            timer = holdTime + fadeTime;
            group.alpha = 1f;
            enabled = true;

            // Shotgun pellets land together: one sound per frame, the kill sound wins.
            if (uiAudio == null) return;
            if (soundFrame == Time.frameCount && !killed) return;
            AudioClip clip = killed && killClip != null ? killClip : hitClip;
            if (clip != null) uiAudio.PlayOneShot(clip, volume);
            soundFrame = Time.frameCount;
        }

        private void Update()
        {
            timer -= Time.deltaTime;
            group.alpha = Mathf.Clamp01(timer / fadeTime);
            if (timer > 0f) return;
            group.alpha = 0f;
            enabled = false;
        }
    }
}
