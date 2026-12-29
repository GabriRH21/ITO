using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class ListaJugadoresUI : MonoBehaviour
    {
        [SerializeField, InspectorName("PlayersContainer")]
        private Transform playersContainer;

        [SerializeField, InspectorName("PlayerInfo")]
        [Tooltip("Prefab del proyecto o el PlayerInfo de ejemplo dentro de PlayersContainer.")]
        private GameObject playerInfo;

        private sealed class Vista
        {
            public GameObject raiz;
            public TMP_Text nombre;
            public Image color;
            public Transform check;
        }

        private readonly List<Vista> vistas = new List<Vista>(12);
        private bool preparada;

        private Vista Leer(GameObject objeto)
        {
            var nombre = objeto.transform.Find("Name")?.GetComponent<TMP_Text>();
            var color = objeto.transform.Find("Color")?.GetComponent<Image>();
            if (nombre == null || color == null)
            {
                Debug.LogError("PlayerInfo necesita los hijos directos Name (TMP) y Color (Image).", objeto);
                return null;
            }
            return new Vista {
                raiz = objeto, nombre = nombre, color = color,
                check = objeto.transform.Find("Color/Check") ?? objeto.transform.Find("Check")
            };
        }

        private bool Preparar()
        {
            if (playersContainer == null || playerInfo == null || playerInfo.transform == playersContainer ||
                playersContainer.IsChildOf(playerInfo.transform))
            {
                Debug.LogError("Asigna PlayersContainer y PlayerInfo en ListaJugadoresUI.", this);
                return false;
            }
            var plantilla = Leer(playerInfo);
            if (plantilla == null) return false;

            // Reutiliza el ejemplo de la escena, incluso si se asignó el prefab de Project.
            if (playerInfo.transform.parent == playersContainer)
                vistas.Add(plantilla);
            else
            {
                var ejemplo = playersContainer.Find("PlayerInfo");
                if (ejemplo != null)
                {
                    var vista = Leer(ejemplo.gameObject);
                    if (vista == null) return false;
                    vistas.Add(vista);
                }
            }
            preparada = true;
            return true;
        }

        private static Color RGB(int rgb) => new Color(
            ((rgb >> 16) & 255)/255f, ((rgb >> 8) & 255)/255f, (rgb & 255)/255f, 1f);

        private static readonly Color[] tonos = {
            RGB(0xFF686C), RGB(0x59B4FB), RGB(0x62DC92), RGB(0xB18BFA),
            RGB(0xFFD365), RGB(0xFF995A), RGB(0xFE82A4), RGB(0x52D5CD),
            RGB(0xAFDA61), RGB(0x809EFE), RGB(0xD4A06B), RGB(0xED80D4)
        };

        public static Color ColorDe(PlayerView jugador)
        {
            int i = jugador.ColorIndex;
            return tonos[i >= 0 && i < tonos.Length ? i : 0];
        }

        public static Color ColorDe(PlayerView[] jugadores, string id)
        {
            for (int i=0; i<jugadores.Length; i++)
                if (jugadores[i].Id == id) return ColorDe(jugadores[i]);
            return Color.white;
        }

        public void Pintar(PlayerView[] jugadores)
        {
            if (!preparada && !Preparar()) return;
            int cantidad = jugadores?.Length ?? 0;
            while (vistas.Count < cantidad)
            {
                var copia = Instantiate(playerInfo, playersContainer, false);
                var vista = Leer(copia);
                if (vista == null)
                {
                    Destroy(copia);
                    return;
                }
                vistas.Add(vista);
            }

            for (int i = 0; i < vistas.Count; i++)
            {
                var vista = vistas[i];
                var jugador = i < cantidad ? jugadores[i] : null;
                if (jugador == null)
                {
                    vista.raiz.SetActive(false);
                    continue;
                }

                vista.color.color = ColorDe(jugador);
                vista.nombre.richText = false;
                string marca = "";
                if (vista.check != null)
                    vista.check.gameObject.SetActive(jugador.HasPlaced);
                else if (jugador.HasPlaced)
                    marca = vista.nombre.font != null && vista.nombre.font.HasCharacter('✓') ? "✓ " : "[x] ";

                vista.nombre.text = marca + jugador.Name;
                if (!vista.raiz.activeSelf) vista.raiz.SetActive(true);
            }
        }
    }
}
