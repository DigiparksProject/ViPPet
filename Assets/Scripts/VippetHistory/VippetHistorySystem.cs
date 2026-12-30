using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "VippetHistorySystem", menuName = "Vippet/History System", order = 4)]
public class VippetHistorySystem : ScriptableObject
{
    [SerializeField] private int maxEntries = 15; // oldest entry (end of list) is evicted first; plenty for a demo log
    [SerializeField] private int maxChatMessages = 20;

    // MOST RECENT event; the last item is the oldest.
    public List<HistoryEntry> entries = new List<HistoryEntry>();

    
    // Opposite order to entries: chatLog[0] is the OLDEST message, so the chat UI renders it top-down.
    [NonSerialized] public List<ChatLogEntry> chatLog = new List<ChatLogEntry>();

    public event Action<HistoryEntry> OnEntryLogged;

    public void LogEvent(HistoryEventType type, string summary, string subjectName = null, string intType = null, int intValue = 0)
    {
        var entry = new HistoryEntry(type, summary, subjectName, intType, intValue);
        entries.Insert(0, entry);

        while (entries.Count > maxEntries)
            entries.RemoveAt(entries.Count - 1);

        OnEntryLogged?.Invoke(entry);
    }

    public void LogQuestStarted(string questName)
    {
        LogEvent(HistoryEventType.QuestStarted, $"Started the quest '{questName}'.", questName);
    }

    public void LogQuestCompleted(Quest quest, bool success)
    {
        string summary = success
            ? $"Completed the quest '{quest.questName}'."
            : $"Failed the quest '{quest.questName}'.";
        LogEvent(HistoryEventType.QuestCompleted, summary, quest.questName, "success", success ? 1 : 0);
    }

    public void LogItemFed(Item item, Needs need, int itemEffectValue, int newNeedValue)
    {
        string summary = $"Used {item.name} on the vippet (+{itemEffectValue} {need}, now {newNeedValue}).";
        LogEvent(HistoryEventType.VippetFed, summary, item.name, need.ToString(), newNeedValue);
    }

    public void LogPurchase(Item item, int unitCost, int quantity)
    {
        int totalCost = unitCost * quantity;
        LogEvent(HistoryEventType.ItemPurchased, $"Bought {quantity}x {item.name} for {totalCost} coins.", item.name, "moneySpent", totalCost);
    }

    public void LogLevelUp(int newLevel)
    {
        LogEvent(HistoryEventType.LevelUp, $"Leveled up to level {newLevel}!", null, "newLevel", newLevel);
    }

    public void LogAchievementUnlocked(Achievement achievement)
    {
        LogEvent(HistoryEventType.AchievementUnlocked, $"Unlocked the achievement '{achievement.title}'.", achievement.title);
    }

    public void LogMiniGameCompleted(string miniGameName, bool success)
    {
        string summary = success ? $"Finished the mini-game '{miniGameName}'." : $"Didn't finish the mini-game '{miniGameName}'.";
        LogEvent(HistoryEventType.MiniGameCompleted, summary, miniGameName, "success", success ? 1 : 0);
    }

    public void LogGameStarted()
    {
        LogEvent(HistoryEventType.GameStarted, "The player opened the game.");
    }

    public void LogGameEnded()
    {
        LogEvent(HistoryEventType.GameEnded, "The player closed the game.");
    }

    public void LogGamePaused()
    {
        LogEvent(HistoryEventType.GamePaused, "The player left the game running in the background.");
    }

    public void LogOnboardingCompleted()
    {
        LogEvent(HistoryEventType.OnboardingCompleted, "The player finished the onboarding.");
    }

    public void LogAttributePointsUsed(Attributes attribute, int newValue)
    {
        LogEvent(HistoryEventType.AttributePointsUsed, $"Spent an attribute point on {attribute} (now {newValue}).", attribute.ToString(), "newValue", newValue);
    }

    // Goes to chatLog, not entries.
    public void LogChatMessage(string speaker, string messageText, ChatAction action = ChatAction.None)
    {
        chatLog.Add(new ChatLogEntry(speaker, messageText, action));

        while (chatLog.Count > maxChatMessages)
            chatLog.RemoveAt(0);
    }

    // ---- Call to action (home-screen chat bubble) ----

    public const int LowNeedThreshold = 30;

    // So each event gets only one reaction.
    [NonSerialized] private string lastReactedTimestamp;

    // Repeated by the home bubble when nothing new happened.
    [NonSerialized] public string lastVippetLine;
    [NonSerialized] public ChatAction lastVippetAction;

    private static bool IsSessionBoundary(HistoryEntry entry)
    {
        return entry.eventType == HistoryEventType.GameStarted
            || entry.eventType == HistoryEventType.GameEnded
            || entry.eventType == HistoryEventType.GamePaused;
    }

    // Newest unreacted event from this session, or null.
    public string GetCallToActionEvent()
    {
        HistoryEntry newest = null;
        foreach (var entry in entries)
        {
            if (IsSessionBoundary(entry)) break; // older = earlier session
            if (entry.eventType == HistoryEventType.ChatMessage) continue;

            newest = entry;
            break;
        }

        if (newest != null && newest.timestampUtc != lastReactedTimestamp)
        {
            lastReactedTimestamp = newest.timestampUtc;
            return newest.eventType.ToString();
        }

        return null;
    }

    // recentCount max 5, the backend rejects more.
    public string BuildAIContextJson(VippetLvlSystem lvl, VippetNeedSystem needs, int recentCount = 5, bool prettyPrint = false)
    {
        int count = Mathf.Min(recentCount, entries.Count);

        var payload = new VippetAIContextPayload
        {
            vippetInfo = new VippetInfo
            {
                name = LoadAndSaveManager.Instance != null ? LoadAndSaveManager.Instance.vippetName : null,
                level = lvl.vippetLevel,
                currentXP = lvl.currentXP,
                levelProgress = lvl.GetLevelProgress(),
                attributePointsAvailable = lvl.attributePointsAvailable
            },
            vippetAttributes = new VippetAttributes
            {
                strength = lvl.vippetStrength,
                speed = lvl.vippetSpeed,
                charisma = lvl.vippetCharisma,
                stamina = lvl.vippetStamina
            },
            vippetNeeds = new VippetNeeds
            {
                hungry = needs.hungry,
                happy = needs.happy,
                sleep = needs.sleep,
                social = needs.social,
                hygiene = needs.hygiene
            }
        };

        foreach (var entry in entries.GetRange(0, count))
            payload.recentHistory.Add(new AIHistoryEntry(entry));

        payload.recentChat.AddRange(chatLog);

        return JsonUtility.ToJson(payload, prettyPrint);
    }

    // Dedicated setter so cap-enforcement stays centralized even on load.
    public void SetEntries(List<HistoryEntry> loadedEntries)
    {
        entries = loadedEntries ?? new List<HistoryEntry>();
        while (entries.Count > maxEntries)
            entries.RemoveAt(entries.Count - 1);
    }

    public void ResetProgress()
    {
        entries.Clear();
        chatLog.Clear();
        lastVippetLine = null;
        lastVippetAction = ChatAction.None;
    }
}

// ============================================================================
// EVENT CALL-SITE INDEX  (keep this updated when wiring a new Log* call)
// Line numbers are approximate — search for the method name if they drift.
// Paths are relative to Assets/Scripts/.
//
// Method                  | HistoryEventType     | Called from                                   | Status
// ------------------------|----------------------|-----------------------------------------------|---------------
// LogQuestStarted         | QuestStarted         | UI Scripts/MapUIController.cs:246             | wired
// LogItemFed              | VippetFed            | ShopAndInventory/InventorySystem.cs:53        | wired
// LogPurchase             | ItemPurchased        | UI Scripts/TabShopController.cs:398           | wired
// LogQuestCompleted       | QuestCompleted       | —                                             | NOT called yet
// LogLevelUp              | LevelUp              | VippetSystems/VippetLvlSystem.cs:LevelUp (private, ~L96) | wired
// LogAchievementUnlocked  | AchievementUnlocked  | —                                             | NOT called yet
// LogMiniGameCompleted    | MiniGameCompleted    | MiniGames/Runner/RunnerGameManager.cs:GameOver (~L117), Minigame3 only | wired (Minigame1/2 not yet)
// LogChatMessage          | (chatLog, session-only) | UI Scripts/TabChatController.cs:OnSend + OnVippetReplied | wired
// LogGameStarted          | GameStarted          | LoadAndSave/LoadAndSaveManager.cs:59 Initialize, after LoadAll | wired
// LogGameEnded            | GameEnded            | FoundationalSystems/OnCloseManager.cs:10 OnApplicationQuit, before SaveAll | wired
// LogGamePaused           | GamePaused           | FoundationalSystems/OnCloseManager.cs:22 OnApplicationPause (device only), before SaveAll | wired
// LogOnboardingCompleted  | OnboardingCompleted  | —                                             | NOT called yet
// LogAttributePointsUsed  | AttributePointsUsed  | VippetSystems/VippetLvlSystem.cs:IncreaseAttribute (~L55) | wired
//
// Other users of this system:
//   LoadAndSave/LoadAndSaveManager.cs:149-152  SetEntries (load)
//   LoadAndSave/LoadAndSaveManager.cs:220      entries (save)
//   LoadAndSave/LoadAndSaveManager.cs:257      ResetProgress
//   BuildAIContextJson                         UI Scripts/TabChatController.cs:OnSend → VippetAIChatSystem
//   chatLog                                    UI Scripts/TabChatController.cs:RestoreChat (rebuilds bubbles on tab open)
//   GetCallToActionEvent                       UI Scripts/TabStartController.cs:StartCallToAction (home-screen bubble, /trigger)
//   LogChatMessage (call-to-action line)       UI Scripts/TabStartController.cs:LogPendingLine (bubble or its action button tapped)
//   lastVippetLine / lastVippetAction          UI Scripts/TabStartController.cs:StartCallToAction (repeated with its button)
// ============================================================================
