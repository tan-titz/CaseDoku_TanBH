using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using CaseDoku.Core;
using CaseDoku.LevelGen;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.LevelEditor
{
    // The Open case dialog (LE02): stories and difficulties, search, every case with its check (run as the list
    // opens), drafts among them; a blank board or a generated case to start from. Also Duplicate and Play in Unity.
    public partial class LevelEditorApp
    {
        private const string PlayFile = "LevelEditorPlay.json";

        // Set by Editor/PlayCase.cs (this assembly cannot see the Editor's): plays a case file in the game scene.
        public static Action<string> PlayCaseFile;

        [Header("Open")]
        [SerializeField] private Button _openButton;
        [SerializeField] private Button _newButton;
        [SerializeField] private Button _duplicate;
        [SerializeField] private Button _play;

        [Header("Open case dialog (LE02)")]
        [SerializeField] private GameObject _dialog;
        [SerializeField] private Button _dialogClose;
        [SerializeField] private RectTransform _storyTabs;
        [SerializeField] private Button _storyTabTemplate;
        [SerializeField] private Button[] _levelTabs; // All, Easy, Medium, Hard
        [SerializeField] private TMP_InputField _search;
        [SerializeField] private RectTransform _rows;
        [SerializeField] private Button _rowTemplate; // Case, Grid, Clues, Solutions, Rounds, Status, StatusIcon, Modified
        [SerializeField] private TextMeshProUGUI _listInfo;
        [SerializeField] private Button[] _blank;     // 5x5, 6x6, 7x7
        [SerializeField] private Button _genLevel;
        [SerializeField] private TextMeshProUGUI _genLevelLabel;
        [SerializeField] private TMP_InputField _genSeed;
        [SerializeField] private Button _generate;
        [SerializeField] private Button _dialogCancel;
        [SerializeField] private Button _dialogOpen;

        private sealed class Entry
        {
            public string Path;
            public bool Draft;
            public DateTime Modified;
            public CaseData Data;
            public CaseReport Report;
            public Button Row;
        }

        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>();
        private readonly List<Entry> _shown = new List<Entry>();
        private string _story = "nextdoor";
        private int _level; // 0 = all
        private Difficulty _genDifficulty = Difficulty.Medium;
        private Entry _picked;
        private Coroutine _checking;
        private bool _discardArmed;

        private void StartOpen()
        {
            _dialog.SetActive(false);
            _storyTabTemplate.gameObject.SetActive(false);
            _rowTemplate.gameObject.SetActive(false);
            _openButton.onClick.AddListener(ShowDialog);
            _newButton.onClick.AddListener(ShowDialog);
            _duplicate.onClick.AddListener(Duplicate);
            _play.onClick.AddListener(PlayInUnity);
            _dialogClose.onClick.AddListener(HideDialog);
            _dialogCancel.onClick.AddListener(HideDialog);
            _dialogOpen.onClick.AddListener(() => { if (_picked != null) OpenPicked(_picked); });
            for (int i = 0; i < _levelTabs.Length; i++)
            {
                int level = i;
                _levelTabs[i].onClick.AddListener(() => { _level = level; FillList(); });
            }
            _search.onValueChanged.AddListener(_ => FillList());
            for (int i = 0; i < _blank.Length; i++)
            {
                int size = 5 + i;
                _blank[i].onClick.AddListener(() => Guard(() => StartNew(size)));
            }
            _genLevel.onClick.AddListener(() => _menu.Show((RectTransform)_genLevel.transform,
                ((Difficulty[])Enum.GetValues(typeof(Difficulty))).Select(d => MenuEntry.Item(d.ToString(), d, d == _genDifficulty)).ToList(),
                e => { _genDifficulty = (Difficulty)e.Tag; _genLevelLabel.text = _genDifficulty.ToString(); }, null, 200f));
            _generate.onClick.AddListener(() => Guard(Generate));
            _genSeed.SetTextWithoutNotify("2026");
            _genLevelLabel.text = _genDifficulty.ToString();
        }

        private bool DialogOpen => _dialog.activeSelf;

        // A second click goes ahead when the open case has unsaved changes; the first one only warns.
        private void Guard(Action go)
        {
            if (_session != null && _session.Dirty && !_discardArmed)
            {
                _discardArmed = true;
                _listInfo.text = "The open case has unsaved changes: click again to drop them, or Cancel and Save first.";
                _note = "Unsaved changes: click again to drop them.";
                RefreshStatus();
                return;
            }
            _discardArmed = false;
            go();
        }

        // ── Dialog ──

        private void ShowDialog()
        {
            _dialog.SetActive(true);
            _dialog.transform.SetAsLastSibling();
            _discardArmed = false;
            if (_session?.Case?.StoryId != null) _story = _session.Case.StoryId;
            BuildStoryTabs();
            FillList();
        }

        private void HideDialog()
        {
            _dialog.SetActive(false);
            if (_checking != null) StopCoroutine(_checking);
            _checking = null;
        }

        private void BuildStoryTabs()
        {
            foreach (Transform t in _storyTabs) if (t != _storyTabTemplate.transform) Destroy(t.gameObject);
            var tabs = Repo.Stories().OrderBy(s => s.Order).Select(s => (id: s.StoryId, name: s.Name.en)).ToList();
            tabs.Add((Repo.StoryDaily, "Daily"));
            float x = 0f;
            Theme th = Theme.Current;
            foreach ((string id, string name) in tabs)
            {
                Button b = Instantiate(_storyTabTemplate, _storyTabs);
                b.gameObject.SetActive(true);
                var label = Find<TextMeshProUGUI>(b.gameObject, "Label");
                label.text = name;
                float w = Mathf.Ceil(label.GetPreferredValues(name).x) + 36f;
                var rect = (RectTransform)b.transform;
                rect.anchoredPosition = new Vector2(x, 0f);
                rect.sizeDelta = new Vector2(w, rect.sizeDelta.y);
                x += w + 10f;
                b.image.sprite = th.Card(id == _story);
                string story = id;
                b.onClick.AddListener(() => { _story = story; BuildStoryTabs(); FillList(); });
            }
        }

        private IEnumerable<(string path, bool draft)> Files()
        {
            string folder = _story == Repo.StoryDaily ? Repo.Daily : Repo.Cases;
            foreach (string f in Repo.CaseFiles(folder)) yield return (f, false);
            foreach (string f in Repo.CaseFiles(Repo.Drafts)) yield return (f, true);
        }

        private void FillList()
        {
            Theme th = Theme.Current;
            for (int i = 0; i < _levelTabs.Length; i++) _levelTabs[i].image.sprite = th.Card(i == _level);
            foreach (Entry e in _shown) if (e.Row != null) Destroy(e.Row.gameObject);
            _shown.Clear();
            _picked = null;

            string query = _search.text.Trim().ToLowerInvariant();
            foreach ((string path, bool draft) in Files())
            {
                DateTime modified = File.GetLastWriteTime(path);
                if (!_entries.TryGetValue(path, out Entry e) || e.Modified != modified)
                {
                    CaseData data;
                    try { data = Repo.Load(path); } catch (Exception) { continue; }
                    e = _entries[path] = new Entry { Path = path, Draft = draft, Modified = modified, Data = data };
                }
                CaseData c = e.Data;
                if (c.StoryId != _story) continue;
                if (_level > 0 && c.Level != (Difficulty)(_level - 1)) continue;
                if (query != "" && !(c.CaseId ?? "").ToLowerInvariant().Contains(query)
                    && !(c.Teaser?.en ?? "").ToLowerInvariant().Contains(query)) continue;
                _shown.Add(e);
            }
            _shown.Sort((a, b) => a.Data.Level != b.Data.Level ? a.Data.Level.CompareTo(b.Data.Level)
                : a.Data.CaseNumber != b.Data.CaseNumber ? a.Data.CaseNumber.CompareTo(b.Data.CaseNumber) : a.Draft.CompareTo(b.Draft));

            float y = 0f;
            foreach (Entry e in _shown)
            {
                Button row = Instantiate(_rowTemplate, _rows);
                row.gameObject.SetActive(true);
                e.Row = row;
                ((RectTransform)row.transform).anchoredPosition = new Vector2(0f, -y);
                y += 44f;
                Entry picked = e;
                row.onClick.AddListener(() =>
                {
                    if (_picked == picked) { OpenPicked(picked); return; } // second click opens
                    _picked = picked;
                    PaintRows();
                });
                PaintRow(e);
            }
            _rows.sizeDelta = new Vector2(_rows.sizeDelta.x, y);
            _rows.anchoredPosition = Vector2.zero;
            StoryData story = Repo.Stories().FirstOrDefault(s => s.StoryId == _story);
            string storyName = _story == Repo.StoryDaily ? "Daily" : story?.Name.en ?? _story;
            _listInfo.text = $"{_shown.Count} cases in {storyName} · checked as the list opens · click a row twice to open it";
            if (_checking != null) StopCoroutine(_checking);
            _checking = StartCoroutine(CheckRows());
        }

        // Every case gets its check a few at a time, so a long list (Daily) opens at once and fills in.
        private IEnumerator CheckRows()
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            foreach (Entry e in _shown.ToList())
            {
                if (e.Report != null) continue;
                try { e.Report = CaseReport.For(e.Data); } catch (Exception ex) { Debug.LogWarning($"[LevelEditor] {e.Path}: {ex.Message}"); }
                if (e.Row != null) PaintRow(e);
                if (watch.ElapsedMilliseconds > 25) { yield return null; watch.Restart(); }
            }
            _checking = null;
        }

        private void PaintRows()
        {
            foreach (Entry e in _shown) PaintRow(e);
        }

        private void PaintRow(Entry e)
        {
            Theme th = Theme.Current;
            GameObject row = e.Row.gameObject;
            CaseData c = e.Data;
            bool current = _session?.Path != null && Path.GetFullPath(_session.Path) == Path.GetFullPath(e.Path);
            e.Row.image.color = e == _picked ? th.colors.sel : current ? th.colors.paper2 : new Color(0f, 0f, 0f, 0f);
            Find<TextMeshProUGUI>(row, "Case").text = c.CaseId + (e.Draft ? "  (draft)" : "");
            Find<TextMeshProUGUI>(row, "Grid").text = $"{c.GridSize}×{c.GridSize}";
            Find<TextMeshProUGUI>(row, "Clues").text = (c.Clues?.Length ?? 0).ToString();
            Find<TextMeshProUGUI>(row, "Modified").text = Ago(e.Modified);
            CaseReport r = e.Report;
            var status = Find<TextMeshProUGUI>(row, "Status");
            var icon = Find<Image>(row, "StatusIcon");
            var solutions = Find<TextMeshProUGUI>(row, "Solutions");
            if (r == null)
            {
                solutions.text = "…";
                Find<TextMeshProUGUI>(row, "Rounds").text = "…";
                status.text = "checking";
                status.color = th.colors.muted;
                icon.enabled = false;
                return;
            }
            int n = r.Solutions.Count;
            solutions.text = r.Unplaced > 0 ? "–" : n >= 2 ? "2+" : n.ToString();
            solutions.color = n == 1 ? th.colors.ink : th.colors.accent;
            Find<TextMeshProUGUI>(row, "Rounds").text = r.Rounds >= 0 ? r.Rounds.ToString() : "–";
            int warnings = r.WarningCount;
            icon.enabled = true;
            if (!r.Ready)
            {
                icon.sprite = th.Icon("xmark");
                icon.color = th.colors.accent;
                status.text = r.Unplaced > 0 ? $"{r.Unplaced} not placed" : n == 0 ? "no solution" : n >= 2 ? "2+ solutions" : "not ready";
                status.color = th.colors.accent;
            }
            else if (warnings > 0)
            {
                icon.sprite = th.Icon("alert");
                icon.color = th.colors.bulb;
                status.text = warnings == 1 ? "1 warning" : warnings + " warnings";
                status.color = th.colors.ink;
            }
            else
            {
                icon.sprite = th.Icon("check");
                icon.color = th.colors.green;
                status.text = "Ready";
                status.color = th.colors.ink;
            }
        }

        private void OpenPicked(Entry e) => Guard(() =>
        {
            HideDialog();
            OpenFile(e.Path);
        });

        // ── New cases ──

        // Next free number for a story and difficulty, counting cases and drafts.
        private int NextNumber(string story, Difficulty level)
        {
            string folder = story == Repo.StoryDaily ? Repo.Daily : Repo.Cases;
            int last = 0;
            foreach (string f in Repo.CaseFiles(folder).Concat(Repo.CaseFiles(Repo.Drafts)))
            {
                CaseData c;
                if (_entries.TryGetValue(f, out Entry e) && e.Modified == File.GetLastWriteTime(f)) c = e.Data;
                else { try { c = Repo.Load(f); } catch (Exception) { continue; } }
                if (c.StoryId == story && c.Level == level) last = Math.Max(last, c.CaseNumber);
            }
            return last + 1;
        }

        private static string CaseIdFor(string story, Difficulty level, int number) =>
            $"{story}_{level.ToString().ToLowerInvariant()}_{number.ToString(story == Repo.StoryDaily ? "000" : "00")}";

        // An empty board: one room, the Victim and the suspects off the board, only the victim clue. Also the tool's
        // first screen when the repo has no case yet.
        private void StartNew(int size)
        {
            HideDialog();
            Difficulty level = size == 5 ? Difficulty.Easy : size == 6 ? Difficulty.Medium : Difficulty.Hard;
            string story = _story ?? "nextdoor";
            int number = NextNumber(story, level);
            RoomKind kind = Themes.Rooms[0];
            var cells = new List<CellData>();
            for (int r = 0; r < size; r++)
                for (int col = 0; col < size; col++)
                    cells.Add(new CellData { Row = r, Col = col, RoomId = 1, ObjectId = "" });
            var cast = new List<SuspectData> { new SuspectData { CharacterId = "victim", IsVictim = true } };
            cast.AddRange(Themes.Suspects().Take(size - 1).Select(id => new SuspectData { CharacterId = id }));
            var c = new CaseData
            {
                CaseId = CaseIdFor(story, level, number), StoryId = story, Difficulty = level.ToString(), CaseNumber = number,
                GridSize = size, Teaser = new LocText("", ""),
                Rooms = new[] { new RoomData { RoomId = 1, Floor = kind.Floor, Name = new LocText(kind.Name.en, kind.Name.vi) } },
                Cells = cells.ToArray(), Suspects = cast.ToArray(), Solution = new PlacementData[0], MurdererId = "",
                Clues = new[] { new ClueData { ClueId = "c1", Parts = new[] { new CluePart { Type = nameof(ClueType.VictimAlone), Subject = "", Target = "", Axis = "" } } } },
                Hints = new ClueData[0],
            };
            Edit(new EditSession(c, null, false));
            _brush = Brush.Room;
            _note = $"New {size}×{size} board: add rooms and paint them, then items, then people, then clues.";
            Refresh(false);
        }

        private void Generate()
        {
            if (!int.TryParse(_genSeed.text.Trim(), out int seed)) seed = Environment.TickCount & 0xFFFF;
            GenSpec spec = GenSpec.For(_genDifficulty);
            GenResult r = Generator.Make(spec, new System.Random(seed), 300);
            _genSeed.SetTextWithoutNotify((seed + 1).ToString()); // the next click makes another case
            if (r == null) { _listInfo.text = $"Seed {seed} gave no case; try again."; return; }
            HideDialog();
            CaseData c = r.Case;
            c.StoryId = _story ?? "nextdoor";
            c.CaseNumber = NextNumber(c.StoryId, _genDifficulty);
            c.CaseId = CaseIdFor(c.StoryId, _genDifficulty, c.CaseNumber);
            Edit(new EditSession(c, null, false));
            _note = $"Generated with seed {seed}: not saved yet.";
            RefreshStatus();
        }

        private void Duplicate()
        {
            CaseData copy = Repo.Parse(_session.Snapshot());
            copy.CaseNumber = NextNumber(copy.StoryId, copy.Level);
            copy.CaseId = CaseIdFor(copy.StoryId, copy.Level, copy.CaseNumber);
            Edit(new EditSession(copy, null, false));
            _note = "A copy, numbered after the last case: not saved yet.";
            RefreshStatus();
        }

        // ── Play in Unity ──

        // The case as it is now (saved or not, draft or not) goes to Library/LevelEditorPlay.json; Editor/PlayCase.cs
        // stops this tool and plays the case in the game scene on a copy of the save.
        private void PlayInUnity()
        {
            if (_report.Unplaced > 0 || _report.Solutions.Count == 0)
            {
                _note = "Play needs everyone on the board and at least one solution.";
                RefreshStatus();
                return;
            }
            string library = Path.Combine(Repo.Root, "Library");
            Directory.CreateDirectory(library);
            string path = Path.Combine(library, PlayFile);
            File.WriteAllText(path, CaseWriter.Write(Case));
            PlayCaseFile?.Invoke(path);
            _note = "Opening the case in the game…";
            RefreshStatus();
        }
    }
}
