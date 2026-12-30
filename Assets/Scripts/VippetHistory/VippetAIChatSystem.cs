using System;
using System.Collections.Generic;
using System.Text;
using Google.MiniJSON;
using UnityEngine;
using UnityEngine.Networking;

// Talks to the Python chat backend. No fallbacks on purpose, so failures are visible.
[CreateAssetMenu(fileName = "VippetAIChatSystem", menuName = "Vippet/AI Chat System", order = 5)]
public class VippetAIChatSystem : ScriptableObject
{
    public const string SleepingMessage = "Vippet is sleeping... try again in a minute."; // timeout / server booting
    public const string NotWorkingMessage = "Vippet isn't working right now."; // 5xx
    public const string BrokenMessage = "Vippet is broken."; // anything else

    private const int MaxMessageLength = 500; // backend rejects longer

    [SerializeField] private string baseUrl = "https://digiparks-chat-backend.onrender.com";

    [SerializeField] private int wakeUpTimeoutSeconds = 120; // cold boot takes ~70 s
    [SerializeField] private int messageTimeoutSeconds = 6;

    // Backend intents that get a button in the vippet's bubble.
    [SerializeField] private List<IntentAction> intentActions = new List<IntentAction>
    {
        new IntentAction { intent = "want_to_play", action = ChatAction.OpenQuestMap },
        new IntentAction { intent = "ask_quest", action = ChatAction.OpenQuestMap },
        new IntentAction { intent = "ask_hungry", action = ChatAction.OpenPetTab }
    };

    private const string ApiKeyResourcePath = "Secrets/vippet_api_key"; // kept out of Plastic

    [NonSerialized] private string apiKey;
    [NonSerialized] private bool isWakingUp;
    [NonSerialized] public bool IsAwake;

    // Opaque backend state, sent back untouched. null = new conversation.
    [NonSerialized] private object session;

    // ---- Chat ----

    public void RequestChatMessage(string userMessage, string contextJson, Action<ChatReply> onReply)
    {
        if (userMessage.Length > MaxMessageLength)
            userMessage = userMessage.Substring(0, MaxMessageLength);

        string json = Json.Serialize(new Dictionary<string, object>
        {
            ["message"] = userMessage,
            ["state"] = Json.Deserialize(contextJson),
            ["session"] = session
        });

        Debug.Log($"User: \"{userMessage}\"");

        Send("POST", "/message", json, messageTimeoutSeconds, (body, error) =>
        {
            if (error != null)
            {
                onReply?.Invoke(new ChatReply { text = error, isError = true });
                return;
            }

            MessageResponse response;
            try
            {
                response = JsonUtility.FromJson<MessageResponse>(body);
                session = (Json.Deserialize(body) as Dictionary<string, object>)?["session"];
            }
            catch (Exception e)
            {
                Debug.LogError($"[AI Chat] Couldn't parse /message response: {e.Message}\n{body}");
                onReply?.Invoke(new ChatReply { text = BrokenMessage, isError = true });
                return;
            }

            var reply = response.reply;
            Debug.Log($"Vippet: \"{reply?.text}\"");
            if (!string.IsNullOrEmpty(response.followup?.text))
                Debug.Log($"Vippet: \"{response.followup.text}\"");

            if (reply != null && reply.escalate)
                Debug.LogWarning("Vippet: safety reply, help button shown.");

            onReply?.Invoke(new ChatReply
            {
                text = NullIfEmpty(reply?.text),
                action = reply != null && reply.escalate ? ChatAction.ShowHelp : GetAction(reply?.intent),
                followup = NullIfEmpty(response.followup?.text),
                followupAction = response.suggest_end ? ChatAction.OpenQuestMap : ChatAction.None,
                mood = NullIfEmpty(reply?.sets_mood)
            });
        });
    }

    // JsonUtility turns null into "".
    private static string NullIfEmpty(string value)
    {
        return string.IsNullOrEmpty(value) ? null : value;
    }

    private ChatAction GetAction(string intent)
    {
        var match = intentActions.Find(entry => entry.intent == intent);
        return match != null ? match.action : ChatAction.None;
    }

    public void ResetSession()
    {
        session = null;
    }

    // Home-screen bubble line. Text is null if the backend has no line for the event.
    public void RequestCallToAction(string contextJson, string eventType, Action<ChatReply> onReply)
    {
        string json = Json.Serialize(new Dictionary<string, object>
        {
            ["event"] = new Dictionary<string, object> { ["eventType"] = eventType },
            ["state"] = Json.Deserialize(contextJson),
            ["session"] = null
        });

        Debug.Log($"Event: {eventType}");

        Send("POST", "/trigger", json, messageTimeoutSeconds, (body, error) =>
        {
            if (error != null)
            {
                onReply?.Invoke(new ChatReply { text = error, isError = true });
                return;
            }

            BackendReply reply;
            try
            {
                reply = JsonUtility.FromJson<MessageResponse>(body).reply;
            }
            catch (Exception e)
            {
                Debug.LogError($"[AI Chat] Couldn't parse /trigger response: {e.Message}\n{body}");
                onReply?.Invoke(new ChatReply { text = BrokenMessage, isError = true });
                return;
            }

            Debug.Log($"Vippet: \"{reply?.text}\"");

            onReply?.Invoke(new ChatReply
            {
                text = NullIfEmpty(reply?.text),
                action = reply != null && reply.escalate ? ChatAction.ShowHelp : GetAction(reply?.intent),
                mood = NullIfEmpty(reply?.sets_mood)
            });
        });
    }

    // ---- Backend connection ----

    // Safe to call repeatedly.
    public void WakeUp()
    {
        if (isWakingUp) return;
        isWakingUp = true;

        Debug.Log("Backend: waking up...");

        Send("GET", "/health", null, wakeUpTimeoutSeconds, (body, error) =>
        {
            isWakingUp = false;
            IsAwake = error == null;

            if (IsAwake)
                Debug.Log("Backend: awake");
        });
    }

    [ContextMenu("Test Health")]
    private void TestHealth()
    {
        WakeUp();
    }

    // done(body, error): error is null on success.
    private void Send(string method, string path, string jsonBody, int timeoutSeconds, Action<string, string> done)
    {
        bool needsKey = path != "/health";
        if (needsKey && !TryLoadApiKey())
        {
            done?.Invoke(null, BrokenMessage);
            return;
        }

        var request = new UnityWebRequest(baseUrl + path, method)
        {
            downloadHandler = new DownloadHandlerBuffer(),
            timeout = timeoutSeconds
        };

        if (jsonBody != null)
        {
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(jsonBody));
            request.SetRequestHeader("Content-Type", "application/json");
        }

        if (needsKey)
            request.SetRequestHeader("X-API-Key", apiKey);

        request.SendWebRequest().completed += _ =>
        {
            var result = request.result;
            long code = request.responseCode;
            string body = request.downloadHandler.text;
            string error = null;

            if (result != UnityWebRequest.Result.Success)
            {
                if (code == 401)
                    Debug.LogError("[AI Chat] API key rejected (401). Check Assets/Resources/Secrets/vippet_api_key.txt.");
                else
                    Debug.LogWarning($"[AI Chat] {method} {path} failed: {result} {code} {request.error}\n{body}");

                if (result == UnityWebRequest.Result.ConnectionError) // includes timeouts
                {
                    error = SleepingMessage;
                    IsAwake = false;
                }
                else if (code >= 500)
                    error = NotWorkingMessage;
                else
                    error = BrokenMessage;
            }

            request.Dispose();
            done?.Invoke(body, error);

            // Keep waking a sleeping backend.
            if (error == SleepingMessage && path != "/health")
                WakeUp();
        };
    }

    private bool TryLoadApiKey()
    {
        if (!string.IsNullOrEmpty(apiKey)) return true;

        var keyAsset = Resources.Load<TextAsset>(ApiKeyResourcePath);
        apiKey = keyAsset != null ? keyAsset.text.Trim() : null;

        if (string.IsNullOrEmpty(apiKey))
        {
            Debug.LogError($"[AI Chat] No API key. Create Assets/Resources/{ApiKeyResourcePath}.txt containing the key (ask Jesper).");
            return false;
        }

        return true;
    }
}
