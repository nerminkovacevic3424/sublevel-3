using System.Collections.Generic;
using HorrorGame.Items;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Full-screen note reader. W/S or arrows scroll long notes; E, Esc or Tab close it.
    /// Gameplay input is off while it's open (via MenuStack) and, by default, the game pauses.
    /// </summary>
    public class NoteReaderUI : MonoBehaviour, IMenuScreen
    {
        [SerializeField] private MenuStack menus;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text title;
        [SerializeField] private Text body;
        [Tooltip("The masked area the body scrolls inside.")]
        [SerializeField] private RectTransform viewport;
        [SerializeField] private Text scrollHint;
        [Tooltip("One ruled line of the sheet, repeated. It moves with the words.")]
        [SerializeField] private RawImage lines;
        [SerializeField] private float scrollStep = 90f;
        [SerializeField] private bool pauseWhileReading = true;

        [Header("Audio (2D)")]
        [SerializeField] private AudioSource uiAudio;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.7f;

        private float scroll;
        private float maxScroll;
        private float pitch, first;

        public bool IsOpen { get; private set; }
        public bool PausesGame => pauseWhileReading;
        public bool UsesCursor => false;

        private void Awake() => SetVisible(false);

        public void Open(NoteData note)
        {
            if (note == null) return;
            if (!IsOpen && (menus == null || !menus.Push(this))) return;
            IsOpen = true;
            title.text = note.title;
            body.text = note.body;
            Write(note);
            SetVisible(true);
            Play(openClip);

            // Work out how far the body can scroll (after the text has been laid out).
            Canvas.ForceUpdateCanvases();
            float height = body.preferredHeight + 12f;
            MeasureLines();
            maxScroll = viewport != null ? Mathf.Max(0f, height - viewport.rect.height) : 0f;
            SetScroll(0f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            SetVisible(false);
            Play(closeClip);
            if (menus != null) menus.Pop(this);
        }

        public void OnNavigate(int direction) => SetScroll(scroll + direction * scrollStep);
        public void OnSubmit() => Close();
        public void OnBack() => Close();

        private void SetScroll(float value)
        {
            scroll = Mathf.Clamp(value, 0f, maxScroll);
            RectTransform rt = body.rectTransform;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, scroll);
            Rule();
            if (scrollHint != null)
                scrollHint.text = maxScroll > 1f ? "[W/S] Scroll     [E] Close" : "[E] Close";
        }

        /// <summary>In the hand of whoever wrote it.</summary>
        private void Write(NoteData note)
        {
            if (note.hand == null) return;
            title.font = body.font = note.hand;
            title.fontStyle = body.fontStyle = FontStyle.Normal;
            title.fontSize = Mathf.RoundToInt(note.handSize * 1.35f);
            body.fontSize = note.handSize;
            body.lineSpacing = 1f;
            title.color = body.color = note.ink;
        }

        /// <summary>How far the written lines are apart, and where the first one stands.</summary>
        private void MeasureLines()
        {
            pitch = 0f;
            IList<UILineInfo> laid = body.cachedTextGenerator.lines;
            if (lines == null || laid.Count == 0) return;
            float unit = 1f / body.pixelsPerUnit;
            pitch = laid.Count > 1 ? (laid[0].topY - laid[1].topY) * unit : laid[0].height * unit;
            first = pitch * 0.79f;
        }

        private void Rule()
        {
            if (lines == null) return;
            lines.enabled = pitch > 1f;
            if (!lines.enabled) return;
            float tall = lines.rectTransform.rect.height;
            // The line is drawn at the bottom of its tile; v runs upwards and is 0 at the bottom of the window.
            lines.uvRect = new Rect(0f, (first - scroll - tall) / pitch, 1f, tall / pitch);
        }

        private void SetVisible(bool visible)
        {
            if (group == null) return;
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            // The group lives on a child, so hiding it also stops it costing anything to draw.
            if (group.gameObject != gameObject) group.gameObject.SetActive(visible);
        }

        private void Play(AudioClip clip)
        {
            if (uiAudio != null && clip != null) uiAudio.PlayOneShot(clip, volume);
        }
    }
}
