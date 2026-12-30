using System.Collections.Generic;
using UnityEngine;

public class ItemPersistanceHandler : MonoBehaviour
{
    //Handles loading and saving items across sessions - listens to the LoadAndSaveManager.cs

    private InventorySystem inventorySystem;

    private Dictionary<int, Item> itemLookup;
    private const string CURRENT_ITEMS_KEY = "Current_Items";
    private const string INVENTORY_MONEY_KEY = "Vippet_Inventory_Money";
    private const string EQUIPPED_HEAD_KEY = "Vippet_Equipped_Head";
    private const string EQUIPPED_FACE_KEY = "Vippet_Equipped_Face";
    private const string EQUIPPED_NECK_KEY = "Vippet_Equipped_Neck";
    private const int NO_ITEM_ID = -1;

    public void Initialize()
    { 
        CreateItemLookupTable(); //TODO! Remove this and make sure items only load once inventory or store is opened - and unload upon closing.
    }

    public void LoadInventorySystem()
    {
        ConnectToInventorySystem();
        if (inventorySystem == null)
        {
            Debug.Log("Unable to load items and money due to inventorysystem not being found!");
            return;
        }

        LoadCurrentItems();
        LoadCurrentMoney();
        LoadEquipment();
    }

    public void SaveInventorySystem()
    {
        ConnectToInventorySystem();
        if (inventorySystem == null)
        {
            Debug.Log("Unable to save items due to inventorysystem not being found!");
            return;
        }

        SaveCurrentItems();
        SaveCurrentMoney();
        SaveEquipment();

        //Flush to disk now - OnApplicationQuit (implicit flush) often isn't called on mobile.
        PlayerPrefs.Save();
    }

    public void LoadCurrentItems()
    {
        //Loads currently held items from PlayerPrefs and assigns them to InventorySystem.
        string itemLoadDataString = PlayerPrefs.GetString(CURRENT_ITEMS_KEY);

        string[] itemsAndAmounts = itemLoadDataString.Split(';');
        List<Item> currentItems = new List<Item>();

        //Clear pin state left over on the ScriptableObjects (persists between play sessions in the Editor).
        foreach (var entry in itemLookup)
        {
            entry.Value.isPinned = false;
        }

        foreach(string s in itemsAndAmounts)
        {
            if (s != "")
            {
                string[] splitString = s.Split(":");

                //Format: id:amount (legacy) or id:amount:pinned
                if (splitString.Length != 2 && splitString.Length != 3)
                {
                    Debug.LogError("Error trying to parse items loaded string! Format is not viable");
                }
                else
                {
                    string itemIDString = splitString[0];
                    string itemAmountString = splitString[1];

                    int itemID = int.Parse(itemIDString);
                    int itemAmount = int.Parse(itemAmountString);
                    bool itemPinned = splitString.Length == 3 && splitString[2] == "1";

                    itemLookup[itemID].amount = itemAmount;
                    itemLookup[itemID].isPinned = itemPinned;
                    currentItems.Add(itemLookup[itemID]);
                }
            }
        }

        inventorySystem.SetCurrentItems(currentItems);
    }

    public void LoadCurrentMoney()
    {
        inventorySystem.Money = PlayerPrefs.GetInt(INVENTORY_MONEY_KEY, inventorySystem.Money);

        //Write it back so the key always exists after Main has opened once (fresh install: the
        //Inspector starting money). Scenes without an InventorySystem read and add to this key.
        PlayerPrefs.SetInt(INVENTORY_MONEY_KEY, inventorySystem.Money);
    }

    //Works in any scene: uses the live InventorySystem if one is loaded (Main), otherwise the save.
    public int GetMoney()
    {
        ConnectToInventorySystem();
        if (inventorySystem != null) return inventorySystem.Money;
        return PlayerPrefs.GetInt(INVENTORY_MONEY_KEY, 0);
    }

    //Works in any scene (e.g. minigame end screens): adds to the live InventorySystem if one is
    //loaded, otherwise straight to the save, which Main loads the next time it opens.
    public void AddMoney(int amount)
    {
        ConnectToInventorySystem();
        if (inventorySystem != null)
        {
            inventorySystem.AddMoney(amount);
            SaveInventorySystem();
            return;
        }

        if (!PlayerPrefs.HasKey(INVENTORY_MONEY_KEY))
            Debug.LogWarning("No saved money yet (Main hasn't opened) - adding to 0, starting money is skipped.");

        PlayerPrefs.SetInt(INVENTORY_MONEY_KEY, PlayerPrefs.GetInt(INVENTORY_MONEY_KEY, 0) + amount);
        PlayerPrefs.Save();
    }

    public void SaveCurrentItems()
    {
        //Saves currently held itemsto PlayerPrefs
        List<Item> currentItems = inventorySystem.GetCurrentItems();
        string itemSaveDataString = "";

        foreach (Item item in currentItems)
        {
            itemSaveDataString += item.id + ":";
            itemSaveDataString += item.amount + ":";
            itemSaveDataString += (item.isPinned ? "1" : "0") + ";";
        }

        PlayerPrefs.SetString(CURRENT_ITEMS_KEY, itemSaveDataString);
    }

    public void SaveCurrentMoney()
    {
        PlayerPrefs.SetInt(INVENTORY_MONEY_KEY, inventorySystem.Money);
    }

    public void SaveEquipment()
    {
        //Equipped items live in a ScriptableObject, which resets on each launch in builds - so persist ids here.
        EquipmentLoadout loadout = inventorySystem.currentEquipment;
        if (loadout == null)
        {
            Debug.LogWarning("Unable to save equipment - no EquipmentLoadout assigned to InventorySystem!");
            return;
        }

        PlayerPrefs.SetInt(EQUIPPED_HEAD_KEY, GetItemId(loadout.GetEquippedHeadItem()));
        PlayerPrefs.SetInt(EQUIPPED_FACE_KEY, GetItemId(loadout.GetEquippedFaceItem()));
        PlayerPrefs.SetInt(EQUIPPED_NECK_KEY, GetItemId(loadout.GetEquippedNeckItem()));
    }

    public void LoadEquipment()
    {
        EquipmentLoadout loadout = inventorySystem.currentEquipment;
        if (loadout == null)
        {
            Debug.LogWarning("Unable to load equipment - no EquipmentLoadout assigned to InventorySystem!");
            return;
        }

        loadout.SetEquippedItems(
            GetItemFromId(PlayerPrefs.GetInt(EQUIPPED_HEAD_KEY, NO_ITEM_ID)),
            GetItemFromId(PlayerPrefs.GetInt(EQUIPPED_FACE_KEY, NO_ITEM_ID)),
            GetItemFromId(PlayerPrefs.GetInt(EQUIPPED_NECK_KEY, NO_ITEM_ID)));
    }

    private int GetItemId(Item item)
    {
        return item != null ? item.id : NO_ITEM_ID;
    }

    private Item GetItemFromId(int id)
    {
        if (id == NO_ITEM_ID) return null;
        if (itemLookup != null && itemLookup.TryGetValue(id, out Item item)) return item;

        Debug.LogWarning("Saved equipped item id " + id + " not found in item lookup. Slot left empty.");
        return null;
    }

    public void ResetInventorySystem()
    {
        //Resets all currently held items stored in PlayerPrefs
        PlayerPrefs.DeleteKey(CURRENT_ITEMS_KEY);
        PlayerPrefs.DeleteKey(INVENTORY_MONEY_KEY);
        PlayerPrefs.DeleteKey(EQUIPPED_HEAD_KEY);
        PlayerPrefs.DeleteKey(EQUIPPED_FACE_KEY);
        PlayerPrefs.DeleteKey(EQUIPPED_NECK_KEY);

        //LoadCurrentMoney falls back to the in-memory money when the key is missing,
        //so reset the live inventory too - otherwise the old money survives the reset.
        ConnectToInventorySystem();
        if (inventorySystem != null)
        {
            inventorySystem.ResetToStartingValues();
        }

        //Find default loadout asset and clear it.
        EquipmentLoadout[] el = Resources.LoadAll<EquipmentLoadout>("Items");
        foreach (EquipmentLoadout elItem in el)
        {
            elItem.ClearAllEquippedItems();
        }

        //Reset pinned status for all items
        if (itemLookup != null)
        {
            foreach (var entry in itemLookup)
            {
                entry.Value.isPinned = false;
            }
        }
    }

    private void CreateItemLookupTable()
    {
        //Finds all available item assets in project and organizes them into a lookup table with item-IDs as keys.

        itemLookup = new Dictionary<int, Item>();

        /* OLD SOLUTION - ONLY WORKS IN EDITOR
        GUID[] itemAssets = AssetDatabase.FindAssetGUIDs("t: item");

        foreach (var asset in itemAssets)
        {
            Item parsedItem = AssetDatabase.LoadAssetByGUID<Item>(asset);
            itemLookup[parsedItem.id] = parsedItem;
        }*/

        Item[] itemAssets = Resources.LoadAll<Item>("Items");

        foreach (Item item in itemAssets)
        {
            itemLookup[item.id] = item;
        }
    }

    private void ConnectToInventorySystem()
    {
        inventorySystem = FindFirstObjectByType<InventorySystem>();
    }
}
