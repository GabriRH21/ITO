using System.Collections.Generic;
using UnityEngine;

namespace OrdenOnline
{
    // PlayersContainer debe contener exclusivamente perfiles y puestos vacíos.
    public sealed class LobbyUI : MonoBehaviour
    {
        [SerializeField] private LobbyPerfilUI lobbyPrefab;
        [SerializeField] private GameObject emptyPlayer;
        [SerializeField] private Sprite[] caras = new Sprite[HostRoom.MaxPlayers];

        private readonly List<LobbyPerfilUI> perfiles = new List<LobbyPerfilUI>();
        private readonly List<GameObject> huecos = new List<GameObject>();
        private bool preparado;

        private bool Preparar()
        {
            if (lobbyPrefab == null || !lobbyPrefab.Listo || emptyPlayer == null ||
                emptyPlayer == gameObject || lobbyPrefab.gameObject == emptyPlayer)
            {
                Debug.LogError("LobbyUI: revisa LobbyPrefab, sus imágenes, nombre, corona y EmptyPlayer.", this);
                return false;
            }
            if (caras == null || caras.Length != HostRoom.MaxPlayers ||
                System.Array.Exists(caras, c => c == null))
            {
                Debug.LogError("LobbyUI: asigna las 12 caras del atlas en orden.", this);
                return false;
            }
            perfiles.Clear();
            huecos.Clear();
            for (int i = 0; i < transform.childCount; i++)
            {
                var hijo = transform.GetChild(i);
                var perfil = hijo.GetComponent<LobbyPerfilUI>();
                if (perfil != null && perfil.Listo) perfiles.Add(perfil);
                else if (perfil == null && (hijo.gameObject == emptyPlayer || hijo.name.StartsWith("EmptyPlayer")))
                    huecos.Add(hijo.gameObject);
                else
                {
                    Debug.LogError("PlayersContainer: revisa este hijo. Debe ser EmptyPlayer o tener LobbyPerfilUI configurado.", hijo.gameObject);
                    return false;
                }
            }
            preparado = true;
            return true;
        }

        public void Pintar(PlayerView[] jugadores)
        {
            if (!preparado && !Preparar()) return;
            int n = System.Math.Min(jugadores?.Length ?? 0, HostRoom.MaxPlayers);
            int libres = HostRoom.MaxPlayers - n;
            while (perfiles.Count < n) perfiles.Add(Instantiate(lobbyPrefab, transform, false));
            while (huecos.Count < libres) huecos.Add(Instantiate(emptyPlayer, transform, false));

            for (int i = 0; i < perfiles.Count; i++)
            {
                var perfil = perfiles[i];
                perfil.gameObject.SetActive(i < n);
                if (i >= n) continue;
                var jugador = jugadores[i];
                int cara = jugador.FaceIndex;
                perfil.Pintar(jugador, caras[cara >= 0 && cara < caras.Length ? cara : 0]);
                perfil.transform.SetSiblingIndex(i);
            }
            for (int i = 0; i < huecos.Count; i++)
            {
                huecos[i].SetActive(i < libres);
                if (i < libres) huecos[i].transform.SetSiblingIndex(n + i);
            }
        }
    }
}
