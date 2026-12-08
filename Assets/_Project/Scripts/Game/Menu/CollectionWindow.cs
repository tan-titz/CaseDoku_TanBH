using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using CharacterInfo = CaseDoku.Core.CharacterInfo;

namespace CaseDoku.Game
{
    // S16 suspect collection, full screen from Home or from the new-suspect popup (S22). The big portrait at the top shows
    // the card in focus: the one passed in (param: character id), else the latest unlocked; tapping an unlocked card
    // focuses it. Filter by the story that unlocked a card (owner's choice 2026-10-24, instead of by colour).
    public class CollectionWindow : UIBaseWindow
    {
        private const string All = "";

        [SerializeField] private Button _back;
        [SerializeField] private Image _featured;
        [SerializeField] private TextMeshProUGUI _count;
        [SerializeField] private RectTransform _filterRoot;
        [SerializeField] private Button _filterTemplate;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private SuspectCardView _cardTemplate;

        private readonly List<SuspectCardView> _cards = new List<SuspectCardView>();
        private readonly List<(Button button, string story)> _filters = new List<(Button, string)>();
        private string _filter = All;
        private string _focus;
        private bool _fromPopup;

        protected override void OnInit()
        {
            _back.OnClicked(OnBack);
            _filterTemplate.gameObject.SetActive(false);
            _cardTemplate.gameObject.SetActive(false);
        }

        protected override void OnShow(object param)
        {
            CollectionService collection = Services.Collection;
            _fromPopup = param is string;
            _focus = param as string ?? collection.Latest?.Id;
            _filter = All;
            _count.text = Strings.Format("collection.count", collection.Count, collection.Total);
            BuildFilters();
            ShowCards(true);
            ShowFocus(false);
        }

        public override void OnBack() => UIManager.Instance.Hide(UiName);

        // All, each story in the library, and Daily once a Daily has unlocked a card.
        private void BuildFilters()
        {
            var stories = new List<(string id, string name)> { (All, Strings.Get("collection.all")) };
            foreach (StoryData s in Services.Stories.Library.Stories)
                if (!s.ComingSoon) stories.Add((s.StoryId, s.Name.Get(Locale.Current))); // nothing to unlock there yet
            foreach (CharacterInfo c in Services.Collection.All)
            {
                CollectedSuspect card = Services.Collection.Get(c.Id);
                if (card == null || card.Story != DailyPool.StoryId) continue;
                stories.Add((DailyPool.StoryId, Strings.Get("collection.daily")));
                break;
            }

            while (_filters.Count < stories.Count)
            {
                Button b = Instantiate(_filterTemplate, _filterRoot, false);
                _filters.Add((b, null));
            }
            for (int i = 0; i < _filters.Count; i++)
            {
                Button b = _filters[i].button;
                bool on = i < stories.Count;
                b.gameObject.SetActive(on);
                if (!on) continue;
                string story = stories[i].id;
                _filters[i] = (b, story);
                b.GetComponentInChildren<TextMeshProUGUI>().text = stories[i].name;
                b.onClick.RemoveAllListeners();
                b.OnClicked(() =>
                {
                    _filter = story;
                    ShowCards(true);
                });
            }
        }

        private void ShowCards(bool animate)
        {
            foreach ((Button button, string story) f in _filters)
                if (f.button.gameObject.activeSelf) f.button.ShowSelected(f.story == _filter);

            CollectionService collection = Services.Collection;
            int i = 0;
            foreach (CharacterInfo c in collection.All)
            {
                CollectedSuspect card = collection.Get(c.Id);
                if (_filter != All && (card == null || card.Story != _filter)) continue;
                if (i == _cards.Count) _cards.Add(Instantiate(_cardTemplate, _scroll.content, false));
                SuspectCardView view = _cards[i++];
                view.gameObject.SetActive(true);
                view.Setup(c, card != null, Focus);
            }
            for (; i < _cards.Count; i++) _cards[i].gameObject.SetActive(false);

            _scroll.verticalNormalizedPosition = 1f;
            if (animate) UiFx.Stagger(_cards, 0.05f, 0.03f, 0.25f, 0.6f);
        }

        private void Focus(SuspectCardView card)
        {
            _focus = card.CharacterId;
            UiFx.Squash(card.Portrait);
            ShowFocus(true);
        }

        // The focused suspect in the circle at the top; a dark silhouette while nothing is unlocked.
        private void ShowFocus(bool animate)
        {
            Theme theme = Theme.Current;
            bool any = _focus != null;
            _featured.sprite = theme.Character(any ? _focus : "bram");
            Color shade = theme.colors.ink2;
            shade.a = 0.35f;
            _featured.color = any ? Color.white : shade;
            if (animate) UiFx.Squash(_featured.transform);

            // Coming from S22: bump the new card once the grid has popped in.
            if (animate || !_fromPopup) return;
            SuspectCardView target = _cards.Find(c => c.gameObject.activeSelf && c.CharacterId == _focus);
            if (target != null)
                DOVirtual.DelayedCall(0.7f, () => UiFx.Punch(target.transform, 0.12f, 0.3f), true).SetLink(gameObject);
        }
    }
}
