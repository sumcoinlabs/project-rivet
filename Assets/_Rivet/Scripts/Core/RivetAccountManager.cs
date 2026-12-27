// Optional account / cloud-save scaffolding. Playing as Guest never requires signing in.
using System;
using UnityEngine;

namespace ProjectRivet
{
    [Serializable]
    public sealed class RivetProgressSnapshot
    {
        public int unlockedLevel;
        public int coins;
        public int selectedCar;
        public int[] unlockedCars;
        public int upgradeBattery;
        public int upgradeFlap;
        public int upgradeBoost;
    }

    public static class RivetAccountManager
    {
        public static bool IsSignedIn { get; private set; }
        public static string Provider { get; private set; } = "Guest";
        public static string Status => IsSignedIn ? "Signed in with " + Provider : "Playing as Guest";

        public static string SignIn(string provider)
        {
            Debug.Log("RivetAccountManager: " + provider + " sign-in not linked yet; staying Guest");
            return provider + " sign-in coming soon. Progress stays saved on this device.";
        }

        public static void SignOut() { IsSignedIn = false; Provider = "Guest"; }

        public static string ExportProgressJson()
        {
            var s = new RivetProgressSnapshot
            {
                unlockedLevel = SaveData.UnlockedLevel,
                coins = SaveData.Coins,
                selectedCar = SaveData.SelectedCar,
                unlockedCars = new int[SaveData.CarCount],
                upgradeBattery = RivetUpgrades.Tier(RivetUpgrades.Battery),
                upgradeFlap = RivetUpgrades.Tier(RivetUpgrades.Flap),
                upgradeBoost = RivetUpgrades.Tier(RivetUpgrades.Boost),
            };
            for (int i = 0; i < SaveData.CarCount; i++) s.unlockedCars[i] = SaveData.IsCarUnlocked(i) ? 1 : 0;
            return JsonUtility.ToJson(s);
        }

        public static bool RestoreProgressJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return false;
            RivetProgressSnapshot s = JsonUtility.FromJson<RivetProgressSnapshot>(json);
            if (s == null) return false;
            SaveData.UnlockLevel(s.unlockedLevel);
            SaveData.AddCoins(s.coins - SaveData.Coins);
            if (s.unlockedCars != null)
                for (int i = 1; i < s.unlockedCars.Length && i < SaveData.CarCount; i++)
                    if (s.unlockedCars[i] == 1) SaveData.UnlockCar(i);
            RivetUpgrades.SetTier(RivetUpgrades.Battery, s.upgradeBattery);
            RivetUpgrades.SetTier(RivetUpgrades.Flap, s.upgradeFlap);
            RivetUpgrades.SetTier(RivetUpgrades.Boost, s.upgradeBoost);
            return true;
        }
    }

    public static class RivetUpgrades
    {
        public const string Battery = "battery";
        public const string Flap = "flap";
        public const string Boost = "boost";
        public const int MaxTier = 3;

        public static int Tier(string track) => Mathf.Clamp(PlayerPrefs.GetInt("RivetUpgrade_" + track, 0), 0, MaxTier);

        public static void SetTier(string track, int tier)
        {
            PlayerPrefs.SetInt("RivetUpgrade_" + track, Mathf.Clamp(tier, 0, MaxTier));
            PlayerPrefs.Save();
        }

        public static int Cost(string track)
        {
            int t = Tier(track);
            return t >= MaxTier ? 0 : (t == 0 ? 12 : t == 1 ? 28 : 50);
        }

        public static bool Buy(string track)
        {
            if (Tier(track) >= MaxTier) return false;
            if (!SaveData.TrySpend(Cost(track))) return false;
            SetTier(track, Tier(track) + 1);
            return true;
        }

        public static CarStats Apply(CarStats src)
        {
            return new CarStats
            {
                Id = src.Id, Name = src.Name, Blurb = src.Blurb, BodySprite = src.BodySprite, DoorSprite = src.DoorSprite,
                CoinCost = src.CoinCost, Mass = src.Mass, LaunchSpeed = src.LaunchSpeed, GlideLift = src.GlideLift,
                Bounce = src.Bounce, GroundSpeed = src.GroundSpeed, BatteryDrain = src.BatteryDrain, Thruster = src.Thruster,
                Tint = src.Tint,
                BatteryMax = src.BatteryMax * (1f + 0.15f * Tier(Battery)),
                FlapImpulse = src.FlapImpulse * (1f + 0.08f * Tier(Flap)),
            };
        }

        public static float BoostMultiplier => 1f + 0.12f * Tier(Boost);
    }
}
