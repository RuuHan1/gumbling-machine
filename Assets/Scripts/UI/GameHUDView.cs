using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GameHUDView : MonoBehaviour
{
    private const string CurrencySymbol = "$";

    [Header("References")]
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private GumSlotUI[] _handSlots;

    [Header("Left Panel (Machine & Round Info)")]
    [SerializeField] private TMP_Text _machineTitleText;
    [SerializeField] private TMP_Text _ruleText;
    [SerializeField] private TMP_Text _targetScoreText;
    [SerializeField] private TMP_Text _rewardText;
    [SerializeField] private TMP_Text _currentScoreText;
    [SerializeField] private TMP_Text _safetyText;

    [Header("Machine Display & Top Bar")]
    [SerializeField] private TMP_Text _estimatedScoreText;
    [SerializeField] private TMP_Text _walletText;
    [SerializeField] private TMP_Text _feedbackText;

    [Header("Score Counter Formatting")]
    [SerializeField] private float _scoreCharacterSpacing = 10f;
    [Tooltip("0 = off. Non-monospace fontlarda '1' gibi dar rakamlar kutudan kayarsa ~0.8 - 1.2 dene.")]
    [SerializeField] private float _scoreMonospaceEm = 0f;

    [Header("Buttons")]
    [SerializeField] private Button _mainActionButton;
    [SerializeField] private TMP_Text _mainActionButtonText;
    [SerializeField] private Button _spinButton;
    [SerializeField] private TMP_Text _spinButtonText;
    [SerializeField] private Button _restartButton;

    private void Awake()
    {
        ApplyCounterSpacing();
    }

    private void OnValidate()
    {
        ApplyCounterSpacing();
    }

    private void OnEnable()
    {
        _mainActionButton.onClick.AddListener(HandleMainActionClick);
        _spinButton.onClick.AddListener(HandleSpinClick);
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
        _mainActionButton.onClick.RemoveListener(HandleMainActionClick);
        _spinButton.onClick.RemoveListener(HandleSpinClick);
        _restartButton.onClick.RemoveListener(HandleRestartClick);

        GameEvents.OnStateChanged -= HandleStateChanged;
        GameEvents.OnWalletChanged -= HandleWalletChanged;
        GameEvents.OnScoreChanged -= HandleScoreChanged;
        GameEvents.OnMachinePrepared -= HandleMachinePrepared;
        GameEvents.OnHandUpdated -= HandleHandUpdated;
        GameEvents.OnGumEaten -= HandleGumEaten;
        GameEvents.OnHandScored -= HandleHandScored;
    }

    private void HandleMainActionClick()
    {
        if (_gameManager.State == GameState.BetweenStages)
            _gameManager.StartCurrentStage();
        else if (_gameManager.State == GameState.GumSelection)
            _gameManager.ConfirmHand();
    }

    private void HandleSpinClick() => _gameManager.Spin();
    private void HandleRestartClick() => _gameManager.StartNewRun();
    private void HandleGumSlotClick(int index) => _gameManager.TryEatGum(index);

    private void HandleMachinePrepared(MachineData machine, int index)
    {
        _machineTitleText.text =  machine.MachineName;

        if (_ruleText != null)
        {
            _ruleText.text = string.IsNullOrEmpty(machine.RuleDescription)
                ? GetDefaultRuleLabel(machine.Rule)
                :$"Rule:" + machine.RuleDescription;
        }

        _targetScoreText.text = $"{machine.TargetScore}";
        _rewardText.text = $"+{CurrencySymbol}{machine.ClearReward}";

        if (_spinButtonText != null)
            _spinButtonText.text = $"{CurrencySymbol}{machine.SpinCost}";

        SetEstimatedScore(0);

        if (_feedbackText != null)
            _feedbackText.text = "Ready to start.";

        RefreshSafetyText();
    }

    private void HandleWalletChanged(int wallet)
    {
        _walletText.text = $"{CurrencySymbol}{wallet}";

        if (_gameManager.CurrentMachine != null && _gameManager.State == GameState.WaitingForSpin)
            _spinButton.interactable = wallet >= _gameManager.CurrentMachine.SpinCost;
    }

    private void HandleScoreChanged(int current, int target)
    {
        _currentScoreText.text = $"{current}";
        _targetScoreText.text = $"{target}";
    }

    private void HandleStateChanged(GameState state)
    {
        switch (state)
        {
            case GameState.BetweenStages:
                _mainActionButton.gameObject.SetActive(true);
                _mainActionButton.interactable = true;
                _mainActionButtonText.text = "START";
                _spinButton.interactable = false;
                SetEstimatedScore(0);
                break;

            case GameState.WaitingForSpin:
                _mainActionButton.gameObject.SetActive(true);
                _mainActionButton.interactable = false;
                _mainActionButtonText.text = "SPIN";
                _spinButton.interactable = _gameManager.CurrentMachine != null &&
                                           _gameManager.Wallet >= _gameManager.CurrentMachine.SpinCost;
                SetEstimatedScore(0);
                break;

            case GameState.GumSelection:
                _mainActionButton.gameObject.SetActive(true);
                _mainActionButton.interactable = true;
                _mainActionButtonText.text = "CONFIRM";
                _spinButton.interactable = false;
                break;

            case GameState.GameOver:
                _mainActionButton.gameObject.SetActive(false);
                _spinButton.interactable = false;
                SetEstimatedScore(0);
                if (_feedbackText != null)
                    _feedbackText.text = "GAME OVER: Out of coins.";
                break;

            case GameState.Victory:
                _mainActionButton.gameObject.SetActive(false);
                _spinButton.interactable = false;
                SetEstimatedScore(0);
                if (_feedbackText != null)
                    _feedbackText.text = "VICTORY: All machines beaten!";
                break;
        }

        if (state != GameState.GumSelection)
            HideAllSlots();

        RefreshSafetyText();
    }

    private void HandleHandUpdated(IReadOnlyList<GumData> hand)
    {
        MachineData machine = _gameManager.CurrentMachine;
        bool canEat = !_gameManager.HasEatenThisSpin && machine.Rule != MachineRule.NoEating;
        float safety = _gameManager.CurrentBadGumSafetyChance;

        for (int i = 0; i < _handSlots.Length; i++)
        {
            if (i < hand.Count && hand[i] != null)
                _handSlots[i].Bind(i, hand[i], canEat, safety, machine.SpinCost, HandleGumSlotClick);
            else
                _handSlots[i].Hide();
        }

        SetEstimatedScore(_gameManager.CalculateCurrentHandScore());
        RefreshSafetyText();
    }

    private void HandleGumEaten(GumData gum, bool isSafe, int coinDelta)
    {
        if (_feedbackText != null)
        {
            if (isSafe)
                _feedbackText.text = coinDelta > 0
                    ? $"Ate {gum.GumName}: +{CurrencySymbol}{coinDelta}"
                    : $"Safely ate {gum.GumName}.";
            else
                _feedbackText.text = $"PENALTY: -{CurrencySymbol}{Mathf.Abs(coinDelta)} & {gum.GumName} stays!";
        }

        RefreshSafetyText();
    }

    private void HandleHandScored(int gainedScore)
    {
        if (_feedbackText != null)
            _feedbackText.text = $"+{gainedScore} Score";
    }

    private void RefreshSafetyText()
    {
        if (_gameManager.CurrentMachine != null && _gameManager.CurrentMachine.Rule == MachineRule.NoEating)
            _safetyText.text = "Eat: Disabled";
        else
            _safetyText.text = $"Safety: {_gameManager.CurrentBadGumSafetyChance * 100f:0}%";
    }

    private void ApplyCounterSpacing()
    {
        if (_estimatedScoreText != null)
            _estimatedScoreText.characterSpacing = _scoreCharacterSpacing;
    }

    private void SetEstimatedScore(int value)
    {
        if (_estimatedScoreText == null)
            return;

        string formatted = value.ToString("D6");

        if (_scoreMonospaceEm > 0f)
        {
            string mspace = _scoreMonospaceEm.ToString("0.##", CultureInfo.InvariantCulture);
            _estimatedScoreText.text = $"<mspace={mspace}em>{formatted}</mspace>";
        }
        else
        {
            _estimatedScoreText.text = formatted;
        }
    }

    private static string GetDefaultRuleLabel(MachineRule rule)
    {
        return rule switch
        {
            MachineRule.DoubleNegativeEffect => "Bad Gums 2x",
            MachineRule.NoEating => "No Eating",
            _ => "Standard"
        };
    }

    private void HideAllSlots()
    {
        for (int i = 0; i < _handSlots.Length; i++)
            _handSlots[i].Hide();
    }
}