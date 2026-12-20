using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TooltipView : MonoBehaviour
{
    [SerializeField] private Canvas _canvas;
    [SerializeField] private RectTransform _panelRect;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _bodyText;

    [Header("Layout")]
    [SerializeField] private Vector2 _cursorOffset = new Vector2(8f, 8f);
    [SerializeField] private float _screenPadding = 4f;

    private RectTransform _canvasRect;
    private string _lastTitle;
    private string _lastBody;

    private void Awake()
    {
        _canvasRect = _canvas.GetComponent<RectTransform>();
        _panelRect.gameObject.SetActive(false);
    }

    private void OnEnable()
    {
        GameEvents.OnTooltipShown += HandleTooltipShown;
        GameEvents.OnTooltipHidden += HandleTooltipHidden;
    }

    private void OnDisable()
    {
        GameEvents.OnTooltipShown -= HandleTooltipShown;
        GameEvents.OnTooltipHidden -= HandleTooltipHidden;
    }

    private void HandleTooltipShown(string title, string body, Vector2 screenPosition)
    {
        if (!_panelRect.gameObject.activeSelf)
            _panelRect.gameObject.SetActive(true);

        if (_lastTitle != title || _lastBody != body)
        {
            _lastTitle = title;
            _lastBody = body;
            _titleText.text = title;

            bool hasBody = !string.IsNullOrEmpty(body);
            if (_bodyText != null)
            {
                _bodyText.gameObject.SetActive(hasBody);
                _bodyText.text = body;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_panelRect);
        }

        UpdatePosition(screenPosition);
    }

    private void HandleTooltipHidden()
    {
        _panelRect.gameObject.SetActive(false);
    }

    private void UpdatePosition(Vector2 screenPosition)
    {
        Camera cam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, screenPosition, cam, out Vector2 localPoint);

        Vector2 size = _panelRect.rect.size;
        Vector2 pivot = _panelRect.pivot;

        // Pivot ayarı ne olursa olsun panelin sol-alt köşesini imlecin hemen yanına koyar.
        Vector2 targetPos = localPoint + _cursorOffset + new Vector2(size.x * pivot.x, size.y * pivot.y);

        Rect bounds = _canvasRect.rect;
        float minX = bounds.xMin + _screenPadding + size.x * pivot.x;
        float maxX = bounds.xMax - _screenPadding - size.x * (1f - pivot.x);
        float minY = bounds.yMin + _screenPadding + size.y * pivot.y;
        float maxY = bounds.yMax - _screenPadding - size.y * (1f - pivot.y);

        targetPos.x = Mathf.Clamp(targetPos.x, minX, maxX);
        targetPos.y = Mathf.Clamp(targetPos.y, minY, maxY);

        _panelRect.anchoredPosition = targetPos;
    }
    public void ShowSimple(string content)
    {
        if (string.IsNullOrEmpty(content))
            return;

        string title = content;
        string body = string.Empty;

        int sepIndex = content.IndexOf('|');
        if (sepIndex >= 0)
        {
            title = content.Substring(0, sepIndex).Trim();
            body = content.Substring(sepIndex + 1).Trim();
        }

        HandleTooltipShown(title, body, GetPointerPosition());
    }

    public void Hide()
    {
        HandleTooltipHidden();
    }

    private static Vector2 GetPointerPosition()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
    return UnityEngine.InputSystem.Mouse.current != null
        ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
        : Vector2.zero;
#else
        return Input.mousePosition;
#endif
    }
}