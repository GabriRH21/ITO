using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class TableroUI : MonoBehaviour
    {
        [SerializeField, InspectorName("0Card")] private GameObject zero;
        [SerializeField, InspectorName("AddCardButton")] private Button initial;
        [SerializeField, InspectorName("Card (prefab)")] private CartaUI cardPrefab;
        [SerializeField, InspectorName("AddCardButton (prefab)")] private Button addButtonPrefab;
        [SerializeField, InspectorName("spriteSelected")] private Sprite selectedSprite;
        [SerializeField, InspectorName("sprite notSelected")] private Sprite nonSelectedSprite;
        private readonly List<CartaUI> Cards = new List<CartaUI>();
        private readonly List<Button> Places = new List<Button>();
        private readonly List<Color> Colors = new List<Color>();
        public event Action<int> Selected;

        public bool Configurado => zero != null && initial != null && cardPrefab != null &&
            cardPrefab.Configurada && addButtonPrefab != null && initial.targetGraphic != null &&
            addButtonPrefab.targetGraphic != null;

        private void Registrar(Button boton, int indice) {
            Places.Add(boton);
            Colors.Add(boton.targetGraphic.color);
            boton.onClick.AddListener(() => Selected?.Invoke(indice));
        }

        public void Pintar(RoomSnapshot s, bool puedeElegir, int elegido) {
            if (Places.Count == 0) Registrar(initial,0);
            zero.SetActive(true);
            zero.transform.SetSiblingIndex(0);
            int n = s.Board.Length;
            while (Cards.Count < n) {
                Cards.Add(Instantiate(cardPrefab,transform,false));
                Registrar(Instantiate(addButtonPrefab,transform,false),Places.Count);
            }
            bool final = s.Phase == RoundPhase.Results;
            for (int i=0; i<Cards.Count; i++)
            {
                Cards[i].gameObject.SetActive(i<n);
                if (i<n)
                {
                    Cards[i].transform.SetSiblingIndex(2*i+2);
                    Cards[i].Pintar(s.Board[i],final);
                }
            }
            for (int i = 0; i < Places.Count; i++)
            {
                var b = Places[i];
                b.gameObject.SetActive(i<=n && !final && s.Phase!=RoundPhase.ReadyToReveal);
                b.transform.SetSiblingIndex(2*i+1);
                b.interactable = puedeElegir && (s.Phase==RoundPhase.WritingAnswer ||
                    Array.IndexOf(s.AvailablePositions,i)>=0);
                b.gameObject.GetComponent<Image>().sprite = i == elegido ? selectedSprite : nonSelectedSprite;
            }
        }
    }
}
