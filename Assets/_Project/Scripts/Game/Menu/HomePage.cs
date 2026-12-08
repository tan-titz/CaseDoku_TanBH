using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S01 Home, variant B "case file": the next case as a dossier (cover, UNSOLVED stamp, teaser, suspects, OPEN CASE).
    // Below it the Daily card. Collection (S16) and How to play on the right; No Ads on the left until bought
    // (Exclusive joins it when an exclusive story exists).
    // OPEN CASE breathes while there is a case to open (step 9b wave 3).
    public class HomePage : MonoBehaviour
    {
        [SerializeField] private HeaderView _header;
        [SerializeField] private GameObject _dossier;
        [SerializeField] private TextMeshProUGUI _fileTab;
        [SerializeField] private Image _cover;
        [SerializeField] private TextMeshProUGUI _storyName;
        [SerializeField] private TextMeshProUGUI _meta;
        [SerializeField] private TextMeshProUGUI _teaser;
        [SerializeField] private Image[] _suspects;
        [SerializeField] private Button _open;
        [SerializeField] private TextMeshProUGUI _allSolved;
        [SerializeField] private Button _howToPlay;
        [SerializeField] private Button _collection;
        [SerializeField] private ProductButton _noAds;
        [SerializeField] private DailyCardView _daily;

        private AppServices _services;
        private CaseData _next;

        public void Init(AppServices services)
        {
            _services = services;
            _header.Bind(services);
            _open.OnClicked(() => { if (_next != null) GameController.Instance.OpenCase(_next); });
            _howToPlay.OnClicked(() => UIManager.Instance.Show(UiName.HowToPlay));
            _collection.OnClicked(() => UIManager.Instance.Show(UiName.Collection));
            _noAds.Init(services);
            services.Shop.Changed += RefreshNoAds;
            _daily.Init(services);
        }

        private void OnDestroy()
        {
            if (_services != null) _services.Shop.Changed -= RefreshNoAds;
        }

        private void RefreshNoAds() => _noAds.gameObject.SetActive(!_services.Shop.NoAds);

        public void Refresh()
        {
            _header.Refresh();
            RefreshNoAds();
            _daily.Refresh();
            _next = _services.Stories.NextCase();
            _dossier.SetActive(_next != null);
            _allSolved.gameObject.SetActive(_next == null);
            if (_next == null) return;
            UiFx.Breathe(_open.transform, 0.3f);

            StoryData story = _services.Stories.Library.Story(_next.StoryId);
            Lang lang = Locale.Current;
            _fileTab.text = Strings.Format("home.case_file", _next.CaseNumber.ToString("00"));
            _cover.sprite = Theme.Current.Cover(story.Cover);
            _storyName.text = story.Name.Get(lang).ToUpperInvariant();
            _meta.text = Strings.Format("home.case_meta", Strings.Level(_next.Level), _next.GridSize);
            _teaser.text = _next.Teaser.Get(lang);

            // Suspects only: the victim is not a suspect.
            int slot = 0;
            foreach (SuspectData s in _next.Suspects)
            {
                if (s.IsVictim || slot >= _suspects.Length) continue;
                _suspects[slot].sprite = Theme.Current.Character(s.CharacterId);
                _suspects[slot].transform.parent.gameObject.SetActive(true);
                slot++;
            }
            for (; slot < _suspects.Length; slot++) _suspects[slot].transform.parent.gameObject.SetActive(false);
        }
    }
}
