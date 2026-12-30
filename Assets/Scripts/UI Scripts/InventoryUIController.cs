using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class InventoryUIController
{
    private VisualElement root;
    private VisualTreeAsset inventorySlotTemplate;
    private InventorySystem inventorySystem;
    
    private VisualElement equipablesScrollViewList;
    private VisualElement consumablesScrollViewList;
    private VisualElement pinnedScollViewList;
    private VisualElement equipablesGrid;
    private Button wardrobeShopButton;
    private VisualElement closetEmptyState;
    private VisualElement consumablesGrid;
    private VisualElement pinnedGrid;

    //Category tab buttons
    private Button firstTabButton;
    private Button secondTabButton;
    private Button thirdTabButton;
    private Button fourthTabButton;
    private VisualElement[] tabButtons = new VisualElement[4];

    private VisualElement itemInfoContainer;
    private Label itemNameLabel;
    private Label itemDescriptionLabel;
    private Label itemOwnedLabel;
    private Label itemEquippedLabel;
    private VisualElement pinnedItemInfoTextContainer;
    private Label pinnedItemsAmountLabel;

    private VisualElement selectedInventorySlot;

    private int amountOfPinnedItems = 0;
    private int maxAmountOfPinnedItems = InventorySystem.MaxPinnedItems;

    // When true, open straight to the Favoriter (pinned) category instead of the
    // default Consumables one.
    private bool openOnPinnedTab;
    private bool inventoryWardrobeMode;

    public InventoryUIController(VisualElement root, InventorySystem inventorySystem, VisualTreeAsset inventorySlotTemplate, bool openOnPinnedTab = false, bool inventoryWardrobeMode = false, Action openShop = null)
    {
        this.root = root;
        this.inventorySystem = inventorySystem;
        this.inventorySlotTemplate = inventorySlotTemplate;
        this.openOnPinnedTab = openOnPinnedTab;
        this.inventoryWardrobeMode = inventoryWardrobeMode;

        Initialize();

        if (wardrobeShopButton != null && openShop != null)
        {
            wardrobeShopButton.clicked += openShop;
        }
    }

    public void Initialize()
    {

        if (inventorySystem == null)
        {
            Debug.LogWarning("Warning! Inventory UI is unable to find an active InventorySystem in this scene. Inventory will not work as intended!");
        }

        root.dataSource = inventorySystem;

        //Initialze UI elements
        equipablesScrollViewList = root.Q("EquipablesList");
        consumablesScrollViewList = root.Q("ConsumablesList");
        pinnedScollViewList = root.Q("PinnedList");
        equipablesGrid = root.Q("EquipablesGrid");
        wardrobeShopButton = root.Q<Button>("WardrobeShopButton");
        closetEmptyState = root.Q("ClosetEmptyState");
        consumablesGrid = root.Q("ConsumablesGrid");
        pinnedGrid = root.Q("PinnedGrid");
        pinnedItemInfoTextContainer = root.Q("InfoTextContainer");
        pinnedItemsAmountLabel = root.Q("PinnedItemsCounterText") as Label;

        itemInfoContainer = root.Q("ItemInfoContainer");
        itemInfoContainer.AddToClassList("hidden");

        itemNameLabel = root.Q("ItemName") as Label;
        itemDescriptionLabel = root.Q("ItemDescptionLabel") as Label;
        itemOwnedLabel = root.Q("OwnedText") as Label;
        itemEquippedLabel = root.Q("EquippedText") as Label;

        //Set up item category tabs
        firstTabButton = root.Q("FirstTabButton") as Button;
        firstTabButton.RegisterCallback<ClickEvent>(OnCategoryTabButtonClicked);
        tabButtons[0] = firstTabButton;

        secondTabButton = root.Q("SecondTabButton") as Button;
        secondTabButton.RegisterCallback<ClickEvent>(OnCategoryTabButtonClicked);
        tabButtons[1] = secondTabButton;

        thirdTabButton = root.Q("ThirdTabButton") as Button;
        thirdTabButton.RegisterCallback<ClickEvent>(OnCategoryTabButtonClicked);
        tabButtons[2] = thirdTabButton;

        fourthTabButton = root.Q("FourthTabButton") as Button;
        fourthTabButton.RegisterCallback<ClickEvent>(OnCategoryTabButtonClicked);
        tabButtons[3] = fourthTabButton;

        InitializePinnedItems();

        DisplayItems();
        StyleInventoryToCorrectMode();

        if (openOnPinnedTab)
        {
            SelectCategoryTab(fourthTabButton);
        }
    }

    private void DisplayItems()
    {
        ClearCurrentlyDisplayedItems();

        //Get new list of currently held items.
        List<Item> itemsToDisplay = inventorySystem.GetCurrentItems();
        bool hasEquipableItems = false;

        foreach (Item item in itemsToDisplay)
        {
            VisualElement uiElement = inventorySlotTemplate.Instantiate();

            //Set correct item image for inventory slot.
            Image img = uiElement.Q("Icon") as Image;
            img.vectorImage = item.icon;

            //Mark as pinned
            if (item.pinnableToHomescreen == true)
            {
                //SET UP AN INVENTORY SLOT COPY - TEMPORARY CODE
                VisualElement slotCopy = inventorySlotTemplate.Instantiate();
                pinnedGrid.Add(slotCopy);

                //Set correct item image for inventory slot.
                Image copyImg = slotCopy.Q("Icon") as Image;
                copyImg.vectorImage = item.icon;

                VisualElement pinBadge = slotCopy.Q("PinBadge");
                pinBadge.RemoveFromClassList("hidden");

                if (item.isPinned == true)
                {
                    pinBadge.AddToClassList("favourited");
                }

                if (item.type == ItemType.Equipable)
                {
                    //Don't display amount on equipables
                    slotCopy.Q("AmountContainer").AddToClassList("hidden");
                }
                else
                {
                    //Display correct amount depending on value in item asset.
                    Label lblCopy = slotCopy.Q("Amount") as Label;
                    lblCopy.text = item.amount.ToString();
                }

                Button copyCardButton = slotCopy.Q("InventorySlot") as Button;
                copyCardButton.RegisterCallback<ClickEvent, Item>(OnInventorySlotClicked, item);

                //Set up button click for pinning feature
                Button pinButton = slotCopy.Q("PinButton") as Button;
                pinButton.RegisterCallbackOnce<ClickEvent, Item>(OnPinButtonClicked, item);

                Button copyUseButton = slotCopy.Q("UseItemButton") as Button;
                copyUseButton.RegisterCallback<ClickEvent, Item>(OnUseButtonClicked, item);
            }

            if (item.type == ItemType.Equipable)
            {
                //Don't display amount on equipables
                uiElement.Q("AmountContainer").AddToClassList("hidden");

                //Update button text
                var button = uiElement.Q<Button>("UseItemButton");
                button.text = "Equip";
                button.RemoveFromClassList("hidden");

                if(inventorySystem.CheckItemEquipped(item)) //If item is already equipped
                {
                    button.text = "Unequip";
                    button.AddToClassList("use-button-unequip-mode");
                }
            }
            else
            {
                //Display correct amount depending on value in item asset.
                Label lbl = uiElement.Q("Amount") as Label;
                lbl.text = item.amount.ToString();
            }

            //Display inventory slot in correct scroll-list.
            switch (item.type)
            {
                case ItemType.Equipable:
                    equipablesGrid.Add(uiElement);
                    hasEquipableItems = true;
                    break;
                case ItemType.Consumable:
                    consumablesGrid.Add(uiElement);
                    break;
                default:
                    Debug.LogWarning("Itemtype matches no defined type - Something has gone wrong!");
                    break;
            }

            //Set up button click event for instantiated inventory slot.
            Button cardButton = uiElement.Q("InventorySlot") as Button;
            cardButton.RegisterCallback<ClickEvent, Item>(OnInventorySlotClicked, item);

            Button useButton = uiElement.Q("UseItemButton") as Button;
            useButton.RegisterCallback<ClickEvent, Item>(OnUseButtonClicked, item);
        }

        bool showEmptyCloset = inventoryWardrobeMode && !hasEquipableItems;
        closetEmptyState?.EnableInClassList("closed", !showEmptyCloset);
        equipablesScrollViewList.parent.EnableInClassList("closed", showEmptyCloset);
    }

    private void ClearCurrentlyDisplayedItems()
    {
        //Delete existing inventory slots
        List<VisualElement> currentInventorySlots = root.Query("InventorySlotWrapper").ToList();

        foreach (VisualElement item in currentInventorySlots)
        {
            item.RemoveFromHierarchy();
        }
    }

    private void StyleInventoryToCorrectMode()
    {
        if(inventoryWardrobeMode == true)
        {
            //Set up for only showing equipable items (wardrobe mode)
            SelectCategoryTab(firstTabButton);

            //Hide all category tabs since they are not usen in VS-version
            firstTabButton.AddToClassList("hidden");
            secondTabButton.AddToClassList("hidden");
            thirdTabButton.AddToClassList("hidden");
            fourthTabButton.AddToClassList("hidden");

            root.AddToClassList("closet-mode");
            root.Q("TopContainer").AddToClassList("closed");
            root.Q("TabCategoriesContaier").AddToClassList("closed");
            root.Q("ClosetBadge").RemoveFromClassList("closed");
            root.Q("ClosetCategoryBanner").RemoveFromClassList("closed");

            var listPanel = root.Q("ScrollViewsContainer");
            listPanel.RemoveFromClassList("inventory-lists");
            listPanel.AddToClassList("shop-list-panel");

            OutlinedTitle.AddOutline(root.Q<Label>("ClosetTitle"));
            OutlinedTitle.AddOutline(root.Q<Label>("ClosetCategoryTitle"));
        }
        else
        {
            //Only show pin-screen with consumables.
            SelectCategoryTab(fourthTabButton);

            //Hide all category tabs since they are not usen in VS-version
            firstTabButton.AddToClassList("hidden");
            secondTabButton.AddToClassList("hidden");
            thirdTabButton.AddToClassList("hidden");
            fourthTabButton.AddToClassList("hidden");

            //Update icon and text header
            Label headerText = root.Q("InventoryHeader") as Label;
            headerText.text = "Bag";

            VisualElement icon = root.Q("InventoryIcon");
            var vectorImage = Resources.Load<VectorImage>("Icons/Backpack");
            icon.style.backgroundImage = new StyleBackground(vectorImage);
        }
    }

    private void SelectCategoryTab(VisualElement selectedTab)
    {
        if (selectedTab.ClassListContains("tab-selected"))
        {
            return;
        }

        if (selectedInventorySlot != null)
        {
            DeselectCurrentItem();
        }

        //Apply correct style based on selection
        foreach (VisualElement v in tabButtons)
        {
            if (v.ClassListContains("tab-selected"))
            {
                v.RemoveFromClassList("tab-selected");
            }
        }
        selectedTab.AddToClassList("tab-selected");


        //Show correct item list view depending based on selected tab

        if (selectedTab == tabButtons[0]) //Equipables
        {
            equipablesScrollViewList.RemoveFromClassList("closed");

            consumablesScrollViewList.AddToClassList("closed");
            pinnedScollViewList.AddToClassList("closed");

            pinnedItemInfoTextContainer.AddToClassList("hidden");
        }
        else if (selectedTab == tabButtons[1]) //Consumables
        {
            consumablesScrollViewList.RemoveFromClassList("closed");

            equipablesScrollViewList.AddToClassList("closed");
            pinnedScollViewList.AddToClassList("closed");

            pinnedItemInfoTextContainer.AddToClassList("hidden");
        }
        else if (selectedTab == tabButtons[2]) //Empty
        {
            equipablesScrollViewList.AddToClassList("closed");
            consumablesScrollViewList.AddToClassList("closed");
            pinnedScollViewList.AddToClassList("closed");

            pinnedItemInfoTextContainer.AddToClassList("hidden");
        }
        else if(selectedTab == tabButtons[3]) //Pinned
        {
            pinnedScollViewList.RemoveFromClassList("closed");

            equipablesScrollViewList.AddToClassList("closed");
            consumablesScrollViewList.AddToClassList("closed");

            pinnedItemInfoTextContainer.RemoveFromClassList("hidden");
        }
    }
    private void DeselectCurrentItem()
    {

        selectedInventorySlot.RemoveFromClassList("selected");
        selectedInventorySlot = null;

        itemInfoContainer.AddToClassList("hidden");

    }

    private void UnregisterClickEvents()
    {
        firstTabButton.UnregisterCallback<ClickEvent>(OnCategoryTabButtonClicked);
        secondTabButton.UnregisterCallback<ClickEvent>(OnCategoryTabButtonClicked);
        thirdTabButton.UnregisterCallback<ClickEvent>(OnCategoryTabButtonClicked);
        fourthTabButton.UnregisterCallback<ClickEvent>(OnCategoryTabButtonClicked);
    }
    private void InitializePinnedItems()
    {
        List<Item> items = inventorySystem.GetCurrentItems();

        foreach (Item item in items)
        {
            if (item.isPinned)
            {
                amountOfPinnedItems++;
            }
        }

        if(amountOfPinnedItems > maxAmountOfPinnedItems)
        {
            Debug.LogWarning("Warning! Amount of pinned items exceed the allowed amount. Pin feature might not work properly");
        }

        UpdatePinnedItemsText();
    }

    private void AddPinnedItem(Item item)
    {
        if(amountOfPinnedItems < maxAmountOfPinnedItems)
        {
            item.isPinned = true;
            amountOfPinnedItems++;
        }

        UpdatePinnedItemsText();
    }

    private void RemovePinnedItem(Item item)
    {
        item.isPinned = false;

        amountOfPinnedItems--;

        if(amountOfPinnedItems < 0)
        {
            amountOfPinnedItems = 0;
        }

        UpdatePinnedItemsText();
    }

    private void UpdatePinnedItemsText()
    {
        pinnedItemsAmountLabel.text = amountOfPinnedItems.ToString() + " / " + maxAmountOfPinnedItems.ToString();
    }

    #region Button Events

    private void OnCategoryTabButtonClicked(ClickEvent evt)
    {
        SelectCategoryTab(evt.currentTarget as VisualElement);
    }

    private void OnInventorySlotClicked(ClickEvent evt, Item clickedItem)
    {
        //Highlight selected inventory slot
        if (selectedInventorySlot == evt.currentTarget as VisualElement)
        {
            return;
        }

        if(selectedInventorySlot !=  null)
        {
            selectedInventorySlot.RemoveFromClassList("selected");
        }

        selectedInventorySlot = evt.currentTarget as VisualElement;
        selectedInventorySlot.AddToClassList("selected");

        //Update name and description text
        itemNameLabel.text = clickedItem.displayName;
        itemDescriptionLabel.text = clickedItem.description;
        itemOwnedLabel.text = "Owned: " + clickedItem.amount;

        if (clickedItem.type == ItemType.Equipable && IsItemEquipped(clickedItem))
        {
            itemEquippedLabel.RemoveFromClassList("hidden");
        }
        else
        {
            itemEquippedLabel.AddToClassList("hidden");
        }

        //Display info box
        itemInfoContainer.RemoveFromClassList("hidden");
    }

    private bool IsItemEquipped(Item item)
    {
        EquipmentLoadout loadout = inventorySystem.currentEquipment;

        return loadout != null && (loadout.GetEquippedHeadItem() == item || loadout.GetEquippedFaceItem() == item || loadout.GetEquippedNeckItem() == item);
    }

    private void OnPinButtonClicked(ClickEvent evt, Item item)
    {
        evt.StopPropagation();

        //Toggle pinned status
        if(item.isPinned == true)
        {
            RemovePinnedItem(item);
        }
        else
        {
            AddPinnedItem(item);
        }

        DisplayItems();
    }

    private void OnUseButtonClicked(ClickEvent evt, Item clickedItem)
    {
        inventorySystem.UseItem(clickedItem);

        if (selectedInventorySlot != null)
        {
            DeselectCurrentItem();
        }

        DisplayItems();

        if (clickedItem.type == ItemType.Equipable && inventorySystem.CheckItemEquipped(clickedItem))
        {
            TutorialEvents.Raise(TutorialEvents.ItemEquipped);
        }
    }

    #endregion

}
