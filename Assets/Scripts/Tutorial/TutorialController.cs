using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

// First-run tutorial shown on top of MainUI. The vippet's bubble walks through the steps; a step with
// waitForEvent shows a disabled Continue and moves on as soon as the player does the task on the highlighted element.
// Everything outside the highlighted element is blocked while the tutorial runs.
public class TutorialController
{
    private const string ActiveClass = "tutorialActive";
    private const string DotClass = "tutorialStepDot";
    private const string DotCurrentClass = "current";
    private const string DotDoneClass = "done";

    // Space between the target and the ring/hole, and between the target and the bubble.
    private const float HolePadding = 14f;
    private const float BubbleGap = 60f;

    private readonly VisualElement root;
    private InventorySystem inventorySystem;

    // MainUI outlives the Main scene, and each Main load creates a new InventorySystem.
    public void SetInventorySystem(InventorySystem inventorySystem)
    {
        this.inventorySystem = inventorySystem;
    }
    private readonly int rewardCoins;
    private readonly Item tutorialFoodItem;

    private readonly VisualElement overlay;
    private readonly VisualElement blockerTop;
    private readonly VisualElement blockerBottom;
    private readonly VisualElement blockerLeft;
    private readonly VisualElement blockerRight;
    private readonly VisualElement blockerHole;
    private readonly VisualElement highlightRing;
    private readonly VisualElement dimLayer;
    private readonly VisualElement bubbleRow;

    // The dim is drawn by dimLayer with a hole cut out, so the hole can be round. The blockers only block input.
    private static readonly Color DimColor = new Color(0f, 0f, 0f, 0.55f);
    private bool dimHasHole;
    private bool dimHoleCircle;
    private Rect dimHoleRect;
    private readonly Label nameTag;
    private readonly VisualElement stepDots;
    private readonly Label text;
    private readonly Button backButton;
    private readonly Button skipButton;
    private readonly Button continueButton;

    private List<TutorialStep> steps;
    private int index;
    private bool taskDone;
    private readonly HashSet<int> completedSteps = new HashSet<int>();
    private IVisualElementScheduledItem layoutTracker;
    private float homeBubbleTop = float.NaN;

    public bool IsRunning { get; private set; }

    public TutorialController(VisualElement root, InventorySystem inventorySystem, int rewardCoins, Item tutorialFoodItem)
    {
        this.root = root;
        this.inventorySystem = inventorySystem;
        this.rewardCoins = rewardCoins;
        this.tutorialFoodItem = tutorialFoodItem;

        overlay = root.Q<VisualElement>("tutorialOverlay");
        if (overlay == null)
        {
            Debug.LogWarning("TutorialController: no tutorialOverlay in MainUI, tutorial disabled.");
            return;
        }

        // The <ui:Instance> wrapper must not swallow taps when the overlay is hidden.
        if (overlay.parent != null)
            overlay.parent.pickingMode = PickingMode.Ignore;

        blockerTop = overlay.Q<VisualElement>("blockerTop");
        blockerBottom = overlay.Q<VisualElement>("blockerBottom");
        blockerLeft = overlay.Q<VisualElement>("blockerLeft");
        blockerRight = overlay.Q<VisualElement>("blockerRight");
        blockerHole = overlay.Q<VisualElement>("blockerHole");
        highlightRing = overlay.Q<VisualElement>("highlightRing");
        bubbleRow = overlay.Q<VisualElement>("tutorialBubbleRow");
        nameTag = overlay.Q<Label>("tutorialNameTag");
        stepDots = overlay.Q<VisualElement>("tutorialStepDots");
        text = overlay.Q<Label>("tutorialText");
        backButton = overlay.Q<Button>("tutorialBackButton");
        skipButton = overlay.Q<Button>("tutorialSkipButton");
        continueButton = overlay.Q<Button>("tutorialContinueButton");

        // First child, so it draws under the ring and the bubble.
        dimLayer = new VisualElement { name = "tutorialDim", pickingMode = PickingMode.Ignore };
        dimLayer.style.position = Position.Absolute;
        dimLayer.style.left = 0f;
        dimLayer.style.top = 0f;
        dimLayer.style.right = 0f;
        dimLayer.style.bottom = 0f;
        dimLayer.generateVisualContent += DrawDim;
        overlay.Insert(0, dimLayer);

        backButton.clicked += Back;
        skipButton.clicked += Skip;
        continueButton.clicked += Continue;

        overlay.style.display = DisplayStyle.None;
    }

    // The tutorial's content: needs, then feeding (in the Pet tab), wardrobe and chat, and finally the map.
    // Steps that live on a specific screen navigate there in onEnter, so Back works across the Pet tab too.
    private List<TutorialStep> BuildSteps()
    {
        return new List<TutorialStep>
        {
            new TutorialStep
            {
                text = "Hi! I'm {name}.\nTap the colored dots to open my needs and see how I'm feeling.",
                targetName = "needsDotsRow",
                waitForEvent = TutorialEvents.NeedsToggled,
                onEnter = CollapseNeeds,
            },
            new TutorialStep
            {
                text = "My five meters show hunger, hygiene, social needs, activity and sleep. They help you know how I feel.",
                targetName = "needsStatsContainer",
                onEnter = r => r.Q<VisualElement>("tabStartRoot")?.AddToClassList("needsExpanded"),
            },
            new TutorialStep
            {
                text = "Come a little closer.\nTap the paw next to the map for focus mode. That's where you can feed me!",
                targetName = "tabAnimal",
                circleHighlight = true,
                waitForEvent = TutorialEvents.PetTabOpened,
                onEnter = r => { EnsureFoodToFeed(); ShowStartScreen(r); },
            },
            // The first pinned-food slot always holds a snack: EnsureFoodToFeed pins one if there was none.
            new TutorialStep
            {
                text = "I'm a little hungry...\nHold a snack until I get excited, then drag it to my mouth!",
                targetName = "firstPinButton",
                circleHighlight = true,
                waitForEvent = TutorialEvents.VippetFed,
                onEnter = ShowPetScreen,
            },
            new TutorialStep
            {
                text = "Mmm, yummy! Thank you!\nSnacks fill up my meters. Pin your favorites in the backpack to keep them here.",
                onEnter = ShowPetScreen,
            },
            new TutorialStep
            {
                text = "This is the shop!\nYou can buy more snacks and cool stuff here. Tap it to take a look.",
                targetName = "tabShop",
                circleHighlight = true,
                waitForEvent = TutorialEvents.ShopOpened,
                onEnter = r => { EnsureCanAffordCosmetic(); ShowStartScreen(r); },
            },
            // The whole shop is usable; any equipable counts. Finishes when the "Added to your bag!" card is tapped away.
            new TutorialStep
            {
                text = "Ooh, look at all this!\nBuy me a hat so I look extra cool. Tap Buy on one you like!",
                targetName = "activeTab",
                freeInteraction = true,
                waitForEvent = TutorialEvents.CosmeticBought,
                onEnter = ShowShopScreen,
            },
            new TutorialStep
            {
                text = "Wow, I love it!\nLet's put it on. Tap the hanger to open my wardrobe.",
                targetName = "tabWardrobe",
                circleHighlight = true,
                waitForEvent = TutorialEvents.WardrobeOpened,
                onEnter = ShowStartScreen,
            },
            // Short pause after equipping so the player sees it on the vippet before heading back.
            new TutorialStep
            {
                text = "Here it is!\nTap Equip to put it on me.",
                targetName = "activeTab",
                freeInteraction = true,
                waitForEvent = TutorialEvents.ItemEquipped,
                advanceDelayMs = 1500,
                onEnter = ShowWardrobeScreen,
            },
            // Last step: tapping the map finishes the tutorial and the map scene opens.
            new TutorialStep
            {
                text = "Looking good! Now I'm ready for an adventure!\nTap the map and let's do a fun quest together.",
                targetName = "tabMap",
                circleHighlight = true,
                waitForEvent = TutorialEvents.MapOpened,
                onEnter = ShowStartScreen,
            },
        };
    }

    // The expanded needs panel would cover the bubble and the vippet on the later steps.
    private static void CollapseNeeds(VisualElement root)
    {
        root.Q<VisualElement>("tabStartRoot")?.RemoveFromClassList("needsExpanded");
    }

    // Back from a Pet-tab step returns to the Start hub; forward it's already there.
    private static void ShowStartScreen(VisualElement root)
    {
        if (root.Q<VisualElement>("tabStartRoot") == null)
            MainUIController.Instance?.GoToStart();

        CollapseNeeds(root);
    }

    // Always re-opened so it lands on the Equipables category (the shop tab button opens Consumables).
    private static void ShowShopScreen(VisualElement root)
    {
        MainUIController.Instance?.ShowShopTab(true);
    }

    // Forward the wardrobe is already open (the player tapped it); Back from the last step re-opens it.
    private static void ShowWardrobeScreen(VisualElement root)
    {
        if (root.Q<VisualElement>("InventoryHeader") == null)
            MainUIController.Instance?.ShowInventoryTab();
    }

    // The shop step needs the player to afford something to wear: top up coins to the cheapest equipable.
    private void EnsureCanAffordCosmetic()
    {
        if (inventorySystem == null) return;

        int cheapest = int.MaxValue;
        foreach (ShopInventory shop in Resources.LoadAll<ShopInventory>("ShopInventories"))
        {
            foreach (ShopEntry entry in shop.GetShotEntries())
            {
                if (entry.item != null && entry.item.type == ItemType.Equipable)
                    cheapest = Mathf.Min(cheapest, entry.cost);
            }
        }

        if (cheapest == int.MaxValue || inventorySystem.Money >= cheapest) return;

        inventorySystem.AddMoney(cheapest - inventorySystem.Money);
        LoadAndSaveManager.Instance?.SaveItems();
    }

    // Back from a Start-hub step re-opens the Pet tab.
    private static void ShowPetScreen(VisualElement root)
    {
        if (root.Q<VisualElement>("panelAnimal") == null)
            MainUIController.Instance?.ShowAnimalTab();
    }

    // A new player may have nothing to feed. Pin a snack (gifting one if needed) before the Pet tab opens,
    // since the Pet tab reads its pinned buttons when it's built.
    private void EnsureFoodToFeed()
    {
        if (inventorySystem == null) return;

        List<Item> items = inventorySystem.GetCurrentItems();
        foreach (Item item in items)
        {
            if (item.isPinned && IsFeedable(item)) return;
        }

        // An unpinned snack the player already owns, else the tutorial snack (or any feedable item).
        // Explicit checks, not ??: an unassigned Inspector field is a Unity "fake null" that ?? doesn't catch.
        Item food = items.Find(i => IsFeedable(i) && i.pinnableToHomescreen);
        if (food == null && IsFeedable(tutorialFoodItem)) food = tutorialFoodItem;
        if (food == null) food = FindAnyFood();
        if (food == null)
        {
            Debug.LogWarning("TutorialController: no feedable item found, the feeding step can't be completed.");
            return;
        }

        if (!items.Contains(food))
            inventorySystem.Additem(food);

        // Free a slot if all five are taken by non-food, so the snack lands in a visible button.
        if (inventorySystem.GetPinnedItemCount() >= InventorySystem.MaxPinnedItems)
        {
            Item lastPinned = items.FindLast(i => i.isPinned);
            if (lastPinned != null) lastPinned.isPinned = false;
        }

        food.isPinned = true;
        // Put it first so it shows in the first pinned slot, the one the step highlights.
        items.Remove(food);
        items.Insert(0, food);

        LoadAndSaveManager.Instance?.SaveItems();
    }

    private static bool IsFeedable(Item item)
    {
        return item != null && item.type == ItemType.Consumable && item.modelPrefab != null;
    }

    private static Item FindAnyFood()
    {
        foreach (Item item in Resources.LoadAll<Item>("Items"))
        {
            if (IsFeedable(item) && item.pinnableToHomescreen) return item;
        }
        return null;
    }

    public void Start()
    {
        if (IsRunning || overlay == null) return;

        IsRunning = true;
        steps = BuildSteps();
        completedSteps.Clear();

        string vippetName = LoadAndSaveManager.Instance != null ? LoadAndSaveManager.Instance.vippetName : null;
        nameTag.text = string.IsNullOrWhiteSpace(vippetName) ? "Vippet" : vippetName;

        BuildStepDots();

        root.AddToClassList(ActiveClass);
        overlay.style.display = DisplayStyle.Flex;
        TutorialEvents.Raised += OnTutorialEvent;

        // Targets live in tabs that are rebuilt on navigation, so re-find and re-measure every frame.
        layoutTracker = overlay.schedule.Execute(UpdateLayout).Every(16);

        ShowStep(0);
    }

    public void Stop()
    {
        if (!IsRunning) return;

        IsRunning = false;
        TutorialEvents.Raised -= OnTutorialEvent;
        layoutTracker?.Pause();

        overlay.style.display = DisplayStyle.None;
        root.RemoveFromClassList(ActiveClass);
    }

    private void ShowStep(int newIndex)
    {
        index = newIndex;
        TutorialStep step = steps[index];

        // A task already done once stays done when coming back with Back, so Continue works.
        taskDone = step.waitForEvent == null || completedSteps.Contains(index);
        step.onEnter?.Invoke(root);

        string vippetName = nameTag.text;
        text.text = step.text.Replace("{name}", vippetName);

        backButton.style.visibility = index > 0 ? Visibility.Visible : Visibility.Hidden;
        continueButton.text = index == steps.Count - 1 ? "Got it!" : "Continue ›";
        // Action steps advance by themselves; Continue stays visible but disabled to show the step isn't done yet.
        continueButton.SetEnabled(taskDone);

        for (int i = 0; i < stepDots.childCount; i++)
        {
            stepDots[i].EnableInClassList(DotCurrentClass, i == index);
            stepDots[i].EnableInClassList(DotDoneClass, i < index);
        }

        UpdateLayout();
    }

    private void OnTutorialEvent(string id)
    {
        if (!IsRunning) return;

        // Get out of the way while a snack is being dragged to the vippet; back once it's eaten or dropped.
        if (id == TutorialEvents.FeedingStarted)
        {
            overlay.style.display = DisplayStyle.None;
            return;
        }
        if (id == TutorialEvents.FeedingEnded || id == TutorialEvents.VippetFed)
            overlay.style.display = DisplayStyle.Flex;

        if (taskDone || id != steps[index].waitForEvent) return;

        // Doing the task is the "Continue": move straight on (or finish if it was the last step).
        taskDone = true;
        completedSteps.Add(index);

        long delay = steps[index].advanceDelayMs;
        if (delay <= 0)
        {
            Continue();
            return;
        }

        // Covered (blockerHole) and Continue enabled while waiting; skip if the player already moved on.
        continueButton.SetEnabled(true);
        int stepIndex = index;
        overlay.schedule.Execute(() =>
        {
            if (IsRunning && index == stepIndex) Continue();
        }).StartingIn(delay);
    }

    private void Continue()
    {
        if (!taskDone) return;

        if (index >= steps.Count - 1)
            Finish();
        else
            ShowStep(index + 1);
    }

    private void Back()
    {
        if (index > 0)
            ShowStep(index - 1);
    }

    private void Skip()
    {
        LoadAndSaveManager.Instance?.SetTutorialDone(true);
        Stop();
    }

    private void Finish()
    {
        var saveManager = LoadAndSaveManager.Instance;
        if (saveManager != null)
        {
            saveManager.SetTutorialDone(true);

            // Only the first completion pays out; replays from Settings don't.
            if (!saveManager.IsTutorialRewarded() && inventorySystem != null && rewardCoins > 0)
            {
                inventorySystem.AddMoney(rewardCoins);
                saveManager.SaveItems();
                saveManager.SetTutorialRewarded(true);
            }
        }

        Stop();
    }

    private void BuildStepDots()
    {
        stepDots.Clear();
        for (int i = 0; i < steps.Count; i++)
        {
            var dot = new VisualElement();
            dot.AddToClassList(DotClass);
            dot.pickingMode = PickingMode.Ignore;
            stepDots.Add(dot);
        }
    }


    // Blockers cover everything except a hole around the target. The hole is only open while the
    // step waits for its task; info steps and finished tasks cover it too.
    private void UpdateLayout()
    {
        if (!IsRunning) return;

        float width = overlay.layout.width;
        float height = overlay.layout.height;
        if (float.IsNaN(width) || float.IsNaN(height)) return;

        TutorialStep step = steps[index];
        VisualElement target = string.IsNullOrEmpty(step.targetName) ? null : root.Q<VisualElement>(step.targetName);
        bool hasTarget = target != null
            && target.resolvedStyle.display != DisplayStyle.None
            && target.worldBound.width > 0f && target.worldBound.height > 0f;

        TrackHomeBubbleTop(height);

        if (!hasTarget)
        {
            SetRect(blockerTop, 0f, 0f, width, height);
            SetRect(blockerBottom, 0f, 0f, 0f, 0f);
            SetRect(blockerLeft, 0f, 0f, 0f, 0f);
            SetRect(blockerRight, 0f, 0f, 0f, 0f);
            blockerHole.style.display = DisplayStyle.None;
            highlightRing.style.display = DisplayStyle.None;
            SetDimHole(false, false, Rect.zero);
            dimLayer.style.display = DisplayStyle.Flex;

            PlaceBubbleAtHome();
            return;
        }

        Rect rect = overlay.WorldToLocal(target.worldBound);

        // Circle: the square around a circle that encloses the target's longer side.
        Rect hole;
        if (step.freeInteraction)
        {
            hole = rect;
        }
        else if (step.circleHighlight)
        {
            float radius = Mathf.Max(rect.width, rect.height) * 0.5f + HolePadding;
            hole = new Rect(rect.center.x - radius, rect.center.y - radius, radius * 2f, radius * 2f);
        }
        else
        {
            hole = new Rect(rect.xMin - HolePadding, rect.yMin - HolePadding,
                rect.width + HolePadding * 2f, rect.height + HolePadding * 2f);
        }

        float xMin = Mathf.Max(0f, hole.xMin);
        float yMin = Mathf.Max(0f, hole.yMin);
        float xMax = Mathf.Min(width, hole.xMax);
        float yMax = Mathf.Min(height, hole.yMax);

        SetRect(blockerTop, 0f, 0f, width, yMin);
        SetRect(blockerBottom, 0f, yMax, width, height - yMax);
        SetRect(blockerLeft, 0f, yMin, xMin, yMax - yMin);
        SetRect(blockerRight, xMax, yMin, width - xMax, yMax - yMin);

        blockerHole.style.display = taskDone ? DisplayStyle.Flex : DisplayStyle.None;
        SetRect(blockerHole, xMin, yMin, xMax - xMin, yMax - yMin);

        // The whole open tab is usable: no dim or ring, bubble tucked at the top of the tab.
        dimLayer.style.display = step.freeInteraction ? DisplayStyle.None : DisplayStyle.Flex;
        if (step.freeInteraction)
        {
            highlightRing.style.display = DisplayStyle.None;
            bubbleRow.style.top = yMin + HolePadding;
            bubbleRow.style.bottom = StyleKeyword.Auto;
            return;
        }

        highlightRing.style.display = DisplayStyle.Flex;
        if (step.circleHighlight)
        {
            // Unclamped so it stays round even if it pokes past the screen edge.
            SetRect(highlightRing, hole.x, hole.y, hole.width, hole.height);
            SetRadius(highlightRing, hole.width * 0.5f);
            SetDimHole(true, true, hole);
        }
        else
        {
            SetRect(highlightRing, xMin, yMin, xMax - xMin, yMax - yMin);
            highlightRing.style.borderTopLeftRadius = StyleKeyword.Null; // back to the USS radius
            highlightRing.style.borderTopRightRadius = StyleKeyword.Null;
            highlightRing.style.borderBottomLeftRadius = StyleKeyword.Null;
            highlightRing.style.borderBottomRightRadius = StyleKeyword.Null;
            SetDimHole(true, false, Rect.MinMaxRect(xMin, yMin, xMax, yMax));
        }

        // Bubble under a target in the top half (the needs dots/panel); for the bottom buttons it stays
        // in its home spot above the vippet, and the ring shows what to tap.
        if (step.bubbleAboveTarget)
        {
            bubbleRow.style.top = StyleKeyword.Auto;
            bubbleRow.style.bottom = height - yMin + BubbleGap;
        }
        else if ((yMin + yMax) * 0.5f < height * 0.5f)
        {
            bubbleRow.style.top = yMax + BubbleGap;
            bubbleRow.style.bottom = StyleKeyword.Auto;
        }
        else
        {
            PlaceBubbleAtHome();
        }
    }

    // Home = where the first step puts the bubble: just under the collapsed needs dots, above the vippet.
    // Measured on the Start hub and remembered for screens without the dots (the Pet tab).
    private void TrackHomeBubbleTop(float height)
    {
        VisualElement startRoot = root.Q<VisualElement>("tabStartRoot");
        VisualElement dots = startRoot?.Q<VisualElement>("needsDotsRow");
        if (dots == null || startRoot.ClassListContains("needsExpanded")) return;

        Rect dotsRect = overlay.WorldToLocal(dots.worldBound);
        if (dotsRect.height <= 0f) return;

        homeBubbleTop = Mathf.Min(height, dotsRect.yMax + HolePadding) + BubbleGap;
    }

    private void PlaceBubbleAtHome()
    {
        bubbleRow.style.top = float.IsNaN(homeBubbleTop) ? overlay.layout.height * 0.35f : homeBubbleTop;
        bubbleRow.style.bottom = StyleKeyword.Auto;
    }

    // Only repaints when the hole actually changes (UpdateLayout runs every frame).
    private void SetDimHole(bool hasHole, bool circle, Rect hole)
    {
        if (hasHole == dimHasHole && circle == dimHoleCircle && hole == dimHoleRect) return;

        dimHasHole = hasHole;
        dimHoleCircle = circle;
        dimHoleRect = hole;
        dimLayer.MarkDirtyRepaint();
    }

    // Full-screen dim with the hole cut out (odd-even fill).
    private void DrawDim(MeshGenerationContext context)
    {
        Rect bounds = dimLayer.contentRect;
        Painter2D painter = context.painter2D;
        painter.fillColor = DimColor;

        painter.BeginPath();
        painter.MoveTo(new Vector2(bounds.xMin, bounds.yMin));
        painter.LineTo(new Vector2(bounds.xMax, bounds.yMin));
        painter.LineTo(new Vector2(bounds.xMax, bounds.yMax));
        painter.LineTo(new Vector2(bounds.xMin, bounds.yMax));
        painter.ClosePath();

        if (dimHasHole)
        {
            if (dimHoleCircle)
            {
                float radius = dimHoleRect.width * 0.5f;
                painter.MoveTo(new Vector2(dimHoleRect.center.x + radius, dimHoleRect.center.y));
                painter.Arc(dimHoleRect.center, radius, 0f, 360f);
            }
            else
            {
                painter.MoveTo(new Vector2(dimHoleRect.xMin, dimHoleRect.yMin));
                painter.LineTo(new Vector2(dimHoleRect.xMax, dimHoleRect.yMin));
                painter.LineTo(new Vector2(dimHoleRect.xMax, dimHoleRect.yMax));
                painter.LineTo(new Vector2(dimHoleRect.xMin, dimHoleRect.yMax));
            }
            painter.ClosePath();
        }

        painter.Fill(FillRule.OddEven);
    }

    private static void SetRadius(VisualElement element, float radius)
    {
        element.style.borderTopLeftRadius = radius;
        element.style.borderTopRightRadius = radius;
        element.style.borderBottomLeftRadius = radius;
        element.style.borderBottomRightRadius = radius;
    }

    private static void SetRect(VisualElement element, float x, float y, float w, float h)
    {
        element.style.left = x;
        element.style.top = y;
        element.style.width = Mathf.Max(0f, w);
        element.style.height = Mathf.Max(0f, h);
    }
}
