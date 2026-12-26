// Persistent progression for Flap N Charge. PlayerPrefs only; no network I/O.
using UnityEngine;

namespace ProjectRivet
{
    public static class SaveData
    {
        public const int LevelCount = 10;
        public const int CarCount = 3;
        public const int AeroCost = 40;
        public const int ApexCost = 80;

        private const string TermsKey = "RivetTermsAccepted";
        private const string AgeKey = "RivetAge16OrOlder";
        private const string LegacyUnder13Key = "RivetUnder13";
        private const string MuteKey = "RivetMuted";
        private const string AdsKey = "RivetAdsRemoved";
        private const string CoinsKey = "RivetWallet";
        private const string CarKey = "RivetSelectedCar";
        private const string UnlockKey = "RivetUnlockedLevel";
        private const string CarUnlockPrefix = "RivetCarUnlock";
        private const string StarsPrefix = "RivetStars";
        private const string AttemptsPrefix = "RivetAttempts";
        private const string BestCoinsPrefix = "RivetBestCoins";

        public static bool TermsAccepted { get; private set; }
        public static bool Age16OrOlder { get; private set; } = true;
        public static bool NonPersonalizedAds => !Age16OrOlder;
        public static bool Muted { get; private set; }
        public static bool AdsRemoved { get; private set; }
        public static int Coins { get; private set; }
        public static int SelectedCar { get; private set; }
        public static int UnlockedLevel { get; private set; }

        public static void Load()
        {
            TermsAccepted = PlayerPrefs.GetInt(TermsKey, 0) == 1;
            if (PlayerPrefs.HasKey(AgeKey))
                Age16OrOlder = PlayerPrefs.GetInt(AgeKey, 1) == 1;
            else if (PlayerPrefs.HasKey(LegacyUnder13Key))
                Age16OrOlder = PlayerPrefs.GetInt(LegacyUnder13Key, 0) != 1;
            else
                Age16OrOlder = true;
            Muted = PlayerPrefs.GetInt(MuteKey, 0) == 1;
            AdsRemoved = PlayerPrefs.GetInt(AdsKey, 0) == 1;
            Coins = Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0));
            SelectedCar = Mathf.Clamp(PlayerPrefs.GetInt(CarKey, 0), 0, CarCount - 1);
            UnlockedLevel = Mathf.Clamp(PlayerPrefs.GetInt(UnlockKey, 0), 0, LevelCount - 1);
            if (!IsCarUnlocked(SelectedCar)) SelectedCar = 0;
        }

        public static void AcceptTerms(bool age16OrOlder)
        {
            TermsAccepted = true;
            Age16OrOlder = age16OrOlder;
            PlayerPrefs.SetInt(TermsKey, 1);
            PlayerPrefs.SetInt(AgeKey, age16OrOlder ? 1 : 0);
            Flush();
        }

        public static void SetMuted(bool muted)
        {
            Muted = muted;
            PlayerPrefs.SetInt(MuteKey, muted ? 1 : 0);
            Flush();
        }

        public static void SetAdsRemoved(bool removed)
        {
            AdsRemoved = removed;
            PlayerPrefs.SetInt(AdsKey, removed ? 1 : 0);
            Flush();
        }

        public static void AddCoins(int amount)
        {
            Coins = Mathf.Max(0, Coins + amount);
            PlayerPrefs.SetInt(CoinsKey, Coins);
            Flush();
        }

        public static bool TrySpend(int amount)
        {
            if (Coins < amount) return false;
            AddCoins(-amount);
            return true;
        }

        public static bool IsCarUnlocked(int carId)
        {
            if (carId <= 0) return true;
            return PlayerPrefs.GetInt(CarUnlockPrefix + carId, 0) == 1;
        }

        public static void UnlockCar(int carId)
        {
            if (carId <= 0 || carId >= CarCount) return;
            PlayerPrefs.SetInt(CarUnlockPrefix + carId, 1);
            Flush();
        }

        public static void SelectCar(int carId)
        {
            if (!IsCarUnlocked(carId)) return;
            SelectedCar = carId;
            PlayerPrefs.SetInt(CarKey, carId);
            Flush();
        }

        public static void UnlockLevel(int levelIndex)
        {
            UnlockedLevel = Mathf.Max(UnlockedLevel, Mathf.Clamp(levelIndex, 0, LevelCount - 1));
            PlayerPrefs.SetInt(UnlockKey, UnlockedLevel);
            Flush();
        }

        public static int GetStars(int level) => Mathf.Clamp(PlayerPrefs.GetInt(StarsPrefix + level, 0), 0, 3);

        public static void SetStars(int level, int stars)
        {
            int best = Mathf.Max(GetStars(level), Mathf.Clamp(stars, 0, 3));
            PlayerPrefs.SetInt(StarsPrefix + level, best);
            Flush();
        }

        public static int GetAttempts(int level) => Mathf.Max(0, PlayerPrefs.GetInt(AttemptsPrefix + level, 0));

        public static void AddAttempt(int level)
        {
            PlayerPrefs.SetInt(AttemptsPrefix + level, GetAttempts(level) + 1);
            Flush();
        }

        public static int GetBestCoins(int level) => Mathf.Max(0, PlayerPrefs.GetInt(BestCoinsPrefix + level, 0));

        public static void SetBestCoins(int level, int coins)
        {
            PlayerPrefs.SetInt(BestCoinsPrefix + level, Mathf.Max(GetBestCoins(level), coins));
            Flush();
        }

        public static void Flush() => PlayerPrefs.Save();
    }

    public sealed class CarStats
    {
        public int Id;
        public string Name;
        public string Blurb;
        public string BodySprite;
        public string DoorSprite;
        public float Mass;
        public float LaunchSpeed;
        public float FlapImpulse;
        public float GlideLift;
        public float BatteryMax;
        public float BatteryDrain;
        public float Bounce;
        public float GroundSpeed;
        public Color Tint;
        public int CoinCost;
    }

    public static class CarCatalog
    {
        public static readonly CarStats[] All =
        {
            new CarStats
            {
                Id = 0, Name = "Model Gull", Blurb = "Pearl SUV with falcon doors. Balanced launch and battery.",
                BodySprite = "car_gull_body", DoorSprite = "car_gull_door",
                Mass = 1.05f, LaunchSpeed = 6.15f, FlapImpulse = 3.55f, GlideLift = 3.1f,
                BatteryMax = 1f, BatteryDrain = 0.28f, Bounce = 0.08f, GroundSpeed = 2.15f,
                Tint = new Color(0.86f, 0.89f, 0.92f), CoinCost = 0
            },
            new CarStats
            {
                Id = 1, Name = "Aero GT", Blurb = "Red fastback. Faster launch and a sleeker glide.",
                BodySprite = "car_aero_body", DoorSprite = "car_aero_door",
                Mass = 0.92f, LaunchSpeed = 6.85f, FlapImpulse = 3.85f, GlideLift = 3.45f,
                BatteryMax = 0.95f, BatteryDrain = 0.30f, Bounce = 0.06f, GroundSpeed = 2.45f,
                Tint = new Color(0.78f, 0.16f, 0.18f), CoinCost = SaveData.AeroCost
            },
            new CarStats
            {
                Id = 2, Name = "Apex Wedge", Blurb = "Brushed-steel truck. Heavier bounce and extra wing battery.",
                BodySprite = "car_apex_body", DoorSprite = "car_apex_door",
                Mass = 1.38f, LaunchSpeed = 5.70f, FlapImpulse = 3.25f, GlideLift = 2.85f,
                BatteryMax = 1.35f, BatteryDrain = 0.24f, Bounce = 0.18f, GroundSpeed = 1.85f,
                Tint = new Color(0.72f, 0.74f, 0.76f), CoinCost = SaveData.ApexCost
            }
        };

        public static CarStats Get(int id) => All[Mathf.Clamp(id, 0, All.Length - 1)];
    }
}
