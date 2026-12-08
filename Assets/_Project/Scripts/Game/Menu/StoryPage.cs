using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // The Story tab: S02 (list of stories) and, after picking one, S03 (its cases by difficulty).
    // Both stay inside the tab so the bottom bar remains, as in the design. Story cards and case tiles pop in one after
    // another (step 9b wave 3).
    public class StoryPage : MonoBehaviour
    {
        [Header("S02 story list")]
        [SerializeField] private GameObject _listPanel;
        [SerializeField] private HeaderView _listHeader;
        [SerializeField] private RectTransform _storyRoot;
        [SerializeField] private StoryCardView _storyPrefab;

        [Header("S03 case select")]
        [SerializeField] private GameObject _casePanel;
        [SerializeField] private HeaderView _caseHeader;
        [SerializeField] private Image _cover;
        [SerializeField] private TextMeshProUGUI _storyName;
        [SerializeField] private Button[] _difficultyButtons; // Easy, Medium, Hard
        [SerializeField] private RectTransform _tileRoot;
        [SerializeField] private CaseTileView _tilePrefab;
        [SerializeField] private TextMeshProUGUI _noCases;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private AppServices _services;
        private string _storyId;
        private Difficulty _difficulty;

        public bool InCaseSelect => _casePanel.activeSelf;

        public void Init(AppServices services)
        {
            _services = services;
            _listHeader.Bind(services);
            _caseHeader.Bind(services, ShowList);
            for (int i = 0; i < _difficultyButtons.Length; i++)
            {
                var d = (Difficulty)i;
                _difficultyButtons[i].OnClicked(() => ShowCases(_storyId, d));
            }
            ShowList();
        }

        public void ShowList()
        {
            _listPanel.SetActive(true);
            _casePanel.SetActive(false);
            Refresh();
        }

        public void ShowCases(string storyId, Difficulty difficulty)
        {
            _storyId = storyId;
            _difficulty = difficulty;
            _listPanel.SetActive(false);
            _casePanel.SetActive(true);
            Refresh();
        }

        public void Refresh()
        {
            Clear();
            if (InCaseSelect) RefreshCases();
            else RefreshList();
        }

        private void RefreshList()
        {
            _listHeader.Refresh();
            StoryService stories = _services.Stories;
            StoryData previous = null;
            foreach (StoryData story in stories.Library.Stories)
            {
                StoryCardView card = Instantiate(_storyPrefab, _storyRoot, false);
                _spawned.Add(card.gameObject);
                string previousName = previous != null ? previous.Name.Get(Locale.Current) : "";
                card.Setup(story, stories.IsStoryOpen(story), stories.SolvedCount(story.StoryId),
                    stories.Library.CaseCount(story.StoryId), previousName, s => ShowCases(s.StoryId, Difficulty.Easy));
                previous = story;
            }
            UiFx.Stagger(Spawned(), 0.05f, 0.06f, 0.3f, 0.85f);
        }

        private void RefreshCases()
        {
            _caseHeader.Refresh();
            StoryService stories = _services.Stories;
            StoryData story = stories.Library.Story(_storyId);
            _cover.sprite = Theme.Current.Cover(story.Cover);
            _storyName.text = story.Name.Get(Locale.Current).ToUpperInvariant();

            for (int i = 0; i < _difficultyButtons.Length; i++) _difficultyButtons[i].ShowSelected(i == (int)_difficulty);

            IReadOnlyList<CaseData> cases = stories.Library.Cases(_storyId, _difficulty);
            CaseData next = stories.NextCase(_storyId, _difficulty);
            _noCases.gameObject.SetActive(cases.Count == 0);
            foreach (CaseData c in cases)
            {
                CaseTileView tile = Instantiate(_tilePrefab, _tileRoot, false);
                _spawned.Add(tile.gameObject);
                tile.Setup(c, stories.StateOf(c), c == next, GameController.Instance.OpenCase);
            }
            UiFx.Stagger(Spawned(), 0.05f, 0.025f, 0.25f);
        }

        private List<Transform> Spawned() => _spawned.ConvertAll(go => go.transform);

        private void Clear()
        {
            foreach (GameObject go in _spawned) Destroy(go);
            _spawned.Clear();
        }
    }
}
