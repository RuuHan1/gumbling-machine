using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct ShopGumEntry
{
    public GumData Gum;
    [Min(1)] public int Price;
    [Min(1)] public int Weight;
}

public class ShopOffer
{
    public GumData Gum;
    public int Price;
    public bool IsSold;
}

public class ShopManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameManager _gameManager;

    [Header("Catalog")]
    [SerializeField] private ShopCatalogData _catalog;
    [SerializeField] private int _offerCount = 3;
    [SerializeField] private bool _allowDuplicateOffers = false;

    [Header("Costs & Limits")]
    [SerializeField] private int _baseRerollCost = 25;
    [SerializeField] private int _rerollCostStep = 10;
    [SerializeField] private int _baseRemoveCost = 60;
    [SerializeField] private int _removeCostStep = 20;
    [SerializeField] private int _minPoolSize = 5;

    private readonly List<ShopOffer> _currentOffers = new List<ShopOffer>();
    private readonly List<GumData> _selectionBuffer = new List<GumData>();

    private int _rerollsUsedThisStage;
    private int _removalsUsedThisStage;

    public event Action OnShopUpdated;

    public IReadOnlyList<ShopOffer> CurrentOffers => _currentOffers;
    public int MinPoolSize => _minPoolSize;
    public int CurrentRerollCost => _baseRerollCost + (_rerollsUsedThisStage * _rerollCostStep);
    public int CurrentRemoveCost => _baseRemoveCost + (_removalsUsedThisStage * _removeCostStep);

    public bool IsShopOpen => _gameManager != null && _gameManager.State == GameState.BetweenStages;

    public int SpinReserve =>
        _gameManager != null && _gameManager.CurrentMachine != null
            ? _gameManager.CurrentMachine.SpinCost
            : 0;

    public int SpendableCoins =>
        _gameManager != null
            ? Mathf.Max(0, _gameManager.Wallet - SpinReserve)
            : 0;

    private void OnEnable()
    {
        GameEvents.OnMachinePrepared += HandleMachinePrepared;
    }

    private void OnDisable()
    {
        GameEvents.OnMachinePrepared -= HandleMachinePrepared;
    }

    private void Start()
    {
        if (_currentOffers.Count == 0)
            RestockShop();
    }

    private void HandleMachinePrepared(MachineData _, int __)
    {
        RestockShop();
    }

    public bool CanAfford(int cost)
    {
        return IsShopOpen && cost >= 0 && SpendableCoins >= cost;
    }

    public bool CanRemoveFromPool()
    {
        return IsShopOpen &&
               _gameManager.MasterPool.Count > _minPoolSize &&
               CanAfford(CurrentRemoveCost);
    }

    public void RestockShop()
    {
        _rerollsUsedThisStage = 0;
        _removalsUsedThisStage = 0;
        GenerateOffers();
        OnShopUpdated?.Invoke();
    }

    public bool TryBuyOffer(int offerIndex)
    {
        if (!IsShopOpen || offerIndex < 0 || offerIndex >= _currentOffers.Count)
            return false;

        ShopOffer offer = _currentOffers[offerIndex];
        if (offer.IsSold || offer.Gum == null || !CanAfford(offer.Price))
            return false;

        _gameManager.SpendCoins(offer.Price);
        _gameManager.AddGumToMasterPool(offer.Gum);
        offer.IsSold = true;
        GameSounds.Play(SfxType.ShopBuy);
        OnShopUpdated?.Invoke();
        return true;
    }

    public bool TryReroll()
    {
        if (!IsShopOpen || _catalog == null || _catalog.Items.Count == 0)
            return false;

        int cost = CurrentRerollCost;
        if (!CanAfford(cost))
            return false;

        _gameManager.SpendCoins(cost);
        _rerollsUsedThisStage++;
        GenerateOffers();
        GameSounds.Play(SfxType.ShopReroll);
        OnShopUpdated?.Invoke();
        return true;
    }

    public bool TryRemoveGum(GumData gum)
    {
        if (gum == null || !CanRemoveFromPool())
            return false;

        int cost = CurrentRemoveCost;
        if (!_gameManager.TryRemoveGumFromMasterPool(gum, _minPoolSize))
            return false;

        _gameManager.SpendCoins(cost);
        _removalsUsedThisStage++;
        GameSounds.Play(SfxType.ShopRemove);
        OnShopUpdated?.Invoke();
        return true;
    }

    private void GenerateOffers()
    {
        _currentOffers.Clear();
        _selectionBuffer.Clear();

        if (_catalog == null)
            return;

        IReadOnlyList<GumData> items = _catalog.Items;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i] != null && items[i].ShopWeight > 0)
                _selectionBuffer.Add(items[i]);
        }

        if (_selectionBuffer.Count == 0)
            return;

        for (int i = 0; i < _offerCount; i++)
        {
            if (_selectionBuffer.Count == 0)
                break;

            int pickedIndex = PickWeightedIndex(_selectionBuffer);
            GumData gum = _selectionBuffer[pickedIndex];

            _currentOffers.Add(new ShopOffer
            {
                Gum = gum,
                Price = gum.ShopPrice,
                IsSold = false
            });

            if (!_allowDuplicateOffers)
                _selectionBuffer.RemoveAt(pickedIndex);
        }
    }

    private static int PickWeightedIndex(List<GumData> entries)
    {
        int totalWeight = 0;
        for (int i = 0; i < entries.Count; i++)
            totalWeight += entries[i].ShopWeight;

        int roll = UnityEngine.Random.Range(0, totalWeight);
        int cumulative = 0;

        for (int i = 0; i < entries.Count; i++)
        {
            cumulative += entries[i].ShopWeight;
            if (roll < cumulative)
                return i;
        }

        return entries.Count - 1;
    }

}