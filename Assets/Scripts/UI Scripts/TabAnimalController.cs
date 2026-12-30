using System;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

public class TabAnimalController
{
    private VisualElement root;
    private InventorySystem inventorySystem;

    private Button backpackButton;

    private Button firstPinnedButton;
    private Button secondPinnedButton;
    private Button thirdPinnedButton;
    private Button fourthPinnedButton;
    private Button fifthPinnedButton;

    private bool pinnedItemIsPressed = false;
    private IVisualElementScheduledItem scheduledButtonEvent;
    List<Item> pinnedItems;
    private Item currentlySpawnedConsumableItem;

    // Same order as the Needs enum.
    private static readonly string[] needRadialNames = { "hungryRadial", "happyRadial", "sleepRadial", "socialRadial", "hygieneRadial" };
    private static readonly string[] needIcons = { "Icons/pizza-slice", "Icons/happy-face", "Icons/bed-frame", "Icons/people", "Icons/shower" };

    private const int NeedsPopupFillDelayMs = 300; // lets the popup fade in first
    private const int NeedsPopupFillMs = 800;
    private const int NeedsPopupVisibleMs = 2500;

    private VisualElement needsPopup;
    private readonly RadialProgress[] needRadials = new RadialProgress[needRadialNames.Length];
    private IVisualElementScheduledItem fillNeedsPopup;
    private IVisualElementScheduledItem hideNeedsPopup;

    public TabAnimalController(VisualElement root, InventorySystem inventorySystem)
    {
        this.root = root;
        this.inventorySystem = inventorySystem;

        Initialize();
    }

    private void Initialize()
    {
        var backpackButtonInstance = root.Q<TemplateContainer>("backpackButton");
        backpackButton = backpackButtonInstance?.Q<Button>();

        var firstPinnedButtonInstance = root.Q<TemplateContainer>("firstPinButton");
        firstPinnedButton = firstPinnedButtonInstance?.Q<Button>();
        var secondPinnedButtonInstance = root.Q<TemplateContainer>("secondPinButton");
        secondPinnedButton = secondPinnedButtonInstance?.Q<Button>();
        var thirdPinnedButtonInstance = root.Q<TemplateContainer>("thirdPinButton");
        thirdPinnedButton = thirdPinnedButtonInstance?.Q<Button>();
        var fourthPinnedButtonInstance = root.Q<TemplateContainer>("fourthPinButton");
        fourthPinnedButton = fourthPinnedButtonInstance?.Q<Button>();
        var fifthPinnedButtonInstance = root.Q<TemplateContainer>("fifthPinButton");
        fifthPinnedButton = fifthPinnedButtonInstance?.Q<Button>();

        // Matches the bottom-nav shop button in MainUI (BottomTabButton template).
        SetupButtonByPath(backpackButton, "Icons/Backpack", "Backpack");
        backpackButton.AddToClassList("sfx-bag"); // see UIButtonSounds

        needsPopup = root.Q<VisualElement>("needsPopup");
        for (int i = 0; i < needRadials.Length; i++)
        {
            needRadials[i] = needsPopup.Q<RadialProgress>(needRadialNames[i]);
            needRadials[i].SetIcon(needIcons[i]);
        }

        UpdatePinnedItemsButtons();

        backpackButton.clicked += () => MainUIController.Instance.ShowBackpackFromPetTab();

        AnimateTabEntrance();
    }

    private void AnimateTabEntrance()
    {
        backpackButton.schedule.Execute(() => PopIn(backpackButton)).StartingIn(20);

        var pinnedButtons = new[] { firstPinnedButton, secondPinnedButton, thirdPinnedButton, fourthPinnedButton, fifthPinnedButton };
        foreach (var button in pinnedButtons)
        {
            button.schedule.Execute(() => PopIn(button)).StartingIn(140);
        }
    }

    private void PopIn(VisualElement element)
    {
        element.style.opacity = 1;
        element.style.scale = new StyleScale(new Scale(Vector3.one));
    }

    void SetupButtonByPath(Button tab, string iconPath, string text)
    {
        Debug.Assert(tab != null);

        var icon = tab.Q<VisualElement>("icon");
        var label = tab.Q<Label>("label");

        var vectorImage = Resources.Load<VectorImage>(iconPath);
        icon.style.backgroundImage = new StyleBackground(vectorImage);

        label.text = text;
    }

    void SetupButtonByReference(Button tab, VectorImage vectorImage, string text)
    {
        var icon = tab.Q<VisualElement>("icon");
        var label = tab.Q<Label>("label");

        icon.style.backgroundImage = new StyleBackground(vectorImage);
        label.text = text;
    }

    private void UpdateAmountBadge(Button button, int amount)
    {
        var badge = button.Q<Label>("amountLabel");
        badge.text = amount.ToString();
        badge.style.display = DisplayStyle.Flex;
    }

    private void ClearAmountBadge(Button button)
    {
        var badge = button.Q<Label>("amountLabel");
        badge.text = "";
        badge.style.display = DisplayStyle.None;
    }

    private void SetUpPinnedButtonsClickEvents(Button pinnedButton, Item item)
    {
        //Store data on the button itself
        pinnedButton.userData = item;

        //Ensure no duplicate registrations
        pinnedButton.UnregisterCallback<PointerDownEvent>(OnPinnedButtonHeldDown, TrickleDown.TrickleDown);
        pinnedButton.UnregisterCallback<PointerUpEvent>(OnPinnedButtonReleased);
        pinnedButton.UnregisterCallback<PointerLeaveEvent>(OnPinnedButtonLeave);

        //Register callbacks
        pinnedButton.RegisterCallback<PointerDownEvent>(OnPinnedButtonHeldDown, TrickleDown.TrickleDown);
        pinnedButton.RegisterCallback<PointerUpEvent>(OnPinnedButtonReleased);
        pinnedButton.RegisterCallback<PointerLeaveEvent>(OnPinnedButtonLeave);
    }

    private void CancelLongPress()
    {
        pinnedItemIsPressed = false;

        if(scheduledButtonEvent != null)
        {
            scheduledButtonEvent.Pause();
            scheduledButtonEvent = null;
        }
    }

    private void UpdatePinnedItemsButtons()
    {
        pinnedItems = new List<Item>();
        
        //Find all pinned items in player inventory
        List<Item> itemList = inventorySystem.GetCurrentItems();

        
        foreach (Item item in itemList)
        {
            if (item.isPinned)
            {
                pinnedItems.Add(item);
            }
        }
        
        if(pinnedItems.Count > 5)
        {
            Debug.LogWarning("Warning! Number of pinned items (#" + pinnedItems.Count + ") exceed the amount of UI buttons that exist (#5). Every pinned item won't be displayed properly");
        }

        //Populate pinned buttons UI with correct icon/text.

        var pinnedButtons = new[] {firstPinnedButton, secondPinnedButton, thirdPinnedButton, fourthPinnedButton, fifthPinnedButton};

        for (int i = 0; i < pinnedButtons.Length; i++)
        {
            if(i < pinnedItems.Count)
            {
                SetupButtonByReference(pinnedButtons[i], pinnedItems[i].icon, "");
                UpdateAmountBadge(pinnedButtons[i], pinnedItems[i].amount);
                SetUpPinnedButtonsClickEvents(pinnedButtons[i], pinnedItems[i]);
            }
            else
            {
                //Set up button with a dummy picture.
                SetupButtonByPath(pinnedButtons[i], "Icons/hexagon-white-border", "");
                ClearAmountBadge(pinnedButtons[i]);
            }
        }
    }

    private void HandleItemUsed()
    {
        bool wasFed = currentlySpawnedConsumableItem.interaction == ItemInteraction.Feed;

        int[] needsBefore = ReadNeeds();
        inventorySystem.UseItem(currentlySpawnedConsumableItem);
        ShowNeedsPopup(currentlySpawnedConsumableItem, needsBefore, ReadNeeds());

        UnsubscribeFromInteractSystemEvents();
        UnregisterAllPinnedButtonEvents();
        UpdatePinnedItemsButtons();

        // Only food completes the tutorial's "feed me" step; cleaning just brings the overlay back.
        TutorialEvents.Raise(wasFed ? TutorialEvents.VippetFed : TutorialEvents.FeedingEnded);
    }

    private int[] ReadNeeds()
    {
        var values = new int[needRadials.Length];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = inventorySystem.needSystem.GetNeed((Needs)i);
        }
        return values;
    }

    // Shows only the needs the item affects (also when already full) and fills them from the old to the new value.
    private void ShowNeedsPopup(Item item, int[] before, int[] after)
    {
        if (item.effects.Count == 0) return;

        for (int i = 0; i < needRadials.Length; i++)
        {
            bool affected = item.effects.Exists(effect => (int)effect.affectedNeed == i);
            needRadials[i].style.display = affected ? DisplayStyle.Flex : DisplayStyle.None;
            needRadials[i].Progress = before[i] / 100f;
        }

        needsPopup.AddToClassList("visible");

        // Restart the timers if another item is used while the popup is showing.
        fillNeedsPopup?.Pause();
        fillNeedsPopup = needsPopup.schedule.Execute(() =>
        {
            for (int i = 0; i < needRadials.Length; i++)
            {
                if (before[i] == after[i]) continue;

                needRadials[i].experimental.animation.Start(before[i] / 100f, after[i] / 100f, NeedsPopupFillMs,
                    (element, value) => ((RadialProgress)element).Progress = value);
            }
        });
        fillNeedsPopup.ExecuteLater(NeedsPopupFillDelayMs);

        hideNeedsPopup?.Pause();
        hideNeedsPopup = needsPopup.schedule.Execute(() => needsPopup.RemoveFromClassList("visible"));
        hideNeedsPopup.ExecuteLater(NeedsPopupVisibleMs);
    }

    private void HandleItemDropped()
    {
        UnsubscribeFromInteractSystemEvents();
        UpdatePinnedItemsButtons();
        TutorialEvents.Raise(TutorialEvents.FeedingEnded);
    }

    private void UnsubscribeFromInteractSystemEvents()
    {
        VippetItemInteractSystem.Instance.OnItemUsed -= HandleItemUsed;
        VippetItemInteractSystem.Instance.OnItemDropped -= HandleItemDropped;
    }

    private void OnPinnedButtonHeldDown(PointerDownEvent evt)
    {
        if (pinnedItemIsPressed == false)
        {
            var button = (Button)evt.currentTarget;
            var item = (Item)button.userData;

            pinnedItemIsPressed = true;
            button.AddToClassList("active");
            Debug.Log(button.name + " clicked!");

            scheduledButtonEvent = button.schedule.Execute(() =>
            {
                if (pinnedItemIsPressed)
                {
                    button.RemoveFromClassList("active");

                    currentlySpawnedConsumableItem = item;

                    VippetItemInteractSystem.Instance.SpawnConsumableRepresentation(item);
                    VippetItemInteractSystem.Instance.OnItemUsed += HandleItemUsed;
                    VippetItemInteractSystem.Instance.OnItemDropped += HandleItemDropped;
                    TutorialEvents.Raise(TutorialEvents.FeedingStarted);
                }

            }).StartingIn(2000); //Milliseconds
        }
    }

    private void OnPinnedButtonReleased(PointerUpEvent evt)
    {
        var button = (Button)evt.currentTarget;
        button.RemoveFromClassList("active");

        CancelLongPress();
    }

    private void OnPinnedButtonLeave(PointerLeaveEvent evt)
    {
        var button = (Button)evt.currentTarget;
        button.RemoveFromClassList("active");

        CancelLongPress();
    }

    private void UnregisterAllPinnedButtonEvents()
    {
        var pinnedButtons = new[] { firstPinnedButton, secondPinnedButton, thirdPinnedButton, fourthPinnedButton, fifthPinnedButton };

        for (int i = 0; i < pinnedButtons.Length; i++)
        {
            pinnedButtons[i].UnregisterCallback<PointerDownEvent>(OnPinnedButtonHeldDown, TrickleDown.TrickleDown);
            pinnedButtons[i].UnregisterCallback<PointerUpEvent>(OnPinnedButtonReleased);
            pinnedButtons[i].UnregisterCallback<PointerLeaveEvent>(OnPinnedButtonLeave);
        }
    }
}