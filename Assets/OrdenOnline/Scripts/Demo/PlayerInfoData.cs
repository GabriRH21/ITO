using OrdenOnline;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PlayerInfoData : MonoBehaviour
{
    [SerializeField] private Image background, border, backCard, card, face;
    [SerializeField] private TMP_Text playerName;
    [SerializeField] private GameObject hostIndicator, played;
    [SerializeField, Range(0f, 1f)] private float whiteBlend = 0.78f;

    private void Reset() => Bind();

    internal bool Bind()
    {
        if (background == null) background = transform.Find("Background")?.GetComponent<Image>();
        if (border == null) border = transform.Find("Background/Border")?.GetComponent<Image>();
        if (backCard == null) backCard = transform.Find("Profile/BackCard")?.GetComponent<Image>();
        if (card == null) card = transform.Find("Profile/Card")?.GetComponent<Image>();
        if (face == null) face = transform.Find("Profile/Card/Image")?.GetComponent<Image>();
        if (playerName == null) playerName = transform.Find("Name")?.GetComponent<TMP_Text>();
        if (hostIndicator == null) hostIndicator = transform.Find("Indicator")?.gameObject;
        if (played == null) played = transform.Find("Played")?.gameObject;
        return background != null && border != null && backCard != null && card != null &&
               face != null && playerName != null && hostIndicator != null && played != null;
    }

    internal void Render(PlayerView player, Sprite expression)
    {
        var accent = PlayerListUI.GetColor(player);
        background.color = Color.Lerp(accent, Color.white, whiteBlend);
        border.color = card.color = accent;
        backCard.color = Color.Lerp(accent, Color.white, 0.65f);
        face.sprite = expression;
        face.color = Color.black;
        face.enabled = expression != null;
        playerName.richText = false;
        playerName.text = player.Name;
        hostIndicator.SetActive(player.IsHost);
        played.SetActive(player.HasPlaced);
    }

    public Transform GetCheck() => played != null ? played.transform : null;
    public TMP_Text GetName() => playerName;
    public Image GetColor() => card;
}
