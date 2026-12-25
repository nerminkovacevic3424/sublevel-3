using HorrorGame.AI;
using HorrorGame.Map;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// The strip at the top of the screen: which way you face (north is +z), a marker towards the
    /// current objective with its distance, and the name of the room you just walked into.
    /// </summary>
    public class CompassUI : MonoBehaviour
    {
        [Tooltip("A strip of ticks that repeats every 45 degrees.")]
        [SerializeField] private RawImage ticks;
        [Tooltip("N, NE, E, SE, S, SW, W, NW.")]
        [SerializeField] private Text[] letters;
        [SerializeField] private RectTransform marker;
        [SerializeField] private CanvasGroup markerGroup;
        [SerializeField] private Text distance;
        [SerializeField] private Text roomName;
        [Tooltip("Degrees visible across the whole strip.")]
        [SerializeField] private float span = 130f;
        [SerializeField] private float roomNameSeconds = 3f;

        private RectTransform strip;
        private MapTracker map;
        private int shownMetres = -1;
        private float roomTimer;
        private float goalTimer;
        private bool hasGoal;
        private Vector3 goal;

        private void Awake()
        {
            strip = (RectTransform)ticks.transform;
            roomName.text = "";
        }

        private void Start()
        {
            map = MapTracker.Instance;
            if (map != null) map.RoomEntered += OnRoom;
        }

        private void OnDestroy()
        {
            if (map != null) map.RoomEntered -= OnRoom;
        }

        private void OnRoom(string name)
        {
            roomName.text = name.ToUpperInvariant();
            roomTimer = roomNameSeconds;
        }

        private void LateUpdate()
        {
            PlayerTarget player = PlayerTarget.Current;
            if (player == null) return;
            float heading = player.transform.eulerAngles.y;
            float width = strip.rect.width;

            ticks.uvRect = new Rect((heading - span * 0.5f) / 45f, 0f, span / 45f, 1f);
            for (int i = 0; i < letters.Length; i++) Put(letters[i].rectTransform, letters[i], i * 45f, heading, width);

            goalTimer -= Time.deltaTime;
            if (goalTimer <= 0f)
            {
                goalTimer = 0.25f;
                hasGoal = map != null && map.TryGetGoal(player.Position, out goal);
            }
            markerGroup.alpha = Mathf.MoveTowards(markerGroup.alpha, hasGoal ? 1f : 0f, Time.deltaTime * 3f);
            if (hasGoal)
            {
                Vector3 to = goal - player.Position;
                to.y = 0f;
                float angle = Mathf.DeltaAngle(heading, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
                float x = Mathf.Clamp(angle / span, -0.5f, 0.5f) * width; // at the edge: it is behind you, that way round
                marker.anchoredPosition = new Vector2(x, marker.anchoredPosition.y);
                int metres = Mathf.RoundToInt(to.magnitude);
                if (metres != shownMetres) { shownMetres = metres; distance.text = metres + " m"; }
            }

            if (roomTimer > 0f || roomName.color.a > 0f)
            {
                roomTimer -= Time.deltaTime;
                Color c = roomName.color;
                c.a = Mathf.MoveTowards(c.a, roomTimer > 0f ? 0.85f : 0f, Time.deltaTime * 1.6f);
                roomName.color = c;
            }
        }

        private void Put(RectTransform rt, Text text, float bearing, float heading, float width)
        {
            float angle = Mathf.DeltaAngle(heading, bearing), edge = Mathf.Abs(angle) / (span * 0.5f);
            bool visible = edge < 1f;
            if (text.enabled != visible) text.enabled = visible;
            if (!visible) return;
            rt.anchoredPosition = new Vector2(angle / span * width, rt.anchoredPosition.y);
            Color c = text.color;
            c.a = Mathf.Clamp01((1f - edge) * 3f) * 0.9f;
            text.color = c;
        }
    }
}
