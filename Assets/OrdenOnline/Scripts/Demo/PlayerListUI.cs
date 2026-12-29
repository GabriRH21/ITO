using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class PlayerListUI : MonoBehaviour
    {
        [SerializeField, InspectorName("PlayersContainer")]
        private Transform playersContainer;

        [SerializeField, InspectorName("PlayerInfo")]
        [Tooltip("Project prefab or PlayerInfo sample under PlayersContainer.")]
        private GameObject playerInfo;

        private sealed class Row
        {
            public GameObject root;
            public TMP_Text playerName;
            public Image color;
            public Transform check;
        }

        private readonly List<Row> rows = new List<Row>(12);
        private bool initialized;

        private Row ReadRow(GameObject item)
        {
            var playerName = item.transform.Find("Name")?.GetComponent<TMP_Text>();
            var color = item.transform.Find("Color")?.GetComponent<Image>();
            if (playerName == null || color == null)
            {
                Debug.LogError("PlayerInfo necesita los hijos directos Name (TMP) y Color (Image).", item);
                return null;
            }
            return new Row {
                root = item, playerName = playerName, color = color,
                check = item.transform.Find("Color/Check") ?? item.transform.Find("Check")
            };
        }

        private bool Initialize()
        {
            if (playersContainer == null || playerInfo == null || playerInfo.transform == playersContainer ||
                playersContainer.IsChildOf(playerInfo.transform))
            {
                Debug.LogError("Asigna PlayersContainer y PlayerInfo en PlayerListUI.", this);
                return false;
            }
            var template = ReadRow(playerInfo);
            if (template == null) return false;

            // Reuse the scene sample even when a project prefab is assigned.
            if (playerInfo.transform.parent == playersContainer)
                rows.Add(template);
            else
            {
                var sample = playersContainer.Find("PlayerInfo");
                if (sample != null)
                {
                    var row = ReadRow(sample.gameObject);
                    if (row == null) return false;
                    rows.Add(row);
                }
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

        public void Render(PlayerView[] players)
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
                    row.root.SetActive(false);
                    continue;
                }

                row.color.color = GetColor(player);
                row.playerName.richText = false;
                string marker = "";
                if (row.check != null)
                    row.check.gameObject.SetActive(player.HasPlaced);
                else if (player.HasPlaced)
                    marker = row.playerName.font != null && row.playerName.font.HasCharacter('✓') ? "✓ " : "[x] ";

                row.playerName.text = marker + player.Name;
                if (!row.root.activeSelf) row.root.SetActive(true);
            }
        }
    }
}
