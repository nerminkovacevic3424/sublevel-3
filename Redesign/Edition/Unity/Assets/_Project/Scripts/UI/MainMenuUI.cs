using System.Collections;
using HorrorGame.Core;
using HorrorGame.Player;
using HorrorGame.Saving;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// Title screen: Continue (greyed out without a save), New Game (asks again if that would
    /// erase a save), Settings and Quit. Fades in from black and out before loading.
    /// Esc / gamepad B closes the settings panel.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [SerializeField] private string gameScene = "Phase1_Test";
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Text continueInfo;
        [SerializeField] private CanvasGroup buttons;
        [SerializeField] private SettingsUI settings;
        [Tooltip("Full-screen black image used to fade in and out.")]
        [SerializeField] private CanvasGroup fader;
        [SerializeField] private float fadeTime = 1.2f;

        [Header("How hard (after New Game)")]
        [SerializeField] private CanvasGroup difficulty;
        [Tooltip("Easy, Normal, Nightmare.")]
        [SerializeField] private Button[] difficultyButtons = new Button[0];
        [SerializeField] private Button difficultyBack;

        [Header("Audio (2D)")]
        [SerializeField] private AudioSource uiAudio;
        [SerializeField] private AudioClip clickClip;
        [SerializeField] private AudioClip startClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.7f;

        private InputAction backAction;
        private Text newGameLabel;
        private string newGameText;
        private float confirmUntil;
        private bool loading;

        private void Awake()
        {
            var root = continueButton.GetComponentInParent<Canvas>().rootCanvas.transform;
            var art = new GameObject("Lower cage",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
            art.texture=Resources.Load<Texture2D>("Cage");
            art.raycastTarget=false;
            art.transform.SetParent(root,false); art.transform.SetAsFirstSibling();
            art.rectTransform.anchorMin=Vector2.zero; art.rectTransform.anchorMax=Vector2.one;
            art.rectTransform.offsetMin=art.rectTransform.offsetMax=Vector2.zero;
            var fit=art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio=16f/9;
            art.rectTransform.pivot=new Vector2(.75f,.5f);
            var dust=new GameObject("Ash",typeof(RectTransform),typeof(CageDust)).GetComponent<CageDust>();
            dust.transform.SetParent(root,false); dust.transform.SetSiblingIndex(1);
            dust.rectTransform.anchorMin=Vector2.zero; dust.rectTransform.anchorMax=Vector2.one;
            dust.rectTransform.offsetMin=dust.rectTransform.offsetMax=Vector2.zero;
            dust.raycastTarget=false;
            var gold=new Color(1,.64f,.23f);
            foreach(var label in root.GetComponentsInChildren<Text>(true))
            {
                if(label.name=="TitleGlow") label.gameObject.SetActive(false);
                if(label.name=="Title" && label.text=="SUBLEVEL 3"){
                    label.rectTransform.anchoredPosition+=new Vector2(0,13);
                    label.supportRichText=true; label.text="SUBLEVEL <color=#FFAC43>3</color>";
                    label.color=new Color(.88f,.94f,.91f);
                }
                if(label.name=="Subtitle"){
                    label.fontStyle=FontStyle.Normal; label.fontSize=23; label.color=gold;
                    label.text="M I N E   R E S C U E     / /     1 9 8 7";
                }
                if(difficulty && label.transform.IsChildOf(difficulty.transform) && label.text.Length>16){
                    label.color=new Color(.91f,.96f,.93f);
                    var shade=label.GetComponent<Shadow>();
                    if(!shade) shade=label.gameObject.AddComponent<Shadow>();
                    shade.effectColor=new Color(0,0,0,.95f);
                    shade.effectDistance=new Vector2(1,-2);
                }
                if(label.name=="Version"){
                    label.color=new Color(.72f,.84f,.81f); label.fontSize=18;
                    label.text="SUBLEVEL 3    /    GPT EDITION     +     V3.0";
                }
            }
            foreach(var im in root.GetComponentsInChildren<Image>(true)){
                if(im.name=="TitleRule") im.color=gold;
                if(im.name=="SideShade") im.color=new Color(.01f,.046f,.05f,.55f);
                if(im.name=="Vignette") im.color=new Color(1,1,1,.38f);
            }
            continueButton.onClick.AddListener(Continue);
            newGameButton.onClick.AddListener(NewGame);
            settingsButton.onClick.AddListener(OpenSettings);
            quitButton.onClick.AddListener(Quit);
            DifficultyLevel[] levels = { DifficultyLevel.Easy, DifficultyLevel.Normal, DifficultyLevel.Nightmare };
            for (int i = 0; i < difficultyButtons.Length; i++)
            {
                DifficultyLevel level = levels[i];
                difficultyButtons[i].onClick.AddListener(() => Begin(level));
            }
            if (difficultyBack != null) difficultyBack.onClick.AddListener(() => ShowDifficulty(false));
            if (difficulty != null) difficulty.gameObject.SetActive(false);
            newGameLabel = newGameButton.GetComponentInChildren<Text>();
            newGameText = newGameLabel != null ? newGameLabel.text : "New Game";

            backAction = new InputAction("Back", InputActionType.Button);
            backAction.AddBinding("<Keyboard>/escape");
            backAction.AddBinding("<Gamepad>/buttonEast");
            backAction.performed += OnBack;
        }

        private void OnEnable() => backAction.Enable();
        private void OnDisable() => backAction.Disable();
        private void OnDestroy() => backAction.Dispose();

        private void Start()
        {
            Time.timeScale = 1f;
            PlayerLook.SetCursorLocked(false);

            bool hasSave = SaveSystem.TryRead(out SaveData save);
            continueButton.interactable = hasSave;
            if (continueInfo != null)
                continueInfo.text = hasSave ? "Last saved " + save.savedAt : "";

            Select(hasSave ? continueButton : newGameButton);
            StartCoroutine(Fade(1f, 0f));
        }

        private void Update()
        {
            // Put "New Game" back once the "are you sure" moment has passed.
            if (confirmUntil > 0f && Time.unscaledTime > confirmUntil)
            {
                confirmUntil = 0f;
                if (newGameLabel != null) newGameLabel.text = newGameText;
            }
        }

        private void Continue()
        {
            if (loading || !SaveSystem.TryRead(out SaveData save)) return;
            if (!Application.CanStreamedLevelBeLoaded(save.player.sceneName))
            {
                Debug.LogWarning($"[Menu] The saved scene '{save.player.sceneName}' is not in Build Settings.");
                return;
            }
            Click(startClip);
            StartCoroutine(LoadRoutine(() => CheckpointManager.LoadFromSave(save)));
        }

        private void NewGame()
        {
            if (loading) return;
            if (SaveSystem.HasSave && confirmUntil <= 0f)
            {
                // First press only asks; a second press within a few seconds confirms.
                confirmUntil = Time.unscaledTime + 4f;
                if (newGameLabel != null) newGameLabel.text = "Erase save and start?";
                Click(clickClip);
                return;
            }
            confirmUntil = 0f;
            if (newGameLabel != null) newGameLabel.text = newGameText;
            if (difficulty == null) { Begin(DifficultyLevel.Normal); return; }
            Click(clickClip);
            ShowDifficulty(true);
        }

        private void ShowDifficulty(bool show)
        {
            difficulty.gameObject.SetActive(show);
            buttons.interactable = !show;
            buttons.alpha = show ? 0f : 1f;
            buttons.blocksRaycasts = !show;
            if (continueInfo != null) continueInfo.enabled = !show;
            if (show) Select(difficultyButtons[1]); else { Click(clickClip); Select(newGameButton); }
        }

        /// <summary>The save is only erased here, once the player has really chosen.</summary>
        private void Begin(DifficultyLevel level)
        {
            if (loading) return;
            Difficulty.Set(level);
            if (difficulty != null) difficulty.interactable = false;
            SaveSystem.Delete();
            CheckpointManager.Clear();
            HorrorGame.Story.IntroSequence.Requested = true;
            Click(startClip);
            StartCoroutine(LoadRoutine(() => HorrorGame.Core.SceneLoader.Load(gameScene)));
        }

        private void OpenSettings()
        {
            if (loading || settings == null) return;
            Click(clickClip);
            buttons.interactable = false;
            buttons.alpha = 0.15f;
            settings.Open(() =>
            {
                buttons.interactable = true;
                buttons.alpha = 1f;
                Select(settingsButton);
            });
        }

        private void Quit()
        {
            Click(clickClip);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        private void OnBack(InputAction.CallbackContext _)
        {
            if (settings != null && settings.IsOpen) settings.OnBack();
            else if (!loading && difficulty != null && difficulty.gameObject.activeSelf) ShowDifficulty(false);
        }

        private IEnumerator LoadRoutine(System.Action load)
        {
            loading = true;
            buttons.interactable = false;
            yield return Fade(0f, 1f);
            load();
        }

        private IEnumerator Fade(float from, float to)
        {
            if (fader == null) yield break;
            fader.blocksRaycasts = true;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(fadeTime, 0.01f))
            {
                fader.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
            fader.alpha = to;
            fader.blocksRaycasts = to > 0.5f;
        }

        private void Click(AudioClip clip)
        {
            if (uiAudio != null && clip != null) uiAudio.PlayOneShot(clip, volume);
        }

        private static void Select(Selectable s)
        {
            if (EventSystem.current != null && s != null) EventSystem.current.SetSelectedGameObject(s.gameObject);
        }
    }
}
