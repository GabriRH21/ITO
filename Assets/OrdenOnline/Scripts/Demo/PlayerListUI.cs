using System.Collections.Generic;
using UnityEngine;

namespace OrdenOnline
{
    public sealed class PlayerListUI : MonoBehaviour
    {
        [SerializeField, InspectorName("PlayersContainer")]
        private Transform playersContainer;

        [SerializeField, InspectorName("PlayerInfo")]
        [Tooltip("Project prefab or PlayerInfo sample under PlayersContainer.")]
        private GameObject playerInfo;

        private readonly List<PlayerInfoData> rows = new List<PlayerInfoData>(12);
        private bool initialized;

        private static PlayerInfoData ReadRow(GameObject item)
        {
            var row = item.GetComponent<PlayerInfoData>();
            if (row != null && row.Bind()) return row;
            Debug.LogError("Revisa PlayerInfoData y sus referencias en el prefab PlayerInfo.", item);
            return null;
        }

        private bool Initialize()
        {
            if (playersContainer == null || playerInfo == null || playerInfo.transform == playersContainer ||
                playersContainer.IsChildOf(playerInfo.transform))
            {
                Debug.LogError("Asigna PlayersContainer y PlayerInfo en PlayerListUI.", this);
                return false;
            }
            // Bind scene instances only, never modify the prefab asset.
            var sample = playerInfo.transform.parent == playersContainer
                ? playerInfo : playersContainer.Find("PlayerInfo")?.gameObject;
            if (sample != null)
            {
                var row = ReadRow(sample);
                if (row == null) return false;
                rows.Add(row);
            }
            initialized = true;
            return true;
        }

        private static Color RGB(int rgb) => new Color(
            ((rgb >> 16) & 255)/255f, ((rgb >> 8) & 255)/255f, (rgb & 255)/255f, 1f);

        private static readonly Color[] palette = {
            RGB(0xFF686C), RGB(0x59B4FB), RGB(0x62DC92), RGB(0xB18BFA),
            RGB(0xFFD365), RGB(0xFF995A), RGB(0xFE82A4), RGB(0x52D5CD),
            RGB(0xAFDA61), RGB(0x809EFE), RGB(0xD4A06B), RGB(0xED80D4)
        };

        public static Color GetColor(PlayerView player)
        {
            int i = player.ColorIndex;
            return palette[i >= 0 && i < palette.Length ? i : 0];
        }

        public static Color GetColor(PlayerView[] players, string id)
        {
            for (int i=0; i<players.Length; i++)
                if (players[i].Id == id) return GetColor(players[i]);
            return Color.white;
        }

        public void Render(PlayerView[] players, LobbyUI profiles = null)
        {
            if (!initialized && !Initialize()) return;
            int count = players?.Length ?? 0;
            while (rows.Count < count)
            {
                var copy = Instantiate(playerInfo, playersContainer, false);
                var row = ReadRow(copy);
                if (row == null)
                {
                    Destroy(copy);
                    return;
                }
                rows.Add(row);
            }

            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var player = i < count ? players[i] : null;
                if (player == null)
                {
                    row.gameObject.SetActive(false);
                    continue;
                }

                row.Render(player, profiles != null ? profiles.GetFace(player.FaceIndex) : null);
                if (!row.gameObject.activeSelf) row.gameObject.SetActive(true);
            }
        }
    }
}
