using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    /// <summary>
    /// Makinelerden gelen income u arttirmam lazim
    /// </summary>
    private const int HandSize = 5;

    [Header("Setup")]
    [SerializeField] private int _startingWallet = 300;
    [SerializeField] private float _safetyDropPerBadEat = 0.25f;
    [SerializeField] private List<GumData> _startingPool = new List<GumData>();
    [SerializeField] private List<MachineData> _machines = new List<MachineData>();
    [Header("Stage Clear Timing")]
    [SerializeField] private float _coinRewardDelay = 0.35f;
    [SerializeField] private float _machineCrushDelay = 0.50f;

    private readonly List<GumData> _masterPool = new List<GumData>();
    private readonly List<GumData> _activeMachinePool = new List<GumData>();
    private readonly List<GumData> _currentHand = new List<GumData>();

    private GameState _state;
    private int _wallet;
    private int _currentScore;
    private int _currentMachineIndex;
    private int _badGumsEatenThisStage;
    private bool _hasEatenThisSpin;

    private Coroutine _stageClearCoroutine;

    public GameState State => _state;
    public int Wallet => _wallet;
    public int CurrentScore => _currentScore;
    public int CurrentMachineIndex => _currentMachineIndex;
    public bool HasEatenThisSpin => _hasEatenThisSpin;
    public MachineData CurrentMachine => _currentMachineIndex < _machines.Count ? _machines[_currentMachineIndex] : null;
    public IReadOnlyList<GumData> MasterPool => _masterPool;
    public IReadOnlyList<GumData> ActiveMachinePool => _activeMachinePool;
    public IReadOnlyList<GumData> CurrentHand => _currentHand;
    public IReadOnlyList<MachineData> Machines => _machines;

    public float CurrentBadGumSafetyChance => Mathf.Clamp01(1f - (_badGumsEatenThisStage * _safetyDropPerBadEat));

    private void Start()
    {
        StartNewRun();
    }

    public void StartNewRun()
    {
        if (_stageClearCoroutine != null)
        {
            StopCoroutine(_stageClearCoroutine);
            _stageClearCoroutine = null;
        }
        if (_machines.Count == 0 || _startingPool.Count == 0)
        {
            Debug.LogError("GameManager: Machines veya StartingPool boş.");
            return;
        }
        GameSounds.PlayMusic(MusicType.MainTheme);
        _masterPool.Clear();
        _masterPool.AddRange(_startingPool);

        _wallet = _startingWallet;
        _currentMachineIndex = 0;

        PrepareNextMachine();
    }

    private void PrepareNextMachine()
    {
        _currentScore = 0;
        _badGumsEatenThisStage = 0;
        _currentHand.Clear();
        _activeMachinePool.Clear();

        SetState(GameState.BetweenStages);
        GameEvents.RaiseWalletChanged(_wallet);
        GameEvents.RaiseScoreChanged(_currentScore, CurrentMachine.TargetScore);
        GameEvents.RaiseMachinePrepared(CurrentMachine, _currentMachineIndex);
    }

    public bool StartCurrentStage()
    {
        if (_state != GameState.BetweenStages || CurrentMachine == null)
            return false;

        if (_wallet < CurrentMachine.SpinCost)
        {
            SetState(GameState.GameOver);
            return false;
        }

        RefillActiveMachinePool();
        SetState(GameState.WaitingForSpin);
        GameSounds.PlayMusic(MusicType.MainTheme);
        return true;
    }

    public bool Spin()
    {
        if (_state != GameState.WaitingForSpin || CurrentMachine == null)
            return false;

        if (_wallet < CurrentMachine.SpinCost)
            return false;

        _wallet -= CurrentMachine.SpinCost;
        GameEvents.RaiseWalletChanged(_wallet);
        _hasEatenThisSpin = false;
        DrawHand();
        SetState(GameState.GumSelection);
        GameEvents.RaiseHandUpdated(_currentHand);
        GameSounds.Play(SfxType.LeverPull);
        return true;
    }

    public bool TryEatGum(int handIndex)
    {
        if (handIndex < 0 || handIndex >= _currentHand.Count || _currentHand[handIndex] == null)
            return false;
        if (_state != GameState.GumSelection || _hasEatenThisSpin)
            return false;

        if (CurrentMachine.Rule == MachineRule.NoEating)
            return false;

        if (handIndex < 0 || handIndex >= _currentHand.Count)
            return false;

        GumData gum = _currentHand[handIndex];
        _hasEatenThisSpin = true;

        if (!gum.IsNegative)
        {
            _currentHand[handIndex] = null;

            int maxAllowed = Mathf.Max(0, CurrentMachine.SpinCost - 1);
            int minCoins = Mathf.Min(gum.EatMinCoins, maxAllowed);
            int maxCoins = Mathf.Min(gum.EatMaxCoins, maxAllowed);
            int reward = UnityEngine.Random.Range(minCoins, maxCoins + 1);

            _wallet += reward;
            GameEvents.RaiseWalletChanged(_wallet);
            GameEvents.RaiseGumEaten(gum, true, reward);
            GameEvents.RaiseHandUpdated(_currentHand);
            return true;
        }

        float safetyChance = CurrentBadGumSafetyChance;
        _badGumsEatenThisStage++;

        bool isSafe = safetyChance >= 1f || (safetyChance > 0f && UnityEngine.Random.value < safetyChance);

        if (isSafe)
        {
            _currentHand[handIndex] = null;
            GameEvents.RaiseGumEaten(gum, true, 0);
            GameEvents.RaiseHandUpdated(_currentHand);
        }
        else
        {
            int penalty = Mathf.Min(_wallet, CurrentMachine.FailedEatCoinPenalty);
            _wallet -= penalty;

            // Ağır ceza: para gider ve kötü sakız elde kalarak puana etki eder.
            GameEvents.RaiseWalletChanged(_wallet);
            GameEvents.RaiseGumEaten(gum, false, -penalty);
            GameEvents.RaiseHandUpdated(_currentHand);
        }

        return true;
    }

    public void ConfirmHand()
    {
        if (_state != GameState.GumSelection)
            return;

        int gainedScore = CalculateCurrentHandScore();
        _currentScore += gainedScore;

        GameEvents.RaiseHandScored(gainedScore);
        GameEvents.RaiseScoreChanged(_currentScore, CurrentMachine.TargetScore);

        if (_currentScore >= CurrentMachine.TargetScore)
        {
            if (_stageClearCoroutine != null)
                StopCoroutine(_stageClearCoroutine);

            _stageClearCoroutine = StartCoroutine(StageClearRoutine());
            return;
        }

        if (_wallet < CurrentMachine.SpinCost)
        {
            SetState(GameState.GameOver);
            return;
        }

        SetState(GameState.WaitingForSpin);
    }

    public int CalculateCurrentHandScore()
    {
        if (CurrentMachine == null)
            return 0;

        float baseAmount = CurrentMachine.SpinCost;
        float multiplier = 1f;
        bool doubleNegative = CurrentMachine.Rule == MachineRule.DoubleNegativeEffect;

        for (int i = 0; i < _currentHand.Count; i++)
        {
            GumData gum = _currentHand[i];
            if (gum == null)
                continue;
            if (gum.Operation == GumOperation.Add)
            {
                float val = gum.Value;
                if (doubleNegative && gum.IsNegative)
                    val *= 2f;

                baseAmount += val;
            }
            else
            {
                float val = gum.Value;
                if (doubleNegative && gum.IsNegative)
                    val *= val;

                multiplier *= val;
            }
        }

        return Mathf.Max(0, Mathf.RoundToInt(baseAmount * multiplier));
    }

    private void DrawHand()
    {
        _currentHand.Clear();

        for (int i = 0; i < HandSize; i++)
        {
            if (_activeMachinePool.Count == 0)
                RefillActiveMachinePool();

            int randomIndex = UnityEngine.Random.Range(0, _activeMachinePool.Count);
            _currentHand.Add(_activeMachinePool[randomIndex]);
            _activeMachinePool.RemoveAt(randomIndex);
        }
    }

    private void RefillActiveMachinePool()
    {
        _activeMachinePool.Clear();
        _activeMachinePool.AddRange(_masterPool);
        GameEvents.RaiseMachineFilled(_activeMachinePool);
    }

    private void SetState(GameState newState)
    {
        _state = newState;
        GameEvents.RaiseStateChanged(newState);
    }
    public void SpendCoins(int amount)
    {
        if (amount <= 0)
            return;

        _wallet = Mathf.Max(0, _wallet - amount);
        GameEvents.RaiseWalletChanged(_wallet);
    }

    public void AddGumToMasterPool(GumData gum)
    {
        if (gum == null)
            return;

        _masterPool.Add(gum);
        GameEvents.RaiseMasterPoolChanged(_masterPool);
    }

    public bool TryRemoveGumFromMasterPool(GumData gum, int minPoolSize)
    {
        if (gum == null || _masterPool.Count <= minPoolSize)
            return false;

        if (!_masterPool.Remove(gum))
            return false;

        GameEvents.RaiseMasterPoolChanged(_masterPool);
        return true;
    }
    private IEnumerator StageClearRoutine()
    {
        SetState(GameState.StageClearing);

        if (_coinRewardDelay > 0f)
            yield return new WaitForSeconds(_coinRewardDelay);

        _wallet += CurrentMachine.ClearReward;
        GameEvents.RaiseWalletChanged(_wallet);
        GameSounds.Play(SfxType.CoinReward);

        if (_machineCrushDelay > 0f)
            yield return new WaitForSeconds(_machineCrushDelay);

        GameSounds.Play(SfxType.MachineCrush);
        GameEvents.RaiseMachineCleared();

        _currentMachineIndex++;
        _stageClearCoroutine = null;

        if (_currentMachineIndex >= _machines.Count)
            SetState(GameState.Victory);
        else
            PrepareNextMachine();
    }

}