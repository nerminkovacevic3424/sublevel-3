using System.Collections.Generic;
using HorrorGame.Items;
using HorrorGame.Player;
using UnityEngine;
using UnityEngine.UI;

namespace HorrorGame.UI
{
    /// <summary>
    /// The Tab screen: carried items and collected notes in one list, details on the right.
    /// W/S picks an entry, E reads the selected note, Tab or Esc closes. Pauses the game.
    /// Rows are created once and reused, so opening it allocates almost nothing.
    /// </summary>
    public class InventoryUI : MonoBehaviour, IMenuScreen
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private MenuStack menus;
        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private NoteReaderUI noteReader;

        [Header("Parts")]
        [SerializeField] private CanvasGroup group;
        [SerializeField] private RectTransform listRoot;
        [Tooltip("A disabled row (Image + child Text 'Label' + child Image 'Swatch') to copy.")]
        [SerializeField] private RectTransform rowTemplate;
        [SerializeField] private Text detailTitle;
        [SerializeField] private Text detailBody;
        [SerializeField] private Text emptyLabel;
        [SerializeField] private Text hint;

        [Header("Look")]
        [SerializeField] private float rowHeight = 34f;
        [SerializeField] private Color rowColor = new Color(1f, 1f, 1f, 0.04f);
        [SerializeField] private Color selectedColor = new Color(0.75f, 0.68f, 0.5f, 0.25f);
        [SerializeField] private Color noteSwatch = new Color(0.85f, 0.82f, 0.7f, 1f);

        [Header("Audio (2D)")]
        [SerializeField] private AudioSource uiAudio;
        [SerializeField] private AudioClip openClip;
        [SerializeField] private AudioClip closeClip;
        [Range(0f, 1f)] [SerializeField] private float volume = 0.6f;

        private struct Entry
        {
            public ItemData item;
            public NoteData note;
        }

        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<Image> rows = new List<Image>();
        private int selected;
        private Font print;
        private int printSize;

        public bool IsOpen { get; private set; }
        public bool PausesGame => true;
        public bool UsesCursor => false;

        private void Awake()
        {
            if (detailBody != null) { print = detailBody.font; printSize = detailBody.fontSize; }
            SetVisible(false);
            if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (input != null) input.InventoryPressed += Open;
            if (inventory != null) inventory.Changed += OnInventoryChanged;
        }

        private void OnDisable()
        {
            if (input != null) input.InventoryPressed -= Open;
            if (inventory != null) inventory.Changed -= OnInventoryChanged;
        }

        public void Open()
        {
            if (IsOpen || menus == null || inventory == null) return;
            if (Time.unscaledTime - menus.LastClosedTime < 0.2f) return; // the Tab that just closed something
            if (!menus.Push(this)) return;
            IsOpen = true;
            selected = 0;
            SetVisible(true);
            Rebuild();
            Play(openClip);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            SetVisible(false);
            Play(closeClip);
            menus.Pop(this);
        }

        public void OnNavigate(int direction)
        {
            if (entries.Count == 0) return;
            int next = Mathf.Clamp(selected + direction, 0, entries.Count - 1);
            if (next == selected) return;
            selected = next;
            menus.PlayNavigate();
            Refresh();
        }

        public void OnSubmit()
        {
            if (selected < entries.Count && entries[selected].note != null && noteReader != null)
                noteReader.Open(entries[selected].note); // opens on top; closing it returns here
        }

        public void OnBack() => Close();

        private void OnInventoryChanged()
        {
            if (IsOpen) Rebuild();
        }

        private void Rebuild()
        {
            entries.Clear();
            foreach (ItemData item in inventory.Items) entries.Add(new Entry { item = item });
            foreach (NoteData note in inventory.Notes) entries.Add(new Entry { note = note });
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, entries.Count - 1));

            while (rows.Count < entries.Count) rows.Add(CreateRow(rows.Count));
            for (int i = 0; i < rows.Count; i++)
            {
                bool used = i < entries.Count;
                rows[i].gameObject.SetActive(used);
                if (!used) continue;
                Entry e = entries[i];
                rows[i].transform.Find("Label").GetComponent<Text>().text =
                    e.item != null ? e.item.displayName : "Note: " + e.note.title;
                rows[i].transform.Find("Swatch").GetComponent<Image>().color = e.item != null ? e.item.color : noteSwatch;
            }
            if (emptyLabel != null) emptyLabel.gameObject.SetActive(entries.Count == 0);
            Refresh();
        }

        private Image CreateRow(int index)
        {
            RectTransform row = Instantiate(rowTemplate, listRoot);
            row.name = "Row " + index;
            row.anchoredPosition = new Vector2(0f, -index * rowHeight);
            return row.GetComponent<Image>();
        }

        private void Refresh()
        {
            for (int i = 0; i < entries.Count; i++) rows[i].color = i == selected ? selectedColor : rowColor;

            if (entries.Count == 0)
            {
                detailTitle.text = "";
                detailBody.text = "";
                hint.text = "[Tab] Close";
                return;
            }

            Entry e = entries[selected];
            if (e.item != null)
            {
                detailTitle.text = e.item.displayName;
                detailBody.font = print;
                detailBody.fontSize = printSize;
                detailBody.text = e.item.description;
                hint.text = "[W/S] Select     [Tab] Close";
            }
            else
            {
                detailTitle.text = e.note.title;
                if (e.note.hand != null) { detailBody.font = e.note.hand; detailBody.fontSize = e.note.handSize; }
                string body = e.note.body ?? "";
                detailBody.text = body.Length > 220 ? body.Substring(0, 220) + "..." : body;
                hint.text = "[W/S] Select     [E] Read     [Tab] Close";
            }
        }

        private void SetVisible(bool visible)
        {
            if (group == null) return;
            group.alpha = visible ? 1f : 0f;
            group.blocksRaycasts = visible;
            if (group.gameObject != gameObject) group.gameObject.SetActive(visible);
        }

        private void Play(AudioClip clip)
        {
            if (uiAudio != null && clip != null) uiAudio.PlayOneShot(clip, volume);
        }
    }
}
