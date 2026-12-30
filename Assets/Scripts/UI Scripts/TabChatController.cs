using System;
using UnityEngine;
using UnityEngine.UIElements;

public class TabChatController
{
    // The newest messages get this class so they leave the character's side of the screen free.
    private const string BesideCharacterClass = "besideCharacter";
    private const int messagesBesideCharacter = 2;

    // Animator bools: the pet sits while the chat is open and thinks/talks along with its bubble.
    private const string SittingBool = "Sitting";
    private const string ThinkingBool = "Thinking";
    private const string TalkingBool = "Talking";

    private Animator vippetAnimator;

    private VisualElement root;
    private VippetHistorySystem historySystem;
    private VippetAIChatSystem aiChatSystem;
    private VippetLvlSystem lvlSystem;
    private VippetNeedSystem needSystem;

    private ScrollView chatMessages;
    private TextField chatInput;
    private Button sendButton;

    // Blocks sending while the vippet is thinking/typing so replies can't overlap.
    private bool isVippetResponding;

    // Bottom padding of #tabChatRoot in TabChat.uss; the keyboard offset is added on top of it.
    private const float ChatRootBottomPadding = 30f;
    private VisualElement chatRoot;
    private float keyboardOffset;
    private Camera shiftedCamera;

    public TabChatController(VisualElement root, VippetHistorySystem historySystem, VippetAIChatSystem aiChatSystem,
        VippetLvlSystem lvlSystem, VippetNeedSystem needSystem)
    {
        this.root = root;
        this.historySystem = historySystem;
        this.aiChatSystem = aiChatSystem;
        this.lvlSystem = lvlSystem;
        this.needSystem = needSystem;

        Initialize();
    }

    private void Initialize()
    {
        chatMessages = root.Q<ScrollView>("chatMessages");
        chatInput = root.Q<TextField>("chatInput");
        sendButton = root.Q<TemplateContainer>("sendButton")?.Q<Button>();

        chatInput.maxLength = 500; // backend rejects longer messages

        sendButton.clicked += OnSend;

        // Each time the chat screen opens is a new conversation for the backend.
        if (aiChatSystem != null)
            aiChatSystem.ResetSession();

        // TrickleDown so we see Enter before the TextField consumes it.
        chatInput.RegisterCallback<KeyDownEvent>(OnInputKeyDown, TrickleDown.TrickleDown);

        // Mobile keyboards send no key events: Return/Done just closes the keyboard and blurs the field.
        chatInput.RegisterCallback<FocusOutEvent>(OnInputFocusOut);

        // Unity doesn't resize the screen for the mobile keyboard, so lift the chat ourselves.
        chatRoot = root.Q("tabChatRoot");
        root.schedule.Execute(UpdateKeyboardOffset).Every(100);

        // Keep the newest message in view whenever the content grows.
        chatMessages.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => ScrollToBottom());

        // Sit down while the chat is open; the tab is detached when another tab replaces it.
        SetAnimatorBool(SittingBool, true);
        root.RegisterCallback<DetachFromPanelEvent>(_ =>
        {
            SetPose(false, false);
            SetAnimatorBool(SittingBool, false);
            ShiftCameraView(0f); // don't leave the view lifted if the tab closes with the keyboard open
        });

        RestoreChat();
    }

    // Rebuilds this session's conversation instantly (no dots/streaming) when the tab reopens.
    private void RestoreChat()
    {
        if (historySystem == null) return;

        foreach (var entry in historySystem.chatLog)
        {
            var label = AddMessage(entry.text, entry.IsPlayer);
            AddActionButton(label, entry.action);
        }
    }

    private void OnInputKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
        {
            OnSend();
            evt.StopPropagation();
        }
    }

    private void OnInputFocusOut(FocusOutEvent evt)
    {
        if (!TouchScreenKeyboard.isSupported) return; // desktop/editor sends via KeyDown
        if (Input.touchCount > 0) return;             // tapped elsewhere = just dismissing the keyboard
        OnSend();                                     // keyboard closed itself = Return/Done
    }

    private void UpdateKeyboardOffset()
    {
        float offset = 0f;
        float panelHeight = root.panel != null ? root.panel.visualTree.layout.height : 0f;

        if (TouchScreenKeyboard.visible && root.panel != null)
        {
            // Keyboard height is in screen pixels; convert to UI units.
            float keyboardHeight = GetKeyboardHeightPixels() * panelHeight / Screen.height;

            // Space already below the chat (e.g. the bottom tab bar) gets covered by the keyboard anyway.
            float spaceBelowChat = panelHeight - root.worldBound.yMax;
            offset = Mathf.Max(0f, keyboardHeight - spaceBelowChat);
        }

        // Layout isn't calculated on the tab's first frame, so worldBound is NaN. Wait for the next tick.
        if (float.IsNaN(offset) || float.IsNaN(panelHeight)) return;

        LogKeyboardDebug(offset); // TEMP: keyboard offset debugging on Android

        if (Mathf.Approximately(offset, keyboardOffset)) return;
        keyboardOffset = offset;

        chatRoot.style.paddingBottom = ChatRootBottomPadding + offset;
        ScrollToBottom();

        // Lift the 3D view (the pet) by the same amount as the chat.
        ShiftCameraView(panelHeight > 0f ? offset / panelHeight : 0f);
    }

    // Shifts what the camera renders up by a fraction of the screen height without moving or zooming the camera.
    // ScreenPointToRay uses the same matrix, so tapping the pet still works while shifted.
    private void ShiftCameraView(float screenFraction)
    {
        if (shiftedCamera == null)
            shiftedCamera = Camera.main;
        if (shiftedCamera == null) return;

        shiftedCamera.ResetProjectionMatrix();
        if (screenFraction <= 0f) return;

        // Screen height is 2 units in clip space, so a fraction f of the screen is 2f.
        shiftedCamera.projectionMatrix = Matrix4x4.Translate(new Vector3(0f, screenFraction * 2f, 0f)) * shiftedCamera.projectionMatrix;
    }

    // TouchScreenKeyboard.area stays zero on Android with GameActivity, so ask Android for the keyboard (IME) inset instead.
    private static float GetKeyboardHeightPixels()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            using var window = activity.Call<AndroidJavaObject>("getWindow");
            using var decorView = window.Call<AndroidJavaObject>("getDecorView");

            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            if (version.GetStatic<int>("SDK_INT") >= 30)
            {
                // Android 11+: exact keyboard height, measured from the bottom of the screen.
                using var insets = decorView.Call<AndroidJavaObject>("getRootWindowInsets");
                if (insets == null) return 0f;

                using var insetTypes = new AndroidJavaClass("android.view.WindowInsets$Type");
                int imeType = insetTypes.CallStatic<int>("ime");
                using var imeInsets = insets.Call<AndroidJavaObject>("getInsets", imeType);
                return imeInsets.Get<int>("bottom");
            }

            // Older Android: whatever is no longer visible at the bottom of the window is the keyboard.
            using var visibleFrame = new AndroidJavaObject("android.graphics.Rect");
            decorView.Call("getWindowVisibleDisplayFrame", visibleFrame);
            int hidden = decorView.Call<int>("getHeight") - visibleFrame.Get<int>("bottom");
            return Mathf.Max(0, hidden);
        }
        catch (Exception e)
        {
            Debug.LogWarning("=== KB === Failed to read Android keyboard height: " + e.Message);
            return 0f;
        }
#else
        return 0f; // Android only; AndroidJavaClass doesn't exist outside Android builds.
#endif
    }

    // With GameActivity the keyboard stays open when the TextField loses focus, so ask Android to close it.
    private static void HideAndroidKeyboard()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");

            // Android only allows touching the keyboard from its UI thread.
            activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                try
                {
                    using var window = activity.Call<AndroidJavaObject>("getWindow");
                    using var decorView = window.Call<AndroidJavaObject>("getDecorView");
                    using var windowToken = decorView.Call<AndroidJavaObject>("getWindowToken");
                    using var inputMethodManager = activity.Call<AndroidJavaObject>("getSystemService", "input_method");
                    inputMethodManager.Call<bool>("hideSoftInputFromWindow", windowToken, 0);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("=== KB === Failed to hide Android keyboard: " + e.Message);
                }
                finally
                {
                    activity.Dispose();
                }
            }));
        }
        catch (Exception e)
        {
            Debug.LogWarning("=== KB === Failed to hide Android keyboard: " + e.Message);
        }
#endif
    }

    // TEMP: keyboard offset debugging. Filter logcat on "=== KB" to see only these lines.
    // Runs every 100 ms, so it only logs when something changes to avoid spamming logcat.
    private string lastKeyboardDebugLine;

    private void LogKeyboardDebug(float offset)
    {
        bool inputFocused = chatInput.focusController?.focusedElement == chatInput;
        float panelHeight = root.panel != null ? root.panel.visualTree.layout.height : -1f;

        string line = $"=== KB === focused={inputFocused} visible={TouchScreenKeyboard.visible} " +
                      $"supported={TouchScreenKeyboard.isSupported} area={TouchScreenKeyboard.area} " +
                      $"androidKbPx={(TouchScreenKeyboard.visible ? GetKeyboardHeightPixels() : 0f)} " +
                      $"screen={Screen.width}x{Screen.height} safeArea={Screen.safeArea} " +
                      $"panelH={panelHeight} rootYMax={root.worldBound.yMax} offset={offset} ===";

        if (line == lastKeyboardDebugLine) return;
        lastKeyboardDebugLine = line;
        Debug.Log(line);
    }

    private void OnSend()
    {
        if (isVippetResponding) return;

        string text = chatInput.value?.Trim();
        if (string.IsNullOrEmpty(text)) return;

        AddMessage(text, true);
        historySystem?.LogChatMessage(ChatLogEntry.PlayerSpeaker, text);

        chatInput.value = "";
        if (TouchScreenKeyboard.isSupported)
        {
            chatInput.Blur();       // mobile: stop typing into the field...
            HideAndroidKeyboard();  // ...and close the keyboard, which GameActivity leaves open on blur.
        }
        else
            chatInput.Focus(); // desktop: keep typing.

        // Dots start right away; the reply is shown once it arrives AND the random think time has passed.
        var label = StartThinking(out float thinkUntil);

        if (aiChatSystem != null)
            aiChatSystem.RequestChatMessage(text, BuildContextJson(), reply => OnVippetReplied(label, thinkUntil, reply));
        else
            OnVippetReplied(label, thinkUntil, new ChatReply { text = VippetAIChatSystem.BrokenMessage });
    }

    private string BuildContextJson()
    {
        if (historySystem == null || lvlSystem == null || needSystem == null) return "{}";
        return historySystem.BuildAIContextJson(lvlSystem, needSystem);
    }

    // Adds the pet bubble with animated dots.
    private Label StartThinking(out float thinkUntil)
    {
        SetResponding(true);

        var label = AddMessage("", false);
        ChatTypingAnimator.StartDots(label, out thinkUntil);
        SetPose(true, false);
        return label;
    }

    // Logged on arrival (not after streaming) so the reply survives the tab being closed mid-typing.
    // A null reply means the backend chose to say nothing, so the dots bubble is removed.
    private void OnVippetReplied(Label label, float thinkUntil, ChatReply reply)
    {
        if (string.IsNullOrEmpty(reply.text))
        {
            label.RemoveFromClassList(ChatTypingAnimator.TypingClass); // stops the dots
            label.parent?.parent?.RemoveFromHierarchy();                // .chatMessage > .chatBubble > label
            UpdateCharacterRoom();
            SetPose(false, false);
            SetResponding(false);
            return;
        }

        historySystem?.LogChatMessage(ChatLogEntry.VippetSpeaker, reply.text, reply.action);
        if (reply.followup != null)
            historySystem?.LogChatMessage(ChatLogEntry.VippetSpeaker, reply.followup, reply.followupAction);

        // The home bubble repeats Vippet's last real line, so error lines don't count.
        if (historySystem != null && !reply.isError)
        {
            bool hasFollowup = reply.followup != null;
            historySystem.lastVippetLine = hasFollowup ? reply.followup : reply.text;
            historySystem.lastVippetAction = hasFollowup ? reply.followupAction : reply.action;
        }

        StreamReply(label, thinkUntil, reply.text, reply.action, () =>
        {
            if (reply.followup == null)
            {
                SetResponding(false);
                return;
            }

            // Followup gets its own bubble with fresh dots once the first reply has finished.
            var followupLabel = AddMessage("", false);
            ChatTypingAnimator.StartDots(followupLabel, out float followupThinkUntil);
            SetPose(true, false);
            StreamReply(followupLabel, followupThinkUntil, reply.followup, reply.followupAction, () => SetResponding(false));
        });
    }

    private void StreamReply(Label label, float thinkUntil, string text, ChatAction action, Action onDone)
    {
        // Same delay StreamWords uses, so the pet starts talking as the dots turn into text.
        label.schedule.Execute(() => SetPose(false, true)).StartingIn(ChatTypingAnimator.MsUntil(thinkUntil));

        ChatTypingAnimator.StreamWords(label, text, () =>
        {
            SetPose(false, false);
            AddActionButton(label, action);
            onDone();
        }, ChatTypingAnimator.MsUntil(thinkUntil));
    }

    // Both off = SitIdle.
    private void SetPose(bool thinking, bool talking)
    {
        SetAnimatorBool(ThinkingBool, thinking);
        SetAnimatorBool(TalkingBool, talking);
    }

    private void SetAnimatorBool(string name, bool value)
    {
        // The pet model spawns at runtime, so find it lazily (same lookup as TabLevelController).
        if (vippetAnimator == null)
        {
            var pet = UnityEngine.Object.FindFirstObjectByType<VippetItemInteractSystem>();
            if (pet != null)
                vippetAnimator = pet.GetComponentInChildren<Animator>();
        }

        if (vippetAnimator == null || !vippetAnimator.isActiveAndEnabled)
            return;

        vippetAnimator.SetBool(name, value);
    }

    // Hex button inside the vippet's bubble, under the text.
    private void AddActionButton(Label textLabel, ChatAction action)
    {
        var button = ChatActionButton.Create(action);
        if (button == null) return;

        // Right after the text, so the tail stays last and keeps covering the bubble's border.
        var bubble = textLabel.parent;
        bubble.Insert(bubble.IndexOf(textLabel) + 1, button);
    }

    private void SetResponding(bool responding)
    {
        isVippetResponding = responding;
        sendButton.SetEnabled(!responding);
    }

    // Builds the same hierarchy as the old UXML placeholders:
    // .chatMessage.user|pet > (.chatName) > .chatBubble > .chatText + .chatTail
    private Label AddMessage(string text, bool isUser)
    {
        var message = new VisualElement();
        message.AddToClassList("chatMessage");
        message.AddToClassList(isUser ? "user" : "pet");

        if (!isUser)
        {
            var name = new Label(GetVippetName());
            name.AddToClassList("chatName");
            message.Add(name);
        }

        var bubble = new VisualElement();
        bubble.AddToClassList("chatBubble");

        var textLabel = new Label(text);
        textLabel.AddToClassList("chatText");
        bubble.Add(textLabel);

        var tail = new VisualElement();
        tail.AddToClassList("chatTail");
        bubble.Add(tail);

        message.Add(bubble);
        chatMessages.Add(message);
        UpdateCharacterRoom();

        return textLabel;
    }

    // Only the newest messages sit next to the character, so only they keep its side free.
    private void UpdateCharacterRoom()
    {
        var content = chatMessages.contentContainer;
        int firstNear = content.childCount - messagesBesideCharacter;

        for (int i = 0; i < content.childCount; i++)
            content[i].EnableInClassList(BesideCharacterClass, i >= firstNear);
    }

    private void ScrollToBottom()
    {
        // scrollOffset is clamped, so MaxValue lands on the bottom.
        chatMessages.scrollOffset = new Vector2(0, float.MaxValue);
    }

    private static string GetVippetName()
    {
        var manager = LoadAndSaveManager.Instance;
        return manager != null && !string.IsNullOrEmpty(manager.vippetName) ? manager.vippetName : "Vippet";
    }
}
