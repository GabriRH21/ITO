using TMPro;
using UnityEngine.EventSystems;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class CardUI : MonoBehaviour, IPointerClickHandler
    {
        [UnityEngine.Serialization.FormerlySerializedAs("interrogacion")]
        [SerializeField, InspectorName("Number")] private TMP_Text numberLabel;
        [SerializeField, InspectorName("Answer")] private TMP_Text Answer;
        [UnityEngine.Serialization.FormerlySerializedAs("autor")]
        [SerializeField, InspectorName("Author")] private TMP_Text author;
        [UnityEngine.Serialization.FormerlySerializedAs("fondo")]
        [SerializeField, InspectorName("Card Background")] private Image background;
        [SerializeField, InspectorName("Question Image")] private Image questionMark;
        private string playerId;
        internal event System.Action<string> Clicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging)
                Clicked?.Invoke(playerId);
        }

        public bool IsConfigured => numberLabel != null && Answer != null && author != null;

        public void Render(CardView card, bool reveal, Color color)
        {
            Render(card, reveal);
            if (background != null) background.color = color;
        }

        public void Render(CardView card, bool reveal)
        {
            playerId = card.PlayerId;
            if (background != null) background.raycastTarget = true;
            Answer.overflowMode = TextOverflowModes.Ellipsis;
            Answer.richText = author.richText = false;
            Answer.text = card.Answer;
            author.text = card.PlayerName;
            numberLabel.text = reveal ? card.Number.ToString() : "";
            if (questionMark != null) questionMark.gameObject.SetActive(!reveal);
        }
    }
}
