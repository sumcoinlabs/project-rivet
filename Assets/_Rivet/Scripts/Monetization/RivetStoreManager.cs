// Data-driven IAP scaffolding for Google Play Billing and Apple StoreKit.
using System;
using UnityEngine;

namespace ProjectRivet
{
    public enum StoreProductType { NonConsumable, Consumable }

    [Serializable]
    public sealed class StoreProduct
    {
        public string productId;
        public string title;
        public string displayPrice;
        public StoreProductType type;
        public int voltsGranted;
    }

    public static class RivetStoreManager
    {
        public static readonly StoreProduct[] ProductCatalog =
        {
            new StoreProduct { productId = "com.sigmasystems.flapncharge.remove_ads", title = "Remove Ads", displayPrice = "$2.99", type = StoreProductType.NonConsumable },
            new StoreProduct { productId = "com.sigmasystems.flapncharge.starter_pack", title = "Starter Pack (+500 Watts)", displayPrice = "$1.99", type = StoreProductType.Consumable, voltsGranted = 500 },
            new StoreProduct { productId = "com.sigmasystems.flapncharge.unlock_all_fleet", title = "Unlock All Fleet", displayPrice = "$4.99", type = StoreProductType.NonConsumable },
        };

        public static bool StoreSdkLinked => false;

        // Friends & Family initial release: all 6 vehicles equippable for free. Set false for production.
        public static bool InitialReleaseUnlockAllVehicles = true;
        public static string LastStatus { get; private set; } = "";

        public static StoreProduct Find(string productId)
        {
            foreach (StoreProduct p in ProductCatalog) if (p.productId == productId) return p;
            return null;
        }

        // Returns a user-facing status. With no live store SDK, purchases are not charged or granted.
        public static string PurchaseProduct(string productId)
        {
            StoreProduct p = Find(productId);
            if (p == null) return LastStatus = "Unknown product";
            if (!StoreSdkLinked) return LastStatus = "Store Coming Soon / Sandbox Preview";
            return LastStatus = "Purchasing " + p.title;
        }

        public static string RestorePurchases()
        {
            if (!StoreSdkLinked) return LastStatus = "Store Coming Soon / Sandbox Preview";
            return LastStatus = "Restoring purchases";
        }
    }
}
