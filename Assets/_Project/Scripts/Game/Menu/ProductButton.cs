using System;
using CaseDoku.Core;
using CaseDoku.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CaseDoku.Game
{
    // A button that buys one product (Shop cards, S07 and S08 rows, Settings, Home No Ads). Shows the store's price
    // (the sheet's until the store has loaded it), and dims when buying would give nothing: already owned, hearts full.
    // The builder sets the product id; story cards set it at runtime.
    public class ProductButton : MonoBehaviour
    {
        [SerializeField] private string _productId;
        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _price;    // optional
        [SerializeField] private string _priceKey;          // optional format with {0}, e.g. "Unlock {0}"
        [SerializeField] private string _ownedKey;          // optional text once a non-consumable is owned
        [SerializeField] private CanvasGroup _group;        // optional: dims when there is nothing to buy

        private AppServices _services;
        private Action<PurchaseResult> _bought;
        private Action _landed;

        public ProductDef Product => _services?.Shop.Catalog.Find(_productId);

        // bought: every outcome, right away; landed: once the goods have flown to their counter.
        public void Init(AppServices services, Action<PurchaseResult> bought = null, Action landed = null)
        {
            _services = services;
            _bought = bought;
            _landed = landed;
            _button.OnClicked(() => PurchaseFlow.Buy(_services, Product, transform, _bought, _landed));
            Refresh();
        }

        public void SetProduct(string productId)
        {
            _productId = productId;
            Refresh();
        }

        public void Refresh()
        {
            ProductDef p = Product;
            if (p == null) return;
            bool owned = p.Type == ProductType.NonConsumable && _services.Shop.Owned.Owns(p.Id);
            if (_price != null)
            {
                string price = _services.Shop.Price(p);
                _price.text = owned && !string.IsNullOrEmpty(_ownedKey) ? Strings.Get(_ownedKey)
                    : string.IsNullOrEmpty(_priceKey) ? price : Strings.Format(_priceKey, price);
            }
            bool can = _services.Shop.CanBuy(p);
            _button.interactable = can;
            if (_group != null) _group.alpha = can || owned ? 1f : 0.45f;
        }
    }
}
