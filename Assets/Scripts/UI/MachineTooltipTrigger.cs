using UnityEngine;
using UnityEngine.EventSystems;

public class MachineTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
{
    [SerializeField] private GameManager _gameManager;

    private bool _isHovered;

    private void OnDisable()
    {
        if (!_isHovered)
            return;

        _isHovered = false;
        GameEvents.RaiseTooltipHidden();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        ShowTooltip(eventData.position);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (!_isHovered)
            return;

        ShowTooltip(eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!_isHovered)
            return;

        _isHovered = false;
        GameEvents.RaiseTooltipHidden();
    }

    private void ShowTooltip(Vector2 screenPosition)
    {
        if (_gameManager == null || _gameManager.CurrentMachine == null)
            return;

        MachineData machine = _gameManager.CurrentMachine;
        string title = string.IsNullOrEmpty(machine.MachineName) ? "Gumball Machine" : machine.MachineName;
        string body = $"Base Score: {machine.SpinCost}\nSpin Cost: ${_gameManager.CurrentSpinCost}";

        GameEvents.RaiseTooltipShown(title, body, screenPosition);
    }
}