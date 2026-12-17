using System;
using System.Collections;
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
    private Coroutine _popCoroutine;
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
        if (_popCoroutine != null)
        {
            StopCoroutine(_popCoroutine);
            _popCoroutine = null;
        }
        transform.localScale = Vector3.one;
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
        {
            _iconImage.color = Color.clear; // Alpha = 0, Image enabled kalir
            //_iconImage.raycastTarget = false;
        }

        if (_emblemText != null)
        {
            _emblemText.text = string.Empty;
            _emblemText.enabled = false;
        }
        if (_popCoroutine != null)
        {
            StopCoroutine(_popCoroutine);
            _popCoroutine = null;
        }
        transform.localScale = Vector3.one;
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
    public void PlayRevealPop(float duration = 0.14f, float peakScale = 1.2f)
    {
        if (!gameObject.activeInHierarchy)
            return;

        if (_popCoroutine != null)
            StopCoroutine(_popCoroutine);

        _popCoroutine = StartCoroutine(RevealPopRoutine(duration, peakScale));
    }

    private IEnumerator RevealPopRoutine(float duration, float peakScale)
    {
        float half = duration * 0.5f;
        float elapsed = 0f;

        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            transform.localScale = Vector3.Lerp(Vector3.zero, Vector3.one * peakScale, t);
            yield return null;
        }

        elapsed = 0f;
        while (elapsed < half)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / half);
            transform.localScale = Vector3.Lerp(Vector3.one * peakScale, Vector3.one, t);
            yield return null;
        }

        transform.localScale = Vector3.one;
        _popCoroutine = null;
    }
}