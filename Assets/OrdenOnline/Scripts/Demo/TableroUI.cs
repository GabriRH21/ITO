using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OrdenOnline
{
    public sealed class TableroUI : MonoBehaviour
    {
        [SerializeField, InspectorName("0Card")] private GameObject cero;
        [SerializeField, InspectorName("AddCardButton")] private Button inicial;
        [SerializeField, InspectorName("Card (prefab)")] private CartaUI cartaPrefab;
        [SerializeField, InspectorName("AddCardButton (prefab)")] private Button masPrefab;
        [SerializeField, InspectorName("spriteSelected")] private Sprite selectedSprite;
        [SerializeField, InspectorName("sprite notSelected")] private Sprite nonSelectedSprite;
        [SerializeField] private Color seleccionado = new Color(.2f,.45f,1f,1f);
        private readonly List<CartaUI> cartas = new List<CartaUI>();
        private readonly List<Button> huecos = new List<Button>();
        private readonly List<Color> colores = new List<Color>();
        public event Action<int> Elegido;

        public bool Configurado => cero != null && inicial != null && cartaPrefab != null &&
            cartaPrefab.Configurada && masPrefab != null && inicial.targetGraphic != null &&
            masPrefab.targetGraphic != null;

        private void Registrar(Button boton, int indice)
        {
            huecos.Add(boton);
            colores.Add(boton.targetGraphic.color);
            boton.onClick.AddListener(() => Elegido?.Invoke(indice));
        }

        public void Pintar(RoomSnapshot s, bool puedeElegir, int elegido)
        {
            if (huecos.Count == 0) Registrar(inicial,0);
            cero.SetActive(true);
            cero.transform.SetSiblingIndex(0);
            int n = s.Board.Length;
            while (cartas.Count < n)
            {
                cartas.Add(Instantiate(cartaPrefab,transform,false));
                Registrar(Instantiate(masPrefab,transform,false),huecos.Count);
            }
            bool final = s.Phase == RoundPhase.Results;
            for (int i=0; i<cartas.Count; i++)
            {
                cartas[i].gameObject.SetActive(i<n);
                if (i<n)
                {
                    cartas[i].transform.SetSiblingIndex(2*i+2);
                    cartas[i].Pintar(s.Board[i],final);
                }
            }
            for (int i=0; i<huecos.Count; i++)
            {
                var b = huecos[i];
                b.gameObject.SetActive(i<=n && !final && s.Phase!=RoundPhase.ReadyToReveal);
                b.transform.SetSiblingIndex(2*i+1);
                b.interactable = puedeElegir && (s.Phase==RoundPhase.WritingAnswer ||
                    Array.IndexOf(s.AvailablePositions,i)>=0);
                b.targetGraphic.color = i==elegido ? seleccionado : colores[i];
                b.gameObject.GetComponent<Image>().sprite = i == elegido ? selectedSprite : nonSelectedSprite;
            }
        }
    }
}
