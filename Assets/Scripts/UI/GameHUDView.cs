using System;
using System.Collections;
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

    [Header("Hand Reveal Polish")]
    [SerializeField] private float _dispenseSoundDelay = 0.12f;
    [SerializeField] private float _revealStartDelay = 0.25f;
    [SerializeField] private float _revealInterval = 0.30f;
    [SerializeField] private float _comboBasePitch = 1f;
    [SerializeField] private float _comboPitchStep = 0.08f;
    [SerializeField] private float _comboMaxPitch = 1.6f;
    [Header("Number Animation")]
    [SerializeField] private float _numberAnimDuration = 0.35f;
    [SerializeField] private float _numberPunchScale = 1.18f;
    [SerializeField] private Color _gainFlashColor = new Color(0.96f, 0.78f, 0.36f, 1f);  // Altin (#F5C85B)
    [SerializeField] private Color _spendFlashColor = new Color(0.91f, 0.29f, 0.37f, 1f); // Kirmizi (#E84A5F)

    private int _displayedWallet;
    private bool _hasWalletInitialized;
    private Color _walletBaseColor;
    private Coroutine _walletAnimCoroutine;

    private int _displayedScore;
    private bool _hasScoreInitialized;
    private Color _scoreBaseColor;
    private Coroutine _scoreAnimCoroutine;

    private Coroutine _revealCoroutine;
    private bool _isRevealingHand;
    private bool _hasRevealedCurrentSpin;
    private Color _feedbackBaseColor;
    private void Awake()
    {
        ApplyCounterSpacing();

        if (_walletText != null)
            _walletBaseColor = _walletText.color;

        if (_currentScoreText != null)
            _scoreBaseColor = _currentScoreText.color;
        if (_feedbackText != null)
            _feedbackBaseColor = _feedbackText.color;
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

        StopReveal();
        StopNumberAnimation(ref _walletAnimCoroutine, _walletText, _walletBaseColor);
        StopNumberAnimation(ref _scoreAnimCoroutine, _currentScoreText, _scoreBaseColor);
    }

    private void HandleMainActionClick()
    {
        if (_isRevealingHand)
            return;

        if (_gameManager.State == GameState.BetweenStages)
        {

            GameSounds.Play(SfxType.ButtonClick);
            _gameManager.StartCurrentStage();
        }
        else if (_gameManager.State == GameState.GumSelection)
            _gameManager.ConfirmHand();
    }

    private void HandleSpinClick() => _gameManager.Spin();
    private void HandleRestartClick()
    {
        GameSounds.Play(SfxType.ButtonClick);
        _gameManager.StartNewRun();
    }

    private void HandleGumSlotClick(int index)
    {
        if (_isRevealingHand)
            return;

        _gameManager.TryEatGum(index);
    }

    private void HandleMachinePrepared(MachineData machine, int index)
    {
        _machineTitleText.text = machine.MachineName;

        if (_ruleText != null)
        {
            _ruleText.text = string.IsNullOrEmpty(machine.RuleDescription)
                ? GetDefaultRuleLabel(machine.Rule)
                : $"Rule:" + machine.RuleDescription;
        }

        _targetScoreText.text = $"{machine.TargetScore}";
        _rewardText.text = $"+{CurrencySymbol}{machine.ClearReward}";

        if (_spinButtonText != null)
            _spinButtonText.text = $"{CurrencySymbol}{_gameManager.CurrentSpinCost}";

        SetEstimatedScore(0);

        if (_feedbackText != null)
            _feedbackText.text = "Ready to start.";

        RefreshSafetyText();
    }

    private void HandleWalletChanged(int wallet)
    {
        if (_walletText != null)
        {
            if (!_hasWalletInitialized || !isActiveAndEnabled)
            {
                _hasWalletInitialized = true;
                _displayedWallet = wallet;
                _walletText.text = $"{CurrencySymbol}{wallet}";
            }
            else if (wallet != _displayedWallet)
            {
                if (_walletAnimCoroutine != null)
                    StopCoroutine(_walletAnimCoroutine);

                Color flashColor = wallet > _displayedWallet ? _gainFlashColor : _spendFlashColor;
                _walletAnimCoroutine = StartCoroutine(AnimateNumberRoutine(
                    _walletText,
                    _displayedWallet,
                    wallet,
                    CurrencySymbol,
                    _walletBaseColor,
                    flashColor,
                    val => _displayedWallet = val,
                    () => _walletAnimCoroutine = null));
            }
        }

        if (_gameManager.CurrentMachine != null && _gameManager.State == GameState.WaitingForSpin)
            _spinButton.interactable = wallet >= _gameManager.CurrentSpinCost;
    }

    private void HandleScoreChanged(int current, int target)
    {
        _targetScoreText.text = $"{target}";

        if (_currentScoreText == null)
            return;

        // Ilk acilista veya yeni makineye gecip puan 0'a sifirlandiginda geri saymasin, aninda otursun
        if (!_hasScoreInitialized || current == 0 || !isActiveAndEnabled)
        {
            _hasScoreInitialized = true;
            StopNumberAnimation(ref _scoreAnimCoroutine, _currentScoreText, _scoreBaseColor);
            _displayedScore = current;
            _currentScoreText.text = $"{current}";
            return;
        }

        if (current == _displayedScore)
            return;

        if (_scoreAnimCoroutine != null)
            StopCoroutine(_scoreAnimCoroutine);

        Color flashColor = current > _displayedScore ? _gainFlashColor : _spendFlashColor;
        _scoreAnimCoroutine = StartCoroutine(AnimateNumberRoutine(
            _currentScoreText,
            _displayedScore,
            current,
            string.Empty,
            _scoreBaseColor,
            flashColor,
            val => _displayedScore = val,
            () => _scoreAnimCoroutine = null));
    }

    private void HandleStateChanged(GameState state)
    {
        if (_feedbackText != null)
            _feedbackText.color = _feedbackBaseColor;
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
                                           _gameManager.Wallet >= _gameManager.CurrentSpinCost;
                SetEstimatedScore(0);
                break;

            case GameState.GumSelection:
                RefreshConfirmButton();
                _mainActionButton.gameObject.SetActive(true);
                _mainActionButton.interactable = !_isRevealingHand;
                _mainActionButtonText.text = "CONFIRM";
                _spinButton.interactable = false;
                break;

            case GameState.GameOver:
                _mainActionButton.gameObject.SetActive(false);
                _spinButton.interactable = false;
                SetEstimatedScore(0);
                if (_feedbackText != null)
                    _feedbackText.text = "Game Over.\nClick Restart for another try.";
                break;

            case GameState.Victory:
                _mainActionButton.gameObject.SetActive(false);
                _spinButton.interactable = false;
                SetEstimatedScore(0);
                if (_feedbackText != null)
                    _feedbackText.text = "All machines beaten!";
                break;
            case GameState.StageClearing:
                _mainActionButton.interactable = false;
                _spinButton.interactable = false;
                SetEstimatedScore(0);
                break;
        }

        if (state != GameState.GumSelection)
        {
            StopReveal();
            _hasRevealedCurrentSpin = false;
            HideAllSlots();
        }

        RefreshSafetyText();
    }

    private void HandleHandUpdated(IReadOnlyList<GumData> hand)
    {
        if (!_hasRevealedCurrentSpin)
        {
            _hasRevealedCurrentSpin = true;
            StopReveal();
            _revealCoroutine = StartCoroutine(RevealHandRoutine(hand));
            return;
        }
        RefreshConfirmButton();
        BindHandImmediate(hand);
    }

    private void BindHandImmediate(IReadOnlyList<GumData> hand)
    {
        MachineData machine = _gameManager.CurrentMachine;
        bool canEat = !_gameManager.HasEatenThisSpin && machine.Rule != MachineRule.NoEating;
        float safety = _gameManager.CurrentBadGumSafetyChance;

        for (int i = 0; i < _handSlots.Length; i++)
        {
            if (i < hand.Count && hand[i] != null)
                _handSlots[i].Bind(i, hand[i], canEat, safety, _gameManager.CurrentSpinCost, HandleGumSlotClick);
            else
                _handSlots[i].Hide();
        }

        SetEstimatedScore(_gameManager.CalculateCurrentHandScore());
        RefreshSafetyText();
    }

    private IEnumerator RevealHandRoutine(IReadOnlyList<GumData> hand)
    {
        _isRevealingHand = true;
        _mainActionButton.interactable = false;
        SetEstimatedScore(0);
        HideAllSlots();

        MachineData machine = _gameManager.CurrentMachine;
        bool canEat = !_gameManager.HasEatenThisSpin && machine.Rule != MachineRule.NoEating;
        float safety = _gameManager.CurrentBadGumSafetyChance;

        int goodCombo = 0;

        if (_dispenseSoundDelay > 0f)
            yield return new WaitForSeconds(_dispenseSoundDelay);

        GameSounds.Play(SfxType.TrayDispense);

        if (_revealStartDelay > 0f)
            yield return new WaitForSeconds(_revealStartDelay);

        int count = Mathf.Min(hand.Count, _handSlots.Length);
        for (int i = 0; i < count; i++)
        {
            GumData gum = hand[i];
            if (gum == null)
            {
                _handSlots[i].Hide();
                continue;
            }

            _handSlots[i].Bind(i, gum, canEat, safety, _gameManager.CurrentSpinCost, HandleGumSlotClick);
            _handSlots[i].PlayRevealPop();

            if (!gum.IsNegative)
            {
                float pitch = Mathf.Min(_comboBasePitch + (goodCombo * _comboPitchStep), _comboMaxPitch);
                GameSounds.PlayPitched(SfxType.GoodGumReveal, pitch);
                goodCombo++;
            }
            else
            {
                goodCombo = 0;
                GameSounds.Play(SfxType.BadGumReveal);
            }

            if (i < count - 1 && _revealInterval > 0f)
                yield return new WaitForSeconds(_revealInterval);
        }

        _isRevealingHand = false;
        _revealCoroutine = null;

        SetEstimatedScore(_gameManager.CalculateCurrentHandScore());
        RefreshSafetyText();

        if (_gameManager.State == GameState.GumSelection)
            _mainActionButton.interactable = true;
    }

    private void HandleGumEaten(GumData gum, bool isSafe, int coinDelta)
    {
        if (_feedbackText == null || gum == null) {
            
            Debug.LogWarning("Feedback text or gum data is null in HandleGumEaten.");
            return; }

        Debug.Log("Gum eaten");
        if (!gum.IsNegative)
        {
            _feedbackText.text = coinDelta > 0
                ? $"You gained {CurrencySymbol}{coinDelta}!"
                : "Ate gum. No coins.";
            _feedbackText.color = _gainFlashColor;
            Debug.Log("positive");
            return;
        }

        if (isSafe)
        {
            _feedbackText.text = "Bad gum removed safely!";
            _feedbackText.color = _gainFlashColor;
            Debug.Log("safe");
            return;
        }

        int lost = Mathf.Abs(coinDelta);
        _feedbackText.text = lost > 0
            ? $"Penalty! Lost {CurrencySymbol}{lost}!"
            : "Penalty! Gum stayed in hand!";
        _feedbackText.color = _spendFlashColor;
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

    private void StopReveal()
    {
        if (_revealCoroutine != null)
        {
            StopCoroutine(_revealCoroutine);
            _revealCoroutine = null;
        }

        _isRevealingHand = false;
    }
    private IEnumerator AnimateNumberRoutine(
    TMP_Text targetText,
    int from,
    int to,
    string prefix,
    Color baseColor,
    Color flashColor,
    Action<int> onValueUpdated,
    Action onComplete)
    {
        float duration = Mathf.Max(0.01f, _numberAnimDuration);
        float elapsed = 0f;
        int lastDisplayed = from;

        Transform textTransform = targetText.transform;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float inv = 1f - t;
            float eased = 1f - (inv * inv * inv); // Ease-Out Cubic: hizli baslar, yumusak durur

            int current = Mathf.RoundToInt(Mathf.Lerp(from, to, eased));
            if (current != lastDisplayed)
            {
                lastDisplayed = current;
                onValueUpdated?.Invoke(current);
                targetText.text = string.IsNullOrEmpty(prefix) ? current.ToString() : $"{prefix}{current}";
            }

            float scale = 1f + (_numberPunchScale - 1f) * (1f - eased);
            textTransform.localScale = Vector3.one * scale;
            targetText.color = Color.Lerp(flashColor, baseColor, eased);

            yield return null;
        }

        onValueUpdated?.Invoke(to);
        targetText.text = string.IsNullOrEmpty(prefix) ? to.ToString() : $"{prefix}{to}";
        textTransform.localScale = Vector3.one;
        targetText.color = baseColor;
        onComplete?.Invoke();
    }
    private static void StopNumberAnimation(ref Coroutine routine, TMP_Text targetText, Color baseColor)
    {
        if (routine != null)
        {
            if (targetText != null)
            {
                targetText.transform.localScale = Vector3.one;
                targetText.color = baseColor;
            }
            routine = null;
        }
    }
    private void RefreshConfirmButton()
    {
        if (_gameManager.State != GameState.GumSelection)
            return;

        bool canConfirm = _gameManager.CanConfirmHand;
        _mainActionButton.interactable = canConfirm;
        if (_feedbackText != null)
            _feedbackText.text = canConfirm ? "CONFIRM" : "EAT 1";
    }

}