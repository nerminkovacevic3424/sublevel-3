using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// The ending: after the lift door shuts the screen fades to black, the title and run stats
    /// appear (time, notes found), credits roll, and E / Enter returns to the main menu.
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
        [SerializeField] private float fadeTime = 2.5f;
        [SerializeField] private float creditsSpeed = 45f;
        [Tooltip("Return to the menu by itself this long after the credits have finished.")]
        [SerializeField] private float autoReturnAfter = 6f;

        [Header("Epilogue")]
        [Tooltip("What became of everybody: shown one after another before the credits.")]
        [SerializeField] private Text epilogue;
        [SerializeField] private string[] epilogueLines = new string[0];
        [SerializeField] private float epilogueTime = 4.6f;
        [SerializeField] private AudioClip lastLineClip;
        [Tooltip("The narrator, one clip per line. A line stays as long as its clip.")]
        [SerializeField] private AudioClip[] epilogueClips = new AudioClip[0];

        [Header("Audio (2D)")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioClip music;
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.7f;

        private string menuScene;
        private bool canLeave;
        private bool leaving;

        public bool PausesGame => false;
        public bool UsesCursor => false;

        private void Awake()
        {
            if(credits && credits.TryGetComponent<Text>(out var roll))
                roll.text += "\n\nRESCUE EDITION   /   CC BY 4.0\nFirst Person arms   -   DJMaesen\nMakarov   -   wallon\nXPS2-1   -   3DGunsmith\nBurned-out Cars   -   Renafox\nGP-5   -   MattMakesSwords\nTactical Helmet   -   Simon Coenen\nBiomechanical Mutant   -   GAME-READY STUDIOS\nAdapted for Unity. Sources in README.txt";
            SetGroup(blackout, 0f);
            SetGroup(content, 0f);
            blackout.gameObject.SetActive(false);
            content.gameObject.SetActive(false);
        }

        public void Play(float playTime, int notesFound, int notesTotal, string mainMenuScene)
        {
            menuScene = mainMenuScene;
            int minutes = Mathf.FloorToInt(playTime / 60f);
            int seconds = Mathf.FloorToInt(playTime % 60f);
            stats.text = $"Time  {minutes}:{seconds:00}\nNotes found  {notesFound} / {notesTotal}";
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            yield return new WaitForSecondsRealtime(delay); // the lift door closes, the lift starts moving
            if (menus != null) menus.Push(this);
            blackout.gameObject.SetActive(true);
            yield return Fade(blackout, fadeTime);

            if (musicSource != null && music != null) musicSource.PlayOneShot(music, musicVolume);
            yield return new WaitForSecondsRealtime(1f);
            if (epilogue != null)
            {
                for (int i = 0; i < epilogueLines.Length; i++)
                {
                    epilogue.text = epilogueLines[i];
                    if (i == epilogueLines.Length - 1 && lastLineClip != null && musicSource != null) musicSource.PlayOneShot(lastLineClip);
                    AudioClip spoken = i < epilogueClips.Length ? epilogueClips[i] : null;
                    if (spoken != null && musicSource != null) musicSource.PlayOneShot(spoken);
                    float shown = spoken != null ? Mathf.Max(epilogueTime, spoken.length + 1.6f) : epilogueTime;
                    for (float t = 0f; t < shown; t += Time.unscaledDeltaTime)
                    {
                        Color c = epilogue.color;
                        c.a = Mathf.Clamp01(Mathf.Min(t, shown - t) / 0.9f);
                        epilogue.color = c;
                        yield return null;
                    }
                }
                epilogue.text = "";
            }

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
