using System.Collections.Generic;
using UnityEngine;

//Struct is used instead of dictionary for visibility in inspector.
[System.Serializable]
public struct ShopEntry
{
    public Item item;
    public int cost;
}

[CreateAssetMenu(fileName = "ShopInventory", menuName = "Vippet/ShopInventory")]
public class ShopInventory : ScriptableObject
{
    public List<ShopEntry> shopEntries = new List<ShopEntry>();

    public List<ShopEntry> GetShotEntries()
    {
        return shopEntries;
    }

}
