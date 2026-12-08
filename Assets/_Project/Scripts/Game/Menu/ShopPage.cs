using System.Collections.Generic;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // S11 Shop tab (Skin A frame "S11 Shop"): Remove ads in the header, then the Starter pack (P40, until bought), Stories (one card per story still locked
    // that can be bought), Hint packs (rewarded ad: 2 hints, 5 a day; six packs) and Hearts (refill, unlimited 1 h / 24 h).
    // Prices and ownership come from ShopService; what a purchase gives is shown by PurchaseFlow.
    public class ShopPage : MonoBehaviour
    {
        [SerializeField] private HeaderView _header;
        [SerializeField] private ProductButton _removeAds;
        [SerializeField] private GameObject _starterSection;
        [SerializeField] private ProductButton _starter;
        [SerializeField] private GameObject _storiesSection;
        [SerializeField] private RectTransform _storyRoot;
        [SerializeField] private ShopStoryCard _storyTemplate;
        [SerializeField] private Button _ad;
        [SerializeField] private TextMeshProUGUI _adsLeft;
        [SerializeField] private ProductButton[] _packs;       // hint packs, then heart packs
        [SerializeField] private RectTransform[] _sections;    // pop in when the tab opens

        private readonly List<ShopStoryCard> _cards = new List<ShopStoryCard>();
        private AppServices _services;
        private SecondTick _tick;

        public void Init(AppServices services)
        {
            _services = services;
            _header.Bind(services);
            _removeAds.Init(services);
            _starter.Init(services);
            foreach (ProductButton pack in _packs) pack.Init(services);
            _storyTemplate.gameObject.SetActive(false);
            _ad.OnClicked(WatchAd);
            services.Shop.Changed += RefreshProducts;
            services.Hearts.Changed += RefreshProducts;
            services.Ads.Changed += RefreshProducts;
        }

        private void OnDestroy()
        {
            if (_services == null) return;
            _services.Shop.Changed -= RefreshProducts;
            _services.Hearts.Changed -= RefreshProducts;
            _services.Ads.Changed -= RefreshProducts;
        }

        // On opening the tab: everything, then the sections pop in.
        public void Refresh()
        {
            _header.Refresh();
            RefreshProducts();
            UiFx.Stagger(_sections, 0.02f, 0.06f, 0.3f, 0.85f); // a hidden section (no story to sell) is skipped
        }

        private void RefreshProducts()
        {
            ShopService shop = _services.Shop;
            _removeAds.gameObject.SetActive(!shop.NoAds);
            _removeAds.Refresh();
            _starterSection.SetActive(!shop.Owned.Owns(ShopCatalog.StarterId));
            _starter.Refresh();
            foreach (ProductButton pack in _packs) pack.Refresh();
            RefreshAd();
            RebuildStories();
        }

        private void RefreshAd()
        {
            AdsService ads = _services.Ads;
            Notices.AdButton(_ad, _adsLeft, ads, AdPlacement.ShopHints,
                Strings.Format("hearts.ads_left", ads.LeftToday(AdPlacement.ShopHints), ads.PerDay(AdPlacement.ShopHints)));
        }

        // An ad may finish loading while the tab is open: ask again once a second.
        private void Update()
        {
            if (_services == null) return;
            if (!_tick.Next()) return;
            RefreshAd();
        }

        private void RebuildStories()
        {
            foreach (ShopStoryCard card in _cards) Destroy(card.gameObject);
            _cards.Clear();
            foreach (ProductDef p in _services.Shop.Catalog.StoryUnlocks)
            {
                if (!_services.Shop.CanBuy(p)) continue;
                ShopStoryCard card = Instantiate(_storyTemplate, _storyRoot, false);
                card.gameObject.SetActive(true);
                card.Bind(_services, p);
                _cards.Add(card);
            }
            _storiesSection.SetActive(_cards.Count > 0);
        }

        private void WatchAd()
        {
            _services.Ads.Watch(AdPlacement.ShopHints, watch =>
            {
                if (watch.Result == AdResult.Rewarded) RewardFly.Play(RewardKind.Hint, _ad.transform, watch.Amount);
                else { RefreshAd(); Notices.Ad(watch.Result); }
            });
        }
    }
}
