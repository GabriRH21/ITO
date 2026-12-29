using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    [DisallowMultipleComponent]
    public sealed class AddCardButtonUI : MonoBehaviour
    {
        [Header("Slot")]
        [SerializeField] private Image plusImage;
        [SerializeField] private Color defaultColor = new Color(.13f,.13f,.13f,1f);
        [SerializeField] private Color checkTint = Color.white;
        [SerializeField] private Button AddButton;
        [Header("Proposal")]
        [SerializeField] private GameObject proposalIndicator;
        [SerializeField] private Image bubbleBackground;
        [SerializeField] private Image bubbleBorder;
        [SerializeField] private TMP_Text playerName;
        [SerializeField] private Image backCard;
        [SerializeField] private Image cardFill;
        [SerializeField] private Image faceImage;
        [Header("Votes")]
        [SerializeField] private GameObject voteCounter;
        [SerializeField] private Image voteBackground;
        [SerializeField] private TMP_Text voteText;
        [SerializeField] private bool showZeroVotes;
        [SerializeField, Range(0f,1f)] private float whiteBlend = .82f;
        private Sprite originalPlus;

        private void Reset() => ResolveReferences();

        private void ResolveReferences()
        {
            if (plusImage == null) plusImage = transform.Find("PlusButton")?.GetComponent<Image>();
            if (proposalIndicator == null)
                proposalIndicator = (transform.Find("proposalIndicator") ?? transform.Find("ProposalIndicator"))?.gameObject;
            if (proposalIndicator != null)
            {
                var root = proposalIndicator.transform;
                if (bubbleBackground == null) bubbleBackground = root.Find("background")?.GetComponent<Image>();
                if (bubbleBorder == null) bubbleBorder = root.Find("background/border")?.GetComponent<Image>();
                if (playerName == null) playerName = root.Find("Name")?.GetComponent<TMP_Text>();
                if (backCard == null) backCard = root.Find("Logo/BackCard")?.GetComponent<Image>();
                if (cardFill == null) cardFill = root.Find("Logo/Card/Background")?.GetComponent<Image>();
                if (cardFill == null) cardFill = root.Find("Logo/Card")?.GetComponent<Image>();
                if (faceImage == null) faceImage = root.Find("Logo/Card/Image")?.GetComponent<Image>();
            }
            if (voteCounter == null) voteCounter = transform.Find("VoteCounter")?.gameObject;
            if (voteCounter != null)
            {
                if (voteBackground == null) voteBackground = voteCounter.transform.Find("Background")?.GetComponent<Image>();
                if (voteText == null) voteText = voteCounter.transform.Find("votes")?.GetComponent<TMP_Text>();
            }
        }

        internal void Initialize(Button button)
        {
            ResolveReferences();
            if (plusImage == null) plusImage = button.image;
            if (plusImage != null)
            {
                originalPlus = plusImage.sprite;
                plusImage.raycastTarget = true;
                button.targetGraphic = plusImage;
                // Keep the author's color visible even once the local vote is locked.
                button.transition = Selectable.Transition.None;
            }
            if (proposalIndicator == null || voteCounter == null || plusImage == null ||
                playerName == null || bubbleBackground == null || bubbleBorder == null ||
                cardFill == null || faceImage == null || voteText == null || voteBackground == null)
                Debug.LogWarning("Revisa los campos de AddCardButtonUI en la raíz de AddCardButton.",this);
            foreach (var group in new[] { proposalIndicator, voteCounter })
            {
                if (group == null) continue;
                foreach (var graphic in group.GetComponentsInChildren<Graphic>(true))
                    graphic.raycastTarget = false;
                group.SetActive(false);
            }
            if (playerName != null) playerName.richText = false;
        }

        internal void Render(bool voting, bool available, bool selected, int count,
            PlayerView proposer, Sprite face, Sprite plus, Sprite check, Color selectionColor)
        {
            bool proposed = voting && proposer != null;
            bool marked = voting && selected && available;
            Color accent = proposed ? PlayerListUI.GetColor(proposer) : defaultColor;
            if (plusImage != null)
            {
                plusImage.overrideSprite = marked && check != null ? check : (plus != null ? plus : originalPlus);
                plusImage.color = marked ? (check != null ? checkTint : selectionColor) :
                    voting && !available ? Color.Lerp(defaultColor,Color.white,.68f) : accent;
            }

            if (proposalIndicator != null) proposalIndicator.SetActive(proposed);
            if (proposed)
            {
                if (playerName != null)
                {
                    playerName.text = proposer.Name;
                    playerName.color = defaultColor;
                }
                if (bubbleBackground != null) bubbleBackground.color = Color.Lerp(accent, Color.white, whiteBlend);
                if (bubbleBorder != null) bubbleBorder.color = accent;
                if (backCard != null) backCard.color = Color.Lerp(accent, Color.white, .65f);
                if (cardFill != null) cardFill.color = accent;
                if (faceImage != null)
                {
                    faceImage.sprite = face;
                    faceImage.enabled = face != null;
                    faceImage.color = Color.black;
                }
            }

            bool showCount = voting && available && (count > 0 || showZeroVotes);
            if (voteCounter != null) voteCounter.SetActive(showCount);
            if (!showCount) return;
            Color tint = marked ? selectionColor : accent;
            if (voteBackground != null) voteBackground.color = Color.Lerp(tint, Color.white, whiteBlend);
            if (voteText != null)
            {
                voteText.text = count == 1 ? "1 voto" : count + " votos";
                voteText.color = Color.Lerp(tint, Color.black, .5f);
            }
        }

        public Button GetButton() {
            return AddButton;
        }
    }
}
