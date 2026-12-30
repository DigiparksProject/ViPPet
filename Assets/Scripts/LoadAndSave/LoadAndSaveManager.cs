using System.Collections.Generic;
using UnityEngine;
using System;

public class LoadAndSaveManager : MonoBehaviour
{
    public static LoadAndSaveManager Instance { get; private set; }

    [Header("ScriptableObjects")]
    [SerializeField] private VippetNeedSystem vippetNeeds;
    [SerializeField] private VippetLvlSystem vippetLvl;

    [SerializeField] private StreakSystem streakSystem;
    [SerializeField] private AchievementSystem achievementSystem;
    [SerializeField] private VippetHistorySystem historySystem;

    private ItemPersistanceHandler itemPersistanceHandler;

    private const string NEED_PREFIX = "Vippet_Need_";
    private const string LVL_PREFIX  = "Vippet_Lvl_";
    private const string LAST_PLAYED_KEY = "Vippet_LastPlayed";
    private bool needsLoaded;   // saved needs are in the need system, so time-away decay can be applied
    private const string VIPPET_APPEARANCE_ID = "Vippet_Appearance_Id";
    private const string VIPPET_NAME = "Vippet_Name";
    private const string STREAK_PREFIX = "Vippet_Streak_";
    private const string ACHIEVEMENT_PREFIX = "Vippet_Achievement_";
    private const string HISTORY_KEY = "Vippet_History_Entries";
    private const string TUTORIAL_DONE_KEY = "Vippet_Tutorial_Done";
    private const string TUTORIAL_REWARDED_KEY = "Vippet_Tutorial_Rewarded";
    private const string MAP_TUTORIAL_DONE_KEY = "Vippet_MapTutorial_Done";

    [HideInInspector] public string vippetName;
    [HideInInspector] public string vippetVariantID;

    #region Load Methods

    private void Awake() //Internal Initialisation
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("Warning! Another LoadAndSaveManager already exists. Duplicate object has been destroyed");
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void Initialize() //Initialise everything with external dependencies.
    {
        //Get reference to item persistance handler - should be on same GameObject in scene.
        itemPersistanceHandler = GetComponent<ItemPersistanceHandler>();
        if (itemPersistanceHandler == null)
        {
            Debug.LogWarning("Warning! No item persistance handler was found. Loading and saving items won't work properly!");
        }

        itemPersistanceHandler.Initialize();

        //Load and distribute data.
        LoadAll();

        historySystem?.LogGameStarted();
    }

    // Lets OnCloseManager log session events without needing its own inspector reference.
    public VippetHistorySystem History => historySystem;
    public VippetLvlSystem Lvl => vippetLvl;
    public VippetNeedSystem Needs => vippetNeeds;

    public void LoadAll()
    {
        LoadVippetNeeds();
        LoadVippetLvl();
        LoadVippetName();
        LoadStreak();
        LoadAchievements();
        LoadHistory();
        //Items are loaded separately when inventorysystem is initialized.
    }

    public void LoadItems()
    {
        itemPersistanceHandler.LoadInventorySystem(); //Loads currently helt items and money into inventory system.
    }

    private void LoadVippetName()
    {
        vippetName = PlayerPrefs.GetString(VIPPET_NAME, "");

        if (string.IsNullOrWhiteSpace(vippetName))
        {
            vippetName = "Vippet";
        }
    }

    private void LoadVippetNeeds()
    {
        vippetNeeds.hungry  = PlayerPrefs.GetInt(NEED_PREFIX + "Hungry",  vippetNeeds.hungry);
        vippetNeeds.happy   = PlayerPrefs.GetInt(NEED_PREFIX + "Happy",   vippetNeeds.happy);
        vippetNeeds.sleep   = PlayerPrefs.GetInt(NEED_PREFIX + "Sleep",   vippetNeeds.sleep);
        vippetNeeds.social  = PlayerPrefs.GetInt(NEED_PREFIX + "Social",  vippetNeeds.social);
        vippetNeeds.hygiene = PlayerPrefs.GetInt(NEED_PREFIX + "Hygiene", vippetNeeds.hygiene);
        needsLoaded = true;

        HandleOfflineTime();

        PlayerPrefs.Save();

    }
    private void LoadVippetLvl()
    {

        vippetLvl.currentXP  = PlayerPrefs.GetInt(LVL_PREFIX + "CurrentXP",  vippetLvl.currentXP);
        vippetLvl.vippetLevel = PlayerPrefs.GetInt(LVL_PREFIX + "Level",     vippetLvl.vippetLevel);
        vippetLvl.attributePointsAvailable = PlayerPrefs.GetInt(LVL_PREFIX + "AttributePoints", vippetLvl.attributePointsAvailable);

        vippetLvl.vippetStrength = PlayerPrefs.GetInt(LVL_PREFIX + "Strength", vippetLvl.vippetStrength);
        vippetLvl.vippetSpeed = PlayerPrefs.GetInt(LVL_PREFIX + "Speed", vippetLvl.vippetSpeed);
        vippetLvl.vippetCharisma = PlayerPrefs.GetInt(LVL_PREFIX + "Charisma", vippetLvl.vippetCharisma);
        vippetLvl.vippetStamina = PlayerPrefs.GetInt(LVL_PREFIX + "Stamina", vippetLvl.vippetStamina);

        PlayerPrefs.Save();
    }
    public string LoadVippetVariantID() //Called from VippetBaseAppearance.cs to load custom character appearance.
    {
        if (PlayerPrefs.HasKey(VIPPET_APPEARANCE_ID))
        {
            return PlayerPrefs.GetString(VIPPET_APPEARANCE_ID);
        }
        else
        {
            return null;
        }
    }

    private void LoadStreak()
    {
        streakSystem.currentStreak = PlayerPrefs.GetInt(STREAK_PREFIX + "Current", 0);
        streakSystem.bestStreak    = PlayerPrefs.GetInt(STREAK_PREFIX + "Best", 0);
        streakSystem.lastOpenDate  = PlayerPrefs.GetString(STREAK_PREFIX + "LastDate", "");

        streakSystem.CheckAndUpdate();
        SaveStreak();
    }

    private void LoadAchievements()
    {
        foreach (var a in achievementSystem.achievements)
        {
            a.isUnlocked = PlayerPrefs.GetInt(ACHIEVEMENT_PREFIX + a.achievementId, 0) == 1;
        }
    }

    private void LoadHistory()
    {
        string json = PlayerPrefs.GetString(HISTORY_KEY, "");
        if (string.IsNullOrEmpty(json)) { historySystem.SetEntries(new List<HistoryEntry>()); return; }

        HistoryEntryListWrapper wrapper = JsonUtility.FromJson<HistoryEntryListWrapper>(json);
        historySystem.SetEntries(wrapper?.entries);
    }


    #endregion

    #region Save Methods

    public void SaveAll()
    {
        SaveVippetNeeds();
        SaveVippetLvl();
        SaveStreak();
        SaveAchievements();
        SaveHistory();
        SaveItems();
    }

    public void SaveItems()
    {
        itemPersistanceHandler.SaveInventorySystem(); //Saves currently held items and money from inventorysystem.
    }

    // Coins from any scene, not just Main (where InventorySystem lives). Saved right away.
    public int GetMoney() => itemPersistanceHandler.GetMoney();
    public void AddMoney(int amount) => itemPersistanceHandler.AddMoney(amount);

    private void SaveVippetNeeds()
    {
        PlayerPrefs.SetInt(NEED_PREFIX + "Hungry",  vippetNeeds.hungry);
        PlayerPrefs.SetInt(NEED_PREFIX + "Happy",   vippetNeeds.happy);
        PlayerPrefs.SetInt(NEED_PREFIX + "Sleep",   vippetNeeds.sleep);
        PlayerPrefs.SetInt(NEED_PREFIX + "Social",  vippetNeeds.social);
        PlayerPrefs.SetInt(NEED_PREFIX + "Hygiene", vippetNeeds.hygiene);

        PlayerPrefs.Save();
    }

    private void SaveVippetLvl()
    {

        PlayerPrefs.SetInt(LVL_PREFIX + "CurrentXP",  vippetLvl.currentXP);
        PlayerPrefs.SetInt(LVL_PREFIX + "Level",      vippetLvl.vippetLevel);
        PlayerPrefs.SetInt(LVL_PREFIX + "AttributePoints", vippetLvl.attributePointsAvailable);

        PlayerPrefs.SetInt(LVL_PREFIX + "Strength", vippetLvl.vippetStrength);
        PlayerPrefs.SetInt(LVL_PREFIX + "Speed", vippetLvl.vippetSpeed);
        PlayerPrefs.SetInt(LVL_PREFIX + "Charisma", vippetLvl.vippetCharisma);
        PlayerPrefs.SetInt(LVL_PREFIX + "Stamina", vippetLvl.vippetStamina);

        PlayerPrefs.Save();
    }
    public void SaveNewVippetCharacter(string variantID, string name)
    {
        PlayerPrefs.SetString(VIPPET_APPEARANCE_ID, variantID);
        PlayerPrefs.SetString(VIPPET_NAME, name);
        vippetName = name; // in-memory name was loaded at boot, before onboarding
    }

    private void SaveStreak()
    {
        PlayerPrefs.SetInt(STREAK_PREFIX + "Current",  streakSystem.currentStreak);
        PlayerPrefs.SetInt(STREAK_PREFIX + "Best",     streakSystem.bestStreak);
        PlayerPrefs.SetString(STREAK_PREFIX + "LastDate", streakSystem.lastOpenDate);
        PlayerPrefs.Save();
    }

    private void SaveAchievements()
    {
        foreach (var a in achievementSystem.achievements)
        {
            PlayerPrefs.SetInt(ACHIEVEMENT_PREFIX + a.achievementId, a.isUnlocked ? 1 : 0);
        }
        PlayerPrefs.Save();
    }

    private void SaveHistory()
    {
        var wrapper = new HistoryEntryListWrapper { entries = historySystem.entries };
        PlayerPrefs.SetString(HISTORY_KEY, JsonUtility.ToJson(wrapper));
        PlayerPrefs.Save();
    }

    #endregion

    #region Tutorial

    // Read straight from PlayerPrefs (not cached) so Replay/Reset take effect immediately.
    public bool IsTutorialDone()
    {
        return PlayerPrefs.GetInt(TUTORIAL_DONE_KEY, 0) == 1;
    }

    public void SetTutorialDone(bool done)
    {
        PlayerPrefs.SetInt(TUTORIAL_DONE_KEY, done ? 1 : 0);
        PlayerPrefs.Save();
    }

    // Separate from "done" so replaying the tutorial from Settings doesn't pay out again.
    public bool IsTutorialRewarded()
    {
        return PlayerPrefs.GetInt(TUTORIAL_REWARDED_KEY, 0) == 1;
    }

    public void SetTutorialRewarded(bool rewarded)
    {
        PlayerPrefs.SetInt(TUTORIAL_REWARDED_KEY, rewarded ? 1 : 0);
        PlayerPrefs.Save();
    }

    public bool IsMapTutorialDone()
    {
        return PlayerPrefs.GetInt(MAP_TUTORIAL_DONE_KEY, 0) == 1;
    }

    public void SetMapTutorialDone(bool done)
    {
        PlayerPrefs.SetInt(MAP_TUTORIAL_DONE_KEY, done ? 1 : 0);
        PlayerPrefs.Save();
    }

    #endregion

    public void ResetAll()
    {
        PlayerPrefs.DeleteKey(TUTORIAL_DONE_KEY);
        PlayerPrefs.DeleteKey(TUTORIAL_REWARDED_KEY);
        PlayerPrefs.DeleteKey(MAP_TUTORIAL_DONE_KEY);

        PlayerPrefs.DeleteKey(NEED_PREFIX + "Hungry");
        PlayerPrefs.DeleteKey(NEED_PREFIX + "Happy");
        PlayerPrefs.DeleteKey(NEED_PREFIX + "Sleep");
        PlayerPrefs.DeleteKey(NEED_PREFIX + "Social");
        PlayerPrefs.DeleteKey(NEED_PREFIX + "Hygiene");
        vippetNeeds.ResetProgress(); // LoadVippetNeeds falls back to the SO's current values, so clear them too.

        PlayerPrefs.DeleteKey(LVL_PREFIX + "CurrentXP");
        PlayerPrefs.DeleteKey(LVL_PREFIX + "Level");
        PlayerPrefs.DeleteKey(LVL_PREFIX + "AttributePoints");
        PlayerPrefs.DeleteKey(LVL_PREFIX + "Strength");
        PlayerPrefs.DeleteKey(LVL_PREFIX + "Speed");
        PlayerPrefs.DeleteKey(LVL_PREFIX + "Charisma");
        PlayerPrefs.DeleteKey(LVL_PREFIX + "Stamina");
        vippetLvl.ResetProgress(); // LoadVippetLvl falls back to the SO's current values, so clear them too.

        PlayerPrefs.DeleteKey(LAST_PLAYED_KEY);

        PlayerPrefs.DeleteKey(STREAK_PREFIX + "Current");
        PlayerPrefs.DeleteKey(STREAK_PREFIX + "Best");
        PlayerPrefs.DeleteKey(STREAK_PREFIX + "LastDate");
        streakSystem.ResetProgress();

        foreach (var a in achievementSystem.achievements)
            PlayerPrefs.DeleteKey(ACHIEVEMENT_PREFIX + a.achievementId);

        achievementSystem.ResetProgress();

        PlayerPrefs.DeleteKey(HISTORY_KEY);
        historySystem.ResetProgress();

        itemPersistanceHandler.ResetInventorySystem();
        ResetVippetCharacter();

        LoadAll(); // reset to defaults in ScriptableObjects
        LoadItems();
    }

    public void ResetVippetCharacter()
    {
        PlayerPrefs.DeleteKey(VIPPET_APPEARANCE_ID);
        PlayerPrefs.DeleteKey(VIPPET_NAME);
    }

    // Applies need decay for the time since the app was last closed/paused, then marks "now" as the new start.
    private void HandleOfflineTime()
    {
        string lastPlayedStr = PlayerPrefs.GetString(LAST_PLAYED_KEY, "");

        if (DateTime.TryParse(lastPlayedStr, out DateTime lastPlayed))
        {
            vippetNeeds.ApplyOfflineDecay(lastPlayed);
        }

        SaveLastPlayedTime();
    }

    // Called when the app is closed or sent to the background, so only real time away counts as offline.
    public void SaveLastPlayedTime()
    {
        PlayerPrefs.SetString(LAST_PLAYED_KEY, DateTime.Now.ToString("o"));
        PlayerPrefs.Save();
    }

    // Called when the app comes back from the background: decay for the time it was away.
    public void ApplyTimeAway()
    {
        // Some platforms send "resumed" at startup too, before the saved needs are loaded. Startup handles its own decay.
        if (!needsLoaded) return;

        HandleOfflineTime();
        SaveVippetNeeds();
    }
}
