using System.Collections.Generic;
using Unity.VectorGraphics;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.SceneManagement;

public class MapUIController : MonoBehaviour
{

    [SerializeField] private Camera mainCamera;
    [SerializeField] private Camera topViewCamera;
    [SerializeField] private AchievementSystem achievementSystem;
    [SerializeField] private VippetHistorySystem historySystem;

    [SerializeField] private Camera firstRenderTextureCamera;
    [SerializeField] private Camera secondRenderTextureCamera;
    [SerializeField] private Camera thirdRenderTextureCamera;
    [SerializeField] private RenderTexture firstRenderTexture;
    [SerializeField] private RenderTexture secondRenderTexture;
    [SerializeField] private RenderTexture thirdRenderTexture;
    [SerializeField] private GameObject[] vippetVariants = new GameObject[3];


    private Image firstRenderTextureImage;
    private Image secondRenderTextureImage;
    private Image thirdRenderTextureImage;


    private VisualElement topViewCameraButton;
    private VisualElement goViewCameraButton;
    
    private VisualElement window;
    private VisualElement MapContainer;
    private Label titleLabel;
    private Label descriptionLabel;
    private Button startButton;
    private Button closeButton;

    private Button infoTabButton;
    private Button highscoresTabButton;
    private VisualElement infoTabContent;
    private VisualElement highscoresTabContent;

    private VisualElement questInfoPopup;
    private Label questPopupTitle;
    private Label questPopupWalkTime;
    private VisualElement questPopupRewardList;
    private VisualElement questPopupIcon;
    private VisualElement dialogRewardList;

    private Label[] lbNames = new Label[6];
    private Label[] lbScores = new Label[6];
    private string currentQuestSceneName;

    private MapTutorialController mapTutorial;

    void Awake()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        window = root.Q<VisualElement>("MyWindowWrapper");
        titleLabel = root.Q<Label>("TitleLabel");
        descriptionLabel = root.Q<Label>("DescriptionLabel");
        dialogRewardList = root.Q<VisualElement>("DialogRewardList");
        MapContainer = root.Q<VisualElement>("MapContainer");

        infoTabButton = root.Q<Button>("InfoTabButton");
        highscoresTabButton = root.Q<Button>("HighscoresTabButton");

        infoTabContent = root.Q<VisualElement>("InfoTabContent");
        highscoresTabContent = root.Q<VisualElement>("HighscoresTabContent");

        firstRenderTextureImage = root.Q<Image>("FirstPlaceRender");
        secondRenderTextureImage = root.Q<Image>("SecondPlaceRender");
        thirdRenderTextureImage = root.Q<Image>("ThirdPlaceRender");

        
        firstRenderTextureCamera.targetTexture = firstRenderTexture;
        secondRenderTextureCamera.targetTexture = secondRenderTexture;
        thirdRenderTextureCamera.targetTexture = thirdRenderTexture;

        firstRenderTextureImage.image = firstRenderTexture;
        secondRenderTextureImage.image = secondRenderTexture;
        thirdRenderTextureImage.image = thirdRenderTexture;

        infoTabButton.clicked += ShowInfoTab;
        highscoresTabButton.clicked += ShowHighscoresTab;

        MapContainer.pickingMode = PickingMode.Ignore;

        var StartButtonInstance = root.Q<TemplateContainer>("StartButton");
        startButton = StartButtonInstance?.Q<Button>();

        topViewCameraButton = root.Q<VisualElement>("map-camera-topview-container");
        goViewCameraButton = root.Q<VisualElement>("map-camera-goview-container");

        // Not real Buttons, so opt in to click sounds, see UIButtonSounds.
        topViewCameraButton?.AddToClassList("sfx-button");
        goViewCameraButton?.AddToClassList("sfx-button");

        SetupButton(startButton, "", "Starta");

        closeButton = root.Q<Button>("CloseButton");

        closeButton.clicked += Close;
        startButton.clicked += StartQuest;

        topViewCameraButton.RegisterCallback<ClickEvent>(_ =>
        {
            SwitchToTopView();
        });

        goViewCameraButton.RegisterCallback<ClickEvent>(_ =>
        {
            SwitchToGoView();
        });

        window.style.display = DisplayStyle.None;

        questInfoPopup = root.Q<VisualElement>("QuestInfoPopup");
        questPopupTitle = root.Q<Label>("QuestPopupTitle");
        questPopupWalkTime = root.Q<Label>("QuestPopupWalkTime");
        questPopupRewardList = root.Q<VisualElement>("QuestPopupRewardList");
        questPopupIcon = root.Q<VisualElement>("QuestPopupIcon");

        questInfoPopup.RegisterCallback<ClickEvent>(_ => HideQuestInfo());

        for (int i = 0; i < 6; i++)
        {
            lbNames[i]  = root.Q<Label>($"lb-name-{i}");
            lbScores[i] = root.Q<Label>($"lb-score-{i}");
        }

        mapTutorial = new MapTutorialController(root);
    }

    void OnDestroy()
    {
        mapTutorial?.Stop();
    }

    private void Start()
    {
        SwitchToGoView();

        var saveManager = LoadAndSaveManager.Instance;
        if (saveManager != null && !saveManager.IsMapTutorialDone())
            mapTutorial.Start();

        Debug.Log("VIPPET SHIT" + vippetVariants);

        // Testing Only. Remove this and use vippet_variant_id from LeaderboardEntry later.
        for (int i = 0; i < 3; i++)
        {
            if (vippetVariants[i] != null)
            {
                var appearance = vippetVariants[i].GetComponent<VippetBaseApperance>();
                Debug.Log(appearance + "vippet_variant_" + (i + 1));
                appearance.InitializeWithId("vippet_variant_" + (i + 1));
                appearance.SpawnCustomVippetCharacter();
            }
        }
    }
    void SetupButton(Button tab, string iconPath, string text)
    {
        Debug.Assert(tab != null);

        var icon = tab.Q<VisualElement>("icon");
        var label = tab.Q<Label>("label");

        var vectorImage = Resources.Load<VectorImage>(iconPath);
        icon.style.backgroundImage = new StyleBackground(vectorImage);

        label.text = text;
    }

    public async void Show(string title, string description, string questSceneName = "")
    {
        ShowInfoTab();
        HideQuestInfo();

        titleLabel.text = title;
        descriptionLabel.text = $"Öppnar det här: {questSceneName}"; 
        currentQuestSceneName = questSceneName;

        // PoiTestScript sets Pending right before opening this dialog.
        dialogRewardList.Clear();
        var quest = QuestPoiStore.Pending?.quest;
        if (quest != null)
        {
            AddRewardChips(dialogRewardList, quest);
        }

        window.style.display = DisplayStyle.Flex;
        TutorialEvents.Raise(TutorialEvents.QuestDialogOpened);

        ResetLeaderboard();
 
        var leaderboardService = LeaderboardService.Instance;
        if (leaderboardService == null)
        {
            Debug.LogWarning("LeaderboardService not found!");
            return;
        }
 
        var entries = await leaderboardService.GetLeaderboard(
            questSceneName,
            descending: false,
            limit: 6
        );
 
        for (int i = 0; i < 6 && i < entries.Count; i++)
        {
            if (lbNames[i]  != null) lbNames[i].text  = entries[i].userName;
            if (lbScores[i] != null) lbScores[i].text = entries[i].score.ToString("F0");
            //Code to load and spawn correct vippet from database here!
        }

    }

    void ShowInfoTab()
    {

        Debug.Log("ShowInfoTab called");

        infoTabContent.style.display = DisplayStyle.Flex;
        highscoresTabContent.style.display = DisplayStyle.None;

        infoTabButton.AddToClassList("tab-button-active");
        highscoresTabButton.RemoveFromClassList("tab-button-active");
    }

    void ShowHighscoresTab()
    {
        infoTabContent.style.display = DisplayStyle.None;
        highscoresTabContent.style.display = DisplayStyle.Flex;

        highscoresTabButton.AddToClassList("tab-button-active");
        infoTabButton.RemoveFromClassList("tab-button-active");
    }

    void ResetLeaderboard()
    {
        for (int i = 0; i < 6; i++)
        {
            if (lbNames[i]  != null) lbNames[i].text  = "---";
            if (lbScores[i] != null) lbScores[i].text = "---";
        }
    }

    // Shown when the player taps a checkpoint that is too far away to start.
    public void ShowQuestInfo(Quest quest, string walkTime)
    {
        questPopupTitle.text = quest.questName;
        SetQuestPopupIcon(quest);
        questPopupWalkTime.text = $"{walkTime} walk";

        questPopupRewardList.Clear();
        AddRewardChips(questPopupRewardList, quest);

        questInfoPopup.style.display = DisplayStyle.Flex;
        TutorialEvents.Raise(TutorialEvents.QuestInfoOpened);
    }

    // Shared by the quest info popup and the start dialog so both show the same rewards.
    void AddRewardChips(VisualElement list, Quest quest)
    {
        switch (quest.questType)
        {
            case QuestType.Needs:
                AddRewardChip(list, GetNeedIconPath(quest.affectedNeed), $"+{quest.needValue}");
                break;
            case QuestType.Money:
                AddRewardChip(list, "Icons/Coin", quest.moneyAwarded.ToString());
                break;
            case QuestType.Training:
                AddRewardChip(list, "Icons/lightning", $"{quest.xpAwarded} XP");
                break;
            case QuestType.Competition:
                AddRewardChip(list, "Icons/trophy", "");
                break;
        }
    }

    // Shown when the player taps a quest they have already played.
    public void ShowQuestDone(Quest quest)
    {
        questPopupTitle.text = quest.questName;
        SetQuestPopupIcon(quest);
        questPopupWalkTime.text = "Quest done! Go and explore more";
        questPopupRewardList.Clear();

        questInfoPopup.style.display = DisplayStyle.Flex;
    }

    void HideQuestInfo()
    {
        questInfoPopup.style.display = DisplayStyle.None;
    }

    void AddRewardChip(VisualElement list, string iconPath, string value)
    {
        var chip = new VisualElement();
        chip.AddToClassList("quest-popup-reward");

        var icon = new VisualElement();
        icon.AddToClassList("quest-popup-reward-icon");
        icon.style.backgroundImage = new StyleBackground(Resources.Load<VectorImage>(iconPath));
        chip.Add(icon);

        if (!string.IsNullOrEmpty(value))
        {
            var label = new Label(value);
            label.AddToClassList("quest-popup-reward-value");
            chip.Add(label);
        }

        list.Add(chip);
    }

    void SetQuestPopupIcon(Quest quest)
    {
        questPopupIcon.style.backgroundImage = new StyleBackground(Resources.Load<VectorImage>(GetQuestTypeIconPath(quest.questType)));
    }

    string GetQuestTypeIconPath(QuestType type)
    {
        switch (type)
        {
            case QuestType.Needs:       return "Icons/Need";
            case QuestType.Money:       return "Icons/NewCoin";
            case QuestType.Training:    return "Icons/Traning";
            case QuestType.Competition: return "Icons/Competion";
            default:                    return "Icons/questmap";
        }
    }

    string GetNeedIconPath(Needs need)
    {
        switch (need)
        {
            case Needs.Hungry:  return "Icons/pizza-slice";
            case Needs.Happy:   return "Icons/happy-face";
            case Needs.Sleep:   return "Icons/bed-frame";
            case Needs.Social:  return "Icons/people";
            case Needs.Hygiene: return "Icons/shower";
            default:            return "Icons/happy-face";
        }
    }

    void Close()
    {
        window.style.display = DisplayStyle.None;
    }

    void StartQuest()
    {
        Debug.Log("Start button pressed");

        window.style.display = DisplayStyle.None;

        achievementSystem?.Unlock("first_quest");

        historySystem?.LogQuestStarted(titleLabel.text);
        Debug.Log($"[History] Started quest '{titleLabel.text}'.");

        if (MainUIController.Instance != null)
        {
            MainUIController.Instance.SetVisible(false);
        }

        // Hand the quest to the minigame/end screen before Pending is cleared.
        MinigameSession.Begin(QuestPoiStore.Pending?.quest);

        // Minigames don't report back to the map yet, so the quest counts as done once started.
        QuestPoiStore.MarkPendingDone();

        SceneTransitionManager.Instance.OpenScene(currentQuestSceneName);
    }

    void SwitchToTopView()
    {
        mainCamera.gameObject.SetActive(false);
        topViewCamera.gameObject.SetActive(true);

        ActiveCameraManager.ActiveCamera = topViewCamera;

        topViewCameraButton.AddToClassList("map-camera-selected");
        goViewCameraButton.RemoveFromClassList("map-camera-selected");

        Debug.Log("Switched to Top View Camera");
        TutorialEvents.Raise(TutorialEvents.MapTopViewOpened);
    }

    void SwitchToGoView()
    {
        topViewCamera.gameObject.SetActive(false);
        mainCamera.gameObject.SetActive(true);

        ActiveCameraManager.ActiveCamera = mainCamera;

        goViewCameraButton.AddToClassList("map-camera-selected");
        topViewCameraButton.RemoveFromClassList("map-camera-selected");

        Debug.Log("Switched to Go View Camera");
        TutorialEvents.Raise(TutorialEvents.MapGoViewOpened);
    }
}