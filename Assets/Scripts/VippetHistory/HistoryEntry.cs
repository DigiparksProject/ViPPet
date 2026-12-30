using System;
using System.Collections.Generic;

public enum HistoryEventType
{
    QuestStarted,
    QuestCompleted,
    VippetFed,
    ItemPurchased,
    LevelUp,
    AchievementUnlocked,
    MiniGameCompleted,
    ChatMessage,
    GameStarted,
    GameEnded,
    GamePaused,
    OnboardingCompleted,
    AttributePointsUsed
}

[Serializable]
public class HistoryEntry
{
    public string timestampUtc; 
    public HistoryEventType eventType;
    public string summary;      // short, human-readable, prompt-ready, e.g. "Fed the vippet a Golden Apple (+20 Hunger)."
    public string subjectName;  

    public string intType;
    public int intValue;

    public HistoryEntry() { } 

    public HistoryEntry(HistoryEventType eventType, string summary, string subjectName = null, string intType = null, int intValue = 0)
    {
        this.timestampUtc = DateTime.UtcNow.ToString("o");
        this.eventType = eventType;
        this.summary = summary;
        this.subjectName = subjectName;
        this.intType = intType;
        this.intValue = intValue;
    }
}

[Serializable]
public class HistoryEntryListWrapper
{
    public List<HistoryEntry> entries;
}

// One chat line. Serializable only so JsonUtility can write it into the AI context
// JSON — the chat log itself is never saved to disk.
[Serializable]
public class ChatLogEntry
{
    public const string PlayerSpeaker = "player";
    public const string VippetSpeaker = "vippet";

    public string timestampUtc;
    public string speaker;
    public string text;
    public ChatAction action; // button inside the bubble, kept so it comes back when the chat tab reopens

    public ChatLogEntry(string speaker, string text, ChatAction action = ChatAction.None)
    {
        this.timestampUtc = DateTime.UtcNow.ToString("o");
        this.speaker = speaker;
        this.text = text;
        this.action = action;
    }

    public bool IsPlayer => speaker == PlayerSpeaker;
}
