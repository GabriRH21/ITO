using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class CartaUI : MonoBehaviour
    {
        [SerializeField, InspectorName("interrogacion")] private TMP_Text interrogacion;
        [SerializeField, InspectorName("Answer")] private TMP_Text Answer;
        [SerializeField, InspectorName("autor")] private TMP_Text autor;
        [SerializeField, InspectorName("Fondo de la carta")] private Image fondo;
        public bool Configurada => interrogacion != null && Answer != null && autor != null;

        public void Pintar(CardView carta, bool revelar, Color color)
        {
            Pintar(carta, revelar);
            if (fondo != null) fondo.color = color;
        }

        public void Pintar(CardView carta, bool revelar)
        {
            Answer.richText = autor.richText = false;
            Answer.text = carta.Answer;
            autor.text = carta.PlayerName;
            interrogacion.text = revelar ? carta.Number.ToString() : "?";
        }
    }
}
