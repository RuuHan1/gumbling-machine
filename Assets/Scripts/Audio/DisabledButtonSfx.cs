using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Selectable))]
public class DisabledButtonSfx : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    [SerializeField] private SfxType _deniedSfx = SfxType.ButtonDenied;

    private Selectable _selectable;
    private bool _wasDisabledOnDown;

    private void Awake()
    {
        _selectable = GetComponent<Selectable>();
    }

    private void OnDisable()
    {
        _wasDisabledOnDown = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        _wasDisabledOnDown = _selectable != null && !_selectable.IsInteractable();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (_wasDisabledOnDown && _selectable != null && !_selectable.IsInteractable())
            GameSounds.Play(_deniedSfx);

        _wasDisabledOnDown = false;
    }
}