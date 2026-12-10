using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ShopCatalog", menuName = "Gumball/Shop Catalog")]
public class ShopCatalogData : ScriptableObject
{
    [SerializeField] private List<GumData> _items = new List<GumData>();

    public IReadOnlyList<GumData> Items => _items;
}