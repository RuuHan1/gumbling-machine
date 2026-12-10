using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public class PoolInfoView : MonoBehaviour
{
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private TMP_Text _headerText;
    [SerializeField] private TMP_Text _listText;

    private readonly Dictionary<GumData, int> _counts = new Dictionary<GumData, int>();
    private readonly List<GumData> _order = new List<GumData>();
    private readonly StringBuilder _sb = new StringBuilder();

    private void OnEnable()
    {
        GameEvents.OnMachinePrepared += HandleMachinePrepared;
        GameEvents.OnMachineFilled += HandleMachineFilled;
        GameEvents.OnHandUpdated += HandleHandUpdated;
        GameEvents.OnStateChanged += HandleStateChanged;
        GameEvents.OnMasterPoolChanged += HandleMasterPoolChanged;
    }

    private void OnDisable()
    {
        GameEvents.OnMachinePrepared -= HandleMachinePrepared;
        GameEvents.OnMachineFilled -= HandleMachineFilled;
        GameEvents.OnHandUpdated -= HandleHandUpdated;
        GameEvents.OnStateChanged -= HandleStateChanged;
        GameEvents.OnMasterPoolChanged -= HandleMasterPoolChanged;
    }
    private void HandleMasterPoolChanged(IReadOnlyList<GumData> _) => Refresh();
    private void Start()
    {
        Refresh();
    }

    private void HandleMachinePrepared(MachineData _, int __) => Refresh();
    private void HandleMachineFilled(IReadOnlyList<GumData> _) => Refresh();
    private void HandleHandUpdated(IReadOnlyList<GumData> _) => Refresh();
    private void HandleStateChanged(GameState _) => Refresh();

    public void Refresh()
    {
        if (_gameManager == null || _listText == null)
            return;

        bool isBetweenStages = _gameManager.State == GameState.BetweenStages;
        IReadOnlyList<GumData> sourcePool = isBetweenStages
            ? _gameManager.MasterPool
            : _gameManager.ActiveMachinePool;

        if (_headerText != null)
        {
            _headerText.text = isBetweenStages
                ? $"POOL ({sourcePool.Count})"
                : $"LEFT ({sourcePool.Count})";
        }

        if (sourcePool.Count == 0)
        {
            _listText.text = isBetweenStages
                ? "Pool empty."
                : "Empty\n(Refills on spin)";
            return;
        }

        _counts.Clear();
        _order.Clear();

        for (int i = 0; i < sourcePool.Count; i++)
        {
            GumData gum = sourcePool[i];
            if (gum == null)
                continue;

            if (_counts.TryGetValue(gum, out int count))
            {
                _counts[gum] = count + 1;
            }
            else
            {
                _counts[gum] = 1;
                _order.Add(gum);
            }
        }

        _sb.Clear();
        int total = sourcePool.Count;

        for (int i = 0; i < _order.Count; i++)
        {
            GumData gum = _order[i];
            int count = _counts[gum];
            float percent = (count / (float)total) * 100f;
            string colorHex = gum.IsNegative ? "#E05252" : "#4BC97A";

            _sb.Append("<color=").Append(colorHex).Append('>');
            _sb.Append(gum.GetEffectLabel());
            _sb.Append("</color> x").Append(count);
            _sb.Append(" (%").Append(Mathf.RoundToInt(percent)).Append("%)");

            if (i < _order.Count - 1)
                _sb.Append('\n');
        }

        _listText.text = _sb.ToString();
    }
}