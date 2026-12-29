using System.Collections.Generic;
using UnityEngine;

namespace OrdenOnline
{
    // PlayersContainer holds only profiles and empty slots.
    public sealed class LobbyUI : MonoBehaviour
    {
        [SerializeField] private LobbyProfileUI lobbyPrefab;
        [SerializeField] private GameObject emptyPlayer;
        [UnityEngine.Serialization.FormerlySerializedAs("caras")]
        [SerializeField] private Sprite[] faces = new Sprite[HostRoom.MaxPlayers];

        private readonly List<LobbyProfileUI> profiles = new List<LobbyProfileUI>();
        private readonly List<GameObject> slots = new List<GameObject>();
        private bool initialized;

        internal Sprite GetFace(int index) =>
            faces != null && index >= 0 && index < faces.Length ? faces[index] : null;

        private bool Initialize()
        {
            if (lobbyPrefab == null || !lobbyPrefab.IsReady || emptyPlayer == null ||
                emptyPlayer == gameObject || lobbyPrefab.gameObject == emptyPlayer)
            {
                Debug.LogError("LobbyUI: revisa LobbyPrefab, sus imágenes, nombre, corona y EmptyPlayer.", this);
                return false;
            }
            if (faces == null || faces.Length != HostRoom.MaxPlayers ||
                System.Array.Exists(faces, c => c == null))
            {
                Debug.LogError("LobbyUI: asigna las 12 caras del atlas en orden.", this);
                return false;
            }
            profiles.Clear();
            slots.Clear();
            for (int i = 0; i < transform.childCount; i++)
            {
                var child = transform.GetChild(i);
                var profile = child.GetComponent<LobbyProfileUI>();
                if (profile != null && profile.IsReady) profiles.Add(profile);
                else if (profile == null && (child.gameObject == emptyPlayer || child.name.StartsWith("EmptyPlayer")))
                    slots.Add(child.gameObject);
                else
                {
                    Debug.LogError("PlayersContainer: revisa este hijo. Debe ser EmptyPlayer o tener LobbyProfileUI configurado.", child.gameObject);
                    return false;
                }
            }
            initialized = true;
            return true;
        }

        public void Render(PlayerView[] players)
        {
            if (!initialized && !Initialize()) return;
            int n = System.Math.Min(players?.Length ?? 0, HostRoom.MaxPlayers);
            int available = HostRoom.MaxPlayers - n;
            while (profiles.Count < n) profiles.Add(Instantiate(lobbyPrefab, transform, false));
            while (slots.Count < available) slots.Add(Instantiate(emptyPlayer, transform, false));

            for (int i = 0; i < profiles.Count; i++)
            {
                var profile = profiles[i];
                profile.gameObject.SetActive(i < n);
                if (i >= n) continue;
                var player = players[i];
                int faceIndex = player.FaceIndex;
                profile.Render(player, faces[faceIndex >= 0 && faceIndex < faces.Length ? faceIndex : 0]);
                profile.transform.SetSiblingIndex(i);
            }
            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].SetActive(i < available);
                if (i < available) slots[i].transform.SetSiblingIndex(n + i);
            }
        }
    }
}
