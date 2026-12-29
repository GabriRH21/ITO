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
        [SerializeField, InspectorName("AddCardButton (prefab)")] private Button slotPrefab;
        [UnityEngine.Serialization.FormerlySerializedAs("seleccionado")]
        [SerializeField] private Color selectedColor = new Color(.2f,.45f,1f,1f);
        [UnityEngine.Serialization.FormerlySerializedAs("lista")]
        [SerializeField, InspectorName("Players")] private PlayerListUI playerList;
        [SerializeField] private Sprite checkSprite;
        [SerializeField] private Sprite addCardSprite;
        private readonly List<CardUI> cards = new List<CardUI>();
        private readonly List<Button> slots = new List<Button>();
        private readonly List<Color> colors = new List<Color>();
        public event Action<int> Selected;

        public bool IsConfigured => zeroCard != null && firstSlot != null && cardPrefab != null &&
            cardPrefab.IsConfigured && slotPrefab != null && firstSlot.targetGraphic != null &&
            slotPrefab.targetGraphic != null;

        private void RegisterSlot(Button button, int index)
        {
            slots.Add(button);
            colors.Add(button.targetGraphic.color);
            button.onClick.AddListener(() => Selected?.Invoke(index));
        }

        public void Render(RoomSnapshot s, bool canSelect, int selectedIndex)
        {
            if (playerList != null) playerList.Render(s.Players);
            if (slots.Count == 0) RegisterSlot(firstSlot,0);
            zeroCard.SetActive(true);
            zeroCard.transform.SetSiblingIndex(0);
            int n = s.Board.Length;
            while (cards.Count < n)
            {
                cards.Add(Instantiate(cardPrefab,transform,false));
                RegisterSlot(Instantiate(slotPrefab,transform,false),slots.Count);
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
            for (int i=0; i<slots.Count; i++)
            {
                var b = slots[i];
                b.gameObject.SetActive(i<=n && !results && s.Phase!=RoundPhase.ReadyToReveal);
                b.transform.SetSiblingIndex(2*i+1);
                b.interactable = canSelect && (s.Phase==RoundPhase.WritingAnswer ||
                    Array.IndexOf(s.AvailablePositions,i)>=0);
                b.image.overrideSprite = i == selectedIndex ? checkSprite : addCardSprite;
            }
        }
    }
}
