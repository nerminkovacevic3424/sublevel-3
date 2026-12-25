using System.Collections.Generic;
using HorrorGame.AI;
using HorrorGame.Interaction;
using HorrorGame.Map;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// The map screen (M). Rooms the player has been in are drawn clearly, with furniture and names;
    /// the rest is only a faint outline. Shows the player, doors (red: locked), hiding places seen so
    /// far and the current objective. W/S looks at the other levels already visited. Pauses the game.
    /// </summary>
    public class MapUI : MonoBehaviour, IMenuScreen
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private MenuStack menus;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RawImage plan;
        [SerializeField] private Text title;
        [SerializeField] private Text goalText;
        [SerializeField] private Image playerMark;
        [SerializeField] private Image goalMark;
        [Tooltip("Disabled templates that are copied for every door, hiding place and room name.")]
        [SerializeField] private Image doorTemplate;
        [SerializeField] private Image hideTemplate;
        [SerializeField] private Text nameTemplate;
        [SerializeField] private AudioSource uiAudio;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;

        [Header("Colours")]
        [SerializeField] private Color32 floor = new Color32(66, 74, 78, 255);
        [SerializeField] private Color32 here = new Color32(92, 104, 108, 255);
        [SerializeField] private Color32 furniture = new Color32(44, 50, 53, 255);
        [SerializeField] private Color32 wall = new Color32(205, 200, 184, 255);
        [SerializeField] private Color32 unknownWall = new Color32(120, 118, 110, 60);
        [SerializeField] private Color doorColor = new Color(0.85f, 0.72f, 0.4f);
        [SerializeField] private Color lockedColor = new Color(0.92f, 0.2f, 0.14f);

        private Texture2D texture;
        private Color32[] pixels;
        private Door[] doors;
        private HidingSpot[] spots;
        private readonly List<Graphic> marks = new List<Graphic>();
        private int shown;
        private float scale; // canvas units per metre
        private int openedFrame;

        public bool IsOpen { get; private set; }
        public bool PausesGame => true;
        public bool UsesCursor => false;

        private void Awake()
        {
            floor=new Color32(24,55,61,255);
            here=new Color32(42,97,94,255);
            furniture=new Color32(10,31,35,255);
            wall=new Color32(163,215,205,255);
            unknownWall=new Color32(110,172,163,67);
            doorColor=new Color(1,.69f,.22f);
            if(title) title.color=new Color(1,.71f,.34f);
            if(playerMark) playerMark.color=Color.white;
            Show(false);
        }
        private void OnEnable() { if (input != null) input.MapPressed += Open; }
        private void OnDisable() { if (input != null) input.MapPressed -= Open; }
        private void OnDestroy() { if (texture != null) Destroy(texture); }

        public void Open()
        {
            MapTracker map = MapTracker.Instance;
            if (IsOpen || map == null || map.Level < 0 || Time.unscaledTime - menus.LastClosedTime < 0.2f || !menus.Push(this)) return;
            IsOpen = true;
            shown = map.Level;
            Show(true);
            Draw();
            if (uiAudio != null && openClip != null) uiAudio.PlayOneShot(openClip, 0.6f);
        }

        public void OnBack()
        {
            if (!IsOpen) return;
            IsOpen = false;
            Show(false);
            if (uiAudio != null && closeClip != null) uiAudio.PlayOneShot(closeClip, 0.6f);
            menus.Pop(this);
        }

        public void OnSubmit() => OnBack();

        public void OnNavigate(int direction)
        {
            MapTracker map = MapTracker.Instance;
            for (int i = shown + direction; i >= 0 && i < map.Data.levels.Length; i += direction)
            {
                if (!map.AnyVisited(i)) continue;
                shown = i;
                menus.PlayNavigate();
                Draw();
                return;
            }
        }

        private void Update()
        {
            if (!IsOpen) return;
            float beat = 1f + 0.18f * Mathf.Sin(Time.unscaledTime * 5f);
            playerMark.rectTransform.localScale = Vector3.one * beat;
            goalMark.rectTransform.localScale = Vector3.one * (2f - beat);
        }

        private void Draw()
        {
            MapTracker map = MapTracker.Instance;
            MapData.Level level = map.Data.levels[shown];
            float cell = map.Data.cellSize;
            Paint(map, level);

            // Fit the plan into its frame.
            var frame = (RectTransform)plan.transform.parent;
            Vector2 room = frame.rect.size;
            scale = Mathf.Min(room.x / (level.width * cell), room.y / (level.height * cell));
            plan.rectTransform.sizeDelta = new Vector2(level.width, level.height) * cell * scale;

            foreach (Graphic g in marks) Destroy(g.gameObject);
            marks.Clear();
            title.text = level.name;

            doors ??= FindObjectsByType<Door>(FindObjectsInactive.Exclude);
            spots ??= FindObjectsByType<HidingSpot>(FindObjectsInactive.Exclude);
            foreach (Door door in doors)
            {
                if (door == null || map.Data.LevelAt(door.transform.position) != shown || !Known(map, door.transform)) continue;
                Vector3 middle = Middle(door);
                Image mark = Add(doorTemplate, middle);
                mark.color = door.IsLocked ? lockedColor : doorColor;
                mark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -door.transform.eulerAngles.y);
                mark.rectTransform.sizeDelta = new Vector2(1.1f * scale, Mathf.Max(3f, 0.22f * scale));
            }
            foreach (HidingSpot spot in spots)
                if (spot != null && map.Data.LevelAt(spot.Exit.position) == shown && map.Visited(shown, map.Data.RoomAt(shown, spot.Exit.position)))
                    Add(hideTemplate, spot.Inside.position);
            for (int i = 0; i < level.rooms.Length; i++)
            {
                MapData.Room r = level.rooms[i];
                if (string.IsNullOrEmpty(r.name) || !map.Visited(shown, i + 1)) continue;
                Text label = Add(nameTemplate, new Vector3(r.centre.x, 0f, r.centre.y));
                label.text = r.name.ToUpperInvariant();
            }

            PlayerTarget player = PlayerTarget.Current;
            bool here = player != null && map.Level == shown;
            playerMark.enabled = here;
            if (here)
            {
                playerMark.rectTransform.anchoredPosition = Place(player.Position);
                playerMark.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -player.transform.eulerAngles.y);
            }
            bool goal = here && map.TryGetGoal(player.Position, out _);
            goalMark.enabled = goal;
            if (goal)
            {
                map.TryGetGoal(player.Position, out Vector3 place);
                goalMark.rectTransform.anchoredPosition = Place(place);
            }
            Core.ObjectiveData objective = Core.GameManager.Instance != null ? Core.GameManager.Instance.CurrentObjective : null;
            goalText.text = objective != null ? objective.text : "";
            playerMark.transform.SetAsLastSibling();
            goalMark.transform.SetAsLastSibling();
        }

        /// <summary>A door is on the map once a room on either side of it has been visited.</summary>
        private bool Known(MapTracker map, Transform door)
        {
            Vector3 p = Middle(door.GetComponent<Door>());
            for (int i = 0; i < 4; i++)
            {
                Vector3 side = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.8f;
                int room = map.Data.RoomAt(shown, p + side);
                if (room > 0 && map.Visited(shown, room)) return true;
            }
            return false;
        }

        private static Vector3 Middle(Door door)
        {
            Collider c = door.GetComponentInChildren<Collider>();
            return c != null && !door.IsOpen ? c.bounds.center : door.transform.position;
        }

        private void Paint(MapTracker map, MapData.Level level)
        {
            if (texture == null || texture.width != level.width || texture.height != level.height)
            {
                if (texture != null) Destroy(texture);
                texture = new Texture2D(level.width, level.height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                pixels = new Color32[level.width * level.height];
                plan.texture = texture;
            }
            var known = new bool[128];
            for (int i = 1; i <= level.rooms.Length; i++) known[i] = map.Visited(shown, i);
            int current = map.Level == shown ? map.Room : 0;
            var none = new Color32(0, 0, 0, 0);
            int w = level.width, h = level.height;
            byte[] cells = level.cells;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    byte c = cells[i];
                    if (c == MapData.Empty) { pixels[i] = none; continue; }
                    if (c < MapData.Opening)
                    {
                        int room = c & 127;
                        pixels[i] = !known[room] ? none : (c & MapData.Furniture) != 0 ? furniture : room == current ? here : floor;
                        if (known[room] && (x%24==0 || y%24==0))
                            pixels[i]=Color32.Lerp(pixels[i],wall,.12f);
                        continue;
                    }
                    // Walls are bright next to a known room.
                    bool near = false;
                    for (int d = 1; d <= 4 && !near; d++)
                        near = Near(cells, known, x - d, y, w, h) || Near(cells, known, x + d, y, w, h) || Near(cells, known, x, y - d, w, h) || Near(cells, known, x, y + d, w, h)
                               || Near(cells, known, x - d, y - d, w, h) || Near(cells, known, x + d, y + d, w, h) || Near(cells, known, x - d, y + d, w, h) || Near(cells, known, x + d, y - d, w, h);
                    pixels[i] = c == MapData.Opening ? near ? floor : none : near ? wall : unknownWall;
                }
            texture.SetPixels32(pixels);
            texture.Apply(false);
        }

        private static bool Near(byte[] cells, bool[] known, int x, int y, int w, int h)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return false;
            byte c = cells[y * w + x];
            return c != 0 && c < MapData.Opening && known[c & 127];
        }

        private T Add<T>(T template, Vector3 world) where T : Graphic
        {
            T copy = Instantiate(template, plan.transform);
            copy.gameObject.SetActive(true);
            copy.rectTransform.anchoredPosition = Place(world);
            marks.Add(copy);
            return copy;
        }

        /// <summary>World place to a place on the plan (its lower left corner is the origin).</summary>
        private Vector2 Place(Vector3 world)
        {
            MapData.Level level = MapTracker.Instance.Data.levels[shown];
            return new Vector2(world.x - level.origin.x, world.z - level.origin.y) * scale;
        }

        private void Show(bool visible)
        {
            group.alpha = visible ? 1f : 0f;
            group.gameObject.SetActive(visible);
        }
    }
}
