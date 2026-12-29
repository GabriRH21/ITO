using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class LobbyPerfilUI : MonoBehaviour
    {
        [SerializeField] private Image backGround, border, cardBack, card, cardBorder, face;
        [SerializeField] private TMP_Text lobbyPlayerName;
        [SerializeField] private GameObject crown;
        [SerializeField, Range(0f,1f)] private float mezclaConBlanco = 0.78f;

        // Unity llama a Reset al añadir el componente en el editor.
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

        internal bool Listo => backGround != null && border != null && card != null &&
            face != null && lobbyPlayerName != null && crown != null;

        internal void Pintar(PlayerView jugador, Sprite expresion)
        {
            var color = ListaJugadoresUI.ColorDe(jugador);
            border.color = card.color = color;
            backGround.color = Color.Lerp(color, Color.white, mezclaConBlanco);
            if (cardBack != null) cardBack.color = Color.Lerp(color, Color.white, 0.65f);
            if (cardBorder != null) cardBorder.color = Color.black;
            face.sprite = expresion;
            face.color = Color.black;
            lobbyPlayerName.richText = false;
            lobbyPlayerName.text = jugador.Name;
            crown.SetActive(jugador.IsHost);
        }
    }
}
