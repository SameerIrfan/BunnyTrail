#if BT_IAP
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Purchasing;

namespace BunnyTrail
{
    /// <summary>
    /// Google Play Billing via Unity IAP 5. Rewards are granted (and saved) when an order is pending,
    /// then the order is confirmed — so a crash mid-purchase can never lose a purchase. Unconfirmed
    /// orders are re-delivered on the next launch; owned non-consumables are restored from fetched purchases.
    /// </summary>
    public sealed class UnityIapService : IIapService
    {
        StoreController _store;
        Action<string> _grant;
        bool _ready;
        readonly Dictionary<string, Action<PurchaseOutcome>> _callbacks = new Dictionary<string, Action<PurchaseOutcome>>();
        readonly HashSet<string> _owned = new HashSet<string>();
        Action<bool> _restoreCallback;

        public bool IsReady => _ready;

        public async void Initialize(Action<string> onPurchaseGranted)
        {
            _grant = onPurchaseGranted;
            try
            {
                _store = UnityIAPServices.StoreController();
                _store.OnPurchasePending += OnPending;
                _store.OnPurchaseConfirmed += order => { };
                _store.OnPurchaseFailed += OnFailed;
                _store.OnPurchaseDeferred += order => Resolve(order, PurchaseOutcome.Pending);
                _store.OnProductsFetched += products =>
                {
                    _ready = true;
                    _store.FetchPurchases();
                };
                _store.OnProductsFetchFailed += f => Debug.LogWarning("[BT] IAP product fetch failed: " + f.FailureReason);
                _store.OnPurchasesFetched += OnPurchasesFetched;
                _store.OnPurchasesFetchFailed += f =>
                {
                    _restoreCallback?.Invoke(false);
                    _restoreCallback = null;
                };
                await _store.Connect();
                _store.FetchProducts(new List<ProductDefinition>
                {
                    new ProductDefinition(Products.RemoveAds, ProductType.NonConsumable),
                    new ProductDefinition(Products.CoinsSmall, ProductType.Consumable),
                    new ProductDefinition(Products.CoinsMedium, ProductType.Consumable),
                    new ProductDefinition(Products.CoinsLarge, ProductType.Consumable),
                    new ProductDefinition(Products.GoldenPass, ProductType.Consumable),
                });
            }
            catch (Exception e)
            {
                Debug.LogWarning("[BT] IAP init failed: " + e.Message);
            }
        }

        static IEnumerable<string> ProductIds(Order order)
        {
            foreach (var item in order.CartOrdered.Items())
            {
                var id = item.Product?.definition?.id;
                if (!string.IsNullOrEmpty(id)) yield return id;
            }
        }

        void OnPending(PendingOrder order)
        {
            MainThread.Post(() =>
            {
                foreach (var id in ProductIds(order))
                {
                    _grant?.Invoke(id);
                    if (id == Products.RemoveAds) _owned.Add(id);
                }
                _store.ConfirmPurchase(order);
                Resolve(order, PurchaseOutcome.Success);
            });
        }

        void OnFailed(FailedOrder order)
        {
            MainThread.Post(() =>
            {
                var outcome = order.FailureReason == PurchaseFailureReason.UserCancelled ? PurchaseOutcome.Cancelled : PurchaseOutcome.Failed;
                Debug.Log("[BT] Purchase failed: " + order.FailureReason + " " + order.Details);
                Resolve(order, outcome);
            });
        }

        void OnPurchasesFetched(Orders orders)
        {
            MainThread.Post(() =>
            {
                foreach (var o in orders.ConfirmedOrders)
                    foreach (var id in ProductIds(o))
                        if (id == Products.RemoveAds)
                        {
                            _owned.Add(id);
                            _grant?.Invoke(id); // IapManager ignores duplicates
                        }
                _restoreCallback?.Invoke(true);
                _restoreCallback = null;
            });
        }

        void Resolve(Order order, PurchaseOutcome outcome)
        {
            foreach (var id in ProductIds(order))
                if (_callbacks.TryGetValue(id, out var cb))
                {
                    _callbacks.Remove(id);
                    cb?.Invoke(outcome);
                }
        }

        public string Price(string productId)
        {
            var p = _store?.GetProductById(productId);
            return p?.metadata?.localizedPriceString;
        }

        public bool Owns(string productId) => _owned.Contains(productId);

        public void Buy(string productId, Action<PurchaseOutcome> onDone)
        {
            if (!_ready || _store == null)
            {
                App.I?.UI.Toast("The store isn't available right now.");
                onDone?.Invoke(PurchaseOutcome.Failed);
                return;
            }
            var product = _store.GetProductById(productId);
            if (product == null || !product.availableToPurchase)
            {
                onDone?.Invoke(PurchaseOutcome.Failed);
                return;
            }
            _callbacks[productId] = onDone;
            _store.PurchaseProduct(product);
        }

        public void Restore(Action<bool> onDone)
        {
            if (_store == null) { onDone?.Invoke(false); return; }
            _restoreCallback = onDone;
            _store.FetchPurchases();
        }
    }
}
#endif
