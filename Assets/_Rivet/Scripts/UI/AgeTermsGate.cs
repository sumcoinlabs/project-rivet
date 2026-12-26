// First-launch Terms checkbox + pre-checked "I am 16 or older" confirmation.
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
        private Toggle terms;
        private Toggle ageSixteen;
        private Button continueBtn;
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
                "Original physics puzzler. Please confirm the Terms of Service & Privacy Policy before play.",
                font, 22, TextAnchor.MiddleCenter, new Vector2(0f, 160f), new Vector2(760f, 90f),
                RivetUI.Silver);

            terms = RivetUI.ToggleRow(card, font, "I agree to the Terms of Service & Privacy Policy",
                new Vector2(0f, 50f));
            ageSixteen = RivetUI.ToggleRow(card, font, "I am 16 or older", new Vector2(0f, -20f));
            ageSixteen.isOn = true;
            terms.onValueChanged.AddListener(_ => Refresh());

            continueBtn = RivetUI.TextButton(card, font, "CONTINUE", new Vector2(0f, -140f), new Vector2(280f, 64f),
                RivetUI.ElectricBlue);
            continueBtn.onClick.AddListener(Submit);
            Refresh();
        }

        public void Show(bool show)
        {
            if (root != null) root.SetActive(show);
        }

        private void Refresh()
        {
            if (continueBtn != null) continueBtn.interactable = terms != null && terms.isOn;
        }

        private void Submit()
        {
            if (terms == null || !terms.isOn) return;
            bool sixteenOrOlder = ageSixteen == null || ageSixteen.isOn;
            SaveData.AcceptTerms(sixteenOrOlder);
            Show(false);
            onDone?.Invoke();
        }
    }
}
