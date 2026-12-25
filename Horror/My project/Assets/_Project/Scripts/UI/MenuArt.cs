using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// The painting behind the main menu, kept alive: two pictures of the same moment (helmet lamps on, lamps off)
    /// lie over each other and the lamps flicker between them, the view creeps in and follows the mouse a little,
    /// and dust drifts through the light.
    /// </summary>
    public class MenuArt : MonoBehaviour
    {
        [Tooltip("The picture with the lamps on. It lies on top of the one with the lamps off.")]
        [SerializeField] private Graphic lampsOn;
        [Tooltip("Moves as one: both pictures.")]
        [SerializeField] private RectTransform pictures;
        [SerializeField] private RectTransform dustRoot;
        [SerializeField] private Texture dustTexture;

        [Header("Lamps")]
        [SerializeField] private Vector2 calmTime = new Vector2(3f, 9f);
        [SerializeField] private Vector2 stutterTime = new Vector2(0.2f, 0.9f);

        [Header("Movement")]
        [SerializeField] private float zoom = 0.06f;
        [SerializeField] private float zoomSeconds = 40f;
        [SerializeField] private float follow = 22f;

        [Header("Dust")]
        [SerializeField] private int dustCount = 46;

        private struct Mote { public RectTransform rect; public Graphic graphic; public Vector2 speed; public float phase, alpha; }

        private Mote[] motes;
        private float nextStutter, stutterEnd, lamp = 1f, lampGoal = 1f, nextFlick;
        private Vector2 offset;

        private void Start()
        {
            nextStutter = Time.unscaledTime + 2.5f;
            motes = new Mote[dustRoot != null && dustTexture != null ? dustCount : 0];
            for (int i = 0; i < motes.Length; i++)
            {
                var go = new GameObject("Dust", typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(dustRoot, false);
                var image = go.GetComponent<RawImage>();
                image.texture = dustTexture;
                image.raycastTarget = false;
                float near = Random.value * Random.value; // most of it is far away and small
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.sizeDelta = Vector2.one * Mathf.Lerp(4f, 26f, near);
                rect.anchoredPosition = new Vector2(Random.value * dustRoot.rect.width, Random.value * dustRoot.rect.height);
                motes[i] = new Mote
                {
                    rect = rect, graphic = image, phase = Random.value * 10f, alpha = Mathf.Lerp(0.35f, 0.1f, near),
                    speed = new Vector2(Random.Range(-14f, 6f), Random.Range(-8f, 12f)) * Mathf.Lerp(0.6f, 2.2f, near),
                };
            }
        }

        private void Update()
        {
            float t = Time.unscaledTime, dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            Lamps(t, dt);
            Move(t, dt);
            Dust(t, dt);
        }

        private void Lamps(float t, float dt)
        {
            if (t >= nextStutter)
            {
                stutterEnd = t + Random.Range(stutterTime.x, stutterTime.y);
                nextStutter = stutterEnd + Random.Range(calmTime.x, calmTime.y);
            }
            if (t >= stutterEnd) lampGoal = 0.94f + 0.06f * Mathf.Sin(t * 5.3f);
            else if (t >= nextFlick)
            {
                lampGoal = Random.value < 0.55f ? Random.Range(0f, 0.2f) : Random.Range(0.6f, 1f);
                nextFlick = t + Random.Range(0.03f, 0.14f);
            }
            lamp = Mathf.MoveTowards(lamp, lampGoal, dt * 14f);
            if (lampsOn == null) return;
            Color c = lampsOn.color;
            c.a = lamp;
            lampsOn.color = c;
        }

        private void Move(float t, float dt)
        {
            if (pictures == null) return;
            float k = 1.035f + zoom * (0.5f - 0.5f * Mathf.Cos(t / zoomSeconds * Mathf.PI * 2f));
            pictures.localScale = new Vector3(k, k, 1f);
            Vector2 goal = Vector2.zero;
            UnityEngine.InputSystem.Mouse mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse != null && Screen.width > 0)
            {
                Vector2 m = mouse.position.ReadValue();
                goal = new Vector2(Mathf.Clamp01(m.x / Screen.width) - 0.5f, Mathf.Clamp01(m.y / Screen.height) - 0.5f) * -follow;
            }
            offset = Vector2.Lerp(offset, goal, 1f - Mathf.Exp(-2.5f * dt));
            pictures.anchoredPosition = offset + new Vector2(Mathf.Sin(t * 0.31f), Mathf.Sin(t * 0.47f)) * 3f;
        }

        private void Dust(float t, float dt)
        {
            if (motes.Length == 0) return;
            Vector2 size = dustRoot.rect.size;
            for (int i = 0; i < motes.Length; i++)
            {
                Mote m = motes[i];
                Vector2 p = m.rect.anchoredPosition + (m.speed + new Vector2(Mathf.Sin(t * 0.6f + m.phase), Mathf.Cos(t * 0.5f + m.phase)) * 6f) * dt;
                m.rect.anchoredPosition = new Vector2(Mathf.Repeat(p.x, size.x), Mathf.Repeat(p.y, size.y));
                // It shows only where a lamp catches it.
                m.graphic.color = new Color(1f, 0.82f, 0.62f, m.alpha * (0.45f + 0.55f * lamp) * (0.6f + 0.4f * Mathf.Sin(t * 0.9f + m.phase * 3f)));
            }
        }
    }
}
