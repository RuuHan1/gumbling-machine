using UnityEngine;
using static GameEvents;

public class RoomCameraController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform _cameraTransform;
    [SerializeField] private GameManager _gameManager;

    [Header("Room Anchors")]
    [SerializeField] private Transform _shopAnchor;
    [SerializeField] private Transform _machineAnchor;
    [SerializeField] private Transform _upcomingAnchor;

    [Header("Movement")]
    [SerializeField] private float _smoothTime = 0.16f;
    [SerializeField] private bool _lockShopDuringStage = true;

    private RoomView _currentView = RoomView.Machine;
    private float _cameraZ;
    private float _velocityX;
    private float _velocityY;

    public RoomView CurrentView => _currentView;

    public bool IsShopAccessible =>
        !_lockShopDuringStage ||
        _gameManager == null ||
        _gameManager.State == GameState.BetweenStages;

    private void Awake()
    {
        if (_cameraTransform == null && Camera.main != null)
            _cameraTransform = Camera.main.transform;

        if (_cameraTransform != null)
            _cameraZ = _cameraTransform.position.z;
    }

    private void OnEnable()
    {
        GameEvents.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnStateChanged -= HandleStateChanged;
    }

    private void Start()
    {
        SnapToView(RoomView.Machine);
    }

    private void LateUpdate()
    {
        if (_cameraTransform == null)
            return;

        Transform targetAnchor = GetAnchor(_currentView);
        if (targetAnchor == null)
            return;

        Vector3 currentPos = _cameraTransform.position;
        float targetX = targetAnchor.position.x;
        float targetY = targetAnchor.position.y;

        if (Mathf.Abs(currentPos.x - targetX) < 0.005f && Mathf.Abs(currentPos.y - targetY) < 0.005f)
        {
            _cameraTransform.position = new Vector3(targetX, targetY, _cameraZ);
            _velocityX = 0f;
            _velocityY = 0f;
            return;
        }

        float nextX = Mathf.SmoothDamp(currentPos.x, targetX, ref _velocityX, _smoothTime);
        float nextY = Mathf.SmoothDamp(currentPos.y, targetY, ref _velocityY, _smoothTime);
        _cameraTransform.position = new Vector3(nextX, nextY, _cameraZ);
    }

    public void MoveLeft()
    {
        if (_currentView == RoomView.UpcomingMachines)
            SetView(RoomView.Machine);
        else if (_currentView == RoomView.Machine && IsShopAccessible)
            SetView(RoomView.Shop);
    }

    public void MoveRight()
    {
        if (_currentView == RoomView.Shop)
            SetView(RoomView.Machine);
        else if (_currentView == RoomView.Machine)
            SetView(RoomView.UpcomingMachines);
    }

    public void SetView(RoomView targetView)
    {
        if (targetView == RoomView.Shop && !IsShopAccessible)
            return;

        if (_currentView == targetView)
            return;

        _currentView = targetView;
        GameEvents.RaiseTooltipHidden();
        GameEvents.RaiseRoomViewChanged(_currentView);
    }

    public void SnapToView(RoomView targetView)
    {
        _currentView = targetView;
        Transform anchor = GetAnchor(targetView);

        if (_cameraTransform != null && anchor != null)
            _cameraTransform.position = new Vector3(anchor.position.x, anchor.position.y, _cameraZ);

        _velocityX = 0f;
        _velocityY = 0f;
        GameEvents.RaiseRoomViewChanged(_currentView);
    }

    private void HandleStateChanged(GameState state)
    {
        if (state == GameState.GameOver || state == GameState.Victory)
        {
            SetView(RoomView.Machine);
            return;
        }

        if (_currentView == RoomView.Shop && !IsShopAccessible)
            SetView(RoomView.Machine);
    }

    private Transform GetAnchor(RoomView view)
    {
        return view switch
        {
            RoomView.Shop => _shopAnchor,
            RoomView.UpcomingMachines => _upcomingAnchor,
            _ => _machineAnchor
        };
    }
}