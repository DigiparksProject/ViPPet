using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class TabShopController
{
    private InventorySystem inventorySystem;
    private ShopInventory shopInventory;
    private VippetHistorySystem historySystem;
    
    private VisualElement root;
    private VisualTreeAsset shopInventorySlotTemplate;
    private VisualTreeAsset shopPurchaseOverlayTemplate;

    private VisualElement equipablesScrollViewList;
    private VisualElement consumablesScrollViewList;
    private VisualElement equipablesGrid;
    private VisualElement consumablesGrid;

    private VisualElement itemInfoContainer;
    private Label itemInfoNameLabel;
    private Label itemInfoOwnedLabel;
    private Label itemInfoDescriptionLabel;

    private Label overlayItemAmountText;
    private SliderInt overlayItemAmountSlider;

    private Button cancelPurchaseButton;
    private Button confirmPurchaseButton;
    private Button overlayDecreaseAmountButton;
    private Button overlayIncreaseAmountButton;

    //Tab menu buttons
    private Button firstTabButton;
    private Button secondTabButton;
    private Label categoryTitle;
    private Label[] categoryOutline;

    private VisualElement overlayInstance;
    private ShopEntry currentItemDisplayed;
    private VisualElement selectedShopRow;
    private bool lastPurchaseWasEquipable;

    public TabShopController(VisualElement root, InventorySystem inventorySystem, VisualTreeAsset shopInventorySlotTemplate, VisualTreeAsset shopPurchaseOverlayTemplate, VippetHistorySystem historySystem, ItemType initialCategory = ItemType.Consumable)
    {
        this.root = root;
        this.shopInventorySlotTemplate = shopInventorySlotTemplate;
        this.shopPurchaseOverlayTemplate = shopPurchaseOverlayTemplate;
        this.inventorySystem = inventorySystem;
        this.historySystem = historySystem;

        Initialize();
        SelectCategoryTab(initialCategory == ItemType.Equipable ? firstTabButton : secondTabButton);
    }

    private void Initialize()
    {
        equipablesScrollViewList = root.Q("EquipablesList");
        consumablesScrollViewList = root.Q("ConsumablesList");
        equipablesGrid = root.Q("EquipablesGrid");
        consumablesGrid = root.Q("ConsumablesGrid");

        itemInfoContainer = root.Q("ShopItemInfoContainer");
        itemInfoNameLabel = root.Q("ShopInfoItemName") as Label;
        itemInfoOwnedLabel = root.Q("ShopInfoOwnedText") as Label;
        itemInfoDescriptionLabel = root.Q("ShopInfoDescriptionText") as Label;

        //Set up item category tabs
        firstTabButton = root.Q("FirstTabButton") as Button;
        firstTabButton.RegisterCallback<ClickEvent>(OnCategoryTabButtonClicked);
        categoryTitle = root.Q<Label>("ShopCategoryTitle");
        categoryOutline = OutlinedTitle.AddOutline(categoryTitle);
        OutlinedTitle.AddOutline(root.Q<Label>("ShopHeader"));

        secondTabButton = root.Q("SecondTabButton") as Button;
        secondTabButton.RegisterCallback<ClickEvent>(OnCategoryTabButtonClicked);

        //Find specific asset by name and load it for later use.
        ShopInventory[] shopInventoryAssets = Resources.LoadAll<ShopInventory>("ShopInventories");

        if (shopInventoryAssets.Length == 1)
        {
            shopInventory = shopInventoryAssets[0];
        }
        else if(shopInventoryAssets.Length > 1)
        {
            Debug.LogError("Failed to load shop inventory asset. Multiple options were found when expecting a single entry");

            //Unload assets to avoid memory leak.
            foreach(ShopInventory s in shopInventoryAssets)
            {
                Resources.UnloadAsset(s);
            }
        }
        else
        {
            Debug.LogError("Failed to load shop inventory asset. No options were found when expecting a single entry");
        }

        DisplayShopItems();
    }

    private void SelectCategoryTab(VisualElement selectedTab)
    {
        if (selectedTab.ClassListContains("tab-selected"))
        {
            return;
        }

        bool showEquipables = selectedTab == firstTabButton;
        firstTabButton.EnableInClassList("tab-selected", showEquipables);
        secondTabButton.EnableInClassList("tab-selected", !showEquipables);
        equipablesScrollViewList.EnableInClassList("closed", !showEquipables);
        consumablesScrollViewList.EnableInClassList("closed", showEquipables);
        categoryTitle.text = showEquipables ? "EQUIPABLES" : "CONSUMABLES";
        foreach (Label outlineLabel in categoryOutline)
        {
            outlineLabel.text = categoryTitle.text;
        }

        itemInfoContainer.AddToClassList("hidden");
        DeselectCurrentShopRow();
    }

    private void DisplayShopItems()
    {
        ClearCurrentlyDisplayedShopItems();

        List<ShopEntry> shopEntries = shopInventory.GetShotEntries();

        foreach (var shopEntry in shopEntries)
        {
            VisualElement uiElement = shopInventorySlotTemplate.Instantiate();

            //Set correct item image for inventory slot.
            Image img = uiElement.Q<Image>("Icon");
            img.vectorImage = shopEntry.item.icon;

            //Display item name and description.
            Label nameLbl = uiElement.Q("ItemName") as Label;
            nameLbl.text = shopEntry.item.displayName;

            Label descriptionLbl = uiElement.Q("ItemDescription") as Label;
            descriptionLbl.text = shopEntry.item.description;

            //Display correct price depending on cost in shop entry.
            Label lbl = uiElement.Q("Cost") as Label;
            lbl.text = shopEntry.cost.ToString();

            //Display inventory slot in correct scroll-list.
            switch (shopEntry.item.type)
            {
                case ItemType.Equipable:
                    equipablesGrid.Add(uiElement);
                    break;
                case ItemType.Consumable:
                    consumablesGrid.Add(uiElement);
                    break;
                default:
                    Debug.LogWarning("Shop entry item type matches no defined type - Something has gone wrong!");
                    break;
            }

            uiElement.RegisterCallback<ClickEvent, ShopEntry>(OnShopItemRowClicked, shopEntry);

            Button buyButton = uiElement.Q("BuyButton") as Button;
            buyButton.RegisterCallback<ClickEvent, ShopEntry>(OnBuyButtonClicked, shopEntry);
        }
    }

    private void ClearCurrentlyDisplayedShopItems()
    {
        //Delete existing inventory slots
        equipablesGrid.Clear();
        consumablesGrid.Clear();
    }

    private void CloseItemUsageMenu()
    {
        root.Q("InventoryPanel").RemoveFromClassList("closed");
        HidePurchaseOverlay();

        DisplayShopItems();
    }

    private void ShowItemInfo(ShopEntry shopEntry)
    {
        itemInfoNameLabel.text = shopEntry.item.displayName;
        itemInfoOwnedLabel.text = "Owned: " + GetOwnedAmount(shopEntry.item);
        itemInfoDescriptionLabel.text = shopEntry.item.description;

        itemInfoContainer.RemoveFromClassList("hidden");
    }

    private void DeselectCurrentShopRow()
    {
        if (selectedShopRow == null)
        {
            return;
        }

        selectedShopRow.RemoveFromClassList("selected");
        selectedShopRow = null;
    }

    private int GetOwnedAmount(Item item)
    {
        List<Item> ownedItems = inventorySystem.GetCurrentItems();
        return ownedItems.Contains(item) ? item.amount : 0;
    }

    private void TogglePurchaseConfirmButtonBasedOnCost(int itemCost)
    {
        if(inventorySystem.Money >= itemCost)
        {
            confirmPurchaseButton.SetEnabled(true);
        }
        else
        {
            confirmPurchaseButton.SetEnabled(false);
        }
    }


    #region Shop Overlay Methods

    private void ShowPurchaseOverlay()
    {
        if (overlayInstance != null)
        {
            return;
        }

        overlayInstance = shopPurchaseOverlayTemplate.CloneTree();

        root.Add(overlayInstance);

        overlayItemAmountSlider = overlayInstance.Q("ItemAmountSlider") as SliderInt;
        overlayItemAmountText = overlayInstance.Q("SelectedAmountText") as Label;
        overlayItemAmountText.text = overlayItemAmountSlider.value.ToString();

        //Set up buttons
        cancelPurchaseButton = root.Q("CancelPurchaseButton") as Button;
        cancelPurchaseButton.RegisterCallback<ClickEvent>(OnCancelButtonClicked);
        confirmPurchaseButton = root.Q("ConfirmPurchaseButton") as Button;
        confirmPurchaseButton.RegisterCallback<ClickEvent, ShopEntry>(OnConfirmButtonClicked, currentItemDisplayed);

        overlayDecreaseAmountButton = overlayInstance.Q("DecreaseAmountButton") as Button;
        overlayDecreaseAmountButton.RegisterCallback<ClickEvent, int>(OnSliderAmountButtonClicked, -1);
        overlayIncreaseAmountButton = overlayInstance.Q("IncreaseAmountButton") as Button;
        overlayIncreaseAmountButton.RegisterCallback<ClickEvent, int>(OnSliderAmountButtonClicked, 1);

        PopulateOverlayItemInfo();

        //Disable slider if item is equipable
        if (currentItemDisplayed.item.type == ItemType.Equipable)
        {
            overlayInstance.Q("SliderContainer").AddToClassList("closed");
            overlayItemAmountSlider.value = 1;
        }

        overlayItemAmountSlider.RegisterValueChangedCallback(OnSliderValueChanged);

    }

    private void OpenConfirmationOverlay()
    {
        overlayInstance.Q("PurchaseOverlay").AddToClassList("closed");
        overlayInstance.Q("ConfirmationOverlay").RemoveFromClassList("closed");

        //Update image
        Image icon = overlayInstance.Q("ConfirmationIcon") as Image;
        icon.vectorImage = currentItemDisplayed.item.icon;

        Label confirmationItemName = overlayInstance.Q("ConfirmationItemName") as Label;
        confirmationItemName.text = currentItemDisplayed.item.displayName;

        Button useButton = overlayInstance.Q<Button>("UseOnVippetButton");
        bool canUse = CanUseOnVippet(currentItemDisplayed.item);
        useButton.EnableInClassList("closed", !canUse);
        if (canUse)
        {
            useButton.RegisterCallback<ClickEvent, Item>(OnUseOnVippetClicked, currentItemDisplayed.item);
        }

        overlayInstance.Q<Button>("ContinueShoppingButton").RegisterCallback<ClickEvent>(OnContinueShoppingClicked);
    }

    // Consumables that can sit in a Pet-tab pin slot can be used right away. Hidden during the tutorial so it can't leave the shop.
    private bool CanUseOnVippet(Item item)
    {
        return item.type == ItemType.Consumable
            && item.pinnableToHomescreen
            && MainUIController.Instance != null
            && !MainUIController.Instance.IsTutorialRunning;
    }

    // Pins the item into the first Pet-tab slot (freeing the last one if all are taken), so it's ready to use.
    private void PinToFirstSlot(Item item)
    {
        List<Item> items = inventorySystem.GetCurrentItems();
        if (!items.Contains(item)) return;

        if (!item.isPinned && inventorySystem.GetPinnedItemCount() >= InventorySystem.MaxPinnedItems)
        {
            Item lastPinned = items.FindLast(i => i.isPinned);
            if (lastPinned != null) lastPinned.isPinned = false;
        }

        item.isPinned = true;
        items.Remove(item);
        items.Insert(0, item);

        LoadAndSaveManager.Instance?.SaveItems();
    }

    private void PopulateOverlayItemInfo()
    {
        Image icon = overlayInstance.Q("ItemIcon") as Image;
        icon.vectorImage = currentItemDisplayed.item.icon;

        Label nameText = overlayInstance.Q("ItemNameText") as Label;
        nameText.text = currentItemDisplayed.item.displayName;

        Label ownedText = overlayInstance.Q("OwnedText") as Label;
        ownedText.text = "Owned: " + GetOwnedAmount(currentItemDisplayed.item);

        Label descriptionText = overlayInstance.Q("DescriptionText") as Label;
        descriptionText.text = currentItemDisplayed.item.description;

        UpdateItemOverlayCostAndConfirmation();
    }

    private void UpdateItemOverlayCostAndConfirmation()
    {
        int totalCost = currentItemDisplayed.cost * overlayItemAmountSlider.value;

        //Item cost text multiplied by amount
        Label costText = overlayInstance.Q("CostText") as Label;
        costText.text = totalCost.ToString();

        TogglePurchaseConfirmButtonBasedOnCost(totalCost);
    }

    private void HidePurchaseOverlay()
    {
        if (overlayInstance == null)
        {
            return;
        }

        cancelPurchaseButton.UnregisterCallback<ClickEvent>(OnCancelButtonClicked);

        overlayInstance.RemoveFromHierarchy();
        overlayInstance = null;
    }

    #endregion


    #region Button Events
    private void OnCategoryTabButtonClicked(ClickEvent evt)
    {
        SelectCategoryTab(evt.currentTarget as VisualElement);
    }

    private void OnShopItemRowClicked(ClickEvent evt, ShopEntry clickedEntry)
    {
        VisualElement clickedRow = evt.currentTarget as VisualElement;

        if (selectedShopRow == clickedRow)
        {
            return;
        }

        DeselectCurrentShopRow();

        selectedShopRow = clickedRow;
        selectedShopRow.AddToClassList("selected");

        ShowItemInfo(clickedEntry);
    }

    private void OnBuyButtonClicked(ClickEvent evt, ShopEntry clickedEntry)
    {
        evt.StopPropagation();

        itemInfoContainer.AddToClassList("hidden");
        DeselectCurrentShopRow();

        currentItemDisplayed = clickedEntry;
        root.Q("InventoryPanel").AddToClassList("closed");
        ShowPurchaseOverlay(); //Take clicked entry as parameter
    }

    private void OnCancelButtonClicked(ClickEvent evt)
    {
        CloseItemUsageMenu();
    }

    private void OnConfirmButtonClicked(ClickEvent evt, ShopEntry purchasedEntry)
    {
        inventorySystem.SubtractMoney(purchasedEntry.cost * overlayItemAmountSlider.value);

        for (int i = 0; i < overlayItemAmountSlider.value; i++)
        {
            inventorySystem.Additem(purchasedEntry.item);
        }

        historySystem?.LogPurchase(purchasedEntry.item, purchasedEntry.cost, overlayItemAmountSlider.value);
        Debug.Log($"[History] Bought {overlayItemAmountSlider.value}x {purchasedEntry.item.name} for {purchasedEntry.cost * overlayItemAmountSlider.value} coins.");

        lastPurchaseWasEquipable = purchasedEntry.item.type == ItemType.Equipable;

        //Persist right away - otherwise only quit/pause saves, and leaving Main reloads the old save.
        LoadAndSaveManager.Instance?.SaveItems();

        OpenConfirmationOverlay();
    }
    private void CloseConfirmationOverlay()
    {
        CloseItemUsageMenu();

        if (lastPurchaseWasEquipable)
        {
            lastPurchaseWasEquipable = false;
            TutorialEvents.Raise(TutorialEvents.CosmeticBought); // after closing, so the tutorial can leave the shop
        }
    }

    private void OnContinueShoppingClicked(ClickEvent evt)
    {
        CloseConfirmationOverlay();
    }

    private void OnUseOnVippetClicked(ClickEvent evt, Item item)
    {
        PinToFirstSlot(item);
        HidePurchaseOverlay();
        lastPurchaseWasEquipable = false;
        MainUIController.Instance.ShowAnimalTab(); // rebuilds the shop tab away; Pet tab reads the pins on build
    }
    private void OnSliderAmountButtonClicked(ClickEvent evt, int valueChange)
    {
        overlayItemAmountSlider.value += valueChange;
    }

    private void OnSliderValueChanged(ChangeEvent<int> evt)
    {
        overlayItemAmountText.text = overlayItemAmountSlider.value.ToString();

        UpdateItemOverlayCostAndConfirmation();
    }

    #endregion
}

