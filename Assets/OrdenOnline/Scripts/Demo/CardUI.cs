using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class CardUI : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("interrogacion")]
        [SerializeField, InspectorName("Number")] private TMP_Text numberLabel;
        [SerializeField, InspectorName("Answer")] private TMP_Text Answer;
        [UnityEngine.Serialization.FormerlySerializedAs("autor")]
        [SerializeField, InspectorName("Author")] private TMP_Text author;
        [UnityEngine.Serialization.FormerlySerializedAs("fondo")]
        [SerializeField, InspectorName("Card Background")] private Image background;
        [SerializeField, InspectorName("Question Image")] private Image questionMark;
        public bool IsConfigured => numberLabel != null && Answer != null && author != null;

        public void Render(CardView card, bool reveal, Color color)
        {
            Render(card, reveal);
            if (background != null) background.color = color;
        }

        public void Render(CardView card, bool reveal)
        {
            Answer.richText = author.richText = false;
            Answer.text = card.Answer;
            author.text = card.PlayerName;
            numberLabel.text = reveal ? card.Number.ToString() : "";
            questionMark.gameObject.SetActive(!reveal);
        }
    }
}
