using System;
using System.Collections.Generic;
using CaseDoku.Core;
using UnityEngine;
using UnityEngine.Purchasing;
// Unity IAP has types of the same names (its legacy listener, its own store service).
using IStoreListener = CaseDoku.Core.IStoreListener;
using IStoreService = CaseDoku.Core.IStoreService;
using ProductType = UnityEngine.Purchasing.ProductType;

namespace CaseDoku.UnityIap
{
    // Registers the real store when this assembly is built (only with com.unity.purchasing 5 installed).
    internal static class UnityIapBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        private static void Register() => StoreRegistry.Register(settings => new UnityIapStore(settings));
    }

    // Google Play and the App Store through Unity IAP 5's StoreController: Connect, FetchProducts, then FetchPurchases
    // (the owned list for OnOwnedFetched; pending orders come again through OnPurchasePending). Each pending order's
    // receipt is checked, ShopService grants it, and only then is it confirmed (acknowledged or consumed); a forged or
    // unknown one stays unconfirmed, so the store refunds it.
    internal sealed class UnityIapStore : IStoreService
    {
        private readonly Dictionary<string, ProductType> _types = new Dictionary<string, ProductType>();
        private readonly GooglePlayReceiptValidator _validator;
        private StoreController _store;
        private IStoreListener _listener;
        private Action<bool> _restoreDone;

        public UnityIapStore(StoreSettings settings) => _validator = new GooglePlayReceiptValidator(settings.GooglePlayPublicKey);

        public bool Ready { get; private set; }

        public async void Initialize(IReadOnlyList<ProductDef> products, IStoreListener listener)
        {
            _listener = listener;
            foreach (ProductDef p in products)
                _types[p.Id] = p.Type == Core.ProductType.NonConsumable ? ProductType.NonConsumable : ProductType.Consumable;

            _store = UnityIAPServices.StoreController();
            _store.OnStoreDisconnected += f => { Ready = false; Debug.LogWarning("[CaseDoku] Store disconnected: " + f.Message); };
            _store.OnProductsFetched += OnProductsFetched;
            _store.OnProductsFetchFailed += OnProductsFetchFailed;
            _store.OnPurchasesFetched += OnPurchasesFetched;
            _store.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
            _store.OnPurchasePending += OnPurchasePending;
            _store.OnPurchaseFailed += OnPurchaseFailed;
            _store.OnPurchaseDeferred += OnPurchaseDeferred;
            _store.ProcessPendingOrdersOnPurchasesFetched(true);

            try
            {
                await _store.Connect();
            }
            catch (Exception e)
            {
                Debug.LogWarning("[CaseDoku] Store connect failed: " + e.Message);
                return;
            }

            var definitions = new List<ProductDefinition>();
            foreach (KeyValuePair<string, ProductType> pair in _types) definitions.Add(new ProductDefinition(pair.Key, pair.Value));
            _store.FetchProducts(definitions);
        }

        private void OnProductsFetched(List<Product> products)
        {
            bool first = !Ready;
            Ready = true;
            if (first) _store.FetchPurchases();
        }

        private void OnProductsFetchFailed(ProductFetchFailed failure)
        {
            var ids = new List<string>();
            foreach (ProductDefinition d in failure.FailedFetchProducts) ids.Add(d.id);
            Debug.LogWarning($"[CaseDoku] Products not in the store ({failure.FailureReason}): {string.Join(", ", ids)}. " +
                             "Check they exist and are active in Play Console / App Store Connect.");
        }

        public string LocalizedPrice(string productId)
        {
            Product product = _store?.GetProductById(productId);
            return product != null && product.availableToPurchase ? product.metadata?.localizedPriceString : null;
        }

        public void Purchase(string productId)
        {
            Product product = _store?.GetProductById(productId);
            if (product == null || !product.availableToPurchase)
            {
                _listener.OnPurchaseFailed(productId, PurchaseFailure.Unavailable);
                return;
            }
            _store.PurchaseProduct(product);
        }

        private void OnPurchasePending(PendingOrder order)
        {
            bool granted = true;
            foreach (CartItem item in order.CartOrdered.Items())
            {
                string id = item.Product.definition.id;
                if (!IsGenuine(order.Info, id))
                {
                    granted = false;
                    _listener.OnPurchaseFailed(id, PurchaseFailure.Invalid);
                    continue;
                }
                granted &= _listener.OnPurchased(new StoreTransaction(id, order.Info?.TransactionID, order.Info?.Receipt));
            }
            if (granted) _store.ConfirmPurchase(order);
        }

        private bool IsGenuine(IOrderInfo info, string productId)
        {
            if (_validator.IsValid(info?.Receipt, productId, out string error)) return true;
            Debug.LogWarning($"[CaseDoku] Rejected purchase {productId} ({info?.TransactionID}): {error}");
            return false;
        }

        private void OnPurchaseDeferred(DeferredOrder order)
        {
            foreach (CartItem item in order.CartOrdered.Items()) _listener.OnPurchaseFailed(item.Product.definition.id, PurchaseFailure.Deferred);
        }

        private void OnPurchaseFailed(FailedOrder order)
        {
            PurchaseFailure reason = ToFailure(order.FailureReason);
            IReadOnlyList<CartItem> items = order.CartOrdered?.Items();
            if (items == null || items.Count == 0)
            {
                _listener.OnPurchaseFailed(null, reason);
                return;
            }
            foreach (CartItem item in items) _listener.OnPurchaseFailed(item.Product.definition.id, reason);
        }

        // Google Play sends owned purchases on FetchPurchases; the App Store needs RestoreTransactions first.
        public void Restore(Action<bool> done)
        {
            if (_store == null || !Ready)
            {
                done?.Invoke(false);
                return;
            }
            _restoreDone = done;
            if (Application.platform == RuntimePlatform.IPhonePlayer)
                _store.RestoreTransactions((ok, error) =>
                {
                    if (ok) _store.FetchPurchases();
                    else FinishRestore(false);
                });
            else _store.FetchPurchases();
        }

        private void OnPurchasesFetched(Orders orders)
        {
            var owned = new List<string>();
            foreach (ConfirmedOrder order in orders.ConfirmedOrders) AddOwned(owned, order);
            foreach (PendingOrder order in orders.PendingOrders) AddOwned(owned, order); // paid, being confirmed now
            _listener.OnOwnedFetched(owned);
            FinishRestore(true);
        }

        private void AddOwned(List<string> owned, Order order)
        {
            foreach (CartItem item in order.CartOrdered.Items())
            {
                string id = item.Product.definition.id;
                if (TypeOf(id) == ProductType.NonConsumable && IsGenuine(order.Info, id) && !owned.Contains(id)) owned.Add(id);
            }
        }

        private void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
        {
            Debug.LogWarning($"[CaseDoku] Fetching purchases failed: {failure.FailureReason} {failure.Message}");
            FinishRestore(false);
        }

        private void FinishRestore(bool ok)
        {
            Action<bool> done = _restoreDone;
            _restoreDone = null;
            done?.Invoke(ok);
        }

        private ProductType TypeOf(string id) => id != null && _types.TryGetValue(id, out ProductType t) ? t : ProductType.Unknown;

        private static PurchaseFailure ToFailure(PurchaseFailureReason reason)
        {
            switch (reason)
            {
                case PurchaseFailureReason.UserCancelled:
                case PurchaseFailureReason.OrderCancelled: return PurchaseFailure.Cancelled;
                case PurchaseFailureReason.PurchasingUnavailable:
                case PurchaseFailureReason.StoreNotConnected:
                case PurchaseFailureReason.UserNotAuthenticated: return PurchaseFailure.NotReady;
                case PurchaseFailureReason.ProductUnavailable:
                case PurchaseFailureReason.NotSupported: return PurchaseFailure.Unavailable;
                case PurchaseFailureReason.PaymentDeclined: return PurchaseFailure.Declined;
                case PurchaseFailureReason.ExistingPurchasePending: return PurchaseFailure.PendingElsewhere;
                case PurchaseFailureReason.SignatureInvalid:
                case PurchaseFailureReason.ValidationFailure: return PurchaseFailure.Invalid;
                case PurchaseFailureReason.DuplicateTransaction: return PurchaseFailure.AlreadyOwned;
                default: return PurchaseFailure.Failed;
            }
        }
    }
}
