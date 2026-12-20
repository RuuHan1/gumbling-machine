using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShopOfferCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    private const string CurrencySymbol = "$";

    [SerializeField] private Button _buyButton;
    [SerializeField] private Image _iconImage;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _effectText;
    [SerializeField] private TMP_Text _priceText;

    [Header("Colors")]
    [SerializeField] private Color _positiveColor = new Color(0.29f, 0.79f, 0.48f);
    [SerializeField] private Color _negativeColor = new Color(0.88f, 0.32f, 0.32f);
    [SerializeField] private Color _affordablePriceColor = Color.white;
    [SerializeField] private Color _unaffordablePriceColor = new Color(0.95f, 0.38f, 0.35f);
    [SerializeField] private Color _soldColor = new Color(0.6f, 0.6f, 0.6f);
    [SerializeField] private float _soldIconAlpha = 0.4f;
    private int _offerIndex;
    private Action<int> _onBuyClicked;
    private string _tooltipTitle;
    private string _tooltipBody;
    private bool _hasTooltip;
    private bool _isHovered;

    private void OnEnable()
    {
        _buyButton.onClick.AddListener(HandleClick);
    }

    private void OnDisable()
    {
        _buyButton.onClick.RemoveListener(HandleClick);

        if (_isHovered)
        {
            _isHovered = false;
            GameEvents.RaiseTooltipHidden();
        }
    }

    public void Bind(int index, ShopOffer offer, bool canAfford, int spinReserve, Action<int> onBuyClicked)
    {
        gameObject.SetActive(true);
        _offerIndex = index;
        _onBuyClicked = onBuyClicked;

        GumData gum = offer.Gum;
        _nameText.text = gum.GumName;
        _effectText.text = gum.GetEffectLabel();
        _effectText.color = gum.IsNegative ? _negativeColor : _positiveColor;

        Color iconColor = _iconImage.color;
        iconColor.a = 1f;
        if (_iconImage != null)
        {
            // GumData icinde sprite alani varsa burada ata:
            // _iconImage.sprite = gum.Icon;
            _iconImage.color = gum.GumColor;
        }

        if (offer.IsSold)
        {
            iconColor.a = _soldIconAlpha;
            _iconImage.color = iconColor;

            _buyButton.interactable = false;
            _priceText.text = "SOLD";
            _priceText.color = _soldColor;

            _hasTooltip = false;
            return;
        }

        _buyButton.interactable = canAfford;
        _priceText.text = $"{CurrencySymbol}{offer.Price}";
        _priceText.color = canAfford ? _affordablePriceColor : _unaffordablePriceColor;

        _tooltipTitle = gum.GumName;
        _tooltipBody = canAfford
            ? $"Effect: {gum.GetEffectLabel()}\nRarity: {gum.Rarity}\nClick to add to pool."
            : $"Effect: {gum.GetEffectLabel()}\nRarity: {gum.Rarity}\nNeed {CurrencySymbol}{spinReserve} reserved for next spin.";
        _hasTooltip = true;
    }

    public void Hide()
    {
        _hasTooltip = false;
        gameObject.SetActive(false);
    }

    private void HandleClick()
    {
        _onBuyClicked?.Invoke(_offerIndex);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_hasTooltip)
            return;

        _isHovered = true;
        GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, eventData.position);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (_isHovered && _hasTooltip)
            GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!_isHovered)
            return;

        _isHovered = false;
        GameEvents.RaiseTooltipHidden();
    }
}