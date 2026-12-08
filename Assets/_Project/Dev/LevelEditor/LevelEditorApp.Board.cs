using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaseDoku.Core;
using CaseDoku.Game;
using CaseDoku.LevelGen;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.LevelEditor
{
    // Brushes (Room, Item, Person, Erase), painting the board, rooms, people, the teaser, the second-solution overlay
    // (LE03) and saving.
    public partial class LevelEditorApp
    {
        private const int MaxRooms = 6;

        private enum Brush { Room, Item, Person, Erase }

        [Header("Brushes")]
        [SerializeField] private Button[] _brushButtons; // Room, Item, Person, Erase
        [SerializeField] private Button _save;
        [SerializeField] private BoardInput _input;
        [SerializeField] private Button _addRoom;
        [SerializeField] private TextMeshProUGUI _lowerCaption; // ITEMS or PEOPLE
        [SerializeField] private GameObject _itemsView;
        [SerializeField] private GameObject _peopleView;
        [SerializeField] private RectTransform _peopleList;
        [SerializeField] private GameObject _personTemplate; // Back, Face, Name, Where, Delete
        [SerializeField] private Button _addPerson;

        [Header("Teaser")]
        [SerializeField] private TMP_InputField _teaserEn;
        [SerializeField] private TMP_InputField _teaserVi;

        [Header("Second solution (LE03)")]
        [SerializeField] private RectTransform _ghosts;
        [SerializeField] private GameObject _ghostTemplate; // Frame, Face, Tag
        [SerializeField] private GameObject _altBar;
        [SerializeField] private TextMeshProUGUI _altText;
        [SerializeField] private Button _altPrev;
        [SerializeField] private Button _altNext;

        private Brush _brush = Brush.Item;
        private int _room;
        private string _item = "chair";
        private string _person;
        private bool _stroke;
        private int _alt = -1; // which solution the overlay shows; -1 = the first one that is not the drawn board
        private readonly List<GameObject> _personRows = new List<GameObject>();
        private readonly List<GameObject> _ghostViews = new List<GameObject>();

        private void StartBoard()
        {
            for (int i = 0; i < _brushButtons.Length; i++)
            {
                var b = (Brush)i;
                _brushButtons[i].onClick.AddListener(() => { _brush = b; Refresh(false); });
            }
            _save.onClick.AddListener(Save);
            _input.StrokeStarted += () => { _stroke = true; _note = null; _session.Begin(); };
            _input.Painted += Paint;
            _input.StrokeEnded += () => { _stroke = false; _session.End(); Refresh(true); };
            _input.Picked += PickAt;
            _input.Hovered += p => _board.Hover(p);
            _addRoom.onClick.AddListener(AddRoom);
            _addPerson.onClick.AddListener(() => ShowCast(null, (RectTransform)_addPerson.transform));
            _personTemplate.SetActive(false);
            _ghostTemplate.SetActive(false);
            _altPrev.onClick.AddListener(() => StepAlt(-1));
            _altNext.onClick.AddListener(() => StepAlt(1));
            _teaserEn.onEndEdit.AddListener(v => Change(() => Teaser().en = v.Trim()));
            _teaserVi.onEndEdit.AddListener(v => Change(() => Teaser().vi = v.Trim()));
        }

        private LocText Teaser() => Case.Teaser ?? (Case.Teaser = new LocText("", ""));

        // One undoable change outside a paint stroke (menus, text fields).
        private void Change(System.Action change, bool structure = false)
        {
            _note = null;
            _session.Begin();
            change();
            if (_session.End()) Refresh(structure);
            else Refresh(false);
        }

        private void ResetBrushState()
        {
            if (!Case.Rooms.Any(r => r.RoomId == _room)) _room = Case.Rooms.Length > 0 ? Case.Rooms[0].RoomId : 0;
            if (_person == null || !Case.Suspects.Any(s => s.CharacterId == _person)) _person = Case.Suspects.FirstOrDefault()?.CharacterId;
            _alt = -1;
        }

        private void PickRoom(int roomId)
        {
            _brush = Brush.Room;
            _room = roomId;
            Refresh(false);
        }

        private void PickItem(string id)
        {
            _brush = Brush.Item;
            _item = id;
            Refresh(false);
        }

        private void PickPerson(string id)
        {
            _brush = Brush.Person;
            _person = id;
            Refresh(false);
        }

        // ── Painting ──

        private CellData CellAt(Pos p) => Case.Cells.First(x => x.Row == p.Row && x.Col == p.Col);

        private void Paint(Pos p)
        {
            CellData cell = CellAt(p);
            bool structure;
            switch (_brush)
            {
                case Brush.Room:
                    if (_room == 0 || cell.RoomId == _room) return;
                    cell.RoomId = _room;
                    structure = true;
                    break;
                case Brush.Item:
                    if (cell.ObjectId == _item) return;
                    cell.ObjectId = _item;
                    structure = true;
                    break;
                case Brush.Person:
                    if (_person == null || WhoIsAt(p) == _person) return;
                    Place(_person, p);
                    structure = false;
                    break;
                default:
                    string who = WhoIsAt(p);
                    if (who != null) { Place(who, null); structure = false; }
                    else if (!string.IsNullOrEmpty(cell.ObjectId)) { cell.ObjectId = ""; structure = true; }
                    else return;
                    break;
            }
            // During a stroke only the board is redrawn; the check runs once the button is released.
            if (structure) _board.Build(new Board(Case), _boardSize);
            Case.MurdererId = MurdererNow(Case);
            RenderBoard();
            if (!_stroke) Refresh(structure);
        }

        private string WhoIsAt(Pos p) => (Case.Solution ?? new PlacementData[0]).FirstOrDefault(x => x.Row == p.Row && x.Col == p.Col)?.CharacterId;

        // Puts someone on a cell (null: off the board). Whoever stood there leaves the board. The list keeps the cast's order.
        private void Place(string id, Pos? p)
        {
            var list = (Case.Solution ?? new PlacementData[0]).Where(x => x.CharacterId != id).ToList();
            if (p is Pos at)
            {
                list.RemoveAll(x => x.Row == at.Row && x.Col == at.Col);
                list.Add(new PlacementData { CharacterId = id, Row = at.Row, Col = at.Col });
            }
            var order = Case.Suspects.Select(s => s.CharacterId).ToList();
            Case.Solution = list.OrderBy(x => order.IndexOf(x.CharacterId)).ToArray();
        }

        // Right click: the room, object or person under the cursor becomes the brush's paint.
        private void PickAt(Pos p)
        {
            string who = WhoIsAt(p);
            string obj = CellAt(p).ObjectId;
            if (_brush == Brush.Person && who != null) PickPerson(who);
            else if (_brush == Brush.Room) PickRoom(CellAt(p).RoomId);
            else if (_brush == Brush.Item && !string.IsNullOrEmpty(obj)) PickItem(obj);
            else if (who != null) PickPerson(who);
            else if (!string.IsNullOrEmpty(obj)) PickItem(obj);
            else PickRoom(CellAt(p).RoomId);
        }

        private void RenderBoard()
        {
            CaseData c = Case;
            var at = new Placement(new Board(c), c.Solution ?? new PlacementData[0]);
            _board.Render(p =>
            {
                string who = at.WhoIsAt(p);
                return new CellLook { Person = who, Murderer = who != null && who == c.MurdererId };
            });
            Theme t = Theme.Current;
            for (int i = 0; i < _brushButtons.Length; i++) _brushButtons[i].image.sprite = t.Card((int)_brush == i);
            bool people = _brush == Brush.Person;
            _itemsView.SetActive(!people);
            _peopleView.SetActive(people);
            _lowerCaption.text = people ? "PEOPLE IN THIS CASE" : "ITEMS";
        }

        // ── Second solution (LE03) ──

        // Boards that fit every clue but are not the drawn one.
        private List<Placement> OtherSolutions()
        {
            var drawn = (Case.Solution ?? new PlacementData[0]).ToDictionary(x => x.CharacterId, x => new Pos(x.Row, x.Col));
            return _report.Solutions.Where(s => s.All.Any(kv => !drawn.TryGetValue(kv.Key, out Pos d) || !d.Equals(kv.Value))).ToList();
        }

        private void StepAlt(int step)
        {
            int n = OtherSolutions().Count;
            if (n == 0) return;
            _alt = ((_alt < 0 ? 0 : _alt) + step + n) % n;
            RenderGhosts();
        }

        private void RenderGhosts()
        {
            foreach (GameObject g in _ghostViews) Destroy(g);
            _ghostViews.Clear();
            List<Placement> others = _report.Solutions.Count >= 2 ? OtherSolutions() : new List<Placement>();
            _altBar.SetActive(others.Count > 0);
            _title.gameObject.SetActive(others.Count == 0); // the bar takes the title's place (LE03)
            if (others.Count == 0) return;
            int i = Mathf.Clamp(_alt, 0, others.Count - 1);
            Placement alt = others[i];
            var drawn = (Case.Solution ?? new PlacementData[0]).ToDictionary(x => x.CharacterId, x => new Pos(x.Row, x.Col));
            var moved = alt.All.Where(kv => !drawn.TryGetValue(kv.Key, out Pos d) || !d.Equals(kv.Value)).ToList();
            string names = string.Join(", ", moved.Select(kv => Catalog.CharacterName(kv.Key, Lang.En)));
            _altText.text = $"Another solution{(others.Count > 1 ? $" ({i + 1} of {others.Count})" : "")} — differs at {names}";

            Theme t = Theme.Current;
            // Fade the drawn cells first, then draw the other board's people on top.
            foreach (KeyValuePair<string, Pos> kv in moved)
                if (drawn.TryGetValue(kv.Key, out Pos from)) Ghost(from, null, t);
            foreach (KeyValuePair<string, Pos> kv in moved) Ghost(kv.Value, kv.Key, t);
        }

        // who == null: the drawn person's cell, faded; otherwise where they stand in the other solution.
        private void Ghost(Pos p, string who, Theme t)
        {
            GameObject g = Instantiate(_ghostTemplate, _ghosts);
            g.SetActive(true);
            _ghostViews.Add(g);
            RectTransform cell = _board.CellRect(p);
            var rect = (RectTransform)g.transform;
            rect.position = cell.position;
            rect.sizeDelta = cell.rect.size;
            Find<Image>(g, "Frame").color = who == null ? new Color(1f, 1f, 1f, 0f) : t.colors.accent;
            Find<Image>(g, "Fade").gameObject.SetActive(who == null);
            Image face = Find<Image>(g, "Face");
            face.gameObject.SetActive(who != null);
            if (who != null) face.sprite = t.Character(who);
            Find<RectTransform>(g, "Tag").gameObject.SetActive(who != null);
        }

        // ── Rooms ──

        private void AddRoom()
        {
            if (Case.Rooms.Length >= MaxRooms) return;
            int id = Case.Rooms.Max(r => r.RoomId) + 1;
            RoomKind kind = Themes.Rooms.FirstOrDefault(k => Case.Rooms.All(r => r.Floor != k.Floor)) ?? Themes.Rooms[0];
            Change(() => Case.Rooms = Case.Rooms.Append(new RoomData { RoomId = id, Floor = kind.Floor, Name = new LocText(kind.Name.en, kind.Name.vi) }).ToArray());
            PickRoom(id);
        }

        private void DeleteRoom(int roomId)
        {
            if (Case.Cells.Any(c => c.RoomId == roomId) || Case.Rooms.Length <= 1) return;
            Change(() => Case.Rooms = Case.Rooms.Where(r => r.RoomId != roomId).ToArray());
            ResetBrushState();
        }

        // The room kinds the generator knows: floor and names together.
        private void ShowRoomKinds(int roomId, RectTransform anchor)
        {
            RoomData room = Case.Rooms.First(r => r.RoomId == roomId);
            var entries = new List<MenuEntry> { MenuEntry.Group("Indoors") };
            entries.AddRange(Themes.Rooms.Where(k => !k.Outdoor).Select(k => MenuEntry.Item($"{k.Name.en}  ·  {k.Name.vi}", k, k.Floor == room.Floor)));
            entries.Add(MenuEntry.Group("Outdoors"));
            entries.AddRange(Themes.Rooms.Where(k => k.Outdoor).Select(k => MenuEntry.Item($"{k.Name.en}  ·  {k.Name.vi}", k, k.Floor == room.Floor)));
            _menu.Show(anchor, entries, e =>
            {
                var k = (RoomKind)e.Tag;
                Change(() => { room.Floor = k.Floor; room.Name = new LocText(k.Name.en, k.Name.vi); }, true);
            }, "Sets the floor and both names", 360f);
        }

        private void BindName(TMP_InputField field, int roomId, bool vi)
        {
            field.onEndEdit.RemoveAllListeners();
            field.onEndEdit.AddListener(v =>
            {
                RoomData room = Case.Rooms.FirstOrDefault(r => r.RoomId == roomId);
                if (room == null || v.Trim() == (vi ? room.Name.vi : room.Name.en)) return;
                Change(() => { if (vi) room.Name.vi = v.Trim(); else room.Name.en = v.Trim(); }, true);
            });
        }

        // ── People ──

        private void RenderPeople()
        {
            Theme t = Theme.Current;
            while (_personRows.Count < Case.Suspects.Length)
            {
                GameObject row = Instantiate(_personTemplate, _peopleList);
                int index = _personRows.Count;
                ((RectTransform)row.transform).anchoredPosition = new Vector2(0f, -index * 52f);
                Find<Button>(row, "Back").onClick.AddListener(() => PickPerson(Case.Suspects[index].CharacterId));
                Find<Button>(row, "Name").onClick.AddListener(() => ShowCast(Case.Suspects[index].CharacterId, Find<RectTransform>(row, "Name")));
                Find<Button>(row, "Delete").onClick.AddListener(() => RemovePerson(Case.Suspects[index].CharacterId));
                _personRows.Add(row);
            }
            for (int i = 0; i < _personRows.Count; i++)
            {
                GameObject row = _personRows[i];
                row.SetActive(i < Case.Suspects.Length);
                if (i >= Case.Suspects.Length) continue;
                SuspectData s = Case.Suspects[i];
                PlacementData at = Case.Solution?.FirstOrDefault(x => x.CharacterId == s.CharacterId);
                Find<Image>(row, "Back").sprite = t.Card(_brush == Brush.Person && _person == s.CharacterId);
                Find<Image>(row, "Face").sprite = t.Character(s.CharacterId);
                Find<TextMeshProUGUI>(row, "Name/Text").text = Catalog.CharacterName(s.CharacterId, Lang.En)
                    + (s.CharacterId == Case.MurdererId ? "  (murderer)" : "");
                Find<TextMeshProUGUI>(row, "Where").text = at == null ? "not placed" : $"row {at.Row + 1}, col {at.Col + 1}";
                Find<TextMeshProUGUI>(row, "Where").color = at == null ? t.colors.accent : t.colors.muted;
                Find<Button>(row, "Delete").gameObject.SetActive(!s.IsVictim);
            }
            _peopleList.sizeDelta = new Vector2(_peopleList.sizeDelta.x, Case.Suspects.Length * 52f);
            _addPerson.gameObject.SetActive(Case.Suspects.Length < Case.GridSize);
        }

        // Pick a character for a new suspect (id == null) or to replace one: the clues and hints follow the new name.
        // The victim row picks from the victim-only characters, the others from the suspects.
        private void ShowCast(string id, RectTransform anchor)
        {
            var used = new HashSet<string>(Case.Suspects.Select(s => s.CharacterId));
            bool victim = id != null && id == Case.VictimId;
            var entries = Catalog.CharacterList.Where(c => c.VictimOnly == victim && (!used.Contains(c.Id) || c.Id == id))
                .Select(c => MenuEntry.Item(c.Name.en, c.Id, c.Id == id)).ToList();
            _menu.Show(anchor, entries, e =>
            {
                string pick = (string)e.Tag;
                if (pick == id) return;
                if (id == null)
                {
                    if (Case.Suspects.Length >= Case.GridSize) return;
                    Change(() => Case.Suspects = Case.Suspects.Append(new SuspectData { CharacterId = pick }).ToArray(), true);
                    PickPerson(pick);
                }
                else Change(() => Rename(id, pick), true);
            }, id == null ? "One person per row: up to " + Case.GridSize + " with the Victim"
                : victim ? "This case's victim (never a suspect)" : "Clues and hints keep pointing at this person", 260f);
        }

        private void Rename(string from, string to)
        {
            foreach (SuspectData s in Case.Suspects) if (s.CharacterId == from) s.CharacterId = to;
            foreach (PlacementData p in Case.Solution ?? new PlacementData[0]) if (p.CharacterId == from) p.CharacterId = to;
            foreach (ClueData clue in (Case.Clues ?? new ClueData[0]).Concat(Case.Hints ?? new ClueData[0]))
                foreach (CluePart part in clue.Parts)
                {
                    if (part.Subject == from) part.Subject = to;
                    if (part.TargetIsCharacter && part.Target == from) part.Target = to;
                }
            if (Case.MurdererId == from) Case.MurdererId = to;
            if (_person == from) _person = to;
        }

        private void RemovePerson(string id)
        {
            Change(() =>
            {
                Case.Suspects = Case.Suspects.Where(s => s.CharacterId != id).ToArray();
                Case.Solution = (Case.Solution ?? new PlacementData[0]).Where(p => p.CharacterId != id).ToArray();
            }, true);
            ResetBrushState();
        }

        // ── Save ──

        // A case with exactly one solution (CaseReport.Ready) goes to Data/Cases; anything else to Dev/Drafts, which
        // the game never reads. Moving between the two removes the old file, so a case lives in one place only.
        private void Save()
        {
            CaseData c = Case;
            if (string.IsNullOrEmpty(c.CaseId)) { _note = "Give the case an id first (Open… > New case names it)."; RefreshStatus(); return; }
            string folder = c.StoryId == Repo.StoryDaily && _report.Ready ? Repo.Daily : _report.Ready ? Repo.Cases : Repo.Drafts;
            string path = Path.GetFullPath(Path.Combine(folder, c.CaseId + ".json"));
            Repo.Save(c, path);
            // Same case moving between Drafts and Cases: drop the old copy. A file with another name is never touched.
            if (_session.Path != null && Path.GetFullPath(_session.Path) != path && Path.GetFileName(_session.Path) == Path.GetFileName(path)
                && File.Exists(_session.Path))
                File.Delete(_session.Path);
            _session.Path = path;
            _session.MarkSaved();
            _savedAt = System.DateTime.Now;
            PlayerPrefs.SetString(LastCaseKey, path);
            _note = _report.Ready ? null : "Saved to Drafts (" + _report.Verdict.Replace("Not ready — ", "") + "). The game does not read drafts.";
            RenderTitle();
            RefreshStatus();
        }
    }
}
