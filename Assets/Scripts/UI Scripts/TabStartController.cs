using UnityEngine;
using UnityEngine.UIElements;

public class TabStartController
{
    private VisualElement root;
    private VippetNeedSystem needSystem;
    private VippetHistorySystem historySystem;
    private VippetAIChatSystem aiChatSystem;
    private VippetLvlSystem lvlSystem;

    private VisualElement tabStartRoot;
    private VisualElement needsStatsContainer;
    private VisualElement needsDotsRow;

    private VisualElement hungryDot;
    private VisualElement happyDot;
    private VisualElement sleepDot;
    private VisualElement socialDot;
    private VisualElement hygieneDot;

    private RadialProgress hungryRadial;
    private RadialProgress happyRadial;
    private RadialProgress sleepRadial;
    private RadialProgress socialRadial;
    private RadialProgress hygieneRadial;

    // Plain VisualElement (not a Button) so it sizes to the wrapped line like the chat bubbles.
    private VisualElement chatButton;
    private Label chatButtonText;

    // The vippet's call-to-action line, logged into the chat only if the player taps the bubble or its button.
    private string pendingLine;
    private ChatAction pendingAction;

    // Matches chatButtonText in TabStart.uxml; shown when the backend has nothing to say.
    private const string DefaultChatButtonText = "Chat";

    // Animator triggers for the backend's sets_mood; the pet's controller decides which clip each one plays.
    private const string HappyTrigger = "Happy";
    private const string SadTrigger = "Sad";
    private const string CelebrateTrigger = "Celebrate";

    // Looked up lazily since the pet model spawns at runtime.
    private Animator vippetAnimator;

    public TabStartController(VisualElement root, VippetNeedSystem needSystem, VippetHistorySystem historySystem,
        VippetAIChatSystem aiChatSystem, VippetLvlSystem lvlSystem)
    {
        this.root = root;
        this.needSystem = needSystem;
        this.historySystem = historySystem;
        this.aiChatSystem = aiChatSystem;
        this.lvlSystem = lvlSystem;

        needSystem.OnChanged += UpdateNeedsUI;

        Initialize();
    }

    private void Initialize()
    {
        tabStartRoot = root.Q<VisualElement>("tabStartRoot");
        needsStatsContainer = root.Q<VisualElement>("needsStatsContainer");
        needsDotsRow = root.Q<VisualElement>("needsDotsRow");

        hungryDot = needsDotsRow.Q<VisualElement>("hungryDot");
        happyDot = needsDotsRow.Q<VisualElement>("happyDot");
        sleepDot = needsDotsRow.Q<VisualElement>("sleepDot");
        socialDot = needsDotsRow.Q<VisualElement>("socialDot");
        hygieneDot = needsDotsRow.Q<VisualElement>("hygieneDot");

        // Tapping either view swaps to the other.
        needsDotsRow.AddManipulator(new Clickable(ToggleNeedsExpanded));
        needsStatsContainer.AddManipulator(new Clickable(ToggleNeedsExpanded));

        hungryRadial = needsStatsContainer.Q<RadialProgress>("hungryRadial");
        hungryRadial.SetIcon("Icons/pizza-slice");

        happyRadial = needsStatsContainer.Q<RadialProgress>("happyRadial");
        happyRadial.SetIcon("Icons/happy-face");

        sleepRadial = needsStatsContainer.Q<RadialProgress>("sleepRadial");
        sleepRadial.SetIcon("Icons/bed-frame");

        socialRadial = needsStatsContainer.Q<RadialProgress>("socialRadial");
        socialRadial.SetIcon("Icons/people");

        hygieneRadial = needsStatsContainer.Q<RadialProgress>("hygieneRadial");
        hygieneRadial.SetIcon("Icons/shower");

        chatButton = root.Q<VisualElement>("chatButton");
        chatButtonText = chatButton.Q<Label>("chatButtonText");
        chatButton.AddManipulator(new Clickable(OnChatButtonClicked)); // also drives :hover/:active

        StartCallToAction();

        UpdateNeedsUI();
    }

    // Dots on the bubble, then the vippet's line streamed in. Without the systems the button stays "Chat".
    private void StartCallToAction()
    {
        if (historySystem == null || needSystem == null || lvlSystem == null) return;

        string eventType = historySystem.GetCallToActionEvent();

        // Nothing new since Vippet last spoke: repeat that line instead of greeting again.
        if (eventType == null && historySystem.lastVippetLine != null)
        {
            string line = historySystem.lastVippetLine;
            var chatLog = historySystem.chatLog;
            bool alreadyInChat = chatLog.Count > 0 && chatLog[chatLog.Count - 1].text == line;

            chatButtonText.text = line;
            pendingLine = alreadyInChat ? null : line; // logged on tap only if the chat doesn't end with it
            pendingAction = historySystem.lastVippetAction;
            StartAttentionPulse(AddActionButton(pendingAction)); // still invites the player in
            return;
        }

        ChatTypingAnimator.StartDots(chatButtonText, out float thinkUntil);

        if (aiChatSystem != null)
            aiChatSystem.RequestCallToAction(historySystem.BuildAIContextJson(lvlSystem, needSystem), eventType ?? "GameStarted", reply => OnCallToActionReplied(thinkUntil, reply));
        else
            OnCallToActionReplied(thinkUntil, new ChatReply { text = VippetAIChatSystem.BrokenMessage, isError = true });
    }

    // Backend line: shown, pulses, and goes into the chat if tapped. Error line: shown only.
    // No line for this event: the button goes back to its plain "Chat" text.
    private void OnCallToActionReplied(float thinkUntil, ChatReply reply)
    {
        bool fromBackend = reply.text != null && !reply.isError;
        pendingLine = fromBackend ? reply.text : null;
        pendingAction = fromBackend ? reply.action : ChatAction.None;
        if (fromBackend)
        {
            historySystem.lastVippetLine = reply.text;
            historySystem.lastVippetAction = reply.action;

            // The pet reacts as the line starts streaming in, not while the dots are still showing.
            if (reply.mood != null)
                chatButtonText.schedule.Execute(() => PlayMoodAnimation(reply.mood))
                    .StartingIn(ChatTypingAnimator.MsUntil(thinkUntil));
        }

        ChatTypingAnimator.StreamWords(chatButtonText, reply.text ?? DefaultChatButtonText, () =>
        {
            if (fromBackend)
                StartAttentionPulse(AddActionButton(pendingAction));
        }, ChatTypingAnimator.MsUntil(thinkUntil));
    }

    // sets_mood from the backend -> the pet's animator trigger. Unknown or null moods do nothing.
    private void PlayMoodAnimation(string mood)
    {
        string trigger;
        switch (mood.Trim().ToLowerInvariant())
        {
            case "happy": trigger = HappyTrigger; break;
            case "sad": trigger = SadTrigger; break;
            case "celebrate": trigger = CelebrateTrigger; break;
            default: return;
        }

        if (vippetAnimator == null)
        {
            var pet = Object.FindFirstObjectByType<VippetItemInteractSystem>();
            if (pet != null)
                vippetAnimator = pet.GetComponentInChildren<Animator>();
        }

        if (vippetAnimator == null || !vippetAnimator.isActiveAndEnabled)
            return;

        // Clear earlier triggers so animations don't queue up.
        foreach (AnimatorControllerParameter parameter in vippetAnimator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger)
                vippetAnimator.ResetTrigger(parameter.nameHash);
        }

        vippetAnimator.SetTrigger(trigger);
    }

    // An action button means Vippet wants to do something rather than chat, so the button pulses instead of the bubble.
    private void StartAttentionPulse(Button actionButton)
    {
        ChatTypingAnimator.StartAttentionPulse(actionButton != null ? actionButton : chatButton);
    }

    // Under the line, before the tail so the tail keeps covering the bubble's border. Null for ChatAction.None.
    // The button's own Clickable stops the press, so tapping it doesn't also open the chat.
    private Button AddActionButton(ChatAction action)
    {
        var button = ChatActionButton.Create(action);
        if (button == null) return null;

        // Log first: the line belongs in the chat whichever way the player leaves from here.
        button.clicked += LogPendingLine;
        chatButton.Insert(chatButton.IndexOf(chatButtonText) + 1, button);
        return button;
    }

    // A tap while the dots are still showing just opens the chat without the line.
    private void OnChatButtonClicked()
    {
        LogPendingLine();
        MainUIController.Instance.ShowChatTab();
    }

    private void LogPendingLine()
    {
        if (!string.IsNullOrEmpty(pendingLine) && !chatButtonText.ClassListContains(ChatTypingAnimator.TypingClass))
            historySystem.LogChatMessage(ChatLogEntry.VippetSpeaker, pendingLine, pendingAction);

        pendingLine = null; // only once, even if both the button and the bubble see the tap
    }

    private void ToggleNeedsExpanded()
    {
        tabStartRoot.ToggleInClassList("needsExpanded");
        TutorialEvents.Raise(TutorialEvents.NeedsToggled);
    }

    public void UpdateNeedsUI()
    {
        hungryRadial.Progress = needSystem.hungry / 100f;
        happyRadial.Progress = needSystem.happy / 100f;
        sleepRadial.Progress = needSystem.sleep / 100f;
        socialRadial.Progress = needSystem.social / 100f;
        hygieneRadial.Progress = needSystem.hygiene / 100f;

        // Same threshold the vippet uses to start complaining about a need.
        hungryDot.EnableInClassList("low", needSystem.hungry < VippetHistorySystem.LowNeedThreshold);
        happyDot.EnableInClassList("low", needSystem.happy < VippetHistorySystem.LowNeedThreshold);
        sleepDot.EnableInClassList("low", needSystem.sleep < VippetHistorySystem.LowNeedThreshold);
        socialDot.EnableInClassList("low", needSystem.social < VippetHistorySystem.LowNeedThreshold);
        hygieneDot.EnableInClassList("low", needSystem.hygiene < VippetHistorySystem.LowNeedThreshold);
    }
}
