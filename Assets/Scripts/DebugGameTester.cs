using System.Collections.Generic;
using System.Text;
using UnityEngine;

public class DebugGameTester : MonoBehaviour
{
    [SerializeField] private GameManager _gameManager;

    private void OnEnable()
    {
        GameEvents.OnStateChanged += HandleStateChanged;
        GameEvents.OnMachinePrepared += HandleMachinePrepared;
        GameEvents.OnHandUpdated += HandleHandUpdated;
        GameEvents.OnGumEaten += HandleGumEaten;
        GameEvents.OnHandScored += HandleHandScored;
    }

    private void OnDisable()
    {
        GameEvents.OnStateChanged -= HandleStateChanged;
        GameEvents.OnMachinePrepared -= HandleMachinePrepared;
        GameEvents.OnHandUpdated -= HandleHandUpdated;
        GameEvents.OnGumEaten -= HandleGumEaten;
        GameEvents.OnHandScored -= HandleHandScored;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            if (_gameManager.State == GameState.BetweenStages)
                _gameManager.StartCurrentStage();
            else if (_gameManager.State == GameState.WaitingForSpin)
                _gameManager.Spin();
        }

        if (_gameManager.State == GameState.GumSelection)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) _gameManager.TryEatGum(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) _gameManager.TryEatGum(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) _gameManager.TryEatGum(2);
            if (Input.GetKeyDown(KeyCode.Alpha4)) _gameManager.TryEatGum(3);
            if (Input.GetKeyDown(KeyCode.Alpha5)) _gameManager.TryEatGum(4);
            if (Input.GetKeyDown(KeyCode.Return)) _gameManager.ConfirmHand();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            _gameManager.StartNewRun();
        }
    }

    private void HandleMachinePrepared(MachineData machine, int index)
    {
        Debug.Log($"=== MAKINE {index + 1}: {machine.MachineName} | Hedef: {machine.TargetScore} | Ucret: {machine.SpinCost} | Odul: {machine.ClearReward} | Kural: {machine.Rule} ===");
        Debug.Log($"Cuzdan: {_gameManager.Wallet} | Makineyi doldurup baslamak icin [SPACE]");
    }

    private void HandleStateChanged(GameState state)
    {
        if (state == GameState.WaitingForSpin)
            Debug.Log($"Hazir. Cuzdan: {_gameManager.Wallet} | Skor: {_gameManager.CurrentScore}/{_gameManager.CurrentMachine.TargetScore} | Cevirmek icin [SPACE]");
        else if (state == GameState.GameOver)
            Debug.LogWarning("GAME OVER - Cevirme yapacak jeton kalmadi. Yeniden baslamak icin [R]");
        else if (state == GameState.Victory)
            Debug.Log("TEBRIKLER - Tum makineler yenildi. Yeniden baslamak icin [R]");
    }

    private void HandleHandUpdated(IReadOnlyList<GumData> hand)
    {
        StringBuilder sb = new StringBuilder();
        sb.Append("EL: ");
        for (int i = 0; i < hand.Count; i++)
        {
            sb.Append($"[{i + 1}: {hand[i].GumName} ({hand[i].GetEffectLabel()})] ");
        }

        sb.Append($"| Tahmini Puan: {_gameManager.CalculateCurrentHandScore()}");
        if (!_gameManager.HasEatenThisSpin)
            sb.Append($" | Kotu Yeme Guvenligi: %{_gameManager.CurrentBadGumSafetyChance * 100f:0} | Ye: [1-5] | Onayla: [ENTER]");
        else
            sb.Append(" | Yeme hakki kullanildi | Onayla: [ENTER]");

        Debug.Log(sb.ToString());
    }

    private void HandleGumEaten(GumData gum, bool isSafe, int coinDelta)
    {
        if (isSafe)
            Debug.Log($"YENDI (Guvenli): {gum.GumName} | Jeton degisimi: {coinDelta:+#;-#;0} | Cuzdan: {_gameManager.Wallet}");
        else
            Debug.LogWarning($"AGIR CEZA: {gum.GumName} yeme basarisiz! Jeton: {coinDelta} | Sakiz elde kaldi! Cuzdan: {_gameManager.Wallet}");
    }

    private void HandleHandScored(int gainedScore)
    {
        Debug.Log($"PUANLANDI: +{gainedScore} | Toplam: {_gameManager.CurrentScore}/{_gameManager.CurrentMachine.TargetScore} | Cuzdan: {_gameManager.Wallet}");
    }
}