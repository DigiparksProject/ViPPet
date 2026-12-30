using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public enum ItemType { Equipable, Consumable };

// How a consumable is used on the Vippet. Play is reserved for later (e.g. a football).
public enum ItemInteraction { Feed, Clean, Play };

[CreateAssetMenu(fileName = "Item", menuName = "Vippet/Item")]

public class Item : ScriptableObject
{
    [HideInInspector] public bool IsEquipable = false;
    [HideInInspector] public bool IsConsumable = false;

    [Header("General Data")]
    public int id = -1;
    public string displayName = "";
    public ItemType type;
    public VectorImage icon;
    public string description = "";

    [Header("Item Type Data")]
    [ConditionalHide("IsConsumable", true)]
    public bool pinnableToHomescreen = false;
    [ConditionalHide("IsConsumable", true)]
    public bool isPinned = false;
    [ConditionalHide("IsConsumable", true)]
    public int amount = 1;
    [ConditionalHide("IsConsumable", true)]
    public GameObject modelPrefab;
    [ConditionalHide("IsConsumable", true)]
    public List<ItemEffect> effects = new List<ItemEffect>();
    [ConditionalHide("IsConsumable", true)]
    public ItemInteraction interaction = ItemInteraction.Feed;


    [ConditionalHide("IsEquipable", true)]
    public EquipmentSlot equipmentSlotUsed = EquipmentSlot.None;
    [ConditionalHide("IsEquipable", true)]
    public GameObject equipableModelPrefab;

    private void OnValidate()
    {
        switch (type)
        {
            case ItemType.Equipable:
                IsEquipable = true;
                IsConsumable = false;
                break;
            case ItemType.Consumable:
                IsEquipable = false;
                IsConsumable = true;
                break;
        }
    }
}
