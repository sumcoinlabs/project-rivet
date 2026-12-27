// First-launch gate: a single pre-checked "I am 16 or older" checkbox (can be unchecked),
// with the Terms of Service & Privacy Policy notice shown directly below it.
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRivet
{
    public sealed class AgeTermsGate : MonoBehaviour
    {
        private RectTransform gateCard;
        public void FitToCanvas(float fit)
        {
            if (gateCard != null) gateCard.localScale = new Vector3(fit, fit, 1f);
        }

        private GameObject root;
        private Toggle ageSixteen;
        private System.Action onDone;

        public bool Visible => root != null && root.activeSelf;

        public void Build(Transform canvas, Font font, System.Action completed)
        {
            onDone = completed;
            root = RivetUI.Panel(canvas, "Age Terms Gate", RivetUI.ObsidianDeep);
            RectTransform card = RivetUI.StretchCard(root.transform, "Gate Card");
            gateCard = card;
            RivetUI.Label(card, "Title", "FLAP N CHARGE", font, 42, TextAnchor.MiddleCenter,
                new Vector2(0f, 240f), new Vector2(780f, 60f), RivetUI.Snow);
            RivetUI.Label(card, "Body",
                "Original physics puzzler. Please confirm your age before play.",
                font, 22, TextAnchor.MiddleCenter, new Vector2(0f, 160f), new Vector2(760f, 90f),
                RivetUI.Silver);

            ageSixteen = RivetUI.ToggleRow(card, font, "I am 16 or older", new Vector2(0f, 40f));
            ageSixteen.isOn = true;

            RivetUI.Label(card, "Terms Notice",
                "By tapping CONTINUE, you agree to the Terms of Service & Privacy Policy.",
                font, 20, TextAnchor.MiddleCenter, new Vector2(0f, -30f), new Vector2(760f, 60f),
                RivetUI.Silver);

            Button continueBtn = RivetUI.TextButton(card, font, "CONTINUE", new Vector2(0f, -140f), new Vector2(280f, 64f),
                RivetUI.ElectricBlue);
            continueBtn.onClick.AddListener(Submit);
        }

        public void Show(bool show)
        {
            if (root != null) root.SetActive(show);
        }

        private void Submit()
        {
            bool sixteenOrOlder = ageSixteen == null || ageSixteen.isOn;
            SaveData.AcceptTerms(sixteenOrOlder);
            Show(false);
            onDone?.Invoke();
        }
    }
}
