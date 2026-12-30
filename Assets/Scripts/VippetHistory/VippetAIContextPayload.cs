using System;
using System.Collections.Generic;

// Per the backend dev's request, this is a plain JSON data-transfer object — no
// prompt-text building. It bundles recent history + vippet stats into one
// [Serializable] shape so JsonUtility.ToJson(...) produces a single JSON blob the
// backend can shape its own prompt from.
[Serializable]
public class VippetAIContextPayload
{
    public VippetInfo vippetInfo = new VippetInfo();
    public VippetAttributes vippetAttributes = new VippetAttributes();
    public VippetNeeds vippetNeeds = new VippetNeeds();
    public List<AIHistoryEntry> recentHistory = new List<AIHistoryEntry>();
    public List<ChatLogEntry> recentChat = new List<ChatLogEntry>(); // oldest-first, ends with the player's latest message
}

[Serializable]
public class VippetInfo
{
    public string name; // backend fills {name} placeholders with it
    public int level;
    public int currentXP;
    public float levelProgress;
    public int attributePointsAvailable;
}

[Serializable]
public class VippetAttributes
{
    public int strength, speed, charisma, stamina;
}

[Serializable]
public class VippetNeeds
{
    public int hungry, happy, sleep, social, hygiene;
}

// ---- Chat backend responses (parsed with JsonUtility; "session" is extracted raw) ----

[Serializable]
public class BackendReply
{
    public string text;      // null/empty = say nothing
    public string intent;    // matched topic, for debugging
    public string stage;     // intent | no_match | boundary | layer1 | layer2 | trigger | wind_down | none
    public string sets_mood; // "happy" / "sad" / null
    public bool escalate;    // safety reply; never hide the text
}

[Serializable]
public class MessageResponse
{
    public BackendReply reply;
    public BackendReply followup; // second bubble, usually null
    public bool suggest_end;
}

// ---- What the chat UI gets back ----

// Button shown inside a vippet chat bubble; TabChatController decides how each one looks and where it goes.
public enum ChatAction
{
    None,
    OpenQuestMap,
    OpenPetTab,
    ShowHelp // escalate: the player may be in distress
}

// Inspector row on VippetAIChatSystem: replies with this backend intent get this button.
[Serializable]
public class IntentAction
{
    public string intent;
    public ChatAction action;
}

public class ChatReply
{
    public string text; // null = say nothing
    public ChatAction action;
    public string followup; // second bubble after text, null = none
    public ChatAction followupAction;
    public string mood;     // "happy" / "sad" / null
    public bool isError;    // text is one of VippetAIChatSystem's error lines, not from the backend
}

// Payload-only copy of HistoryEntry. JsonUtility writes enums as ints, so eventType is
// a string here (readable for the AI). The saved HistoryEntry is left untouched.
[Serializable]
public class AIHistoryEntry
{
    public string timestampUtc;
    public string eventType;
    public string summary;
    public string subjectName;
    public string intType;
    public int intValue;

    public AIHistoryEntry(HistoryEntry e)
    {
        timestampUtc = e.timestampUtc;
        eventType = e.eventType.ToString();
        summary = e.summary;
        subjectName = e.subjectName;
        intType = e.intType;
        intValue = e.intValue;
    }
}
