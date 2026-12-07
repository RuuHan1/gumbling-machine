using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHUDView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private GumSlotUI[] _handSlots;

    [Header("HUD Texts")]
    [SerializeField] private TMP_Text _machineInfoText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _walletText;
    [SerializeField] private TMP_Text _safetyText;
    [SerializeField] private TMP_Text _feedbackText;

    [Header("Buttons")]
    [SerializeField] private Button _startStageButton;
    [SerializeField] private Button _spinButton;
    [SerializeField] private TMP_Text _spinButtonText;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private TMP_Text _confirmButtonText;
    [SerializeField] private Button _restartButton;

    private void OnEnable()
    {
        _startStageButton.onClick.AddListener(HandleStartStageClick);
        _spinButton.onClick.AddListener(HandleSpinClick);
        _confirmButton.onClick.AddListener(HandleConfirmClick);
        _restartButton.onClick.AddListener(HandleRestartClick);

        GameEvents.OnStateChanged += HandleStateChanged;
        GameEvents.OnWalletChanged += HandleWalletChanged;
        GameEvents.OnScoreChanged += HandleScoreChanged;
        GameEvents.OnMachinePrepared += HandleMachinePrepared;
        GameEvents.OnHandUpdated += HandleHandUpdated;
        GameEvents.OnGumEaten += HandleGumEaten;
        GameEvents.OnHandScored += HandleHandScored;
    }

    private void OnDisable()
    {
        _startStageButton.onClick.RemoveListener(HandleStartStageClick);
        _spinButton.onClick.RemoveListener(HandleSpinClick);
        _confirmButton.onClick.RemoveListener(HandleConfirmClick);
        _restartButton.onClick.RemoveListener(HandleRestartClick);

        GameEvents.OnStateChanged -= HandleStateChanged;
        GameEvents.OnWalletChanged -= HandleWalletChanged;
        GameEvents.OnScoreChanged -= HandleScoreChanged;
        GameEvents.OnMachinePrepared -= HandleMachinePrepared;
        GameEvents.OnHandUpdated -= HandleHandUpdated;
        GameEvents.OnGumEaten -= HandleGumEaten;
        GameEvents.OnHandScored -= HandleHandScored;
    }

    private void HandleStartStageClick() => _gameManager.StartCurrentStage();
    private void HandleSpinClick() => _gameManager.Spin();
    private void HandleConfirmClick() => _gameManager.ConfirmHand();
    private void HandleRestartClick() => _gameManager.StartNewRun();
    private void HandleGumSlotClick(int index) => _gameManager.TryEatGum(index);

    private void HandleMachinePrepared(MachineData machine, int index)
    {
        string ruleText = string.IsNullOrEmpty(machine.RuleDescription)
            ? machine.Rule.ToString()
            : machine.RuleDescription;

        _machineInfoText.text = $"Makine {index + 1}: {machine.MachineName} | Kural: {ruleText}";
        _spinButtonText.text = $"CEVIR ({machine.SpinCost} J)";
        _feedbackText.text = $"Odul: +{machine.ClearReward} Jeton. Hazirsan bolumu baslat.";
        RefreshSafetyText();
    }

    private void HandleWalletChanged(int wallet)
    {
        _walletText.text = $"Cuzdan: {wallet} J";

        if (_gameManager.CurrentMachine != null)
            _spinButton.interactable = wallet >= _gameManager.CurrentMachine.SpinCost;
    }

    private void HandleScoreChanged(int current, int target)
    {
        _scoreText.text = $"Skor: {current} / {target}";
    }

    private void HandleStateChanged(GameState state)
    {
        _startStageButton.gameObject.SetActive(state == GameState.BetweenStages);
        _spinButton.gameObject.SetActive(state == GameState.WaitingForSpin);
        _confirmButton.gameObject.SetActive(state == GameState.GumSelection);
        _restartButton.gameObject.SetActive(state == GameState.GameOver || state == GameState.Victory);

        if (state != GameState.GumSelection)
            HideAllSlots();

        if (state == GameState.WaitingForSpin && _gameManager.CurrentMachine != null)
            _spinButton.interactable = _gameManager.Wallet >= _gameManager.CurrentMachine.SpinCost;
        else if (state == GameState.GameOver)
            _feedbackText.text = "GAME OVER: Cevirme yapacak jeton kalmadi.";
        else if (state == GameState.Victory)
            _feedbackText.text = "KAZANDIN: Tum makineler yenildi.";

        RefreshSafetyText();
    }

    private void HandleHandUpdated(IReadOnlyList<GumData> hand)
    {
        MachineData machine = _gameManager.CurrentMachine;
        bool canEat = !_gameManager.HasEatenThisSpin && machine.Rule != MachineRule.NoEating;
        float safety = _gameManager.CurrentBadGumSafetyChance;

        for (int i = 0; i < _handSlots.Length; i++)
        {
            if (i < hand.Count)
                _handSlots[i].Bind(i, hand[i], canEat, safety, machine.SpinCost, HandleGumSlotClick);
            else
                _handSlots[i].Hide();
        }

        int previewScore = _gameManager.CalculateCurrentHandScore();
        _confirmButtonText.text = $"ONAYLA (+{previewScore} Puan)";
        RefreshSafetyText();
    }

    private void HandleGumEaten(GumData gum, bool isSafe, int coinDelta)
    {
        if (isSafe)
            _feedbackText.text = coinDelta > 0
                ? $"{gum.GumName} yendi: +{coinDelta} Jeton"
                : $"{gum.GumName} guvenle yendi (etki iptal).";
        else
            _feedbackText.text = $"AGIR CEZA: {coinDelta} Jeton ve {gum.GumName} elde kaldi!";

        RefreshSafetyText();
    }

    private void HandleHandScored(int gainedScore)
    {
        _feedbackText.text = $"El puanlandi: +{gainedScore}";
    }

    private void RefreshSafetyText()
    {
        if (_gameManager.CurrentMachine != null && _gameManager.CurrentMachine.Rule == MachineRule.NoEating)
            _safetyText.text = "Yeme: Bu makinede kapali";
        else
            _safetyText.text = $"Kotu Sakiz Guvenligi: %{_gameManager.CurrentBadGumSafetyChance * 100f:0}";
    }

    private void HideAllSlots()
    {
        for (int i = 0; i < _handSlots.Length; i++)
            _handSlots[i].Hide();
    }
}