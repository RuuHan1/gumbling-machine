using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class GumSlotUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _iconImage;
    [SerializeField] private TMP_Text _emblemText; // Opsiyonel: Sadece "+50", "2x" gibi kisa etiket
    [SerializeField] private Sprite _defaultIconSprite;
    [Header("Graybox Colors")]
    [SerializeField] private Color _goodColor = new Color(0.25f, 0.78f, 0.45f);
    [SerializeField] private Color _badColor = new Color(0.85f, 0.28f, 0.28f);

    private int _handIndex;
    private Action<int> _onClick;
    private string _tooltipTitle;
    private string _tooltipBody;
    private bool _isHovered;
    private Vector2 _lastPointerPosition;
    private bool _hasGum;

    private void OnEnable()
    {
        _button.onClick.AddListener(HandleClick);
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(HandleClick);

        if (_isHovered)
        {
            _isHovered = false;
            GameEvents.RaiseTooltipHidden();
        }
    }

    public void Bind(int index, GumData gum, bool canEat, float badGumSafetyChance, int spinCost, Action<int> onClick)
    {
        _handIndex = index;
        _onClick = onClick;
        _hasGum = true;
        if (_iconImage != null)
            _iconImage.enabled = true;
        if (_emblemText != null)
            _emblemText.enabled = true;
        gameObject.SetActive(true);
        _button.interactable = canEat;

        if (_iconImage != null)
        {
            if (gum.IconSprite != null)
            {
                _iconImage.sprite = gum.IconSprite;
                _iconImage.color = Color.white;
            }
            else
            {
                if (_defaultIconSprite != null)
                    _iconImage.sprite = _defaultIconSprite;
                _iconImage.color = gum.GumColor;
            }
        }

        if (_emblemText != null)
            _emblemText.text = gum.GetEffectLabel();

        BuildTooltipText(gum, canEat, badGumSafetyChance, spinCost);

        if (_isHovered)
            GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, _lastPointerPosition);
    }

    public void Hide()
    {
        _hasGum = false;

        if (_isHovered)
        {
            _isHovered = false;
            GameEvents.RaiseTooltipHidden();
        }

        if (_button != null)
            _button.interactable = false;

        if (_iconImage != null)
            _iconImage.enabled = false;

        if (_emblemText != null)
        {
            _emblemText.text = string.Empty;
            _emblemText.enabled = false;
        }
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!_hasGum) return;
        _isHovered = true;
        _lastPointerPosition = eventData.position;
        GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, eventData.position);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (!_hasGum) return;
        if (!_isHovered)
            return;

        _lastPointerPosition = eventData.position;
        GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        GameEvents.RaiseTooltipHidden();
    }

    private void HandleClick()
    {
        _onClick?.Invoke(_handIndex);
    }

    private void BuildTooltipText(GumData gum, bool canEat, float badGumSafetyChance, int spinCost)
    {
        _tooltipTitle = $"{gum.GumName} ({gum.GetEffectLabel()})";

        string eatLine;
        if (!canEat)
            eatLine = "Eating disabled";
        else if (!gum.IsNegative)
        {
            int maxAllowed = Mathf.Max(0, spinCost - 1);
            int minCoins = Mathf.Min(gum.EatMinCoins, maxAllowed);
            int maxCoins = Mathf.Min(gum.EatMaxCoins, maxAllowed);
            eatLine = $"Click to eat: +${minCoins}-${maxCoins}";
        }
        else
        {
            eatLine = $"Click to eat: {badGumSafetyChance * 100f:0}% safe";
        }

        _tooltipBody = $"Rarity: {gum.Rarity}\n{eatLine}";
    }
}