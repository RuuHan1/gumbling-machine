using UnityEngine;

public enum MachineRule
{
    None,
    DoubleNegativeEffect,
    NoEating,
    DrawFour,
    MustEat,
    RisingSpinCost,
    HalfStartingSafety,
    ContaminatedPool
}
[CreateAssetMenu(fileName = "NewMachine", menuName = "GumballGambler/Machine Data")]
public class MachineData : ScriptableObject
{
    [SerializeField] private string _machineName;
    [SerializeField] private string _ruleDescription;
    [SerializeField] private int _targetScore = 1000;
    [SerializeField] private int _spinCost = 100;
    [SerializeField] private int _clearReward = 250;
    [SerializeField] private int _failedEatCoinPenalty = 50;
    [SerializeField] private MachineRule _rule = MachineRule.None;
    [Header("Visuals")]
    [SerializeField] private Sprite _machineSprite; // Upcoming kart ikonu (tam makine)
    [SerializeField] private Sprite _bodySprite;
    public Sprite MachineSprite => _machineSprite;
    public Sprite BodySprite => _bodySprite;
    public string MachineName => _machineName;
    public string RuleDescription => _ruleDescription;
    public int TargetScore => _targetScore;
    public int SpinCost => _spinCost;
    public int ClearReward => _clearReward;
    public int FailedEatCoinPenalty => _failedEatCoinPenalty;
    public MachineRule Rule => _rule;
    public string GetDisplayRule()
    {
        if (!string.IsNullOrEmpty(_ruleDescription))
            return _ruleDescription;

        return _rule switch
        {
            MachineRule.DoubleNegativeEffect => "Bad Gums 2x",
            MachineRule.NoEating => "No Eating",
            MachineRule.DrawFour => "Pull 4 Gums",
            MachineRule.MustEat => "Must Eat 1 Gum",
            MachineRule.RisingSpinCost => "Spin +$20 Each",
            MachineRule.HalfStartingSafety => "Safety Starts 50%",
            MachineRule.ContaminatedPool => "+2 Bad Gums",
            _ => "Standard"
        };
    }
}