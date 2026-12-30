using System;
using UnityEngine;

public enum EquipmentSlot { None, Head, Face, Neck }

[CreateAssetMenu(fileName = "EquipmentLoadout", menuName = "Vippet/EquipmentLoadout")]
public class EquipmentLoadout : ScriptableObject
{
    [SerializeField] private Item equippedHeadItem;
    [SerializeField] private Item equippedFaceItem;
    [SerializeField] private Item equippedNeckItem;

    public Action OnEquipmentChanged;

    public void EquipItem(Item item)
    {
        if(item.type != ItemType.Equipable)
        {
            Debug.LogWarning("Trying to equip an item of wrong type. Nothing will happen");
        }
        else
        {
            switch (item.equipmentSlotUsed)
            {
                case EquipmentSlot.None:
                    Debug.LogWarning("Trying to equip an item with no defined equipment slot. Nothing will happen");
                    break;
                case EquipmentSlot.Head:
                    equippedHeadItem = item;
                    OnEquipmentChanged?.Invoke();
                    return;
                case EquipmentSlot.Face:
                    equippedFaceItem = item;
                    OnEquipmentChanged?.Invoke();
                    return;
                case EquipmentSlot.Neck:
                    equippedNeckItem = item;
                    OnEquipmentChanged?.Invoke();
                    return;
            }
        }
    }

    public void UnequipItem(Item item)
    {
        if (item.type != ItemType.Equipable)
        {
            Debug.LogWarning("Trying to equip an item of wrong type. Nothing will happen");
        }
        else
        {
            switch (item.equipmentSlotUsed)
            {
                case EquipmentSlot.None:
                    Debug.LogWarning("Trying to equip an item with no defined equipment slot. Nothing will happen");
                    break;
                case EquipmentSlot.Head:
                    equippedHeadItem = null;
                    OnEquipmentChanged?.Invoke();
                    return;
                case EquipmentSlot.Face:
                    equippedFaceItem = null;
                    OnEquipmentChanged?.Invoke();
                    return;
                case EquipmentSlot.Neck:
                    equippedNeckItem = null;
                    OnEquipmentChanged?.Invoke();
                    return;
            }
        }
    }

    public Item GetEquippedHeadItem()
    {
        return equippedHeadItem;
    }

    public Item GetEquippedFaceItem()
    {
        return equippedFaceItem;
    }

    public Item GetEquippedNeckItem()
    {
        return equippedNeckItem;
    }

    public void SetEquippedItems(Item head, Item face, Item neck)
    {
        //Used when loading saved equipment. Fires event so visuals refresh.
        equippedHeadItem = head;
        equippedFaceItem = face;
        equippedNeckItem = neck;
        OnEquipmentChanged?.Invoke();
    }

    public void ClearAllEquippedItems()
    {
        equippedHeadItem = null;
        equippedFaceItem = null;
        equippedNeckItem = null;
    }
}
