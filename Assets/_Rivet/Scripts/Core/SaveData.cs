// Persistent progression for Flap N Charge. PlayerPrefs only; no network I/O.
using UnityEngine;

namespace ProjectRivet
{
    public static class SaveData
    {
        public const int LevelCount = 10;
        public const int CarCount = 6;
        public const int AeroCost = 150;
        public const int ApexCost = 900;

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
            MigrateGarage();
            SelectedCar = Mathf.Clamp(PlayerPrefs.GetInt(CarKey, 0), 0, CarCount - 1);
            if (!IsCarUnlocked(SelectedCar)) SelectedCar = 0;
        }

        // Six-vehicle garage: the old third car (Apex Wedge, id 2) is now the Cybertruck (id 4).
        private static void MigrateGarage()
        {
            if (PlayerPrefs.GetInt("RivetGarageSix", 0) == 1) return;
            if (PlayerPrefs.GetInt(CarUnlockPrefix + 2, 0) == 1) PlayerPrefs.SetInt(CarUnlockPrefix + 4, 1);
            if (PlayerPrefs.GetInt(CarKey, 0) == 2) PlayerPrefs.SetInt(CarKey, 4);
            PlayerPrefs.SetInt("RivetGarageSix", 1);
            Flush();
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
            if (RivetStoreManager.InitialReleaseUnlockAllVehicles) return true;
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
        public bool Thruster;
        public Color Tint;
        public int CoinCost;
    }

    public static class CarCatalog
    {
        public static readonly CarStats[] All =
        {
            new CarStats
            {
                Id = 0, Name = "Model 3", Blurb = "Pearl-white Tesla Model 3. Balanced starter EV.",
                BodySprite = "car_model3", DoorSprite = "",
                Mass = 1.0f, LaunchSpeed = 6.35f, FlapImpulse = 5.81f, GlideLift = 2.4f,
                BatteryMax = 1.6f, BatteryDrain = 0.12f, Bounce = 0.08f, GroundSpeed = 2.35f,
                Tint = Color.white, CoinCost = 0
            },
            new CarStats
            {
                Id = 1, Name = "Model S", Blurb = "Crimson Tesla Model S. Stronger fling velocity.",
                BodySprite = "car_models", DoorSprite = "",
                Mass = 0.95f, LaunchSpeed = 7.25f, FlapImpulse = 6.02f, GlideLift = 2.6f,
                BatteryMax = 1.55f, BatteryDrain = 0.13f, Bounce = 0.06f, GroundSpeed = 2.7f,
                Tint = Color.white, CoinCost = 150
            },
            new CarStats
            {
                Id = 2, Name = "Model X", Blurb = "Pearl Tesla Model X SUV. Stronger flap lift.",
                BodySprite = "car_modelx", DoorSprite = "",
                Mass = 1.1f, LaunchSpeed = 6.3f, FlapImpulse = 6.86f, GlideLift = 2.7f,
                BatteryMax = 1.75f, BatteryDrain = 0.11f, Bounce = 0.08f, GroundSpeed = 2.3f,
                Tint = Color.white, CoinCost = 350
            },
            new CarStats
            {
                Id = 3, Name = "Cybercab", Blurb = "Champagne-gold Tesla Cybercab. Nimble air control, big battery.",
                BodySprite = "car_cybercab", DoorSprite = "",
                Mass = 0.85f, LaunchSpeed = 6.7f, FlapImpulse = 6.44f, GlideLift = 3.1f,
                BatteryMax = 2.1f, BatteryDrain = 0.09f, Bounce = 0.07f, GroundSpeed = 2.9f,
                Tint = Color.white, CoinCost = 600
            },
            new CarStats
            {
                Id = 4, Name = "Cybertruck", Blurb = "Stainless Tesla Cybertruck. Heavy momentum, rugged bounce.",
                BodySprite = "car_cybertruck", DoorSprite = "",
                Mass = 1.4f, LaunchSpeed = 6.1f, FlapImpulse = 5.60f, GlideLift = 2.2f,
                BatteryMax = 1.9f, BatteryDrain = 0.10f, Bounce = 0.22f, GroundSpeed = 2.05f,
                Tint = Color.white, CoinCost = 900
            },
            new CarStats
            {
                Id = 5, Name = "Starship", Blurb = "Stainless Starship. Raptor retro-thrusters, huge battery.",
                BodySprite = "car_starship", DoorSprite = "",
                Mass = 1.15f, LaunchSpeed = 6.6f, FlapImpulse = 7.56f, GlideLift = 2.5f,
                BatteryMax = 2.6f, BatteryDrain = 0.09f, Bounce = 0.05f, GroundSpeed = 2.2f,
                Tint = Color.white, CoinCost = 1400, Thruster = true
            }
        };

        public static CarStats Get(int id) => All[Mathf.Clamp(id, 0, All.Length - 1)];
    }
}
