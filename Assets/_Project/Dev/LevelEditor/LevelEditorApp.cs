using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaseDoku.Core;
using CaseDoku.Game;
using CaseDoku.LevelGen;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CaseDoku.LevelEditor
{
    // The Level Editor (Figma page "Level Editor (tool)", LE01-LE03): one scene played inside the Unity Editor
    // (CaseDoku > Level Editor > Run in Unity); it never ships in the game. It reads cases, story names and art straight
    // from the repo and writes case files in the same layout as Tools/LevelGen. The game screen's BoardView draws the
    // board, so a case looks exactly as in the game.
    // Partial files: Board (brushes and painting), Clues (clue and hint rows), Open (the Open case dialog, New,
    // Generate, Play).
    public partial class LevelEditorApp : MonoBehaviour
    {
        private const string LastCaseKey = "LevelEditor.LastCase";

        [SerializeField] private Theme _theme;
        [SerializeField] private PickMenu _menu;

        [Header("Top bar")]
        [SerializeField] private Button _caseButton;
        [SerializeField] private TextMeshProUGUI _caseName;
        [SerializeField] private Button _reload;
        [SerializeField] private Button _undo;
        [SerializeField] private Button _redo;

        [Header("Centre")]
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private BoardView _board;
        [SerializeField] private float _boardSize = 740f;
        [SerializeField] private TextMeshProUGUI _status;

        [Header("Left")]
        [SerializeField] private RectTransform _roomList;
        [SerializeField] private GameObject _roomTemplate;
        [SerializeField] private RectTransform _itemGrid;
        [SerializeField] private Button _itemTemplate;

        [Header("Right")]
        [SerializeField] private CheckPanel _check;

        private readonly List<GameObject> _roomRows = new List<GameObject>();
        private readonly List<Button> _itemTiles = new List<Button>();
        private EditSession _session;
        private CaseReport _report;
        private DateTime _savedAt;
        private string _note; // one-off message on the status bar ("Saved to Drafts: ...")

        private CaseData Case => _session.Case;

        private void Start()
        {
            Locale.Current = Lang.En;
            Repo.LiveTheme(_theme);
            Repo.LoadStrings(); // the board's MURDERER tag
            _roomTemplate.SetActive(false);
            _itemTemplate.gameObject.SetActive(false);

            _caseButton.onClick.AddListener(ShowCaseMenu);
            _reload.onClick.AddListener(Reload);
            _undo.onClick.AddListener(() => { if (_session.Undo()) Refresh(true); });
            _redo.onClick.AddListener(() => { if (_session.Redo()) Refresh(true); });
            StartBoard();
            StartClues();
            StartOpen();

            string last = PlayerPrefs.GetString(LastCaseKey, "");
            string first = File.Exists(last) ? last : Repo.CaseFiles(Repo.Cases).FirstOrDefault();
            if (first != null) OpenFile(first);
            else StartNew(5);
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null || _session == null || TypingInField()) return;
            bool ctrl = k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed;
            if (ctrl && k.zKey.wasPressedThisFrame && !k.leftShiftKey.isPressed) { if (_session.Undo()) Refresh(true); }
            else if (ctrl && (k.yKey.wasPressedThisFrame || (k.zKey.wasPressedThisFrame && k.leftShiftKey.isPressed))) { if (_session.Redo()) Refresh(true); }
            else if (ctrl && k.sKey.wasPressedThisFrame) Save();
            else if (k.escapeKey.wasPressedThisFrame)
            {
                if (_menu.IsOpen) _menu.Close();
                else if (DialogOpen) HideDialog();
            }
        }

        private static bool TypingInField()
        {
            GameObject selected = UnityEngine.EventSystems.EventSystem.current?.currentSelectedGameObject;
            return selected != null && selected.GetComponent<TMP_InputField>() is TMP_InputField f && f.isFocused;
        }

        // ── Load ──

        public void OpenFile(string path)
        {
            CaseData c;
            try { c = Repo.Load(path); }
            catch (Exception e) { _note = "Could not read " + Repo.Short(path) + ": " + e.Message; RefreshStatus(); return; }
            Edit(new EditSession(c, path, true));
            _savedAt = File.GetLastWriteTime(path);
            PlayerPrefs.SetString(LastCaseKey, path);
        }

        private void Edit(EditSession session)
        {
            _session = session;
            _note = null;
            ResetBrushState();
            Refresh(true);
        }

        private void Reload()
        {
            if (_session.Path != null && File.Exists(_session.Path)) OpenFile(_session.Path);
        }

        private void ShowCaseMenu()
        {
            var entries = new List<MenuEntry>();
            foreach ((string title, string folder) in new[] { ("Cases", Repo.Cases), ("Drafts", Repo.Drafts) })
            {
                List<string> files = Repo.CaseFiles(folder).ToList();
                if (files.Count == 0) continue;
                entries.Add(MenuEntry.Group(title));
                foreach (string f in files)
                    entries.Add(MenuEntry.Item(Path.GetFileNameWithoutExtension(f) + (folder == Repo.Drafts ? " (draft)" : ""), f, f == _session.Path));
            }
            _menu.Show((RectTransform)_caseButton.transform, entries, e => Guard(() => OpenFile((string)e.Tag)), "Daily cases and new cases: Open…", 420f);
        }

        // ── Refresh ──

        // Redraws everything from the case. structure: rooms, size or the cast changed, so the board is rebuilt.
        private void Refresh(bool structure)
        {
            CaseData c = Case;
            c.MurdererId = MurdererNow(c);
            _report = CaseReport.For(c);

            if (structure) _board.Build(new Board(c), _boardSize);
            RenderBoard();
            RenderTitle();
            RenderRooms();
            RenderItems();
            RenderPeople();
            RenderClues();
            RenderTeaser();
            RenderGhosts();
            _check.Show(_report);
            _undo.interactable = _session.CanUndo;
            _redo.interactable = _session.CanRedo;
            RefreshStatus();
        }

        // The murderer is whoever is alone with the victim; the tool keeps MurdererId in step with the board.
        private static string MurdererNow(CaseData c)
        {
            if (c.Solution == null || c.VictimId == null) return "";
            var board = new Board(c);
            return SubmitChecker.FindMurderer(board, new Placement(board, c.Solution), c.VictimId) ?? "";
        }

        private void RenderTitle()
        {
            CaseData c = Case;
            StoryData story = Repo.Stories().FirstOrDefault(s => s.StoryId == c.StoryId);
            string storyName = c.StoryId == Repo.StoryDaily ? "Daily" : story?.Name.en ?? c.StoryId;
            _title.text = $"{c.Difficulty} · {c.GridSize}×{c.GridSize} · {storyName} #{c.CaseNumber:00}";
            _caseName.text = string.IsNullOrEmpty(c.CaseId) ? "(new case)" : c.CaseId + (InDrafts ? " (draft)" : "");
        }

        private bool InDrafts => _session.Path != null && Path.GetDirectoryName(_session.Path) == Path.GetFullPath(Repo.Drafts);

        private void RefreshStatus()
        {
            if (_session == null) return;
            string where = Repo.Short(_session.Path);
            string state = _session.Path == null ? "Not saved yet"
                : _session.Dirty ? "Unsaved changes"
                : "Saved · " + Ago(_savedAt);
            _status.text = _note ?? $"{state} · {where} · then run CaseDoku > Build Scene to put new cases in the game";
        }

        private static string Ago(DateTime t)
        {
            TimeSpan d = DateTime.Now - t;
            return d.TotalMinutes < 1 ? "just now" : d.TotalHours < 1 ? $"{(int)d.TotalMinutes} min ago"
                : d.TotalDays < 1 ? $"{(int)d.TotalHours} h ago" : t.ToString("MMM d");
        }

        private float _nextStatus;

        private void LateUpdate()
        {
            if (Time.unscaledTime < _nextStatus) return;
            _nextStatus = Time.unscaledTime + 1f;
            if (_note == null) RefreshStatus();
        }

        // ── Rooms and items (left panel) ──

        // Rows are made once per room count and then only updated, so a name being typed keeps its focus.
        private void RenderRooms()
        {
            Theme t = Theme.Current;
            while (_roomRows.Count < Case.Rooms.Length)
            {
                GameObject row = Instantiate(_roomTemplate, _roomList);
                int index = _roomRows.Count;
                ((RectTransform)row.transform).anchoredPosition = new Vector2(0f, -index * 52f);
                Find<Button>(row, "Back").onClick.AddListener(() => PickRoom(Case.Rooms[index].RoomId));
                Find<Button>(row, "Swatch").onClick.AddListener(() => ShowRoomKinds(Case.Rooms[index].RoomId, Find<RectTransform>(row, "Swatch")));
                Find<Button>(row, "Delete").onClick.AddListener(() => DeleteRoom(Case.Rooms[index].RoomId));
                _roomRows.Add(row);
            }
            for (int i = 0; i < _roomRows.Count; i++)
            {
                GameObject row = _roomRows[i];
                row.SetActive(i < Case.Rooms.Length);
                if (i >= Case.Rooms.Length) continue;
                RoomData r = Case.Rooms[i];
                Find<Image>(row, "Swatch").sprite = t.Floor(r.Floor);
                SetField(Find<TMP_InputField>(row, "Name"), r.Name.en);
                SetField(Find<TMP_InputField>(row, "NameVi"), r.Name.vi);
                BindName(Find<TMP_InputField>(row, "Name"), r.RoomId, false);
                BindName(Find<TMP_InputField>(row, "NameVi"), r.RoomId, true);
                int cells = Case.Cells.Count(x => x.RoomId == r.RoomId);
                Find<TextMeshProUGUI>(row, "Cells").text = cells == 1 ? "1 cell" : cells + " cells";
                Find<Button>(row, "Delete").gameObject.SetActive(cells == 0 && Case.Rooms.Length > 1);
                Find<Image>(row, "Back").sprite = t.Card(_brush == Brush.Room && _room == r.RoomId);
            }
            _addRoom.gameObject.SetActive(Case.Rooms.Length < MaxRooms);
            ((RectTransform)_addRoom.transform).anchoredPosition = new Vector2(((RectTransform)_addRoom.transform).anchoredPosition.x,
                _roomList.anchoredPosition.y - Case.Rooms.Length * 52f - 2f);
        }

        // Text fields keep what is being typed; anything else shows the case.
        private static void SetField(TMP_InputField field, string value)
        {
            if (!field.isFocused) field.SetTextWithoutNotify(value ?? "");
        }

        private void RenderTeaser()
        {
            SetField(_teaserEn, Case.Teaser?.en);
            SetField(_teaserVi, Case.Teaser?.vi);
        }

        private void RenderItems()
        {
            Theme t = Theme.Current;
            if (_itemTiles.Count == 0)
            {
                int i = 0;
                foreach (ObjectInfo o in Catalog.Objects.Values.OrderBy(o => o.CellType).ThenBy(o => o.Id, StringComparer.Ordinal))
                {
                    Button tile = Instantiate(_itemTemplate, _itemGrid);
                    tile.gameObject.SetActive(true);
                    tile.name = o.Id;
                    ((RectTransform)tile.transform).anchoredPosition = new Vector2(i % 6 * 60f, -(i / 6) * 60f);
                    Find<Image>(tile.gameObject, "Item").sprite = t.Item(o.Id);
                    Find<Image>(tile.gameObject, "Dot").color = o.CellType == CellType.Floor ? t.colors.blue
                        : o.CellType == CellType.Seat ? t.colors.green : t.colors.accent;
                    string id = o.Id;
                    tile.onClick.AddListener(() => PickItem(id));
                    _itemTiles.Add(tile);
                    i++;
                }
                _itemGrid.sizeDelta = new Vector2(_itemGrid.sizeDelta.x, (i + 5) / 6 * 60f);
            }
            foreach (Button tile in _itemTiles)
                tile.image.sprite = t.Card(_brush == Brush.Item && tile.name == _item);
        }

        internal static T Find<T>(GameObject root, string path) where T : Component
        {
            Transform child = root.transform.Find(path);
            if (child == null) throw new InvalidOperationException($"[LevelEditor] {root.name} has no child '{path}'");
            return child.GetComponent<T>();
        }
    }
}
