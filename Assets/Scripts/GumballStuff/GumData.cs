using UnityEngine;

public enum GumOperation
{
    Add,
    Multiply
}

public enum GumRarity
{
    Common,
    Rare,
    Epic
}

[CreateAssetMenu(fileName = "NewGum", menuName = "GumballGambler/Gum Data")]
public class GumData : ScriptableObject
{
    [SerializeField] private string _gumName;
    [SerializeField] private Sprite _sprite;
    [SerializeField] private GumOperation _operation;
    [SerializeField] private float _value;
    [SerializeField] private bool _isNegative;
    [SerializeField] private GumRarity _rarity;

    [Header("Good Gum Eat Reward")]
    [SerializeField] private int _eatMinCoins = 10;
    [SerializeField] private int _eatMaxCoins = 30;
    [Header("Visuals")]
    [SerializeField] private Color _gumColor = Color.white;
    [Tooltip("Bos birakilirsa varsayilan beyaz top sprite'i GumColor ile boyanir.")]
    [SerializeField] private Sprite _iconSprite;

    [Header("Shop (Weight 0 = Markette Cikmaz)")]
    [Min(0)][SerializeField] private int _shopPrice = 60;
    [Min(0)][SerializeField] private int _shopWeight = 0;
    public string GumName => _gumName;
    public Sprite Sprite => _sprite;
    public GumOperation Operation => _operation;
    public float Value => _value;
    public bool IsNegative => _isNegative;
    public GumRarity Rarity => _rarity;
    public int EatMinCoins => _eatMinCoins;
    public int EatMaxCoins => _eatMaxCoins;
    public Color GumColor => _gumColor;
    public Sprite IconSprite => _iconSprite;
    public int ShopPrice => _shopPrice;
    public int ShopWeight => _shopWeight;
    public string GetEffectLabel()
    {
        if (_operation == GumOperation.Add)
            return _value >= 0f ? $"+{_value:0}" : $"{_value:0}";

        return $"{_value:0.##}x";
    }
}