using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static GameEvents;

public class ShopView : MonoBehaviour
{
    private const string CurrencySymbol = "$";

    [Header("References")]
    [SerializeField] private GameManager _gameManager;
    [SerializeField] private ShopManager _shopManager;

    [Header("Header & Reroll")]
    [SerializeField] private TMP_Text _spendableText;
    [SerializeField] private Button _rerollButton;
    [SerializeField] private TMP_Text _rerollButtonText;

    [Header("Offer Cards")]
    [SerializeField] private ShopOfferCardUI[] _offerSlots;

    [Header("Pool Removal List")]
    [SerializeField] private TMP_Text _removeHeaderText;
    [SerializeField] private Transform _poolListContainer;
    [SerializeField] private ShopPoolItemUI _poolItemPrefab;

    private readonly List<ShopPoolItemUI> _spawnedPoolItems = new List<ShopPoolItemUI>();
    private readonly Dictionary<GumData, int> _poolCounts = new Dictionary<GumData, int>();
    private readonly List<GumData> _poolOrder = new List<GumData>();

    private void OnEnable()
    {
        _rerollButton.onClick.AddListener(HandleRerollClick);

        if (_shopManager != null)
            _shopManager.OnShopUpdated += Refresh;

        GameEvents.OnWalletChanged += HandleWalletChanged;
        GameEvents.OnMasterPoolChanged += HandlePoolChanged;
        GameEvents.OnStateChanged += HandleStateChanged;
        GameEvents.OnRoomViewChanged += HandleRoomViewChanged;
    }

    private void OnDisable()
    {
        _rerollButton.onClick.RemoveListener(HandleRerollClick);

        if (_shopManager != null)
            _shopManager.OnShopUpdated -= Refresh;

        GameEvents.OnWalletChanged -= HandleWalletChanged;
        GameEvents.OnMasterPoolChanged -= HandlePoolChanged;
        GameEvents.OnStateChanged -= HandleStateChanged;
        GameEvents.OnRoomViewChanged -= HandleRoomViewChanged;
    }

    private void Start()
    {
        Refresh();
    }

    private void HandleWalletChanged(int _) => Refresh();
    private void HandlePoolChanged(IReadOnlyList<GumData> _) => Refresh();
    private void HandleStateChanged(GameState _) => Refresh();

    private void HandleRoomViewChanged(RoomView view)
    {
        if (view == RoomView.Shop)
            Refresh();
    }

    private void HandleRerollClick() => _shopManager.TryReroll();
    private void HandleOfferBuy(int index) => _shopManager.TryBuyOffer(index);
    private void HandlePoolRemove(GumData gum) => _shopManager.TryRemoveGum(gum);

    public void Refresh()
    {
        if (_gameManager == null || _shopManager == null)
            return;

        RefreshHeader();
        RefreshOffers();
        RefreshPoolList();
    }

    private void RefreshHeader()
    {
        if (_spendableText != null)
        {
            _spendableText.text =
                $"Spendable: {CurrencySymbol}{_shopManager.SpendableCoins} (Reserve: {CurrencySymbol}{_shopManager.SpinReserve})";
        }

        int rerollCost = _shopManager.CurrentRerollCost;
        _rerollButton.interactable = _shopManager.CanAfford(rerollCost);

        if (_rerollButtonText != null)
            _rerollButtonText.text = $"REROLL ({CurrencySymbol}{rerollCost})";
    }

    private void RefreshOffers()
    {
        IReadOnlyList<ShopOffer> offers = _shopManager.CurrentOffers;
        int reserve = _shopManager.SpinReserve;

        for (int i = 0; i < _offerSlots.Length; i++)
        {
            if (i < offers.Count && offers[i].Gum != null)
            {
                bool canAfford = _shopManager.CanAfford(offers[i].Price);
                _offerSlots[i].Bind(i, offers[i], canAfford, reserve, HandleOfferBuy);
            }
            else
            {
                _offerSlots[i].Hide();
            }
        }
    }

    private void RefreshPoolList()
    {
        IReadOnlyList<GumData> pool = _gameManager.MasterPool;

        if (_removeHeaderText != null)
        {
            _removeHeaderText.text =
                $"REMOVE ({CurrencySymbol}{_shopManager.CurrentRemoveCost}) | Pool: {pool.Count}";
        }

        _poolCounts.Clear();
        _poolOrder.Clear();

        for (int i = 0; i < pool.Count; i++)
        {
            GumData gum = pool[i];
            if (gum == null)
                continue;

            if (_poolCounts.TryGetValue(gum, out int count))
            {
                _poolCounts[gum] = count + 1;
            }
            else
            {
                _poolCounts[gum] = 1;
                _poolOrder.Add(gum);
            }
        }

        bool canRemove = _shopManager.CanRemoveFromPool();
        int removeCost = _shopManager.CurrentRemoveCost;
        int minPool = _shopManager.MinPoolSize;

        for (int i = 0; i < _poolOrder.Count; i++)
        {
            ShopPoolItemUI item = GetOrCreatePoolItem(i);
            GumData gum = _poolOrder[i];
            item.Bind(gum, _poolCounts[gum], removeCost, canRemove, pool.Count, minPool, HandlePoolRemove);
        }

        for (int i = _poolOrder.Count; i < _spawnedPoolItems.Count; i++)
            _spawnedPoolItems[i].Hide();
    }

    private ShopPoolItemUI GetOrCreatePoolItem(int index)
    {
        while (_spawnedPoolItems.Count <= index)
        {
            ShopPoolItemUI instance = Instantiate(_poolItemPrefab, _poolListContainer);
            _spawnedPoolItems.Add(instance);
        }

        return _spawnedPoolItems[index];
    }
}