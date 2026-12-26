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
            var nombre = objeto.GetComponent<PlayerInfoData>().GetName();
            var color = objeto.GetComponent<PlayerInfoData>().GetColor();
            if (nombre == null || color == null)
            {
                Debug.LogError("PlayerInfo necesita los hijos directos Name (TMP) y Color (Image).", objeto);
                return null;
            }
            return new Vista {
                raiz = objeto, nombre = nombre, color = color,
                check = objeto.GetComponent<PlayerInfoData>().GetCheck()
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
            RGB(0xF59C91), RGB(0x92C6F5), RGB(0x92DAB9), RGB(0xCCAEF2),
            RGB(0xF6D778), RGB(0xF1A6CE), RGB(0x80D6DC), RGB(0xFFBB84),
            RGB(0xB6D987), RGB(0xA6ACF0), RGB(0xDBAF93), RGB(0xE994AF)
        };

        // HostRoom envía Players en el mismo orden a todos. El orden de Board sí cambia.
        private static Color Tono(int i) => tonos[i % tonos.Length];

        public static Color ColorDe(PlayerView[] jugadores, string id)
        {
            for (int i=0; i<jugadores.Length; i++)
                if (jugadores[i].Id == id) return Tono(i);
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

                vista.color.color = Tono(i);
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
