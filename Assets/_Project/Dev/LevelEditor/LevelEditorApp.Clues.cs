using System;
using System.Collections.Generic;
using System.Linq;
using CaseDoku.Core;
using CaseDoku.LevelGen;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.LevelEditor
{
    // CLUES and HINTS (LE01 right column, LE03 menu): one row per clue with chips for who / what / which (one line per
    // part of a compound clue), the sentence in English and Vietnamese as the game writes it, Suggest (true facts, or a
    // whole clue set from the generator) and the hint list, which is edited the same way.
    public partial class LevelEditorApp
    {
        private const float ChipHeight = 36f, ChipGap = 8f, ChipPad = 44f, LineGap = 6f;
        private const int MaxParts = 3;

        [Header("Clues")]
        [SerializeField] private RectTransform _clueList;
        [SerializeField] private GameObject _clueTemplate; // Back, Portrait/Face, Chips, En, Vi, Delete
        [SerializeField] private Button _chipTemplate;     // Text, Arrow
        [SerializeField] private Button _tabClues;
        [SerializeField] private Button _tabHints;
        [SerializeField] private Button _suggest;
        [SerializeField] private Button _addClue;
        [SerializeField] private TextMeshProUGUI _addClueLabel;
        [SerializeField] private TextMeshProUGUI _hintSummary;
        [SerializeField] private Button _regenerate;

        private readonly List<GameObject> _clueRows = new List<GameObject>();
        private bool _hintsTab;
        private int _selected = -1;

        private ClueData[] List => (_hintsTab ? Case.Hints : Case.Clues) ?? new ClueData[0];

        private void SetList(ClueData[] list)
        {
            string prefix = _hintsTab ? "h" : "c";
            for (int i = 0; i < list.Length; i++) list[i].ClueId = prefix + (i + 1);
            if (_hintsTab) Case.Hints = list; else Case.Clues = list;
        }

        private void StartClues()
        {
            _clueTemplate.SetActive(false);
            _chipTemplate.gameObject.SetActive(false);
            _tabClues.onClick.AddListener(() => ShowTab(false));
            _tabHints.onClick.AddListener(() => ShowTab(true));
            _suggest.onClick.AddListener(ShowSuggest);
            _addClue.onClick.AddListener(AddClue);
            _regenerate.onClick.AddListener(RegenerateHints);
        }

        private void ShowTab(bool hints)
        {
            _hintsTab = hints;
            _selected = -1;
            RenderClues();
        }

        // ── Rows ──

        private void RenderClues()
        {
            foreach (GameObject row in _clueRows) Destroy(row);
            _clueRows.Clear();
            CaseData c = Case;
            var board = new Board(c);
            ClueData[] list = List;
            if (_selected >= list.Length) _selected = -1;
            float y = 0f;
            for (int i = 0; i < list.Length; i++) y += ClueRow(list[i], i, board, y);
            _clueList.sizeDelta = new Vector2(_clueList.sizeDelta.x, y + 8f);

            Theme t = Theme.Current;
            _tabClues.image.sprite = t.Card(!_hintsTab);
            _tabHints.image.sprite = t.Card(_hintsTab);
            _addClueLabel.text = _hintsTab ? "+ Hint" : "+ Clue";
            int hints = c.Hints?.Length ?? 0;
            _hintSummary.text = hints == 0 ? "No hints yet: Regenerate writes them once the case is solvable"
                : $"{hints} facts, {(HintsArePlanned() ? "auto-planned" : "edited by hand")} · never name the murderer";
        }

        // True when the hints are exactly what HintPlanner would write now.
        private bool HintsArePlanned()
        {
            if (!_report.Ready) return false;
            try
            {
                var planned = HintPlanner.Plan(Case);
                var board = new Board(Case);
                return planned.Count == Case.Hints.Length && planned.Select(h => ClueText.Build(h, board, Lang.En, false))
                    .SequenceEqual(Case.Hints.Select(h => ClueText.Build(h, board, Lang.En, false)));
            }
            catch (Exception) { return false; }
        }

        private float ClueRow(ClueData clue, int index, Board board, float y)
        {
            Theme t = Theme.Current;
            GameObject row = Instantiate(_clueTemplate, _clueList);
            row.SetActive(true);
            _clueRows.Add(row);
            var rect = (RectTransform)row.transform;
            rect.anchoredPosition = new Vector2(0f, -y);
            float width = _clueList.rect.width;

            Image back = Find<Image>(row, "Back");
            back.color = index == _selected ? new Color(t.colors.sel.r, t.colors.sel.g, t.colors.sel.b, 0.35f) : new Color(0f, 0f, 0f, 0f);
            Find<Button>(row, "Back").onClick.AddListener(() => { _selected = index; RenderClues(); });
            Find<Button>(row, "Delete").onClick.AddListener(() => DeleteClue(index));

            string who = clue.Parts.Length == 0 ? null : clue.Parts[0].Kind == ClueType.VictimAlone ? Case.VictimId : clue.Parts[0].Subject;
            Image face = Find<Image>(row, "Portrait/Face");
            face.sprite = string.IsNullOrEmpty(who) ? null : t.Character(who);
            face.enabled = face.sprite != null;

            // Chips, wrapping to a new line when the width runs out; each part starts a line.
            var chips = Find<RectTransform>(row, "Chips");
            float room = width - 130f;
            float x = 0f, line = 0f;
            void Put(string text, Action<RectTransform> click, bool menu = true)
            {
                float w = ChipWidth(text, menu);
                if (x > 0f && x + w > room) { x = 0f; line += ChipHeight + LineGap; }
                Chip(chips, text, x, line, w, click, menu);
                x += w + ChipGap;
            }
            for (int p = 0; p < clue.Parts.Length; p++)
            {
                if (p > 0) { x = 0f; line += ChipHeight + LineGap; }
                int part = p;
                CluePart cp = clue.Parts[p];
                ClueKind k = ClueVocab.Of(cp);
                if (k.Type == ClueType.VictimAlone) Put("The Victim", null, false);
                else if (k.HasSubject) Put((p > 0 ? "and " : "") + Catalog.CharacterName(cp.Subject, Lang.En), a => ShowSubjects(index, part, a));
                Put(k.Label, a => ShowKinds(index, part, a));
                string target = ClueVocab.TargetName(cp, Case);
                if (target != null) Put(target, a => ShowTargets(index, part, a));
                if (k.Type == ClueType.RoomCount) Put(cp.Count == 0 ? "nobody" : cp.Count + " people", a => ShowCounts(index, part, a));
            }
            line += ChipHeight;
            Find<Button>(row, "Reword").onClick.AddListener(() => Reword(index));
            bool canAdd = !_hintsTab && clue.Parts.Length < MaxParts && clue.Parts.All(p => ClueVocab.Of(p).HasSubject);
            Find<Button>(row, "AddPart").gameObject.SetActive(canAdd);
            Find<Button>(row, "AddPart").onClick.AddListener(() => AddPart(index));

            TextMeshProUGUI en = Find<TextMeshProUGUI>(row, "En"), vi = Find<TextMeshProUGUI>(row, "Vi");
            en.text = Sentence(ClueText.Build(clue, board, Lang.En, false));
            vi.text = Sentence(ClueText.Build(clue, board, Lang.Vi, false));
            float textWidth = width - 130f; // En and Vi sit between the portrait (80) and the delete button (50)
            float enH = en.GetPreferredValues(en.text, textWidth, 0f).y, viH = vi.GetPreferredValues(vi.text, textWidth, 0f).y;
            var enRect = (RectTransform)en.transform;
            var viRect = (RectTransform)vi.transform;
            enRect.anchoredPosition = new Vector2(enRect.anchoredPosition.x, -(16f + line));
            enRect.sizeDelta = new Vector2(enRect.sizeDelta.x, enH);
            viRect.anchoredPosition = new Vector2(viRect.anchoredPosition.x, -(16f + line + enH));
            viRect.sizeDelta = new Vector2(viRect.sizeDelta.x, viH);
            float h = Mathf.Max(canAdd ? 118f : 84f, 16f + line + enH + viH + 12f);
            rect.sizeDelta = new Vector2(0f, h);
            return h;
        }

        private static string Sentence(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1) + (s.EndsWith(".") ? "" : ".");

        private float ChipWidth(string text, bool menu)
        {
            var label = Find<TextMeshProUGUI>(_chipTemplate.gameObject, "Text");
            return Mathf.Ceil(label.GetPreferredValues(text).x) + (menu ? ChipPad : 26f);
        }

        private void Chip(RectTransform parent, string text, float x, float y, float w, Action<RectTransform> click, bool menu)
        {
            Button chip = Instantiate(_chipTemplate, parent);
            chip.gameObject.SetActive(true);
            Find<TextMeshProUGUI>(chip.gameObject, "Text").text = text;
            Find<Image>(chip.gameObject, "Arrow").gameObject.SetActive(menu);
            var rect = (RectTransform)chip.transform;
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(w, ChipHeight);
            chip.interactable = click != null;
            if (click != null) chip.onClick.AddListener(() => click(rect));
            else chip.image.color = new Color(1f, 1f, 1f, 0.6f);
        }

        // ── Chip menus ──

        private CluePart PartAt(int clue, int part) => List[clue].Parts[part];

        private void EditPart(int clue, int part, Func<CluePart, CluePart> edit)
        {
            Change(() =>
            {
                ClueData[] list = List;
                list[clue].Parts[part] = edit(list[clue].Parts[part]);
                SetList(list);
            });
        }

        private void ShowSubjects(int clue, int part, RectTransform anchor)
        {
            CluePart p = PartAt(clue, part);
            var entries = Case.Suspects.Select(s => MenuEntry.Item(Catalog.CharacterName(s.CharacterId, Lang.En)
                + (s.CharacterId == Case.MurdererId ? "  (murderer)" : ""), s.CharacterId, s.CharacterId == p.Subject)).ToList();
            _menu.Show(anchor, entries, e => EditPart(clue, part, old => TrueOf(ClueVocab.Make(ClueVocab.Of(old), (string)e.Tag, Case, old))), null, 240f);
        }

        private void ShowKinds(int clue, int part, RectTransform anchor)
        {
            CluePart p = PartAt(clue, part);
            ClueKind current = ClueVocab.Of(p);
            var entries = new List<MenuEntry>();
            string group = null;
            foreach (ClueKind k in ClueVocab.Kinds)
            {
                if (_hintsTab && !k.HintOk) continue;
                if (!k.HasSubject && part > 0) continue; // the victim clue and head counts stand alone
                if (k.Group != group) { group = k.Group; entries.Add(MenuEntry.Group(group)); }
                entries.Add(MenuEntry.Item(k.Label, k, k == current));
            }
            if (List[clue].Parts.Length > 1)
            {
                entries.Add(MenuEntry.Group("This part"));
                entries.Add(MenuEntry.Item("Remove this part", "remove"));
            }
            _menu.Show(anchor, entries, e =>
            {
                if (e.Tag as string == "remove") { RemovePart(clue, part); return; }
                string subject = !string.IsNullOrEmpty(p.Subject) ? p.Subject : FirstWithoutClue();
                EditPart(clue, part, old => TrueOf(ClueVocab.Make((ClueKind)e.Tag, subject, Case, old)));
            }, "The sentence updates as you pick", 320f);
        }

        private void ShowTargets(int clue, int part, RectTransform anchor)
        {
            CluePart p = PartAt(clue, part);
            ClueKind k = ClueVocab.Of(p);
            var entries = ClueVocab.Targets(k.Target, Case, p.Subject).Select(v =>
            {
                var probe = new CluePart { Type = p.Type, Subject = p.Subject, Target = v, Axis = p.Axis };
                return MenuEntry.Item(ClueVocab.TargetName(probe, Case), v, v == p.Target);
            }).ToList();
            if (entries.Count == 0) entries.Add(MenuEntry.Group(k.Target == TargetKind.Seat ? "No seats on this board"
                : k.Target == TargetKind.Rug ? "No rugs on this board" : "Nothing to pick"));
            _menu.Show(anchor, entries, e => EditPart(clue, part, old =>
            {
                old.Target = (string)e.Tag;
                return old;
            }), null, 240f);
        }

        private void ShowCounts(int clue, int part, RectTransform anchor)
        {
            CluePart p = PartAt(clue, part);
            var entries = Enumerable.Range(0, Case.GridSize + 1)
                .Select(n => MenuEntry.Item(n == 0 ? "nobody" : n + (n == 1 ? " person" : " people"), n, n == p.Count)).ToList();
            _menu.Show(anchor, entries, e => EditPart(clue, part, old => { old.Count = (int)e.Tag; return old; }),
                "The Victim counts as a person", 240f);
        }

        // Cycles the wording (R07) of every part: same meaning, another sentence.
        private void Reword(int clue)
        {
            Change(() =>
            {
                ClueData[] list = List;
                foreach (CluePart p in list[clue].Parts) p.Say = (p.Say + 1) % ClueText.MaxWordings;
                SetList(list);
            });
        }

        private void AddPart(int clue)
        {
            Change(() =>
            {
                ClueData[] list = List;
                ClueData c = list[clue];
                string subject = c.Parts.Length > 0 ? c.Parts[0].Subject : FirstWithoutClue();
                CluePart fact = TrueFacts(subject).FirstOrDefault(f => c.Parts.All(p => p.Type != f.Type || p.Target != f.Target))
                                ?? ClueVocab.Make(ClueVocab.Kinds[0], subject, Case);
                fact.Say = c.Parts.Length > 0 ? c.Parts[0].Say : 0;
                c.Parts = c.Parts.Append(fact).ToArray();
                SetList(list);
            });
        }

        private void RemovePart(int clue, int part)
        {
            Change(() =>
            {
                ClueData[] list = List;
                list[clue].Parts = list[clue].Parts.Where((_, i) => i != part).ToArray();
                SetList(list);
            });
        }

        private void DeleteClue(int clue)
        {
            _selected = -1;
            Change(() => SetList(List.Where((_, i) => i != clue).ToArray()));
        }

        // ── Adding and suggesting ──

        // The first suspect no clue is about yet (for hints: no hint, and never the murderer).
        private string FirstWithoutClue()
        {
            var said = new HashSet<string>(List.SelectMany(c => c.Parts).Select(p => p.Subject));
            IEnumerable<SuspectData> pool = Case.Suspects.Where(s => !s.IsVictim && !(_hintsTab && s.CharacterId == Case.MurdererId));
            return (pool.FirstOrDefault(s => !said.Contains(s.CharacterId)) ?? pool.FirstOrDefault())?.CharacterId;
        }

        // A new part keeps its target when that is true on the drawn board; otherwise it takes a target that is,
        // if the kind has one for this person, so a clue made from the menus reads true from the start.
        private CluePart TrueOf(CluePart part)
        {
            if (Case.Solution == null || string.IsNullOrEmpty(part.Subject)) return part;
            var board = new Board(Case);
            if (ClueRules.Holds(part, board, new Placement(board, Case.Solution), Case.VictimId) == true) return part;
            ClueKind k = ClueVocab.Of(part);
            CluePart truth = TrueFacts(part.Subject).FirstOrDefault(f => k.Matches(f));
            if (truth != null) part.Target = truth.Target;
            return part;
        }

        private List<CluePart> TrueFacts(string subject)
        {
            if (subject == null || Case.Solution == null) return new List<CluePart>();
            var board = new Board(Case);
            List<CluePart> facts = Generator.Facts(board, new Placement(board, Case.Solution), subject);
            return _hintsTab ? facts.Where(f => HintPlanner.Kinds.Contains(f.Kind)).ToList() : facts;
        }

        private void AddClue()
        {
            string who = FirstWithoutClue();
            if (who == null) { _note = "Add a suspect first."; RefreshStatus(); return; }
            CluePart fact = TrueFacts(who).FirstOrDefault() ?? ClueVocab.Make(ClueVocab.Kinds[0], who, Case);
            _selected = List.Length;
            Change(() => SetList(List.Append(new ClueData { Parts = new[] { fact } }).ToArray()));
        }

        // True facts about the selected clue's person (or the first one without a clue), and in the clue list the
        // generator's own clue set for this board.
        private void ShowSuggest()
        {
            ClueData sel = _selected >= 0 && _selected < List.Length ? List[_selected] : null;
            string who = sel?.Parts.FirstOrDefault(p => !string.IsNullOrEmpty(p.Subject))?.Subject ?? FirstWithoutClue();
            var entries = new List<MenuEntry>();
            if (!_hintsTab)
            {
                entries.Add(MenuEntry.Group("Generator"));
                entries.Add(MenuEntry.Item("Write every clue for this board", "all"));
            }
            var board = new Board(Case);
            if (who != null)
            {
                entries.Add(MenuEntry.Group("True about " + Catalog.CharacterName(who, Lang.En)));
                foreach (CluePart f in TrueFacts(who))
                    entries.Add(MenuEntry.Item(Sentence(ClueText.Build(new ClueData { Parts = new[] { f } }, board, Lang.En, false)), f));
            }
            int selected = _selected;
            _menu.Show((RectTransform)_suggest.transform, entries, e =>
            {
                if (e.Tag as string == "all") { WriteAllClues(); return; }
                var fact = (CluePart)e.Tag;
                if (sel != null)
                    Change(() => { ClueData[] list = List; fact.Say = sel.Parts[0].Say; list[selected].Parts = new[] { fact }; SetList(list); });
                else
                {
                    _selected = List.Length;
                    Change(() => SetList(List.Append(new ClueData { Parts = new[] { fact } }).ToArray()));
                }
            }, sel != null ? "Replaces the selected clue" : "Adds a clue", 460f);
        }

        private void WriteAllClues()
        {
            if (_report.Unplaced > 0 || _report.Lines.Any(l => (l.Label == "Rows & columns" || l.Label == "Murderer") && l.Level == CheckLevel.Error))
            {
                _note = "Place everyone first: one per row and column, exactly one suspect with the Victim.";
                RefreshStatus();
                return;
            }
            GenResult r = Generator.WriteClues(Case, new System.Random(Environment.TickCount));
            if (r == null)
            {
                _note = $"The generator found no clue set for this board within {Case.Difficulty}'s window. Move someone and try again.";
                RefreshStatus();
                return;
            }
            Change(() => { Case.Clues = r.Case.Clues; Case.Hints = r.Case.Hints; });
            _note = $"Clues written by the generator: {r.Case.Clues.Length} clues, {r.Case.Hints.Length} hints.";
            RefreshStatus();
        }

        private void RegenerateHints()
        {
            if (!_report.Lines.Any(l => l.Label == "Solutions" && l.Level == CheckLevel.Ok))
            {
                _note = "Hints need a case with exactly one solution.";
                RefreshStatus();
                return;
            }
            Change(() => Case.Hints = HintPlanner.Plan(Case).ToArray());
        }
    }
}
