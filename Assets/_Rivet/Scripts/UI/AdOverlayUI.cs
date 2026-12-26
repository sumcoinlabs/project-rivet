// Clearly labeled TEST interstitial and rewarded overlays. No real ad SDK.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRivet
{
    public sealed class AdOverlayUI : MonoBehaviour
    {
        private GameObject root;
        private Text title;
        private Text body;
        private Text timer;
        private Button closeBtn;
        private Font font;
        private Action interstitialDone;
        private Action<bool> rewardedDone;
        private float remain;
        private bool rewarded;
        private bool watching;

        public bool Visible => root != null && root.activeSelf;

        public void Build(Transform canvas, Font uiFont)
        {
            font = uiFont;
            root = RivetUI.Panel(canvas, "Ad Overlay", new Color(0.02f, 0.02f, 0.04f, 0.92f));
            RectTransform card = RivetUI.StretchCard(root.transform, "Ad Card");
            title = RivetUI.Label(card, "Ad Title", "TEST INTERSTITIAL AD", font, 34, TextAnchor.MiddleCenter,
                new Vector2(0f, 150f), new Vector2(720f, 50f), new Color(1f, 0.85f, 0.3f));
            body = RivetUI.Label(card, "Ad Body", "Simulated ad. Replace SimulatedAdService for production.",
                font, 22, TextAnchor.MiddleCenter, new Vector2(0f, 50f), new Vector2(700f, 90f), Color.white);
            timer = RivetUI.Label(card, "Ad Timer", "3", font, 48, TextAnchor.MiddleCenter,
                new Vector2(0f, -30f), new Vector2(200f, 70f), Color.white);
            closeBtn = RivetUI.TextButton(card, font, "CLOSE", new Vector2(0f, -150f), new Vector2(240f, 60f),
                new Color(0.25f, 0.45f, 0.85f));
            closeBtn.onClick.AddListener(Close);
            root.SetActive(false);
        }

        public void ShowInterstitial(Action onClosed)
        {
            interstitialDone = onClosed;
            rewardedDone = null;
            rewarded = false;
            watching = true;
            remain = 3f;
            title.text = "TEST INTERSTITIAL AD";
            body.text = "Simulated interstitial between levels. Labeled TEST — not a live network ad.";
            closeBtn.interactable = false;
            closeBtn.GetComponentInChildren<Text>().text = "PLEASE WAIT";
            root.SetActive(true);
        }

        public void ShowRewarded(RewardedPlacement placement, bool childDirected, Action<bool> onComplete)
        {
            rewardedDone = onComplete;
            interstitialDone = null;
            rewarded = true;
            watching = true;
            remain = 3.2f;
            title.text = "TEST REWARDED AD";
            string npa = childDirected ? " Non-personalized / child-directed mode." : "";
            body.text = "Watch this TEST rewarded ad for: " + PlacementLabel(placement) + "." + npa;
            closeBtn.interactable = false;
            closeBtn.GetComponentInChildren<Text>().text = "WATCHING…";
            root.SetActive(true);
        }

        private void Update()
        {
            if (!watching || root == null || !root.activeSelf) return;
            remain -= Time.unscaledDeltaTime;
            timer.text = Mathf.CeilToInt(Mathf.Max(0f, remain)).ToString();
            if (remain <= 0f)
            {
                watching = false;
                closeBtn.interactable = true;
                closeBtn.GetComponentInChildren<Text>().text = rewarded ? "CLAIM REWARD" : "CLOSE";
                timer.text = "READY";
            }
        }

        private void Close()
        {
            if (watching) return;
            root.SetActive(false);
            if (rewarded) rewardedDone?.Invoke(true);
            else interstitialDone?.Invoke();
            rewardedDone = null;
            interstitialDone = null;
        }

        private static string PlacementLabel(RewardedPlacement placement)
        {
            switch (placement)
            {
                case RewardedPlacement.ExtraWingCharge: return "Extra Wing Charge / Super-Flap";
                case RewardedPlacement.SkipLevel: return "Skip Level";
                case RewardedPlacement.TrajectoryHint: return "Optimal Trajectory Hint";
                default: return "Unlock Car Skin";
            }
        }
    }
}
