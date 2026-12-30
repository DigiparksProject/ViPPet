using Firebase.Firestore;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class UIEndGameController : MonoBehaviour
{
    [Tooltip("Camera, light and background (podium etc). Only active while the end screen is shown.")]
    [SerializeField] private GameObject sceneVisualsRoot;

    [Tooltip("Animator on the Vippet model under sceneVisualsRoot. Needs the triggers Happy, Celebrate and LevelUp. Found automatically if left empty.")]
    [SerializeField] private Animator vippetAnimator;

    [Tooltip("Used when the minigame wasn't started from the map, or this scene is played on its own. Pick one with debugQuestIndex.")]
    [SerializeField] private Quest[] debugQuests;
    [SerializeField] private int debugQuestIndex;

    [Tooltip("Faked result when this scene is played on its own in the editor.")]
    [SerializeField] private float debugScore = 42;
    [SerializeField] private ScoreType debugScoreType = ScoreType.Points;

    [Tooltip("Level system used when this scene is played on its own (no LoadAndSaveManager). A runtime copy is used, so the asset isn't changed.")]
    [SerializeField] private VippetLvlSystem debugLvlSystem;
    private VippetLvlSystem debugLvlCopy;

    [SerializeField] private string mapSceneName = "MapBoxScene";

    [Tooltip("TabLevel.uxml, shown inside the end screen when the player spends attribute points.")]
    [SerializeField] private VisualTreeAsset tabLevelAsset;

    [Tooltip("Strength, Speed, Charisma, Stamina")]
    [SerializeField] private GameObject[] attributeVfx = new GameObject[4];

    [SerializeField] private GameObject levelUpVfx;
    [SerializeField] private AudioSource SFXPlayer;
    [SerializeField] private ParticleSystem NewRecordVFX;
    [SerializeField] private AudioClip levelUpSFX;

    private VisualElement root;
    private VisualElement endOverlay;

    private VisualElement resultWindow;
    private Label gameOverScoreLabel;
    private Label scoreUnitLabel;
    private Label gameOverLabel;
    private VisualElement resultStatRow;
    private Label resultStatValueLabel;
    private Label resultStatUnitLabel;
    private VisualElement resultDiffRow;
    private Label resultDiffLabel;
    private Label resultDiffValueLabel;
    private Label resultDiffUnitLabel;
    private Button continueButton;
    private Button playAgainButton;

    private VisualElement leaderboardWindow;
    private VisualElement top1Row;
    private Label top1Name;
    private Label top1Score;
    private VisualElement top2Row;
    private Label top2Name;
    private Label top2Score;
    private VisualElement top3Row;
    private Label top3Name;
    private Label top3Score;
    private VisualElement yourRankRow;
    private Label yourRankLabel;
    private Label yourScoreLabel;
    private Button leaderboardContinueButton;
    private Button leaderboardPlayAgainButton;

    private VisualElement rewardWindow;
    private Label rewardTitle;
    private VisualElement rewardBarBlock;
    private VisualElement rewardBarFill;
    private Label rewardBarLabel;
    private VisualElement rewardBarLevels;
    private Label rewardBarLeftLabel;
    private Label rewardBarRightLabel;
    private VisualElement rewardAmountRow;
    private VisualElement rewardIcon;
    private Label rewardAmountLabel;
    private VisualElement levelUpInfo;
    private Label attributePointsLabel;
    private Button collectButton;
    private Button spendPointsButton;
    private Button laterButton;
    private Button backToMapButton;
    private Button backToHomeButton;

    private VisualElement spendPointsWindow;
    private VisualElement spendPointsHost;
    private TabLevelController levelTab;

    private Task submitTask;

    private const int MoneyBarMax = 1000;

    // Animator triggers; the controller decides which clip each one plays.
    private const string HappyTrigger = "Happy";
    private const string CelebrateTrigger = "Celebrate";
    private const string LevelUpTrigger = "LevelUp";

    private int rewardAmount;
    private string barUnit;
    private int barValue;
    private int barMax;

    // Debug quest fallback so the reward steps also run without the map.
    private Quest ActiveQuest => MinigameSession.Quest != null ? MinigameSession.Quest : DebugQuest;

    private Quest DebugQuest => debugQuests != null && debugQuestIndex >= 0 && debugQuestIndex < debugQuests.Length
        ? debugQuests[debugQuestIndex] : null;

    // Debug copy fallback so level-up also runs without Bootstrap.
    private VippetLvlSystem Lvl => LoadAndSaveManager.Instance != null ? LoadAndSaveManager.Instance.Lvl : debugLvlCopy;

    // The Vippet model is spawned at runtime by VippetManager.Start, which can run after our Start
    // (and only once sceneVisualsRoot is active), so look it up when needed instead of once.
    private Animator VippetAnimator
    {
        get
        {
            if (vippetAnimator == null && sceneVisualsRoot != null)
                vippetAnimator = sceneVisualsRoot.GetComponentInChildren<Animator>(true);
            return vippetAnimator;
        }
    }

    void OnEnable()
    {
        MinigameSession.Ended += OnEnded;
        if (NewRecordVFX != null) 
        {
            NewRecordVFX.Stop();
        }
    }

    void OnDisable()
    {
        MinigameSession.Ended -= OnEnded;
        CloseLevelTab();

        if (debugLvlCopy != null)
            Destroy(debugLvlCopy);
    }

    void Start()
    {
        root = GetComponent<UIDocument>().rootVisualElement;

        endOverlay = root.Q<VisualElement>("EndOverlay");

        resultWindow = root.Q<VisualElement>("resultWindow");
        gameOverScoreLabel = root.Q<Label>("GameOverScoreLabel");
        scoreUnitLabel = root.Q<Label>("ScoreUnitLabel");
        gameOverLabel = root.Q<Label>("GameOverLabel");
        resultStatRow = root.Q<VisualElement>("ResultStatRow");
        resultStatValueLabel = root.Q<Label>("ResultStatValue");
        resultStatUnitLabel = root.Q<Label>("ResultStatUnit");
        resultDiffRow = root.Q<VisualElement>("ResultDiffRow");
        resultDiffLabel = root.Q<Label>("ResultDiffLabel");
        resultDiffValueLabel = root.Q<Label>("ResultDiffValue");
        resultDiffUnitLabel = root.Q<Label>("ResultDiffUnit");

        leaderboardWindow = root.Q<VisualElement>("LeaderBoardWindow");
        top1Row = root.Q<VisualElement>("Top1Row");
        top1Name = root.Q<Label>("Top1Name");
        top1Score = root.Q<Label>("Top1Score");
        top2Row = root.Q<VisualElement>("Top2Row");
        top2Name = root.Q<Label>("Top2Name");
        top2Score = root.Q<Label>("Top2Score");
        top3Row = root.Q<VisualElement>("Top3Row");
        top3Name = root.Q<Label>("Top3Name");
        top3Score = root.Q<Label>("Top3Score");
        yourRankRow = root.Q<VisualElement>("YourRankRow");
        yourRankLabel = root.Q<Label>("YourRank");
        yourScoreLabel = root.Q<Label>("YourScore");

        rewardWindow = root.Q<VisualElement>("RewardWindow");
        rewardTitle = root.Q<Label>("RewardTitle");
        rewardBarBlock = root.Q<VisualElement>("RewardBarBlock");
        rewardBarFill = root.Q<VisualElement>("RewardBarFill");
        rewardBarLabel = root.Q<Label>("RewardBarLabel");
        rewardBarLevels = rewardBarBlock.Q<VisualElement>(className: "reward-bar-levels");
        rewardBarLeftLabel = root.Q<Label>("RewardBarLeftLabel");
        rewardBarRightLabel = root.Q<Label>("RewardBarRightLabel");
        rewardAmountRow = root.Q<VisualElement>("RewardAmountRow");
        rewardIcon = root.Q<VisualElement>("RewardIcon");
        rewardAmountLabel = root.Q<Label>("RewardAmountLabel");
        levelUpInfo = root.Q<VisualElement>("LevelUpInfo");
        attributePointsLabel = root.Q<Label>("AttributePointsLabel");
        root.Q<VisualElement>("AttributePillIcon").style.backgroundImage = LoadIcon("Icons/white_hexagon-svgrepo-com"); // White so the USS yellow tint shows.

        continueButton = root.Q<Button>("ContinueButton");
        continueButton.clicked += OnContinueClicked;

        playAgainButton = root.Q<Button>("PlayAgainButton");
        playAgainButton.clicked += OnPlayAgainClicked;

        leaderboardContinueButton = root.Q<Button>("LeaderboardContinueButton");
        leaderboardContinueButton.clicked += OnContinueClicked;

        leaderboardPlayAgainButton = root.Q<Button>("LeaderboardPlayAgainButton");
        leaderboardPlayAgainButton.clicked += OnPlayAgainClicked;

        collectButton = root.Q<Button>("CollectButton");
        collectButton.clicked += OnCollectClicked;

        spendPointsButton = root.Q<Button>("SpendPointsButton");
        spendPointsButton.clicked += OnSpendPointsClicked;

        laterButton = root.Q<Button>("LaterButton");
        laterButton.clicked += () => ShowCollected(afterLevelUp: true);

        backToMapButton = root.Q<Button>("BackToMapButton");
        backToMapButton.clicked += GoBackToMap;

        backToHomeButton = root.Q<Button>("BackToHomeButton");
        backToHomeButton.clicked += GoBackToHome;

        spendPointsWindow = root.Q<VisualElement>("SpendPointsWindow");
        spendPointsHost = root.Q<VisualElement>("SpendPointsHost");
        root.Q<Button>("SpendPointsDoneButton").clicked += OnSpendPointsDone;

        Hide();

        // The minigame could end before this scene finished loading.
        if (MinigameSession.HasEnded)
            OnEnded();
        // Scene played on its own (not loaded additively by a minigame): fake a finished run so the end screen can be tested.
        else if (Application.isEditor && SceneManager.GetActiveScene() == gameObject.scene)
            StartDebugRun();
    }

    void StartDebugRun()
    {
        Quest quest = DebugQuest;
        Debug.Log($"EndGameScene standalone test run (quest: {(quest != null ? quest.name : "none")}).");

        // Work on a copy: play-mode edits to the asset would stick and become the save defaults.
        if (LoadAndSaveManager.Instance == null && debugLvlSystem != null)
        {
            debugLvlCopy = Instantiate(debugLvlSystem);
            debugLvlCopy.historySystem = null;
            debugLvlCopy.achievementSystem = null;
        }

        MinigameSession.Begin(quest);
        MinigameSession.End(debugScore, debugScoreType, null, PlayAgainDebugRun);
    }

    // A different score each time so the better/worse row shows.
    void PlayAgainDebugRun()
    {
        MinigameSession.End(Random.Range(0f, debugScore * 2f), debugScoreType, null, PlayAgainDebugRun);
    }

    void OnEnded()
    {
        // Ended can fire before Start has run (scene still loading); Start picks it up via HasEnded.
        if (root == null)
            return;

        ShowResult();

        Quest quest = ActiveQuest;
        if (quest != null && quest.questType == QuestType.Competition)
            submitTask = SubmitScore();
    }

    // ---------- Step 1: result ----------

    void ShowResult()
    {
        string unit = MinigameSession.ScoreUnit;

        gameOverScoreLabel.text = MinigameSession.FormatScore(MinigameSession.Score);
        scoreUnitLabel.text = unit;
        resultStatUnitLabel.text = unit;
        root.Query<Label>(className: "leaderboard-score-unit").ForEach(l => l.text = unit);

        if (MinigameSession.LastScore.HasValue)
        {
            resultStatRow.style.display = DisplayStyle.Flex;
            resultStatValueLabel.text = MinigameSession.FormatScore(MinigameSession.LastScore.Value);
            gameOverLabel.text = MinigameSession.IsNewBest ? "New record!" : "Well played!";
            ShowResultDiff(MinigameSession.Score, MinigameSession.LastScore.Value, unit);
            
            // Check if the VFX exists and if it's a new best record
            if (NewRecordVFX != null && MinigameSession.IsNewBest)
            {
                NewRecordVFX.Play();
            }

        }
        else
        {
            resultStatRow.style.display = DisplayStyle.None;
            resultDiffRow.style.display = DisplayStyle.None;
            gameOverLabel.text = "Well played!";
        }

        // Competition goes to the leaderboard first, so only label "Rewards" when that's the next step.
        Quest quest = ActiveQuest;
        bool rewardNext = RewardPending && quest.questType != QuestType.Competition;
        continueButton.text = rewardNext ? "Rewards" : "Continue";

        DisplayStyle playAgainDisplay = MinigameSession.OnPlayAgain != null ? DisplayStyle.Flex : DisplayStyle.None;
        playAgainButton.style.display = playAgainDisplay;
        leaderboardPlayAgainButton.style.display = playAgainDisplay;

        resultWindow.style.display = DisplayStyle.Flex;
        leaderboardWindow.style.display = DisplayStyle.None;
        rewardWindow.style.display = DisplayStyle.None;
        endOverlay.style.display = DisplayStyle.Flex;

        if (sceneVisualsRoot != null)
            sceneVisualsRoot.SetActive(true);
    }

    // Green "More points +2" / red "Less points -4". For time, less is better: "Faster -0:01.2".
    void ShowResultDiff(float score, float lastScore, string unit)
    {
        float diff = score - lastScore;
        bool isTime = MinigameSession.ScoreType == ScoreType.Time;
        bool same = Mathf.Approximately(diff, 0f);
        bool better = !same && MinigameSession.IsBetter(score, lastScore);

        if (same)
            resultDiffLabel.text = "Same as before";
        else if (isTime)
            resultDiffLabel.text = better ? "Faster" : "Slower";
        else
            resultDiffLabel.text = diff > 0 ? "More points" : "Less points";

        string sign = diff > 0 ? "+" : (diff < 0 ? "-" : "");
        resultDiffValueLabel.text = sign + MinigameSession.FormatScore(Mathf.Abs(diff));
        resultDiffUnitLabel.text = unit;

        resultDiffRow.EnableInClassList("stat-row-better", better);
        resultDiffRow.EnableInClassList("stat-row-worse", !same && !better);
        resultDiffRow.style.display = DisplayStyle.Flex;
    }

    public void Hide()
    {
        endOverlay.style.display = DisplayStyle.None;
        resultWindow.style.display = DisplayStyle.None;
        leaderboardWindow.style.display = DisplayStyle.None;
        rewardWindow.style.display = DisplayStyle.None;
        CloseLevelTab();

        if (sceneVisualsRoot != null)
            sceneVisualsRoot.SetActive(false);
    }

    // Flow: result -> (leaderboard, Competition only) -> reward (once per session) -> map.
    void OnContinueClicked()
    {
        Quest quest = ActiveQuest;
        bool onLeaderboard = leaderboardWindow.style.display == DisplayStyle.Flex;

        if (!onLeaderboard && quest != null && quest.questType == QuestType.Competition)
            ShowLeaderboard();
        else if (RewardPending)
            ShowReward(quest);
        else
            GoBackToMap();
    }

    bool RewardPending => ActiveQuest != null && !MinigameSession.RewardCollected;

    void OnPlayAgainClicked()
    {
        Hide();
        MinigameSession.OnPlayAgain?.Invoke();
    }

    void GoBackToMap()
    {
        if (SceneTransitionManager.Instance == null)
        {
            Debug.LogWarning("No SceneTransitionManager found!");
            return;
        }

        MinigameSession.Reset();
        SceneTransitionManager.Instance.OpenScene(mapSceneName);
    }

    // ---------- Step 2: reward ----------

    void ShowReward(Quest quest)
    {
        rewardAmount = GetRewardAmount(quest);

        rewardTitle.text = GetRewardTitle(quest);
        rewardIcon.style.backgroundImage = LoadIcon(GetRewardIconPath(quest));
        rewardAmountLabel.text = GetRewardText(quest, rewardAmount);
        collectButton.text = GetCollectText(quest);

        barUnit = GetBarUnit(quest);
        GetBarValues(quest, out int value, out int max);
        SetBar(value, value, max);

        UpdateLevelLabels(quest);

        rewardAmountRow.style.display = DisplayStyle.Flex;
        levelUpInfo.style.display = DisplayStyle.None;
        ShowButtons(collectButton);

        resultWindow.style.display = DisplayStyle.None;
        leaderboardWindow.style.display = DisplayStyle.None;
        rewardWindow.style.display = DisplayStyle.Flex;

        PlayAnimation(HappyTrigger);
    }

    void OnCollectClicked()
    {
        Quest quest = ActiveQuest;
        if (quest == null)
            return;

        VippetLvlSystem lvl = Lvl;
        int levelBefore = lvl != null ? lvl.vippetLevel : 0;
        int pointsBefore = lvl != null ? lvl.attributePointsAvailable : 0;

        ApplyReward(quest, rewardAmount);
        MinigameSession.MarkRewardCollected();

        if (GivesXp(quest) && lvl != null && lvl.vippetLevel > levelBefore)
            ShowLevelUp(lvl.attributePointsAvailable - pointsBefore);
        else
        {
            ShowCollected(afterLevelUp: false);
            PlayAnimation(CelebrateTrigger);
        }
    }

    // ---------- Level-up ----------

    void ShowLevelUp(int pointsGained)
    {
        rewardTitle.text = "Level-Up!";

        // Labels keep the pre-collect levels: the bar fills up to the right-hand "Level N+1".
        SetBar(barValue, barMax, barMax);

        attributePointsLabel.text = pointsGained == 1 ? "+1 Attribute Point" : $"+{pointsGained} Attribute Points";
        rewardAmountRow.style.display = DisplayStyle.None;
        levelUpInfo.style.display = DisplayStyle.Flex;
        ShowButtons(spendPointsButton, laterButton);

        PlayAnimation(LevelUpTrigger);

        if (SFXPlayer != null && levelUpSFX != null)
        {
            SFXPlayer.PlayOneShot(levelUpSFX);
        }

        if (levelUpVfx != null && VippetAnimator != null)
            Destroy(Instantiate(levelUpVfx, VippetAnimator.transform.position, Quaternion.identity), 3f);
    }

    // ---------- Step 2.25: spend points (the Main scene's Level tab, hosted here) ----------

    void OnSpendPointsClicked()
    {
        VippetLvlSystem lvl = Lvl;
        if (tabLevelAsset == null || lvl == null)
        {
            Debug.LogWarning("TabLevel asset or level system missing - spending points in Main instead.");
            GoBackToHome();
            return;
        }

        CloseLevelTab();

        VisualElement tab = tabLevelAsset.Instantiate();
        tab.style.flexGrow = 1;
        spendPointsHost.Add(tab);
        levelTab = new TabLevelController(tab, lvl, VippetAnimator, attributeVfx);

        rewardWindow.style.display = DisplayStyle.None;
        spendPointsWindow.style.display = DisplayStyle.Flex;
    }

    // Unconfirmed points are dropped, same as leaving the tab in Main.
    void OnSpendPointsDone()
    {
        CloseLevelTab();
        rewardWindow.style.display = DisplayStyle.Flex;
        ShowCollected(afterLevelUp: true);
    }

    void CloseLevelTab()
    {
        levelTab?.Dispose();
        levelTab = null;

        if (spendPointsHost == null)
            return;

        spendPointsHost.Clear();
        spendPointsWindow.style.display = DisplayStyle.None;
    }

    void GoBackToHome()
    {
        if (SceneTransitionManager.Instance == null)
        {
            Debug.LogWarning("No SceneTransitionManager found!");
            return;
        }

        MinigameSession.Reset();
        SceneTransitionManager.Instance.OpenMainScene();
    }

    // ---------- Step 2.5: collected ----------

    void ShowCollected(bool afterLevelUp)
    {
        Quest quest = ActiveQuest;

        rewardTitle.text = $"{GetRewardText(quest, rewardAmount)} collected";

        UpdateLevelLabels(quest); // Re-read: may be a new level now.
        if (GivesXp(quest))
        {
            // Re-read: XP may have rolled over into a new level.
            GetBarValues(quest, out int value, out int max);
            SetBar(afterLevelUp ? 0 : barValue, value, max);
        }
        else
        {
            // Needs and money simply add up.
            SetBar(barValue, Mathf.Min(barValue + rewardAmount, barMax), barMax);
        }

        rewardAmountRow.style.display = DisplayStyle.None;
        levelUpInfo.style.display = DisplayStyle.None;

        ShowButtons(backToMapButton, backToHomeButton);
    }

    // ---------- Progress bar ----------

    // "Level 2 ... Level 3" under the bar, only for XP rewards.
    void UpdateLevelLabels(Quest quest)
    {
        VippetLvlSystem lvl = Lvl;
        bool showLevels = GivesXp(quest) && lvl != null;
        rewardBarLevels.style.display = showLevels ? DisplayStyle.Flex : DisplayStyle.None;
        if (!showLevels)
            return;

        rewardBarLeftLabel.text = $"Level {lvl.vippetLevel}";
        rewardBarRightLabel.text = $"Level {lvl.vippetLevel + 1}";
    }

    // Snaps the fill to 'from', then lets the USS width transition animate it to 'to'.
    void SetBar(int from, int to, int max)
    {
        barValue = to;
        barMax = max;
        rewardBarLabel.text = $"{to} / {max} {barUnit}".TrimEnd();

        rewardBarFill.style.transitionDuration = new StyleList<TimeValue>(new List<TimeValue> { new TimeValue(0f) });
        rewardBarFill.style.width = Length.Percent(GetFillPercent(from, max));

        rewardBarFill.schedule.Execute(() =>
        {
            rewardBarFill.style.transitionDuration = StyleKeyword.Null; // Back to the USS duration.
            rewardBarFill.style.width = Length.Percent(GetFillPercent(to, max));
        }).ExecuteLater(50);
    }

    static float GetFillPercent(int value, int max)
    {
        return max > 0 ? Mathf.Clamp01((float)value / max) * 100f : 0f;
    }

    // Current value and max for the bar: XP in this level, need 0-100, or coins up to MoneyBarMax.
    void GetBarValues(Quest quest, out int value, out int max)
    {
        value = 0;
        max = 100;
        LoadAndSaveManager save = LoadAndSaveManager.Instance;

        switch (quest.questType)
        {
            case QuestType.Training:
            case QuestType.Competition:
                if (Lvl != null) Lvl.GetLevelXp(out value, out max);
                break;
            case QuestType.Needs:
                if (save != null) value = save.Needs.GetNeed(quest.affectedNeed);
                break;
            case QuestType.Money:
                if (save != null) value = save.GetMoney();
                max = MoneyBarMax;
                break;
        }
    }

    static string GetBarUnit(Quest quest)
    {
        switch (quest.questType)
        {
            case QuestType.Training:
            case QuestType.Competition: return "XP";
            case QuestType.Money: return "coins";
            default: return "";
        }
    }

    // ---------- Rewards ----------

    static int GetRewardAmount(Quest quest)
    {
        switch (quest.questType)
        {
            case QuestType.Training:
            case QuestType.Competition: return quest.xpAwarded;
            case QuestType.Money: return quest.moneyAwarded;
            case QuestType.Needs: return quest.needValue;
            default: return 0;
        }
    }

    void ApplyReward(Quest quest, int amount)
    {
        LoadAndSaveManager save = LoadAndSaveManager.Instance;

        switch (quest.questType)
        {
            case QuestType.Training:
            case QuestType.Competition:
                if (Lvl != null)
                    Lvl.AddExperience(amount);
                else
                    Debug.LogWarning("No level system found - XP not granted.");
                break;

            case QuestType.Needs:
                if (save != null && save.Needs != null)
                    save.Needs.SetNeed(quest.affectedNeed, save.Needs.GetNeed(quest.affectedNeed) + amount);
                else
                    Debug.LogWarning("No need system found - need not updated.");
                break;

            case QuestType.Money:
                // InventorySystem lives only in Main, so this writes to the save when it isn't loaded.
                if (save != null)
                    save.AddMoney(amount);
                else
                    Debug.LogWarning("No LoadAndSaveManager - coins not granted.");
                break;
        }
    }

    static string GetRewardText(Quest quest, int amount)
    {
        switch (quest.questType)
        {
            case QuestType.Training:
            case QuestType.Competition: return $"+{amount} XP";
            case QuestType.Money: return $"+{amount} coins";
            case QuestType.Needs: return $"+{amount} {GetNeedName(quest.affectedNeed)}";
            default: return "";
        }
    }

    static string GetCollectText(Quest quest)
    {
        switch (quest.questType)
        {
            case QuestType.Training:
            case QuestType.Competition: return "Collect XP";
            case QuestType.Money: return "Collect coins";
            default: return "Collect";
        }
    }

    static bool GivesXp(Quest quest)
    {
        return quest.questType == QuestType.Training || quest.questType == QuestType.Competition;
    }

    static string GetRewardTitle(Quest quest)
    {
        switch (quest.questType)
        {
            case QuestType.Training: return "Training complete!";
            case QuestType.Competition: return "Competition complete!";
            default: return "Quest complete!";
        }
    }

    static string GetRewardIconPath(Quest quest)
    {
        switch (quest.questType)
        {
            case QuestType.Training:
            case QuestType.Competition: return "Icons/star";
            case QuestType.Money: return "Icons/Coin";
            case QuestType.Needs: return "Icons/vippet-icon";
            default: return "Icons/trophy";
        }
    }

    static string GetNeedName(Needs need)
    {
        switch (need)
        {
            case Needs.Hungry: return "Hunger";
            case Needs.Happy: return "Happiness";
            case Needs.Sleep: return "Sleep";
            case Needs.Social: return "Social";
            case Needs.Hygiene: return "Hygiene";
            default: return "";
        }
    }

    static StyleBackground LoadIcon(string path)
    {
        VectorImage vector = Resources.Load<VectorImage>(path);
        if (vector != null)
            return new StyleBackground(vector);

        Texture2D texture = Resources.Load<Texture2D>(path);
        return texture != null ? new StyleBackground(texture) : new StyleBackground(StyleKeyword.None);
    }

    // ---------- Vippet animations ----------

    void PlayAnimation(string trigger)
    {
        if (string.IsNullOrEmpty(trigger))
            return;

        if (VippetAnimator == null)
        {
            Debug.LogWarning("No Vippet animator assigned or found under sceneVisualsRoot.");
            return;
        }

        if (!VippetAnimator.isActiveAndEnabled)
            return;

        // Clear triggers from earlier steps so a quick click-through doesn't queue them up.
        foreach (AnimatorControllerParameter parameter in VippetAnimator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger)
                VippetAnimator.ResetTrigger(parameter.nameHash);
        }

        if (HasTrigger(trigger))
            VippetAnimator.SetTrigger(trigger);
        else
            Debug.LogWarning($"Vippet animator has no trigger '{trigger}'.");
    }

    bool HasTrigger(string trigger)
    {
        foreach (AnimatorControllerParameter parameter in VippetAnimator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger && parameter.name == trigger)
                return true;
        }
        return false;
    }

    void ShowButtons(params Button[] visible)
    {
        foreach (Button button in new[] { collectButton, spendPointsButton, laterButton, backToMapButton, backToHomeButton })
            button.style.display = System.Array.IndexOf(visible, button) >= 0 ? DisplayStyle.Flex : DisplayStyle.None;
    }

    // ---------- Leaderboard (Competition only) ----------

    async Task SubmitScore()
    {
        if (LeaderboardService.Instance == null)
        {
            Debug.LogError("LeaderboardService not found!");
            return;
        }

        if (string.IsNullOrEmpty(MinigameSession.LeaderboardId))
        {
            Debug.LogWarning("No LeaderboardId set on MinigameSession - score not submitted.");
            return;
        }

        float score = MinigameSession.Score;
        bool isTime = MinigameSession.ScoreType == ScoreType.Time;

        var entry = new LeaderboardEntry
        {
            userId = SystemInfo.deviceUniqueIdentifier,
            userName = "Jeppe",
            score = score,
            points = isTime ? 0 : Mathf.RoundToInt(score),
            timeSeconds = isTime ? score : 0,
            completedAt = Timestamp.GetCurrentTimestamp()
        };

        try
        {
            await LeaderboardService.Instance.SubmitScore(MinigameSession.LeaderboardId, entry);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"SubmitScore failed: {e}");
        }
    }

    async void ShowLeaderboard()
    {
        resultWindow.style.display = DisplayStyle.None;
        leaderboardWindow.style.display = DisplayStyle.Flex;
        leaderboardContinueButton.text = RewardPending ? "Rewards" : "Continue";

        if (LeaderboardService.Instance == null || string.IsNullOrEmpty(MinigameSession.LeaderboardId))
            return;

        // Make sure our own score is in before we read the list.
        if (submitTask != null)
            await submitTask;

        var leaderboard = await LeaderboardService.Instance
            .GetLeaderboard(MinigameSession.LeaderboardId, MinigameSession.ScoreType == ScoreType.Points, 100);

        if (leaderboard.Count > 0)
        {
            top1Name.text = leaderboard[0].userName;
            top1Score.text = MinigameSession.FormatScore(leaderboard[0].score);
        }

        if (leaderboard.Count > 1)
        {
            top2Name.text = leaderboard[1].userName;
            top2Score.text = MinigameSession.FormatScore(leaderboard[1].score);
        }

        if (leaderboard.Count > 2)
        {
            top3Name.text = leaderboard[2].userName;
            top3Score.text = MinigameSession.FormatScore(leaderboard[2].score);
        }

        string myId = SystemInfo.deviceUniqueIdentifier;
        int myRank = -1;
        LeaderboardEntry myEntry = null;

        for (int i = 0; i < leaderboard.Count; i++)
        {
            if (leaderboard[i].userId == myId)
            {
                myRank = i + 1;
                myEntry = leaderboard[i];
                break;
            }
        }

        top1Row.RemoveFromClassList("leaderboard-row-you");
        top2Row.RemoveFromClassList("leaderboard-row-you");
        top3Row.RemoveFromClassList("leaderboard-row-you");
        yourRankRow.style.display = DisplayStyle.None;

        if (myRank > 0 && myRank <= 3)
        {
            VisualElement myRow = myRank == 1 ? top1Row : (myRank == 2 ? top2Row : top3Row);
            myRow.AddToClassList("leaderboard-row-you");

            // The fetch is async - skip if the player already moved on to the reward.
            if (leaderboardWindow.style.display == DisplayStyle.Flex)
                PlayAnimation(CelebrateTrigger);
        }
        else if (myRank > 3)
        {
            yourRankRow.style.display = DisplayStyle.Flex;
            yourRankLabel.text = myRank.ToString();
            yourScoreLabel.text = MinigameSession.FormatScore(myEntry.score);
        }
    }
}
