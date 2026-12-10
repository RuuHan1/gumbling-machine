using System.Collections.Generic;
using TMPro;
using UnityEngine;
using static GameEvents;

public class UpcomingMachinesView : MonoBehaviour
{
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private TMP_Text _headerText;
    [SerializeField] private MachineCardUI[] _cardSlots;

    private void OnEnable()
    {
        GameEvents.OnMachinePrepared += HandleMachinePrepared;
        GameEvents.OnStateChanged += HandleStateChanged;
        GameEvents.OnRoomViewChanged += HandleRoomViewChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnMachinePrepared -= HandleMachinePrepared;
        GameEvents.OnStateChanged -= HandleStateChanged;
        GameEvents.OnRoomViewChanged -= HandleRoomViewChanged;
    }

    private void Start()
    {
        Refresh();
    }

    private void HandleMachinePrepared(MachineData _, int __) => Refresh();
    private void HandleStateChanged(GameState _) => Refresh();

    private void HandleRoomViewChanged(RoomView view)
    {
        if (view == RoomView.UpcomingMachines)
            Refresh();
    }

    public void Refresh()
    {
        if (_gameManager == null || _cardSlots == null || _cardSlots.Length == 0)
            return;

        IReadOnlyList<MachineData> machines = _gameManager.Machines;
        int total = machines.Count;

        if (total == 0)
        {
            HideAllCards();
            return;
        }

        int currentIndex = _gameManager.CurrentMachineIndex;
        int displayStage = Mathf.Min(currentIndex + 1, total);

        if (_headerText != null)
            _headerText.text = $"MACHINES ({displayStage} / {total})";

        int maxStartIndex = Mathf.Max(0, total - _cardSlots.Length);
        int startIndex = Mathf.Clamp(currentIndex, 0, maxStartIndex);

        for (int i = 0; i < _cardSlots.Length; i++)
        {
            int machineIndex = startIndex + i;
            if (machineIndex >= total)
            {
                _cardSlots[i].Hide();
                continue;
            }

            MachineCardStatus status = GetStatus(machineIndex, currentIndex);
            _cardSlots[i].Bind(machines[machineIndex], machineIndex, status);
        }
    }

    private static MachineCardStatus GetStatus(int machineIndex, int currentIndex)
    {
        if (machineIndex < currentIndex)
            return MachineCardStatus.Defeated;

        if (machineIndex == currentIndex)
            return MachineCardStatus.Current;

        if (machineIndex == currentIndex + 1)
            return MachineCardStatus.Next;

        return MachineCardStatus.Upcoming;
    }

    private void HideAllCards()
    {
        for (int i = 0; i < _cardSlots.Length; i++)
            _cardSlots[i].Hide();
    }
}