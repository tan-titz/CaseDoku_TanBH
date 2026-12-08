using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    public class GameScreenParam
    {
        public CaseData Case;
        public SavedBoard Saved; // reopens an unfinished case as it was left (ResumeService)
        public Guide Guide;      // the guided first case (F01): a hand leads, nothing else can be pressed
    }

    // S04: top bar, revealed hints, board, tools, character chips, clue notebook, Submit.
    // Opening it with a GameScreenParam starts a fresh board; opening it again without one (after Failed) keeps the board
    // and the hints shown so far. A fresh case opens with an intro (step 9b): a HARD CASE stamp for Hard cases, then the
    // board grows in a wave and the chips and clue lines pop in; the case clock starts when it ends, and any tap skips it.
    // Chips can be tapped (select, then tap a cell) or dragged straight onto a cell, and people already on the board can
    // be dragged to another cell or onto someone else to swap (G33).
    // A guided case (F01) shows its steps over the screen once the intro ends; every tap that is not the step's
    // action is ignored, so it cannot be failed or left, and it is not kept when the app goes away.
    // One class in four files: this one (fields, case start, taps, hints, layout, Submit, render), .Drag (drags),
    // .Menu (gear menu, leave, replay) and .Guide (guided case). What a Submit records is SubmitService's (Core).
    public partial class GameScreenWindow : UIBaseWindow, ITokenDrag
    {
        // Layout (S04-T, 2026-11-05). The screen is 1080 wide and at least 1920 tall; a taller phone (up to 2.2:1, 2376)
        // gets the roomier spacing of the Figma frame, and whatever height is left goes to the clue notebook.
        private const float ShortHeight = 1920f, TallHeight = 2376f;
        private const float BarHeight = 112f;
        private const float BarGap = 28f;           // top bar to the board (or to the hint chips)
        private const float HintBoardGap = 14f;
        private const float BoardLowerGap = 30f;    // board to the tool row
        private const float LowerFixed = 302f;      // tools and chips, above the notebook
        private const float NotebookMin = 300f;     // the board shrinks before the notebook gets smaller than this
        private const float SubmitHeight = 110f;    // with its hard shadow
        private const float SubmitGap = 24f;        // notebook to Submit
        private const float ClueTopPad = 6f;        // gap above a clue scrolled into view
        private const float ClueBottomReserve = 56f; // kept clear at the bottom for the "more below" arrow
        private const float GhostLift = 120f;       // the dragged token floats above the finger, so the finger never hides it

        [Header("Top bar: Undo, clock, hearts, hints, Settings")]
        [SerializeField] private RectTransform _topBar;
        [SerializeField] private Button _undo;
        [SerializeField] private TextMeshProUGUI _timer;
        [SerializeField] private TextMeshProUGUI _hearts;
        [SerializeField] private GameObject _heartsInfinity;
        [SerializeField] private Button _hint;
        [SerializeField] private CanvasGroup _hintGroup;
        [SerializeField] private TextMeshProUGUI _hintCount;  // hints in the wallet
        [SerializeField] private GameObject _hintAd;          // in its place at 0: an ad gets one
        [SerializeField] private Button _settings;

        [Header("Hints")]
        [SerializeField] private HintStripView _hintStrip;

        [Header("Board")]
        [SerializeField] private BoardView _board;
        [SerializeField] private RectTransform _lower;  // tools, chips and notebook; moves up for the smaller 7x7 board

        [Header("Tools: Place, Pencil, Mark, Eraser")]
        [SerializeField] private Button[] _tools;

        [Header("Chips and clues")]
        [SerializeField] private RectTransform _chipRoot;
        [SerializeField] private ChipView _chipPrefab;
        [SerializeField] private ScrollRect _clueScroll;
        [SerializeField] private ClueRowView _cluePrefab;

        [Header("Submit")]
        [SerializeField] private Button _submit;
        [SerializeField] private Image _submitBackground;
        [SerializeField] private TextMeshProUGUI _submitLabel;

        [Header("Drag a chip")]
        [SerializeField] private RectTransform _ghost;
        [SerializeField] private CanvasGroup _ghostGroup;
        [SerializeField] private Image _ghostFace;

        [Header("Effects")]
        [SerializeField] private BurstView _burst;
        [SerializeField] private CanvasGroup _hardIntro;   // dim + HARD CASE stamp before a Hard case
        [SerializeField] private RectTransform _hardSeal;
        [SerializeField] private Button _hardSkip;
        [SerializeField] private ToastView _toast;          // short notes over the board ("Eraser is on")

        [Header("Guided case")]
        [SerializeField] private GuideView _guideView;

        private readonly List<ChipView> _chips = new List<ChipView>();
        private readonly List<ClueRowView> _clues = new List<ClueRowView>();
        private PuzzleState _state;
        private Tool _tool;
        private string _selected;
        private float _seconds;
        private int _shownSecond = -1;
        private float _boardSize;
        private float _introEnds;   // unscaled time the intro is over
        private Sequence _hardFade;
        private bool _ready;        // every suspect placed: SUBMIT breathes
        private bool _finishing;    // submitted: the board plays its reaction, then the result opens
        private bool _live;         // a case is being played (not solved, not left): its board is kept on pause
        private Transform _undoIcon;

        private const float HardSealAngle = -6f;
        private const float TipHold = 3.5f; // the one-time move tip is a full sentence

        protected override void OnInit()
        {
            Services.Hearts.Changed += ShowHearts;
            Services.Wallet.Changed += ShowHintButton;
            Services.Settings.Changed += OnSettingsChanged;
            RewardFly.Changed += ShowHearts;
            RewardFly.Changed += ShowHintButton;
            RewardFly.Register(RewardKind.Hint, (RectTransform)_hint.transform);
            RewardFly.Register(RewardKind.Heart, (RectTransform)_hearts.transform.parent);
            _settings.OnClicked(OpenMenu);
            // Undo takes every tap (no double-tap guard: a player may spam it to step back several moves).
            _undo.onClick.AddListener(OnUndo);
            _undoIcon = _undo.transform.Find("Icon");
            _submit.OnClicked(Submit);
            _board.CellTapped += OnCellTapped;
            _board.Drag = this; // people on the board can be picked up (before the first Build)
            for (int i = 0; i < _tools.Length; i++)
            {
                var tool = (Tool)i;
                _tools[i].OnClicked(() =>
                {
                    if (Guided) return;
                    _tool = tool;
                    if (tool != Tool.Eraser) _toast.Hide(); // the note about the Eraser no longer applies
                    Render();
                }, Sfx.Tool);
            }
            _hint.OnClicked(OnHint);
            _hardSkip.OnClicked(SkipIntro);
            _guideView.Continued += OnGuideContinue;
            _guideView.Hide();
            _toast.Hide();
            _board.Animated = true;
            _hardIntro.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Services == null) return;
            Services.Hearts.Changed -= ShowHearts;
            Services.Wallet.Changed -= ShowHintButton;
            Services.Settings.Changed -= OnSettingsChanged;
            RewardFly.Changed -= ShowHearts;
            RewardFly.Changed -= ShowHintButton;
            RewardFly.Unregister(RewardKind.Hint, (RectTransform)_hint.transform);
            RewardFly.Unregister(RewardKind.Heart, (RectTransform)_hearts.transform.parent);
        }

        protected override void OnShow(object param)
        {
            if (!(param is GameScreenParam p)) return;
            StartCase(p.Case, p.Saved, p.Guide);
            bool resumed = p.Saved != null;
            int attempt = resumed ? Services.Cases.Tries(p.Case.CaseId) : Services.Cases.StartTry(p.Case.CaseId);
            GameEvents.CaseStarted(p.Case, attempt, resumed, guided: p.Guide != null);
        }

        protected override void OnHide()
        {
            HideBanner();
            _live = false;
            CancelDrag();
            _guideView.Hide();
            _toast.Hide();
        }

        // The window's height follows the phone (and its safe area); lay the screen out again when it changes.
        private void OnRectTransformDimensionsChange()
        {
            if (_state != null && isActiveAndEnabled) Layout(false);
        }

        // The auto-mark switch in the gear menu applies to the board straight away.
        private void OnSettingsChanged()
        {
            if (_state == null || Guided || _state.AutoMark == Services.Settings.AutoMark) return;
            _state.AutoMark = Services.Settings.AutoMark;
            Render();
        }

        // The phone may close the app any time it is in the background, so the board is kept then (and on quit);
        // the next start reopens it. Solving or leaving the case drops it.
        private void OnApplicationPause(bool paused)
        {
            if (paused) KeepBoard();
        }

        private void OnApplicationQuit() => KeepBoard();

        private void KeepBoard()
        {
            if (!_live || _state == null) return;
            if (_guide != null)
            {
                Services.Resume.Clear(); // the guided case starts over on the next start
                return;
            }
            SavedBoard board = _state.ToSaved(_seconds);
            if (board.IsBlank) Services.Resume.Clear();
            else Services.Resume.Save(board);
        }

        private void StartCase(CaseData data, SavedBoard saved, Guide guide = null)
        {
            if (_state != null) _state.Changed -= Render;
            _guide = guide;
            _guideShown = false;
            _guideView.Hide();
            _toast.Hide();
            // The guide explains the X's that auto-mark draws, so they are on whatever the setting says.
            _state = new PuzzleState(data) { AutoMark = guide != null || Services.Settings.AutoMark };
            if (saved != null) _state.Restore(saved);
            else Services.Resume.Clear();
            _state.Changed += Render;
            _live = true;
            _tool = Tool.Place;
            _selected = data.Suspects[1].CharacterId; // chip 1 is the victim, already on the board
            foreach (SuspectData s in data.Suspects)   // a reopened board: the first one still to place
                if (!_state.IsPlaced(s.CharacterId)) { _selected = s.CharacterId; break; }
            if (guide != null) _selected = null;       // the guide says whom to pick
            _seconds = saved != null ? saved.Seconds : 0f;
            _shownSecond = -1;
            _ready = false;
            _finishing = false;
            _submit.transform.DOKill();
            _submit.transform.localScale = Vector3.one;
            ShowHearts();

            _boardSize = data.GridSize >= 7 ? 840f : 960f;
            _board.Build(_state.Board, _boardSize);
            _hintStrip.Clear();
            for (int i = 0; i < _state.HintsShown; i++) _hintStrip.Add(_state.Hint(i), _state.Board, false);
            CancelDrag();
            Layout(false);
            ShowHintButton();

            BuildChips(data);
            BuildClues();
            Render();
            PlayIntro(data);
        }

        private void PlayIntro(CaseData data)
        {
            float start = data.Level == Difficulty.Hard ? PlayHardSeal() : 0f;
            DOVirtual.DelayedCall(start, () => SoundPlayer.Play(Sfx.Board), true).SetLink(gameObject);
            float end = _board.PlayIntro(start);
            end = Mathf.Max(end, UiFx.Stagger(_chips, start + 0.3f, 0.05f, 0.28f));
            end = Mathf.Max(end, UiFx.Stagger(_clues, start + 0.4f, 0.06f, 0.25f, 0.85f));
            _introEnds = Time.unscaledTime + end;
        }

        // Hard case: the screen dims and a HARD CASE stamp slams down onto a paper slip.
        // Returns when the board intro may start.
        private float PlayHardSeal()
        {
            _hardIntro.gameObject.SetActive(true);
            _hardIntro.DOKill();
            _hardIntro.alpha = 0f;
            _hardFade?.Kill();
            _hardFade = DOTween.Sequence()
                .Append(_hardIntro.DOFade(1f, 0.2f))
                .AppendInterval(0.95f)
                .Append(_hardIntro.DOFade(0f, 0.25f))
                .OnComplete(() => _hardIntro.gameObject.SetActive(false))
                .LinkTo(_hardIntro);
            UiFx.Stamp(_hardSeal, HardSealAngle, 0.12f, () =>
            {
                SoundPlayer.Play(Sfx.HardCase);
                _burst.Play(_hardSeal.position, 16, 320f);
            });
            return 1.2f;
        }

        private bool InIntro => Time.unscaledTime < _introEnds;

        // Any tap during the intro jumps everything to its end.
        private void SkipIntro()
        {
            if (!InIntro) return;
            _introEnds = 0f;
            _hardFade?.Complete();
            _hardSeal.DOComplete();
            _board.FinishIntro();
            foreach (ChipView chip in _chips) chip.transform.DOComplete();
            foreach (ClueRowView row in _clues) row.transform.DOComplete();
        }

        private void BuildChips(CaseData data)
        {
            foreach (ChipView chip in _chips) Destroy(chip.gameObject);
            _chips.Clear();
            foreach (SuspectData s in data.Suspects)
            {
                ChipView chip = Instantiate(_chipPrefab, _chipRoot, false);
                chip.Setup(s.CharacterId, s.IsVictim, SelectChip, this);
                _chips.Add(chip);
            }
        }

        private void BuildClues()
        {
            foreach (ClueRowView row in _clues) Destroy(row.gameObject);
            _clues.Clear();
            // The victim's clue first, then by the chip order of the first person named (R06).
            var order = new Dictionary<string, int>();
            for (int i = 0; i < _state.Case.Suspects.Length; i++) order[_state.Case.Suspects[i].CharacterId] = i;
            var sorted = new List<ClueData>(_state.Case.Clues);
            sorted.Sort((a, b) => FirstIndex(a, order).CompareTo(FirstIndex(b, order)));
            foreach (ClueData clue in sorted)
            {
                ClueRowView row = Instantiate(_cluePrefab, _clueScroll.content, false);
                row.Setup(clue, _state.Board);
                _clues.Add(row);
            }
            _clueScroll.verticalNormalizedPosition = 1f;
        }

        private int FirstIndex(ClueData clue, Dictionary<string, int> order)
        {
            foreach (string id in clue.Characters(_state.Case.VictimId))
                return order.TryGetValue(id, out int i) ? i : int.MaxValue;
            return int.MaxValue;
        }

        private void SelectChip(string id)
        {
            if (_finishing) return;
            SkipIntro();
            bool guided = Guided;
            if (guided && !GuideTakes(_guide.ExpectsChip(id))) return;
            _selected = id;
            SoundPlayer.Play(Sfx.Chip);
            Render();
            ScrollToClue(_selected);
            if (guided) NextGuideStep();
            // Already on the board: the person there bobs, so the player sees where they stand.
            if (_state.Placement.TryGet(id, out Pos at)) _board.Nudge(at);
        }

        // One step back per tap. Only the icon gives a little twist: the button itself is ButtonPress's to scale, and
        // its DOKill on every press would cut a twist on the button halfway and leave it tilted.
        private void OnUndo()
        {
            if (_finishing || _state == null || !_state.CanUndo || Guided) return;
            SoundPlayer.Play(Sfx.Click);
            if (_undoIcon != null)
            {
                _undoIcon.DOKill();
                _undoIcon.localRotation = Quaternion.identity;
                _undoIcon.DOPunchRotation(new Vector3(0f, 0f, 25f), 0.35f, 6, 0.6f).LinkTo(_undoIcon);
            }
            _state.Undo();
        }

        private void OnCellTapped(Pos p)
        {
            if (_finishing || _dragId != null) return;
            SkipIntro();
            bool guided = Guided;
            if (guided && !GuideTakes(_guide.ExpectsCell(p, _selected))) return;
            ApplyAt(_tool, p, _selected);
            if (guided) NextGuideStep();
        }

        private void ApplyAt(Tool tool, Pos p, string characterId)
        {
            // Moving someone already on the board the long way (their chip, then a cell): once, a tip says they can be
            // dragged instead.
            bool moving = tool == Tool.Place && characterId != null &&
                          _state.Placement.TryGet(characterId, out Pos was) && !was.Equals(p);
            // A placed person's auto-mark X's ripple out along the row and column from where they land.
            _board.RippleFrom = tool == Tool.Place ? p : (Pos?)null;
            ActionResult result = _state.Apply(tool, p, characterId);
            _board.RippleFrom = null;
            ShowResult(result, p, tool, characterId);
            if (moving && result == ActionResult.Done && !Guided && Services.TakeMoveTip())
                _toast.Show(Strings.Get("game.move_tip"), TipHold);
        }

        // How the board answers a tap or a drop: a shake for a refused cell, a press and a sound for a change.
        private void ShowResult(ActionResult result, Pos p, Tool tool, string characterId = null)
        {
            switch (result)
            {
                case ActionResult.Occupied:
                case ActionResult.Blocked:
                    _board.Shake(p);
                    SoundPlayer.Play(Sfx.Wrong);
                    break;
                case ActionResult.Done:
                case ActionResult.Swapped:
                    _board.Press(p);
                    SoundPlayer.Play(tool == Tool.Place ? Sfx.Place : Sfx.Mark);
                    break;
                case ActionResult.Removed:
                    _board.Press(p);
                    SoundPlayer.Play(Sfx.Unmark);
                    break;
                case ActionResult.EmptyCell:
                    // A blank cell tapped with the Eraser while a suspect is picked: the player most likely meant to
                    // place them, so say which tool is on.
                    if (characterId != null && characterId != _state.VictimId) _toast.Show(Strings.Get("game.eraser_on"));
                    break;
            }
        }

        // A hint costs one from the wallet and shows the case's next fact (tab Hint H01); with none left,
        // the "No hints left" sheet offers an ad for one (H11).
        private void OnHint()
        {
            if (_finishing || !_state.HasMoreHints || Guided) return;
            if (Services.Wallet.TrySpendHint()) { RevealHint(); return; }
            UIManager.Instance.Show(UiName.Hints, new HintsParam
            {
                OnGotHint = () => { if (_state.HasMoreHints && Services.Wallet.TrySpendHint()) RevealHint(); }
            });
        }

        private void RevealHint()
        {
            _hintStrip.Add(_state.RevealHint(), _state.Board, true);
            GameEvents.HintRevealed(_state.Case, Services.Cases.Tries(_state.Case.CaseId), _state.HintsShown);
            SoundPlayer.Play(Sfx.Hint);
            Layout(true);
            ShowHintButton();
        }

        // Lays the screen out for this phone's height (S04-T). From top to bottom: the top bar, the hint chips (if any),
        // the board, tools and chips, the notebook, Submit. The bar and Submit move in from the edges on taller phones.
        // The board shrinks under the hint chips and keeps its bottom edge, so the tools below never move (H02); on a
        // short phone it also shrinks so the notebook keeps at least NotebookMin.
        private void Layout(bool animate)
        {
            float height = ((RectTransform)transform).rect.height;
            float t = Mathf.Clamp01((height - ShortHeight) / (TallHeight - ShortHeight));
            float barTop = Mathf.Lerp(96f, 128f, t);
            float submitBottom = Mathf.Lerp(20f, 44f, t) + BannerSpace();
            _topBar.anchoredPosition = new Vector2(0f, -barTop);
            var submit = (RectTransform)_submit.transform;
            submit.anchoredPosition = new Vector2(submit.anchoredPosition.x, submitBottom + SubmitHeight / 2f);

            float boardTop = barTop + BarHeight + BarGap;
            var strip = (RectTransform)_hintStrip.transform;
            strip.anchoredPosition = new Vector2(strip.anchoredPosition.x, -boardTop);
            float notebookBottom = submitBottom + SubmitHeight + SubmitGap;
            float maxBottom = height - notebookBottom - NotebookMin - LowerFixed - BoardLowerGap;
            float boardBottom = Mathf.Min(boardTop + _boardSize, maxBottom);
            float hints = _hintStrip.VisibleHeight;
            float top = hints > 0f ? boardTop + hints + HintBoardGap : boardTop;
            float scale = Mathf.Min(1f, (boardBottom - top) / _boardSize);
            boardBottom = top + _boardSize * scale;

            _lower.offsetMin = new Vector2(_lower.offsetMin.x, notebookBottom);
            _lower.offsetMax = new Vector2(_lower.offsetMax.x, -(boardBottom + BoardLowerGap));

            var rect = (RectTransform)_board.transform;
            rect.DOKill();
            if (!animate)
            {
                rect.anchoredPosition = new Vector2(0f, -top);
                rect.localScale = Vector3.one * scale;
                return;
            }
            rect.DOAnchorPosY(-top, 0.25f).SetEase(Ease.OutQuad).LinkTo(rect);
            rect.DOScale(scale, 0.25f).SetEase(Ease.OutQuad).LinkTo(rect);
        }

        private void ShowHintButton()
        {
            int count = Services.Wallet.Hints - RewardFly.Pending(RewardKind.Hint);
            _hintCount.gameObject.SetActive(count > 0);
            _hintCount.text = count > 999 ? "999+" : count.ToString();
            _hintAd.SetActive(count == 0);
            bool more = _state != null && _state.HasMoreHints;
            _hint.interactable = more;
            _hintGroup.alpha = more ? 1f : 0.45f; // every fact of this case is already shown (H07)
        }

        private void Submit()
        {
            if (_finishing || !_state.AllPlaced) return;
            if (Guided && !GuideTakes(_guide.ExpectsSubmit)) return;
            // Hearts, XP, streak, story, collection: SubmitService records it all.
            SubmitResult submit = Services.Submits.Submit(_state, _seconds);
            bool solved = submit.Solved;
            if (solved)
            {
                _live = false;
                if (Guided)
                {
                    NextGuideStep();          // the last step: the guide is done and goes away
                    Services.MarkGuideDone(); // F01: from now on the app starts at Home
                }
            }
            var result = new CaseResultParam { State = _state, Submit = submit };
            SoundPlayer.Play(solved ? Sfx.Win : Sfx.Fail);
            // The board answers first: everyone hops in a wave (solved) or the board jolts (failed); then the result.
            _finishing = true;
            float wait;
            if (solved) wait = _board.Celebrate();
            else
            {
                _board.Jolt();
                wait = 0.45f;
            }
            DOVirtual.DelayedCall(wait, () =>
            {
                _finishing = false;
                UIManager.Instance.Show(solved ? UiName.Solved : UiName.Failed, result);
            }, true).SetLink(gameObject);
        }

#if UNITY_EDITOR
        // Debug menu: fills the board with the answer (win), or the answer with two suspects swapped (lose: the solution
        // is unique, so some clue breaks), then submits like the player would, hearts and rewards included.
        public void DebugFinish(bool win)
        {
            if (_state == null) return;
            SkipIntro();
            var at = new Dictionary<string, Pos>();
            foreach (PlacementData p in _state.Case.Solution) at[p.CharacterId] = new Pos(p.Row, p.Col);
            if (!win)
            {
                var swap = new List<string>();
                foreach (SuspectData s in _state.Case.Suspects)
                    if (s.CharacterId != _state.VictimId && swap.Count < 2) swap.Add(s.CharacterId);
                (at[swap[0]], at[swap[1]]) = (at[swap[1]], at[swap[0]]);
            }
            foreach (SuspectData s in _state.Case.Suspects) _state.TakeBack(s.CharacterId);
            foreach (KeyValuePair<string, Pos> p in at) _state.Place(p.Key, p.Value);
            Submit();
        }
#endif

        private void Update()
        {
            UpdateBanner();
            if (_state == null || UIManager.Instance == null || UIManager.Instance.HasOpenPopup || InIntro) return;
            if (Guided && !_guideShown) ShowGuideStep();
            // A frame after the app comes back from the background carries the whole time away; count at most a
            // fraction of a second per frame so a locked phone does not run the case clock (or cost time XP).
            _seconds += Mathf.Min(Time.unscaledDeltaTime, 0.25f);

            // Both labels change at most once a second, so only touch them then.
            int whole = Mathf.FloorToInt(_seconds);
            if (whole == _shownSecond) return;
            _shownSecond = whole;
            _timer.text = TimeText.Elapsed(whole);
            ShowHearts(); // reading the count lets a heart refill during play; a lost heart shows through Hearts.Changed
        }

        private void ShowHearts()
        {
            HeartService hearts = Services.Hearts;
            int count = hearts.Current - RewardFly.Pending(RewardKind.Heart);
            HeaderView.ShowHearts(hearts, count, _hearts, _heartsInfinity);
        }

        private void Render()
        {
            Theme theme = Theme.Current;
            _board.Render(p => new CellLook
            {
                Person = _state.PersonAt(p),
                Mark = _state.HasMark(p),
                AutoMark = _state.HasAutoMark(p),
                Notes = _state.OpenNotesAt(p)
            });

            for (int i = 0; i < _tools.Length; i++) _tools[i].ShowSelected(i == (int)_tool);

            foreach (ChipView chip in _chips)
                chip.Render(chip.CharacterId == _selected, _state.IsPlaced(chip.CharacterId));

            foreach (ClueRowView row in _clues)
                row.Render(row.Mentions(_selected), _state.IsClueDone(row.Clue), animate: true);

            _undo.interactable = _state.CanUndo;
            bool ready = _state.AllPlaced;
            _submit.interactable = ready;
            _submitBackground.sprite = theme.Ui(ready ? "btn_primary" : "btn_disabled");
            _submitLabel.color = ready ? theme.colors.surface : Theme.Hex(0xA79B78);

            // SUBMIT pops when the last suspect lands, then breathes until the player presses it or takes someone back.
            if (ready == _ready) return;
            _ready = ready;
            Transform submit = _submit.transform;
            if (ready)
            {
                UiFx.PopIn(submit, 0f, 0.35f, 0.85f);
                DOVirtual.DelayedCall(0.4f, () => { if (_ready) UiFx.Breathe(submit); }, true).SetLink(gameObject);
            }
            else
            {
                submit.DOKill();
                submit.localScale = Vector3.one;
            }
        }

        // R05: bring the first clue about a person fully into view. Rows already fully visible (and clear of
        // the "more below" arrow) do not move the notebook; otherwise it glides just enough to show the whole row.
        private void ScrollToClue(string characterId)
        {
            ClueRowView first = _clues.Find(r => r.Mentions(characterId));
            if (first == null) return;

            RectTransform content = _clueScroll.content;
            RectTransform viewport = _clueScroll.viewport;
            Canvas.ForceUpdateCanvases();
            var corners = new Vector3[4];
            ((RectTransform)first.transform).GetWorldCorners(corners);
            float rowTop = -content.InverseTransformPoint(corners[1]).y;    // distance from the content's top edge
            float rowBottom = -content.InverseTransformPoint(corners[0]).y;

            float view = viewport.rect.height;
            float max = Mathf.Max(0f, content.rect.height - view);
            float current = content.anchoredPosition.y;
            float target = current;
            if (rowTop - ClueTopPad < current) target = rowTop - ClueTopPad;
            else if (rowBottom > current + view - ClueBottomReserve)
                target = Mathf.Min(rowTop - ClueTopPad, rowBottom - view + ClueBottomReserve);
            target = Mathf.Clamp(target, 0f, max);
            if (Mathf.Approximately(target, current)) return;

            _clueScroll.StopMovement();
            content.DOKill();
            content.DOAnchorPosY(target, 0.25f).SetEase(Ease.OutQuad).LinkTo(content);
        }
    }
}
