using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class CartaUI : MonoBehaviour
    {
        [SerializeField, InspectorName("Interrogacion")] private Image interrogacion;
        [SerializeField, InspectorName("Answer")] private TextMeshProUGUI answer;
        [SerializeField, InspectorName("Autor")] private TextMeshProUGUI autor;
        [SerializeField, InspectorName("Number")] private TextMeshProUGUI number;
        public bool Configurada => interrogacion != null && answer != null && autor != null;

        public void Pintar(CardView carta, bool revelar)
        {
            answer.richText = autor.richText = false;
            answer.text = carta.Answer;
            autor.text = carta.PlayerName;
            interrogacion.enabled = revelar ? false : true;
            number.text = revelar ? carta.Number.ToString() : "";
        }
    }
}
