using System.Collections;
using HorrorGame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// The current objective, always shown top-left. When it changes the old one is marked
    /// complete for a moment, then the new one fades in under a "NEW OBJECTIVE" header.
    /// </summary>
    public class ObjectiveUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup group;
        [SerializeField] private Text header;
        [SerializeField] private Text body;
        [SerializeField] private AudioSource uiAudio;
        [SerializeField] private AudioClip newObjectiveClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.6f;

        [SerializeField] private Color headerColor = new Color(0.6f, 0.57f, 0.5f, 0.9f);
        [SerializeField] private Color highlightColor = new Color(1f, 0.78f, 0.35f, 1f);
        [SerializeField] private Color completeColor = new Color(0.5f, 0.85f, 0.55f, 1f);

        private GameManager manager;
        private Coroutine routine;

        private void Start()
        {
            // GameManager lives in the scene; it sets Instance in Awake, before any Start.
            manager = GameManager.Instance;
            if (manager == null)
            {
                group.alpha = 0f;
                return;
            }
            manager.ObjectiveChanged += OnChanged;
            Show(manager.CurrentObjective);
        }

        private void OnDestroy()
        {
            if (manager != null) manager.ObjectiveChanged -= OnChanged;
        }

        private void OnChanged(ObjectiveData objective, bool announce)
        {
            if (routine != null) StopCoroutine(routine);
            if (!announce || !isActiveAndEnabled)
            {
                Show(objective);
                return;
            }
            routine = StartCoroutine(Announce(objective));
        }

        private void Show(ObjectiveData objective)
        {
            header.text = "OBJECTIVE";
            header.color = headerColor;
            body.text = objective != null ? objective.text : "";
            group.alpha = objective != null ? 1f : 0f;
        }

        private IEnumerator Announce(ObjectiveData next)
        {
            // 1. Tick off the old one.
            if (!string.IsNullOrEmpty(body.text))
            {
                header.text = "OBJECTIVE COMPLETE";
                header.color = completeColor;
                group.alpha = 1f;
                yield return new WaitForSecondsRealtime(1.6f);
            }
            yield return Fade(0f, 0.35f);
            if (next == null) yield break;

            // 2. Bring in the new one, header glowing for a while.
            header.text = "NEW OBJECTIVE";
            header.color = highlightColor;
            body.text = next.text;
            if (uiAudio != null && newObjectiveClip != null) uiAudio.PlayOneShot(newObjectiveClip, volume);
            yield return Fade(1f, 0.5f);
            yield return new WaitForSecondsRealtime(3.5f);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 1.5f)
            {
                header.color = Color.Lerp(highlightColor, headerColor, t);
                yield return null;
            }
            header.text = "OBJECTIVE";
            header.color = headerColor;
            routine = null;
        }

        private IEnumerator Fade(float to, float time)
        {
            float from = group.alpha;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / time)
            {
                group.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
