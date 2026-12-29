using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class BoardUI : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("cero")]
        [SerializeField, InspectorName("0Card")] private GameObject zeroCard;
        [UnityEngine.Serialization.FormerlySerializedAs("inicial")]
        [SerializeField, InspectorName("AddCardButton")] private Button firstSlot;
        [UnityEngine.Serialization.FormerlySerializedAs("cartaPrefab")]
        [SerializeField, InspectorName("Card (prefab)")] private CardUI cardPrefab;
        [UnityEngine.Serialization.FormerlySerializedAs("masPrefab")]
        [SerializeField, InspectorName("AddCardButton (prefab)")] private AddCardButtonUI slotPrefab;
        [UnityEngine.Serialization.FormerlySerializedAs("seleccionado")]
        [SerializeField] private Color selectedColor = new Color(.2f,.45f,1f,1f);
        [UnityEngine.Serialization.FormerlySerializedAs("lista")]
        [SerializeField, InspectorName("Players")] private PlayerListUI playerList;
        [SerializeField] private Sprite checkSprite;
        [SerializeField] private Sprite addCardSprite;
        [Header("Card details")]
        [SerializeField] private InfoCardToolbox toolboxPrefab;
        private RoomSnapshot snapshot;
        private LobbyUI lobbyProfiles;
        private GameObject overlay;
        private InfoCardToolbox toolbox;
        private string openPlayerId;
        private int openRound;

        private void OpenToolbox(string playerId)
        {
            if (overlay != null || snapshot == null || string.IsNullOrEmpty(playerId)) return;
            var canvas = GetComponentInParent<Canvas>();
            if (toolboxPrefab == null || canvas == null)
            {
                Debug.LogWarning("Asigna Toolbox Prefab en BoardUI y revisa el Canvas.", this);
                return;
            }

            // Keep the modal outside ScrollRect and its clipping mask.
            overlay = new GameObject("Card Details Overlay", typeof(RectTransform));
            var parent = canvas.rootCanvas.transform;
            overlay.layer = parent.gameObject.layer;
            Stretch(overlay, parent);
            var shade = new GameObject("Dismiss", typeof(RectTransform), typeof(Image), typeof(Button));
            shade.layer = overlay.layer;
            Stretch(shade, overlay.transform);
            var dimmer = shade.GetComponent<Image>();
            dimmer.raycastTarget = true;
            var dismiss = shade.GetComponent<Button>();
            dismiss.targetGraphic = dimmer;
            dismiss.transition = Selectable.Transition.None;
            dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            dismiss.onClick.AddListener(CloseToolbox);

            toolbox = Instantiate(toolboxPrefab, overlay.transform, false);
            var panel = (RectTransform)toolbox.transform;
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, 0.5f);
            panel.anchoredPosition = Vector2.zero;
            toolbox.gameObject.SetActive(true);
            if (!toolbox.Initialize(dimmer, CloseToolbox))
            {
                CloseToolbox();
                return;
            }
            openPlayerId = playerId;
            openRound = snapshot.Round;
            RefreshToolbox();
        }

        private static void Stretch(GameObject target, Transform parent)
        {
            var rect = (RectTransform)target.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private void RefreshToolbox()
        {
            if (overlay == null) return;
            if (toolbox == null || snapshot == null || snapshot.Round != openRound)
            {
                CloseToolbox();
                return;
            }
            // Each player has one card per round. Its board index may change after a vote.
            var card = Array.Find(snapshot.Board, c => c != null && c.PlayerId == openPlayerId);
            var player = Array.Find(snapshot.Players, p => p != null && p.Id == openPlayerId);
            if (player == null || card == null)
            {
                CloseToolbox();
                return;
            }
            var face = lobbyProfiles != null ? lobbyProfiles.GetFace(player.FaceIndex) : null;
            toolbox.Render(card, player, face, snapshot.Phase == RoundPhase.Results);
        }

        public void CloseToolbox()
        {
            if (overlay != null)
            {
                overlay.SetActive(false);
                Destroy(overlay);
            }
            overlay = null;
            toolbox = null;
            openPlayerId = null;
        }

        private void OnDisable()
        {
            CloseToolbox();
            snapshot = null;
        }

        private readonly List<CardUI> cards = new List<CardUI>();
        private readonly List<Button> slots = new List<Button>();
        private readonly List<AddCardButtonUI> slotViews = new List<AddCardButtonUI>();
        public event Action<int> Selected;

        public bool IsConfigured => zeroCard != null && firstSlot != null && cardPrefab != null &&
            cardPrefab.IsConfigured && slotPrefab != null;

        // Preserve the whole slot hierarchy even if Button is on the PlusButton child.
        private static Transform SlotRoot(Button button)
        {
            var t = button.transform;
            return t.name == "PlusButton" && t.parent != null ? t.parent : t;
        }

        private Button CreateSlot() {
            var slot = Instantiate(slotPrefab, transform, false);
            return slot.GetButton();
        }

        private void RegisterSlot(Button button, int index) {
            slots.Add(button);

            var slotView = button.GetComponentInParent<AddCardButtonUI>(true);

            slotView.Initialize(button);
            slotViews.Add(slotView);

            button.onClick.AddListener(() => Selected?.Invoke(index));
        }

        public void Render(RoomSnapshot s, bool canSelect, int selectedIndex, LobbyUI profiles = null)
        {
            snapshot = s;
            lobbyProfiles = profiles;
            RefreshToolbox();
            if (playerList != null) playerList.Render(s.Players);
            if (slots.Count == 0) RegisterSlot(firstSlot,0);
            zeroCard.SetActive(true);
            zeroCard.transform.SetSiblingIndex(0);
            int n = s.Board.Length;
            while (cards.Count < n)
            {
                var view = Instantiate(cardPrefab, transform, false);
                view.Clicked += OpenToolbox;
                cards.Add(view);
                RegisterSlot(CreateSlot(),slots.Count);
            }
            bool results = s.Phase == RoundPhase.Results;
            for (int i=0; i<cards.Count; i++)
            {
                cards[i].gameObject.SetActive(i<n);
                if (i<n)
                {
                    cards[i].transform.SetSiblingIndex(2*i+2);
                    var card = s.Board[i];
                    cards[i].Render(card,results,PlayerListUI.GetColor(s.Players,card.PlayerId));
                }
            }
            bool voting = s.Phase == RoundPhase.Voting;
            var proposer = voting ? Array.Find(s.Players, p => p != null && p.Id == s.ActivePlayerId) : null;
            var face = proposer != null && profiles != null ? profiles.GetFace(proposer.FaceIndex) : null;
            for (int i=0; i<slots.Count; i++)
            {
                var b = slots[i];
                var view = slotViews[i];
                bool visible = i <= n && !results && s.Phase != RoundPhase.ReadyToReveal;
                view.gameObject.SetActive(visible);
                if (!visible) continue;
                view.transform.SetSiblingIndex(2*i+1);
                bool available = voting && s.AvailablePositions != null &&
                    Array.IndexOf(s.AvailablePositions, i) >= 0;
                b.interactable = canSelect && (s.Phase == RoundPhase.WritingAnswer || available);
                int count = voting && s.VotesByPosition != null && i < s.VotesByPosition.Length
                    ? s.VotesByPosition[i] : 0;
                view.Render(voting, available, i == selectedIndex, count,
                    i == s.ProposedPosition ? proposer : null, face, addCardSprite, checkSprite, selectedColor);
            }
        }
    }
}
