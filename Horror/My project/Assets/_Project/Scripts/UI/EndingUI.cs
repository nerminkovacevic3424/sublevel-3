using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// The ending: after its scene the title and run stats appear (which ending, time, notes found),
    /// credits roll, and E / Enter returns to the main menu - after one more scene, if this ending has one.
    /// Started by GameManager.BeginEnding(). Unscaled time throughout.
    /// </summary>
    public class EndingUI : MonoBehaviour, IMenuScreen
    {
        [SerializeField] private MenuStack menus;
        [SerializeField] private CanvasGroup blackout;
        [SerializeField] private CanvasGroup content;
        [SerializeField] private Text title;
        [SerializeField] private Text stats;
        [SerializeField] private RectTransform credits;
        [SerializeField] private Text prompt;

        [SerializeField] private float delay = 2.2f;
        [SerializeField] private float creditsSpeed = 45f;
        [Tooltip("Return to the menu by itself this long after the credits have finished.")]
        [SerializeField] private float autoReturnAfter = 6f;

        [Header("Audio (2D)")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioClip music;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.7f;

        private string menuScene;
        private HorrorGame.Story.Cutscene last;
        private bool canLeave;
        private bool leaving;

        public bool PausesGame => false;
        public bool UsesCursor => false;

        private void Awake()
        {
            SetGroup(blackout, 0f);
            SetGroup(content, 0f);
            blackout.gameObject.SetActive(false);
            content.gameObject.SetActive(false);
        }

        /// <summary>after = shown once the credits are over (or cut short).</summary>
        public void Play(float playTime, int notesFound, int notesTotal, string ending, HorrorGame.Story.Cutscene after, string mainMenuScene)
        {
            last = after;
            menuScene = mainMenuScene;
            int minutes = Mathf.FloorToInt(playTime / 60f);
            int seconds = Mathf.FloorToInt(playTime % 60f);
            stats.text = $"Ending  {ending}\nTime  {minutes}:{seconds:00}\nNotes found  {notesFound} / {notesTotal}";
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            // The scene before this ended in the dark, and it stays dark: nothing of the game's display may show.
            blackout.gameObject.SetActive(true);
            blackout.alpha = 1f;
            if (menus != null) menus.Push(this);
            yield return new WaitForSecondsRealtime(delay);

            if (musicSource != null && music != null) musicSource.PlayOneShot(music, musicVolume);
            yield return new WaitForSecondsRealtime(1f);
            content.gameObject.SetActive(true);
            prompt.text = "";
            yield return Fade(content, 2f);
            yield return new WaitForSecondsRealtime(2.5f);

            canLeave = true;
            prompt.text = "[E] Return to the main menu";

            // Roll the credits up through their mask.
            var mask = (RectTransform)credits.parent;
            float start = -mask.rect.height;
            var creditsText = credits.GetComponent<Text>();
            float end = Mathf.Max(credits.rect.height, creditsText != null ? creditsText.preferredHeight : 0f);
            // As tall as the text: the mask hides it as soon as its box, not the text, has rolled past.
            credits.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, end);
            credits.anchoredPosition = new Vector2(0f, start);
            for (float y = start; y < end && !leaving; y += creditsSpeed * Time.unscaledDeltaTime)
            {
                credits.anchoredPosition = new Vector2(0f, y);
                yield return null;
            }

            yield return new WaitForSecondsRealtime(autoReturnAfter);
            Leave();
        }

        public void OnNavigate(int direction) { }
        public void OnSubmit() => Leave();
        public void OnBack() => Leave();

        private void Leave()
        {
            if (!canLeave || leaving) return;
            leaving = true;
            Time.timeScale = 1f;
            StartCoroutine(Finish());
        }

        private IEnumerator Finish()
        {
            if (last != null)
            {
                for (float a = content.alpha; a > 0f; a -= Time.unscaledDeltaTime) { content.alpha = a; yield return null; }
                content.alpha = 0f;
                if (musicSource != null) musicSource.Stop();
                yield return new WaitForSecondsRealtime(1.2f);
                bool over = false;
                last.Play(() => over = true, 0f);
                while (!over) yield return null;
            }
            HorrorGame.Core.SceneLoader.Load(string.IsNullOrEmpty(menuScene) ? "MainMenu" : menuScene);
        }

        private static IEnumerator Fade(CanvasGroup group, float time)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(time, 0.01f))
            {
                group.alpha = t * t * (3f - 2f * t);
                yield return null;
            }
            group.alpha = 1f;
        }

        private static void SetGroup(CanvasGroup group, float alpha)
        {
            if (group == null) return;
            group.alpha = alpha;
            group.interactable = false;
            group.blocksRaycasts = false;
        }
    }
}
