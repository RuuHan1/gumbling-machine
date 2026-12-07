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

    [Header("Graybox Colors")]
    [SerializeField] private Color _goodColor = new Color(0.25f, 0.78f, 0.45f);
    [SerializeField] private Color _badColor = new Color(0.85f, 0.28f, 0.28f);

    private int _handIndex;
    private Action<int> _onClick;
    private string _tooltipTitle;
    private string _tooltipBody;
    private bool _isHovered;
    private Vector2 _lastPointerPosition;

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

        gameObject.SetActive(true);
        _button.interactable = canEat;

        _iconImage.sprite = gum.Sprite;
        _iconImage.color = gum.Sprite != null
            ? Color.white
            : (gum.IsNegative ? _badColor : _goodColor);

        if (_emblemText != null)
            _emblemText.text = gum.GetEffectLabel();

        BuildTooltipText(gum, canEat, badGumSafetyChance, spinCost);

        if (_isHovered)
            GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, _lastPointerPosition);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        _lastPointerPosition = eventData.position;
        GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, eventData.position);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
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
        {
            eatLine = "Yeme hakki kapali";
        }
        else if (!gum.IsNegative)
        {
            int maxAllowed = Mathf.Max(0, spinCost - 1);
            int minCoins = Mathf.Min(gum.EatMinCoins, maxAllowed);
            int maxCoins = Mathf.Min(gum.EatMaxCoins, maxAllowed);
            eatLine = $"Yemek icin tikla: +{minCoins}-{maxCoins} Jeton";
        }
        else
        {
            eatLine = $"Yemek icin tikla: %{badGumSafetyChance * 100f:0} guvenli";
        }

        _tooltipBody = $"Nadirlik: {gum.Rarity}\n{eatLine}";
    }
}