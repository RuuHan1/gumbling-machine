using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GameEvents;

public class RoomNavigationUI : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RoomCameraController _cameraController;
    [SerializeField] private GameManager _gameManager;

    [Header("Navigation Buttons")]
    [SerializeField] private Button _leftButton;
    [SerializeField] private TMP_Text _leftButtonText;
    [SerializeField] private Button _rightButton;
    [SerializeField] private TMP_Text _rightButtonText;

    private void OnEnable()
    {
        _leftButton.onClick.AddListener(HandleLeftClick);
        _rightButton.onClick.AddListener(HandleRightClick);

        GameEvents.OnRoomViewChanged += HandleRoomViewChanged;
        GameEvents.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _leftButton.onClick.RemoveListener(HandleLeftClick);
        _rightButton.onClick.RemoveListener(HandleRightClick);

        GameEvents.OnRoomViewChanged -= HandleRoomViewChanged;
        GameEvents.OnStateChanged -= HandleStateChanged;
    }

    private void Start()
    {
        RefreshButtons();
    }

    private void HandleLeftClick() => _cameraController.MoveLeft();
    private void HandleRightClick() => _cameraController.MoveRight();
    private void HandleRoomViewChanged(RoomView _) => RefreshButtons();
    private void HandleStateChanged(GameState _) => RefreshButtons();

    private void RefreshButtons()
    {
        if (_cameraController == null)
            return;

        if (_gameManager != null &&
            (_gameManager.State == GameState.GameOver || _gameManager.State == GameState.Victory))
        {
            _leftButton.gameObject.SetActive(false);
            _rightButton.gameObject.SetActive(false);
            return;
        }

        switch (_cameraController.CurrentView)
        {
            case RoomView.Shop:
                _leftButton.gameObject.SetActive(false);
                _rightButton.gameObject.SetActive(true);
                _rightButton.interactable = true;
                SetLabel(_rightButtonText, "Machine");
                break;

            case RoomView.Machine:
                _leftButton.gameObject.SetActive(true);
                bool canEnterShop = _cameraController.IsShopAccessible;
                _leftButton.interactable = canEnterShop;
                SetLabel(_leftButtonText, canEnterShop ? "Shop" : "Shop (Closed)");

                _rightButton.gameObject.SetActive(true);
                _rightButton.interactable = true;
                SetLabel(_rightButtonText, "Machines");
                break;

            case RoomView.UpcomingMachines:
                _leftButton.gameObject.SetActive(true);
                _leftButton.interactable = true;
                SetLabel(_leftButtonText, "Machine");
                _rightButton.gameObject.SetActive(false);
                break;
        }
    }

    private static void SetLabel(TMP_Text label, string text)
    {
        if (label != null)
            label.text = text;
    }
}