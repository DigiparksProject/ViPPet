using System.Collections.Generic;
using UnityEngine;

public class InventorySystem : MonoBehaviour
{
    //Responsible for all systematic and mechanical behaviours of inventory.

    [SerializeField] private List<Item> currentItems;
    [SerializeField] private int money;
    public EquipmentLoadout currentEquipment;
    public VippetNeedSystem needSystem;
    public VippetHistorySystem historySystem;

    public const int MaxPinnedItems = 5;

    public int Money { get => money; set => money = value; }

    private int startingMoney;

    private void Awake()
    {
        //Remember the money set in the Inspector, so Reset All can go back to it.
        startingMoney = money;
    }

    public void ResetToStartingValues()
    {
        //Load falls back to the in-memory values when nothing is saved, so clear those too.
        money = startingMoney;
        currentItems = new List<Item>();
    }

    private void Start()
    {
        //Request inventory to be loaded.
        LoadAndSaveManager.Instance.LoadItems();
    }

    public void UseItem(Item usedItem)
    {
        if(usedItem.type == ItemType.Equipable)
        {
            if (CheckItemEquipped(usedItem)) //If item is already equipped -> unequip it
            {
                currentEquipment.UnequipItem(usedItem);
            }
            else //else -> equip used item
            {
                currentEquipment.EquipItem(usedItem);
            }
        }
        else if(usedItem.type == ItemType.Consumable)
        {
            //Cycle through all listed effects and apply to affected need.
            List<ItemEffect> effects = new List<ItemEffect>();
            effects = usedItem.effects;

            if (effects.Count > 0)
            {
                foreach (ItemEffect effect in effects)
                {
                    ApplyNeedEffect(effect.affectedNeed, needSystem.GetNeed(effect.affectedNeed), effect.amount, usedItem);
                }
            }

            RemoveUsedItem(usedItem);
        }
        else
        {
            Debug.LogWarning("Equipment used with no defined type. Nothing will happen");
            return;
        }

        //Persist right away: Main reloads items from PlayerPrefs every time it opens,
        //so unsaved equip/unequip changes would otherwise be reverted (and other scenes,
        //like EndGameScene, would show a different loadout than the home Vippet).
        LoadAndSaveManager.Instance?.SaveItems();
    }

    public bool CheckItemEquipped(Item checkedItem)
    {
        Item headItem = currentEquipment.GetEquippedHeadItem();
        Item faceItem = currentEquipment.GetEquippedFaceItem();
        Item neckItem = currentEquipment.GetEquippedNeckItem();

        //If checked item exists in loadout - it is equipped
        if(checkedItem == headItem || checkedItem == faceItem || checkedItem == neckItem)
        {
            return true;
        }

        return false;
    }

    private void ApplyNeedEffect(Needs need, int currentValue, int itemEffectValue, Item usedItem)
    {
        int newValue = Mathf.Clamp(currentValue + itemEffectValue, 0, 100);
        needSystem.SetNeed(need, newValue);

        historySystem?.LogItemFed(usedItem, need, itemEffectValue, newValue);
        Debug.Log($"[History] Fed {usedItem.name} to vippet (+{itemEffectValue} {need}, now {newValue}).");

        // TEMP: dump the full AI context JSON so the AI backend engineer can see the data shape.
        var lvl = LoadAndSaveManager.Instance?.Lvl;
        if (historySystem != null && lvl != null)
            Debug.Log("[AI Context JSON]\n" + historySystem.BuildAIContextJson(lvl, needSystem, 10, true));
    }

    public void RemoveUsedItem(Item itemToRemove)
    {
        if (itemToRemove.amount > 1)
        {
            itemToRemove.amount--;
        }
        else
        {
            //Free up the pin slot when the last one is used up.
            itemToRemove.isPinned = false;
            currentItems.Remove(itemToRemove);
        }
    }

    public void Additem(Item item)
    {
        //Check if item exist - if so, add multiples of it
        if (currentItems.Contains(item))
        {
            if(item.type == ItemType.Equipable)
            {
                Debug.LogWarning("Warning! Trying to add multiples of equipable item. Nothing will happen");
            }
            else if(item.type == ItemType.Consumable)
            {
                item.amount++;
            }
        }
        else
        {
            //Item does not already exist - add it to list.
            //Auto-pin newly acquired consumables if there's room (count is taken before this item is pinned).
            bool shouldAutoPin = item.type == ItemType.Consumable
                              && item.pinnableToHomescreen
                              && GetPinnedItemCount() < MaxPinnedItems;

            currentItems.Add(item);
            item.amount = 1;
            item.isPinned = shouldAutoPin;
        }
    }

    public int GetPinnedItemCount()
    {
        int count = 0;
        foreach (Item item in currentItems)
        {
            if (item.isPinned)
            {
                count++;
            }
        }
        return count;
    }

    public void AddMoney(int amount)
    {
        money += amount;
    }

    public void SubtractMoney(int amount)
    {
        money -= amount;
    }

    public List<Item> GetCurrentItems()
    {
        Debug.Log("Item list contains: " + currentItems.Count + " amount of items");
        return currentItems; 
    }

    public void SetCurrentItems(List<Item> items)
    {
        currentItems = items;
    }

    public void FlushEquippedItems()
    {
        if(currentEquipment != null)
        {
            currentEquipment.ClearAllEquippedItems();
        }
    }
}
