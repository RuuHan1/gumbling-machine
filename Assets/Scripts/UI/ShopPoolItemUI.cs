using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ShopPoolItemUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    private const string CurrencySymbol = "$";

    [SerializeField] private Button _removeButton;
    [SerializeField] private TMP_Text _labelText;
    [SerializeField] private TMP_Text _countText;

    [Header("Colors")]
    [SerializeField] private Color _positiveColor = new Color(0.29f, 0.79f, 0.48f);
    [SerializeField] private Color _negativeColor = new Color(0.88f, 0.32f, 0.32f);

    private GumData _gum;
    private Action<GumData> _onRemoveClicked;
    private string _tooltipTitle;
    private string _tooltipBody;
    private bool _isHovered;

    private void OnEnable()
    {
        _removeButton.onClick.AddListener(HandleClick);
    }

    private void OnDisable()
    {
        _removeButton.onClick.RemoveListener(HandleClick);

        if (_isHovered)
        {
            _isHovered = false;
            GameEvents.RaiseTooltipHidden();
        }
    }

    public void Bind(
        GumData gum,
        int count,
        int removeCost,
        bool canRemove,
        int currentPoolSize,
        int minPoolSize,
        Action<GumData> onRemoveClicked)
    {
        gameObject.SetActive(true);
        _gum = gum;
        _onRemoveClicked = onRemoveClicked;

        _labelText.text = $"{gum.GetEffectLabel()} {gum.GumName}";
        _labelText.color = gum.IsNegative ? _negativeColor : _positiveColor;
        _countText.text = $"x{count}";
        _removeButton.interactable = canRemove;

        _tooltipTitle = $"Remove {gum.GumName}";
        if (currentPoolSize <= minPoolSize)
            _tooltipBody = $"Cannot remove: Pool cannot go below {minPoolSize} gums.";
        else if (!canRemove)
            _tooltipBody = $"Costs {CurrencySymbol}{removeCost} (must keep spin reserve).";
        else
            _tooltipBody = $"Click to permanently remove 1 copy for {CurrencySymbol}{removeCost}.";
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void HandleClick()
    {
        if (_gum != null)
            _onRemoveClicked?.Invoke(_gum);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, eventData.position);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (_isHovered)
            GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        GameEvents.RaiseTooltipHidden();
    }
}