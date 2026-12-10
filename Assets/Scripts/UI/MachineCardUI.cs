using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum MachineCardStatus
{
    Defeated,
    Current,
    Next,
    Upcoming
}

public class MachineCardUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
{
    private const string CurrencySymbol = "$";

    [Header("Card UI")]
    [SerializeField] private Image _backgroundImage;
    [SerializeField] private Image _machineIcon;
    [SerializeField] private TMP_Text _statusText;
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _targetText;
    [SerializeField] private TMP_Text _spinCostText;
    [SerializeField] private TMP_Text _rewardText;
    [SerializeField] private TMP_Text _ruleText;

    [Header("Status Colors")]
    [SerializeField] private Color _defeatedColor = new Color(0.22f, 0.24f, 0.26f, 0.75f);
    [SerializeField] private Color _currentColor = new Color(0.20f, 0.45f, 0.30f, 1f);
    [SerializeField] private Color _nextColor = new Color(0.24f, 0.32f, 0.48f, 1f);
    [SerializeField] private Color _upcomingColor = new Color(0.18f, 0.20f, 0.25f, 0.92f);

    [Header("Rule Text Colors")]
    [SerializeField] private Color _standardRuleColor = new Color(0.80f, 0.80f, 0.80f);
    [SerializeField] private Color _specialRuleColor = new Color(0.95f, 0.42f, 0.35f);

    private string _tooltipTitle;
    private string _tooltipBody;
    private bool _isHovered;

    private void OnDisable()
    {
        if (_isHovered)
        {
            _isHovered = false;
            GameEvents.RaiseTooltipHidden();
        }
    }

    public void Bind(MachineData machine, int index, MachineCardStatus status)
    {
        gameObject.SetActive(true);

        string displayName = string.IsNullOrEmpty(machine.MachineName)
            ? $"Machine {index + 1}"
            : $"#{index + 1} {machine.MachineName}";

        _titleText.text = displayName;
        _targetText.text = $"{machine.TargetScore}";
        _spinCostText.text = $"Spin: {CurrencySymbol}{machine.SpinCost}";
        _rewardText.text = $"Reward: +{CurrencySymbol}{machine.ClearReward}";

        string ruleLabel = machine.GetDisplayRule();
        _ruleText.text = ruleLabel;
        _ruleText.color = machine.Rule == MachineRule.None ? _standardRuleColor : _specialRuleColor;

        if (_machineIcon != null)
        {
            bool hasSprite = machine.MachineSprite != null;
            _machineIcon.enabled = hasSprite;
            if (hasSprite)
                _machineIcon.sprite = machine.MachineSprite;
        }

        ApplyStatusVisuals(status);
        BuildTooltip(machine, displayName, ruleLabel);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isHovered = true;
        GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, eventData.position);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (_isHovered)
            GameEvents.RaiseTooltipShown(_tooltipTitle, _tooltipBody, eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isHovered = false;
        GameEvents.RaiseTooltipHidden();
    }

    private void ApplyStatusVisuals(MachineCardStatus status)
    {
        if (_statusText != null)
        {
            _statusText.text = status switch
            {
                MachineCardStatus.Defeated => "DEFEATED",
                MachineCardStatus.Current => "ACTIVE",
                MachineCardStatus.Next => "UP NEXT",
                _ => "UPCOMING"
            };
        }

        if (_backgroundImage != null)
        {
            _backgroundImage.color = status switch
            {
                MachineCardStatus.Defeated => _defeatedColor,
                MachineCardStatus.Current => _currentColor,
                MachineCardStatus.Next => _nextColor,
                _ => _upcomingColor
            };
        }
    }

    private void BuildTooltip(MachineData machine, string displayName, string ruleLabel)
    {
        _tooltipTitle = displayName;
        _tooltipBody = $"Rule: {ruleLabel}\nFailed Eat Penalty: -{CurrencySymbol}{machine.FailedEatCoinPenalty}";
    }
}