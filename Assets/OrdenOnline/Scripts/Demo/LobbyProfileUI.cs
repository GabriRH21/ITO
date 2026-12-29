using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class LobbyProfileUI : MonoBehaviour
    {
        [SerializeField] private Image backGround, border, cardBack, card, cardBorder, face;
        [SerializeField] private TMP_Text lobbyPlayerName;
        [SerializeField] private GameObject crown;
        [UnityEngine.Serialization.FormerlySerializedAs("mezclaConBlanco")]
        [SerializeField, Range(0f,1f)] private float whiteBlend = 0.78f;

        // Resolve references when the component is added in the editor.
        private void Reset()
        {
            backGround = transform.GetComponent<Image>();
            border = transform.Find("Border")?.GetComponent<Image>();
            cardBack = transform.Find("CardBack")?.GetComponent<Image>();
            card = transform.Find("CardBack/Card")?.GetComponent<Image>();
            cardBorder = transform.Find("CardBack/CardBorder")?.GetComponent<Image>();
            face = transform.Find("CardBack/CardBorder/face")?.GetComponent<Image>();
            lobbyPlayerName = transform.Find("LobbyPlayerName")?.GetComponent<TMP_Text>();
            crown = transform.Find("Crown")?.gameObject;
        }

        internal bool IsReady => backGround != null && border != null && card != null &&
            face != null && lobbyPlayerName != null && crown != null;

        internal void Render(PlayerView player, Sprite expression)
        {
            var color = PlayerListUI.GetColor(player);
            border.color = card.color = color;
            backGround.color = Color.Lerp(color, Color.white, whiteBlend);
            if (cardBack != null) cardBack.color = Color.Lerp(color, Color.white, 0.65f);
            if (cardBorder != null) cardBorder.color = Color.black;
            face.sprite = expression;
            face.color = Color.black;
            lobbyPlayerName.richText = false;
            lobbyPlayerName.text = player.Name;
            crown.SetActive(player.IsHost);
        }
    }
}
