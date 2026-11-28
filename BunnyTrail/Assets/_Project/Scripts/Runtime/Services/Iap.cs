using System;
using System.Collections.Generic;

namespace BunnyTrail
{
    public static class Products
    {
        public const string RemoveAds = "remove_ads";
        public const string CoinsSmall = "coins_small";
        public const string CoinsMedium = "coins_medium";
        public const string CoinsLarge = "coins_large";
        public const string GoldenPass = "golden_pass";

        public static readonly Dictionary<string, int> Coins = new Dictionary<string, int>
        {
            { CoinsSmall, 500 }, { CoinsMedium, 1500 }, { CoinsLarge, 4000 },
        };

        public static readonly Dictionary<string, string> FallbackPrice = new Dictionary<string, string>
        {
            { RemoveAds, "$2.99" }, { CoinsSmall, "$0.99" }, { CoinsMedium, "$2.99" }, { CoinsLarge, "$5.99" }, { GoldenPass, "$3.99" },
        };
    }

    public enum PurchaseOutcome { Success, Cancelled, Failed, Pending }

    public interface IIapService
    {
        void Initialize(Action<string> onPurchaseGranted);
        bool IsReady { get; }
        string Price(string productId);
        bool Owns(string productId);
        void Buy(string productId, Action<PurchaseOutcome> onDone);
        void Restore(Action<bool> onDone);
    }

    /// <summary>Applies purchase rewards exactly once and persists them before the store purchase is confirmed.</summary>
    public sealed class IapManager
    {
        readonly IIapService _svc;
        readonly SaveService _save;
        readonly Economy _economy;
        public event Action Changed;

        public IapManager(IIapService svc, SaveService save, Economy economy)
        {
            _svc = svc;
            _save = save;
            _economy = economy;
        }

        public bool IsReady => _svc.IsReady;
        public string Price(string id) => _svc.IsReady ? _svc.Price(id) ?? Products.FallbackPrice[id] : Products.FallbackPrice[id];
        public bool AdsRemoved => _save.Data.removeAds;

        public void Initialize() => _svc.Initialize(Grant);

        /// <summary>Called by the store backend for every purchase that must be fulfilled (including restores).</summary>
        void Grant(string productId)
        {
            if (productId == Products.RemoveAds)
            {
                if (_save.Data.removeAds) return; // already granted (restore)
                _save.Data.removeAds = true;
                _save.Save();
                _economy.AddCoins(Economy.RemoveAdsBonus);
            }
            else if (productId == Products.GoldenPass)
            {
                App.I?.Rewards?.ActivateGolden();
            }
            else if (Products.Coins.TryGetValue(productId, out var coins))
            {
                _economy.AddCoins(coins);
            }
            Analytics.Log("purchase", productId);
            Changed?.Invoke();
        }

        public void Buy(string productId, Action<PurchaseOutcome> onDone)
        {
            if (productId == Products.RemoveAds && _save.Data.removeAds) { onDone?.Invoke(PurchaseOutcome.Success); return; }
            _svc.Buy(productId, r => { onDone?.Invoke(r); Changed?.Invoke(); });
        }

        public void Restore(Action<bool> onDone) => _svc.Restore(onDone);
    }

    /// <summary>Editor/desktop store that succeeds immediately (for testing the flow).</summary>
    public sealed class FakeIapService : IIapService
    {
        Action<string> _grant;
        public bool IsReady => true;
        public void Initialize(Action<string> onPurchaseGranted) => _grant = onPurchaseGranted;
        public string Price(string productId) => Products.FallbackPrice.TryGetValue(productId, out var p) ? p : "$0.99";
        public bool Owns(string productId) => false;

        public void Buy(string productId, Action<PurchaseOutcome> onDone)
        {
            _grant?.Invoke(productId);
            onDone?.Invoke(PurchaseOutcome.Success);
        }

        public void Restore(Action<bool> onDone) => onDone?.Invoke(true);
    }
}
