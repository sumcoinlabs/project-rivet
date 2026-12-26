// First-launch Terms checkbox + 13+ / Under 13 age confirmation.
using UnityEngine;
using UnityEngine.UI;

namespace ProjectRivet
{
    public sealed class AgeTermsGate : MonoBehaviour
    {
        private GameObject root;
        private Toggle terms;
        private Toggle ageAdult;
        private Toggle ageChild;
        private Button continueBtn;
        private System.Action onDone;

        public bool Visible => root != null && root.activeSelf;

        public void Build(Transform canvas, Font font, System.Action completed)
        {
            onDone = completed;
            root = RivetUI.Panel(canvas, "Age Terms Gate", new Color(0.03f, 0.06f, 0.12f, 0.94f));
            RectTransform card = RivetUI.StretchCard(root.transform, "Gate Card");
            RivetUI.Label(card, "Title", "FLAP N CHARGE", font, 42, TextAnchor.MiddleCenter,
                new Vector2(0f, 240f), new Vector2(780f, 60f), Color.white);
            RivetUI.Label(card, "Body",
                "Original physics puzzler. Please confirm the Terms of Service & Privacy Policy and your age group before play.",
                font, 22, TextAnchor.MiddleCenter, new Vector2(0f, 160f), new Vector2(760f, 90f),
                new Color(0.75f, 0.9f, 1f));

            terms = RivetUI.ToggleRow(card, font, "I agree to the Terms of Service & Privacy Policy",
                new Vector2(0f, 50f));
            RivetUI.Label(card, "AgePrompt", "Age confirmation", font, 22, TextAnchor.MiddleCenter,
                new Vector2(0f, -20f), new Vector2(700f, 36f), Color.white);
            ageAdult = RivetUI.ToggleRow(card, font, "I am 13 or older", new Vector2(0f, -80f));
            ageChild = RivetUI.ToggleRow(card, font, "I am under 13", new Vector2(0f, -140f));
            ageAdult.onValueChanged.AddListener(on => { if (on) ageChild.isOn = false; Refresh(); });
            ageChild.onValueChanged.AddListener(on => { if (on) ageAdult.isOn = false; Refresh(); });
            terms.onValueChanged.AddListener(_ => Refresh());

            continueBtn = RivetUI.TextButton(card, font, "CONTINUE", new Vector2(0f, -230f), new Vector2(280f, 64f),
                new Color(0.15f, 0.72f, 0.62f));
            continueBtn.onClick.AddListener(Submit);
            Refresh();
        }

        public void Show(bool show)
        {
            if (root != null) root.SetActive(show);
        }

        private void Refresh()
        {
            bool agePicked = (ageAdult != null && ageAdult.isOn) || (ageChild != null && ageChild.isOn);
            if (continueBtn != null) continueBtn.interactable = terms != null && terms.isOn && agePicked;
        }

        private void Submit()
        {
            if (terms == null || !terms.isOn) return;
            if (!ageAdult.isOn && !ageChild.isOn) return;
            SaveData.AcceptTerms(ageChild.isOn);
            Show(false);
            onDone?.Invoke();
        }
    }
}
