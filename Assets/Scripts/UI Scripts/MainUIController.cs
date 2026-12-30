using Mapbox.Unity.MeshGeneration.Modifiers;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class MainUIController : MonoBehaviour
{
    private static MainUIController instance;
    public static MainUIController Instance => instance;

    // Unity Props
    public UIDocument uiDocument;
    public Camera cameraMain;
    public Camera cameraTest;
    public SensorManager sensorManager;
    public GPSController gpsController;
    public InventorySystem inventorySystem;
    public VippetLvlSystem VippetLvlSystem;
    public StepsController stepsController;
    public VippetNeedSystem needSystem;
    public VisualTreeAsset inventorySlotTemplate;
    public VisualTreeAsset shopItemSlotTemplate;
    public StreakSystem streakSystem;
    public AchievementSystem achievementSystem;
    public VippetHistorySystem historySystem;
    public VippetAIChatSystem aiChatSystem;
    public VisualTreeAsset shopPurchaseOverlayTemplate;
    [Tooltip("Strength, Speed, Charisma, Stamina")]
    public GameObject[] attributeVfx = new GameObject[4];

    [Header("Tutorial")]
    [Tooltip("Coins given the first time the tutorial is completed (not when skipped or replayed).")]
    [SerializeField] private int tutorialRewardCoins = 50;
    [Tooltip("Snack gifted and pinned for the feeding step if the player has none. Empty = first pinnable consumable in Resources/Items.")]
    [SerializeField] private Item tutorialFoodItem;
    private TutorialController tutorialController;
    public bool IsTutorialRunning => tutorialController != null && tutorialController.IsRunning;

    // the Tabs
    public VisualTreeAsset tabStartAsset;
    public VisualTreeAsset tabHomeAsset;
    public VisualTreeAsset tabAnimalAsset;
    public VisualTreeAsset tabLevelAsset;
    public VisualTreeAsset tabMapAsset;
    public VisualTreeAsset tabShopAsset;
    public VisualTreeAsset tabInventoryAsset;
    public VisualTreeAsset tabChatAsset;
    public VisualTreeAsset tabSettingsAsset;

    // Top nav
    private VisualElement inventoryHeaderContainer;

    // The coin label binds to "money". In Main that's InventorySystem's field (inherited data source);
    // on the map InventorySystem is gone, so the container gets a snapshot of the saved coins instead.
    private VisualElement moneyContainer;
    private class SavedMoneySource { public int money; }

    // Header shield badge: vippet name + level-progress ring
    private VisualElement sheildContainer;
    private RadialProgress sheildRadial;

    // Header hexagon menu
    private Button headerMenuButton;
    private VisualElement headerMenuButtonsContainer;
    private bool headerMenuOpen;

    // Header button acts as a back button on every screen except the Start hub.
    private bool headerBackMode;

    // While the map scene is open the header button becomes a home button.
    private bool headerHomeMode;
    private const string mapSceneName = "MapBoxScene";

    // Bottom nav
    private VisualElement bottomNav;
    private VisualElement bottomNavWrapper;
    private Button tabAnimal;
    private Button tabMap;
    private Button tabShop;
    private Button tabWardrobe;

    // For the tabs
    private VisualElement tabContainer;
    private VisualElement activeTab;

    private Button currentSelectedButton;

    private VisualTreeAsset inventoryReturnTab;
    private bool openInventoryOnPinnedTab;
    private bool inventoryWardrobeMode;

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        var root = uiDocument.rootVisualElement;
        tabContainer = root.Q<VisualElement>("tabContainer");

        var tabAnimalInstance = root.Q<TemplateContainer>("tabAnimal");
        tabAnimal = tabAnimalInstance?.Q<Button>();
        var tabMapInstance = root.Q<TemplateContainer>("tabMap");
        tabMap = tabMapInstance?.Q<Button>();
        var tabShopInstance = root.Q<TemplateContainer>("tabShop");
        tabShop = tabShopInstance?.Q<Button>();
        var tabWardrobeInstance = root.Q<TemplateContainer>("tabWardrobe");
        tabWardrobe = tabWardrobeInstance?.Q<Button>();


        //Inventory header setup since inventory is not currently located in bottom navbar.
        inventoryHeaderContainer = root.Q<VisualElement>("InventoryHeaderContainer");
        moneyContainer = root.Q<VisualElement>("MoneyContainer");

        sheildContainer = root.Q<VisualElement>("SheildContainer");
        sheildRadial = root.Q<RadialProgress>("SheildRadial");
        sheildRadial?.SetIcon("Icons/shield_yellow");

        var headerMenuButtonInstance = root.Q<TemplateContainer>("menuButton");
        headerMenuButton = headerMenuButtonInstance?.Q<Button>();
        headerMenuButtonsContainer = root.Q<VisualElement>("menuButtonsContainer");

        bottomNavWrapper = root.Q<VisualElement>("bottomNavWrapper");

        //Set data source to make bound UI elements work properly.
        inventoryHeaderContainer.dataSource = inventorySystem;

        tutorialController = new TutorialController(root, inventorySystem, tutorialRewardCoins, tutorialFoodItem);
    }

    void Start()
    {
        // Free Render backend sleeps when idle; ping it now so it's awake by the time the player chats.
        aiChatSystem?.WakeUp();

        SetupTab(tabAnimal, "Icons/Paw", "Pet");
        SetupTab(tabMap, "Icons/questmap", "Quest");
        SetupTab(tabWardrobe, "Icons/Wardrobe", "Wardrobe");
        tabWardrobe.AddToClassList("sfx-bag"); // see UIButtonSounds
        SetupTab(tabShop, "Icons/shop-icon", "Shop");

        tabAnimal.clicked += () =>
        {
            ShowAnimalTab();
            TutorialEvents.Raise(TutorialEvents.PetTabOpened); // after, so the Pet tab exists for the next step
        };
        tabMap.clicked += () =>
        {
            TutorialEvents.Raise(TutorialEvents.MapOpened); // finishes the tutorial before the scene changes
            GoToMapScene();
        };
        tabWardrobe.clicked += () =>
        {
            ShowInventoryTab();
            SelectButton(tabWardrobe);
            TutorialEvents.Raise(TutorialEvents.WardrobeOpened);
        };
        tabShop.clicked += () =>
        {
            ShowShopTab();
            TutorialEvents.Raise(TutorialEvents.ShopOpened);
        };

        SetupHeaderMenu();

        // Shield badge: name binds to the saved vippet name; ring shows XP toward next level.
        if (sheildContainer != null && LoadAndSaveManager.Instance != null)
        {
            sheildContainer.dataSource = LoadAndSaveManager.Instance;
        }

        VippetLvlSystem.OnChanged += UpdateShieldRadial;
        UpdateShieldRadial();

        // Start screen is the default view on app open. No bottom-nav button is
        // selected while it's showing.
        currentSelectedButton = null;
        ShowTab(tabStartAsset);

        // Subscribed here (not Awake) so the tabs are set up before the first scene change.
        SceneManager.activeSceneChanged += OnActiveSceneChanged;

        TryStartTutorial();
    }

    // First run after character creation (or after Replay/Reset): show the tutorial on the Start hub.
    void TryStartTutorial()
    {
        var saveManager = LoadAndSaveManager.Instance;
        if (tutorialController == null || tutorialController.IsRunning || saveManager == null) return;
        if (saveManager.IsTutorialDone()) return;

        tutorialController.Start();
    }

    // Settings' "Replay tutorial": clear the flag and go back to the Start hub, which starts it.
    public void ReplayTutorial()
    {
        LoadAndSaveManager.Instance?.SetTutorialDone(false);
        LoadAndSaveManager.Instance?.SetMapTutorialDone(false);
        GoToStart();
    }

    void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;

        if (VippetLvlSystem != null)
        {
            VippetLvlSystem.OnChanged -= UpdateShieldRadial;
        }

        if (instance == this)
        {
            instance = null;
        }
    }

    private void UpdateShieldRadial()
    {
        if (sheildRadial != null)
        {
            sheildRadial.Progress = VippetLvlSystem.GetLevelProgress();
        }
    }

    void SetupTab(Button tab, string iconPath, string text)
    {
        Debug.Assert(tab != null);

        var icon = tab.Q<VisualElement>("icon");
        var label = tab.Q<Label>("label");

        var vectorImage = Resources.Load<VectorImage>(iconPath);
        icon.style.backgroundImage = new StyleBackground(vectorImage);

        label.text = text;
    }

    private static readonly string[] headerMenuIconPaths =
    {
        "Icons/vippet-icon", "Icons/shop-icon", "Icons/level-icon", "Icons/settings-icon"
    };

    private const string headerMenuClosedIcon = "Icons/menu-lines";
    private const string headerMenuOpenIcon = "Icons/close-menu";
    private const string headerBackIcon = "Icons/arrow-up";
    private const string headerHomeIcon = "Icons/new-house";

    void SetupHeaderMenu()
    {
        if (headerMenuButton == null)
        {
            return;
        }

        SetupTab(headerMenuButton, headerMenuClosedIcon, "");

        for (int i = 0; i < headerMenuIconPaths.Length; i++)
        {
            var itemInstance = headerMenuButtonsContainer?.Q<TemplateContainer>($"menuItem{i + 1}");
            var itemButton = itemInstance?.Q<Button>();

            if (itemButton != null)
            {
                SetupTab(itemButton, headerMenuIconPaths[i], "");
            }
        }

        //menuItem2 (shop-icon) is hidden in InventoryHeader.uxml: the Shop lives in the bottom navbar now.

        //menuItem3 is the level-icon: opens the Level Stats tab.
        var levelMenuItem = headerMenuButtonsContainer?.Q<TemplateContainer>("menuItem3")?.Q<Button>();
        if (levelMenuItem != null)
        {
            levelMenuItem.clicked += () => { ShowTab(tabLevelAsset); UnselectCurrentButton(); SetMapUIVisible(false); };
        }

        //menuItem4 is the settings-icon: opens the Settings tab.
        var settingsMenuItem = headerMenuButtonsContainer?.Q<TemplateContainer>("menuItem4")?.Q<Button>();
        if (settingsMenuItem != null)
        {
            settingsMenuItem.clicked += () => { ShowTab(tabSettingsAsset); UnselectCurrentButton(); SetMapUIVisible(false); };
        }

        headerMenuButton.clicked += () =>
        {
            if (headerHomeMode)
            {
                GoToHomeScene();
                return;
            }

            if (headerBackMode)
            {
                // Backpack opened from the Pet tab returns there; everything else
                // returns to the Start hub.
                if (inventoryReturnTab == tabAnimalAsset)
                {
                    ShowAnimalTab();
                }
                else
                {
                    GoToStart();
                }
                return;
            }

            SetHeaderMenuOpen(!headerMenuOpen);
        };
    }

    void SetHeaderMenuOpen(bool open)
    {
        headerMenuOpen = open;
        headerMenuButton?.EnableInClassList("selected", open);

        if (headerMenuButton != null)
        {
            SetupTab(headerMenuButton, open ? headerMenuOpenIcon : headerMenuClosedIcon, "");
            headerMenuButton.EnableInClassList("sfx-back", open || headerBackMode); // the X closes the menu, see UIButtonSounds
        }

        if (headerMenuButtonsContainer == null)
        {
            return;
        }

        if (open)
        {
            // Put it in the tree, wait one frame so the hidden state is committed,
            // then drop "hideMenu" so the opacity/scale transition plays.
            headerMenuButtonsContainer.style.display = DisplayStyle.Flex;
            headerMenuButtonsContainer.schedule
                .Execute(() => { if (headerMenuOpen) headerMenuButtonsContainer.RemoveFromClassList("hideMenu"); })
                .StartingIn(16);
        }
        else
        {
            headerMenuButtonsContainer.AddToClassList("hideMenu");

            // Wait for the transition to finish, then remove it from layout/hit-testing.
            headerMenuButtonsContainer.schedule.Execute(() =>
            {
                if (!headerMenuOpen)
                {
                    headerMenuButtonsContainer.style.display = DisplayStyle.None;
                }
            }).StartingIn(250);
        }
    }

    void CloseHeaderMenu()
    {
        if (headerMenuOpen)
        {
            SetHeaderMenuOpen(false);
        }
    }

    // On the Start hub the header button is the hex menu and the bottom nav is
    // shown. Inside any sub-view it becomes a back button (returns to Start) and
    // the bottom nav is hidden.
    void SetHeaderBackMode(bool backMode)
    {
        headerBackMode = backMode;
        headerHomeMode = false;

        CloseHeaderMenu();

        if (headerMenuButton != null)
        {
            SetupTab(headerMenuButton, backMode ? headerBackIcon : headerMenuClosedIcon, "");
            headerMenuButton.EnableInClassList("sfx-back", backMode); // see UIButtonSounds

            var icon = headerMenuButton.Q<VisualElement>("icon");
            if (icon != null)
            {
                // arrow-up turned a quarter-turn left reads as a back arrow.
                icon.style.rotate = new StyleRotate(
                    new Rotate(new Angle(backMode ? -90f : 0f, AngleUnit.Degree)));
            }
        }

        bottomNavWrapper?.EnableInClassList("hidden", backMode);
    }

    // On the map scene the header button becomes a home button (returns to the
    // Main scene) and the bottom nav is hidden.
    void SetHeaderHomeMode(bool homeMode)
    {
        headerHomeMode = homeMode;
        headerBackMode = false;

        CloseHeaderMenu();

        if (headerMenuButton != null)
        {
            SetupTab(headerMenuButton, homeMode ? headerHomeIcon : headerMenuClosedIcon, "");
            headerMenuButton.RemoveFromClassList("sfx-back");

            var icon = headerMenuButton.Q<VisualElement>("icon");
            if (icon != null)
            {
                icon.style.rotate = new StyleRotate(new Rotate(new Angle(0f, AngleUnit.Degree)));
            }
        }

        bottomNavWrapper?.EnableInClassList("hidden", homeMode);
    }

    public void GoToStart()
    {
        ShowTab(tabStartAsset);
        UnselectCurrentButton();
        SetMapUIVisible(false);

        SetupTab(tabWardrobe, "Icons/Wardrobe", "Wardrobe"); //Revert inventory button to wardRobe mode on start screen.

        TryStartTutorial();
    }

    public void ShowChatTab()
    {
        ShowTab(tabChatAsset);
        UnselectCurrentButton();
        SetMapUIVisible(false);
    }

    // openOnEquipables: start on the Equipables category instead of Consumables (used by the tutorial).
    public void ShowShopTab(bool openOnEquipables = false)
    {
        ShowShopTab(openOnEquipables ? ItemType.Equipable : ItemType.Consumable);
    }

    public void ShowShopTab(ItemType category)
    {
        ShowTab(tabShopAsset, category);
        SelectButton(tabShop);
        SetMapUIVisible(false);
    }

    public void ShowInventoryTab()
    {
        ShowInventoryTab(null, false, true);
    }

    // Pet tab's backpack button: open the inventory on the Favoriter category and
    // route "back" to the Pet tab.
    public void ShowBackpackFromPetTab()
    {
        ShowInventoryTab(tabAnimalAsset, true, false);
    }

    void ShowInventoryTab(VisualTreeAsset returnTab, bool openOnPinnedTab, bool wardrobeMode)
    {
        inventoryReturnTab = returnTab;
        openInventoryOnPinnedTab = openOnPinnedTab;
        inventoryWardrobeMode = wardrobeMode;
        ShowTab(tabInventoryAsset);
        UnselectCurrentButton();
        SetMapUIVisible(false);
    }

    public void ShowAnimalTab()
    {
        ShowTab(tabAnimalAsset);
        SelectButton(tabAnimal);
        SetMapUIVisible(false);

        SetupTab(tabWardrobe, "Icons/Backpack", "Backpack"); //Update inventory button to display backpack instead of wardrobeMode.
    }

    void ShowTab(VisualTreeAsset asset, ItemType shopCategory = ItemType.Consumable)
    {
        // Any navigation to another tab drops the Pet-tab back override.
        if (asset != tabInventoryAsset)
        {
            inventoryReturnTab = null;
            openInventoryOnPinnedTab = false;
        }

        CloseHeaderMenu();
        tabContainer.Clear();

        activeTab = asset.Instantiate();
        activeTab.name = "activeTab"; // the tutorial highlights the whole open tab by this name
        //fix for full layout
        activeTab.style.flexGrow = 1;
        tabContainer.Add(activeTab);

        CreateTabController(asset, activeTab, shopCategory);

        // Null outside the main scene (e.g. MapBoxScene), so this is a no-op there.
        var sceneCamera = MainSceneCameraScript.Instance;
        if (sceneCamera != null)
        {
            if (asset == tabLevelAsset)
            {
                Debug.Log("Moving camera to level view");
                sceneCamera.MoveToLevelView();
            }
            // Shop and Inventory share the same camera framing.
            else if (asset == tabShopAsset || asset == tabInventoryAsset)
            {
                Debug.Log("Moving camera to shop view");
                sceneCamera.MoveToShopView();
            }
            else if (asset == tabAnimalAsset)
            {
                Debug.Log("Moving camera to animal view");
                sceneCamera.MoveToAnimalView();
            }
            else if (asset == tabChatAsset)
            {
                Debug.Log("Moving camera to chat view");
                sceneCamera.MoveToChatView();
            }
            else
            {
                sceneCamera.MoveToDefault();
            }
        }

        SetHeaderBackMode(asset != tabStartAsset);
    }

    void CreateTabController(VisualTreeAsset asset, VisualElement tabRoot, ItemType shopCategory)
    {
        if (asset == tabStartAsset)
        {
            new TabStartController(tabRoot, needSystem, historySystem, aiChatSystem, VippetLvlSystem);
            SetInventoryHeaderVisibility(true);
        }

        else if (asset == tabHomeAsset)
        {
            new TabHomeController(tabRoot, streakSystem, achievementSystem);
            SetInventoryHeaderVisibility(true);
        }

        else if (asset == tabAnimalAsset)
        {
            new TabAnimalController(tabRoot, inventorySystem);
            SetInventoryHeaderVisibility(true);
        }

        else if (asset == tabLevelAsset)
        {
            new TabLevelController(tabRoot, VippetLvlSystem, null, attributeVfx);
            SetInventoryHeaderVisibility(true);
        }

        else if (asset == tabMapAsset)
        {
            new TabMapController(tabRoot, gpsController, stepsController);
            SetInventoryHeaderVisibility(true);
        }

        else if (asset == tabShopAsset)
        {
            new TabShopController(tabRoot, inventorySystem, shopItemSlotTemplate,
                shopPurchaseOverlayTemplate, historySystem, shopCategory);
            SetInventoryHeaderVisibility(true);
        }

        else if(asset == tabInventoryAsset)
        {
            new InventoryUIController(tabRoot, inventorySystem, inventorySlotTemplate,
                openInventoryOnPinnedTab, inventoryWardrobeMode, () => ShowShopTab(ItemType.Equipable));
            SetInventoryHeaderVisibility(true);
        }

        else if (asset == tabChatAsset)
        {
            new TabChatController(tabRoot, historySystem, aiChatSystem, VippetLvlSystem, needSystem);
            SetInventoryHeaderVisibility(true);
        }

        else if (asset == tabSettingsAsset)
        {
            new TabSettingsController(tabRoot);
            SetInventoryHeaderVisibility(true);
        }
    }

    public void GoToMapScene()
    {
        CloseHeaderMenu();
        tabContainer.Clear();

        SceneTransitionManager.Instance.OpenScene(mapSceneName);
    }

    void GoToHomeScene()
    {
        SceneTransitionManager.Instance.OpenMainScene();
    }

    // MainUI survives scene loads, so it picks its mode from the active scene. This also
    // covers arriving at the map straight from a minigame's end screen.
    void OnActiveSceneChanged(Scene previous, Scene next)
    {
        if (next.name == mapSceneName)
        {
            SetVisible(true);
            tabContainer.Clear();
            ShowSavedMoney();
            SetInventoryHeaderVisibility(true);
            SetHeaderHomeMode(true);
            SetMapUIVisible(true);
        }
        else if (next.name == SceneTransitionManager.Instance.MainSceneName)
        {
            // Before GoToStart, so the rebuilt tabs get the new inventory.
            RebindInventorySystem(next);
            if (moneyContainer != null) moneyContainer.dataSource = null; // back to the live InventorySystem
            SetVisible(true);
            SetHeaderHomeMode(false);
            GoToStart();
        }
        else
        {
            // Minigames and their end screen have their own UI.
            SetVisible(false);
        }

        // The tutorial only lives on the Start hub (it finishes when the map opens). A half-done one restarts next time Start opens.
        if (next.name != SceneTransitionManager.Instance.MainSceneName)
        {
            tutorialController?.Stop();
        }
    }

    // The map has no InventorySystem, so show the saved coins (they don't change on the map).
    void ShowSavedMoney()
    {
        if (moneyContainer == null || LoadAndSaveManager.Instance == null) return;
        moneyContainer.dataSource = new SavedMoneySource { money = LoadAndSaveManager.Instance.GetMoney() };
    }

    // MainUI survives scene loads, but InventorySystem lives in the Main scene and is
    // destroyed when Main unloads. Each new Main brings a new one, so point everything at it.
    // Searched in the new scene only: the old Main is still loaded while the transition runs.
    void RebindInventorySystem(Scene mainScene)
    {
        InventorySystem found = null;
        foreach (GameObject rootObject in mainScene.GetRootGameObjects())
        {
            found = rootObject.GetComponentInChildren<InventorySystem>(true);
            if (found != null) break;
        }

        if (found == null)
        {
            Debug.LogWarning("MainUIController: no InventorySystem found in the Main scene. Inventory UI will not work.");
            return;
        }

        if (found == inventorySystem) return;

        inventorySystem = found;
        if (inventoryHeaderContainer != null)
        {
            inventoryHeaderContainer.dataSource = inventorySystem;
        }
        tutorialController?.SetInventorySystem(inventorySystem);
    }

    public void SetVisible(bool visible)
    {
        uiDocument.rootVisualElement.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
    }

    void SetMapUIVisible(bool visible)
    {
        var mapUI = FindFirstObjectByType<MapUIController>();

        if (mapUI != null)
        {
            var root = mapUI.GetComponent<UIDocument>().rootVisualElement;

            root.style.display = visible
                ? DisplayStyle.Flex
                : DisplayStyle.None;
        }
    }

    void SelectButton(Button newlySelected)
    {

        currentSelectedButton?.RemoveFromClassList("selected");

        newlySelected.AddToClassList("selected");

        currentSelectedButton = newlySelected;
    }

    private void UnselectCurrentButton()
    {
        currentSelectedButton?.RemoveFromClassList("selected");
        currentSelectedButton = null;
    }

    private void SetInventoryHeaderVisibility(bool visible)
    {
        inventoryHeaderContainer.EnableInClassList("hidden", !visible);
        tabContainer.EnableInClassList("header-visible", visible);
    }
}
