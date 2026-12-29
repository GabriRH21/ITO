using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    [DisallowMultipleComponent]
    public sealed class InfoCardToolbox : MonoBehaviour
    {
        [Header("Panel")]
        [SerializeField] private Image background;
        [SerializeField] private Image border;
        [SerializeField] private TMP_Text playerName;
        [SerializeField] private TMP_Text answerText;
        [SerializeField] private TMP_Text numberText;
        [SerializeField] private GameObject padlockImage;
        [SerializeField] private Button closeButton;
        [Header("Logo")]
        [SerializeField] private Image backCard;
        [SerializeField] private Image card;
        [SerializeField] private Image faceImage;
        [Header("Appearance")]
        [SerializeField, Range(0f,1f)] private float whiteBlend = 0.88f;
        [SerializeField, Range(0f,1f)] private float overlayOpacity = 0.60f;

        private void Reset() => ResolveReferences();

        private void ResolveReferences()
        {
            if (background == null) background = transform.Find("Background")?.GetComponent<Image>();
            if (border == null) border = transform.Find("Border")?.GetComponent<Image>();
            if (playerName == null) playerName = transform.Find("Name")?.GetComponent<TMP_Text>();
            if (answerText == null) answerText = transform.Find("AnswerText")?.GetComponent<TMP_Text>();
            if (numberText == null) numberText = transform.Find("NumberText")?.GetComponent<TMP_Text>();
            if (padlockImage == null) padlockImage = transform.Find("padlockImage")?.gameObject;
            if (closeButton == null) closeButton = transform.Find("CloseButton")?.GetComponent<Button>();
            if (backCard == null) backCard = transform.Find("Logo/BackCard")?.GetComponent<Image>();
            if (card == null) card = transform.Find("Logo/Card")?.GetComponent<Image>();
            if (faceImage == null) faceImage = transform.Find("Logo/Card/faceImage")?.GetComponent<Image>();
        }

        internal bool Initialize(Image dimmer, UnityEngine.Events.UnityAction close)
        {
            ResolveReferences();
            if (closeButton == null)
            {
                var icon = transform.Find("CloseButton")?.GetComponent<Image>();
                if (icon != null)
                {
                    closeButton = icon.gameObject.AddComponent<Button>();
                    closeButton.targetGraphic = icon;
                }
            }
            if (background == null || border == null || card == null || faceImage == null ||
                playerName == null || answerText == null || numberText == null ||
                padlockImage == null || closeButton == null)
            {
                Debug.LogError("Revisa las referencias de InfoCardToolbox en el prefab.", this);
                return false;
            }
            dimmer.color = new Color(0, 0, 0, overlayOpacity);
            background.raycastTarget = true;
            if (closeButton.targetGraphic != null) closeButton.targetGraphic.raycastTarget = true;
            closeButton.onClick.AddListener(close);
            playerName.richText = answerText.richText = numberText.richText = false;
            answerText.overflowMode = TextOverflowModes.Overflow;
            answerText.enableAutoSizing = true;
            return true;
        }

        internal void Render(CardView data, PlayerView player, Sprite face, bool results)
        {
            var color = PlayerListUI.GetColor(player);
            background.color = Color.Lerp(color, Color.white, whiteBlend);
            border.color = card.color = color;
            if (backCard != null) backCard.color = Color.Lerp(color, Color.white, 0.65f);
            faceImage.enabled = face != null;
            faceImage.sprite = face;
            faceImage.color = Color.black;
            playerName.text = player.Name;
            answerText.text = data.Answer;
            bool revealed = results && data.Number >= 1 && data.Number <= 100;
            padlockImage.SetActive(!revealed);
            numberText.text = revealed ? data.Number.ToString() : "Número oculto";
        }
    }
}
