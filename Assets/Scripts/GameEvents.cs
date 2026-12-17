using System;
using System.Collections.Generic;
using UnityEngine;

public enum GameState
{
    BetweenStages,
    WaitingForSpin,
    GumSelection,
    GameOver,
    StageClearing,
    Victory
}

public static class GameEvents
{
    public static event Action<GameState> OnStateChanged;
    public static event Action<int> OnWalletChanged;
    public static event Action<int, int> OnScoreChanged; // current, target
    public static event Action<IReadOnlyList<GumData>> OnHandUpdated;
    public static event Action<MachineData, int> OnMachinePrepared; // machine, index
    public static event Action<GumData, bool, int> OnGumEaten; // gum, isSafe, coinDelta
    public static event Action<int> OnHandScored;
    public static event Action<IReadOnlyList<GumData>> OnMachineFilled;
    public static event Action OnMachineCleared;
    public static event Action<string, string, Vector2> OnTooltipShown;
    public static event Action OnTooltipHidden;
    public static event Action<RoomView> OnRoomViewChanged;
    public static event Action<IReadOnlyList<GumData>> OnMasterPoolChanged;
    public static void RaiseStateChanged(GameState state) => OnStateChanged?.Invoke(state);
    public static void RaiseWalletChanged(int wallet) => OnWalletChanged?.Invoke(wallet);
    public static void RaiseScoreChanged(int current, int target) => OnScoreChanged?.Invoke(current, target);
    public static void RaiseHandUpdated(IReadOnlyList<GumData> hand) => OnHandUpdated?.Invoke(hand);
    public static void RaiseMachinePrepared(MachineData machine, int index) => OnMachinePrepared?.Invoke(machine, index);
    public static void RaiseGumEaten(GumData gum, bool isSafe, int coinDelta) => OnGumEaten?.Invoke(gum, isSafe, coinDelta);
    public static void RaiseHandScored(int gainedScore) => OnHandScored?.Invoke(gainedScore);
    public static void RaiseMachineFilled(IReadOnlyList<GumData> pool) => OnMachineFilled?.Invoke(pool);
    public static void RaiseMachineCleared() => OnMachineCleared?.Invoke();
    public static void RaiseTooltipShown(string title, string body, Vector2 screenPosition) => OnTooltipShown?.Invoke(title, body, screenPosition);
    public static void RaiseTooltipHidden() => OnTooltipHidden?.Invoke();
    public static void RaiseRoomViewChanged(RoomView view) => OnRoomViewChanged?.Invoke(view);
    public static void RaiseMasterPoolChanged(IReadOnlyList<GumData> pool) => OnMasterPoolChanged?.Invoke(pool);
    public enum RoomView
    {
        Shop = 0,
        Machine = 1,
        UpcomingMachines = 2
    }
}