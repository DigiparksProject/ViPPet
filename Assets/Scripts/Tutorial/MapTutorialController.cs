using UnityEngine;
using UnityEngine.UIElements;

// First-visit tutorial on the quest map. Unlike the main TutorialController there is no dim or highlight: a small
// card (MapTutorialCard.uxml) sits above the camera buttons so the pet in the screen center stays visible and the
// map stays usable. Steps: welcome, switch to the top-down view, tap quests to see distance and reward, switch back
// to the 3D view. Then the card hides until the player walks up to a quest, and the last step pops up telling them
// to tap it.
public class MapTutorialController
{
    private const string DotClass = "mapTutorialStepDot";
    private const string DotCurrentClass = "current";
    private const string DotDoneClass = "done";
    private const string HiddenClass = "hidden";
    private const float PopupGap = 20f;
    // Must match #mapTutorialCard's top in MapTutorialCard.uss.
    private const float DefaultTopPercent = 0.29f;

    private const int WelcomeStepIndex = 0;
    private const int TopViewStepIndex = 1;
    private const int QuestInfoStepIndex = 2;
    private const int GoViewStepIndex = 3;
    private const int CloseStepIndex = 4;

    private static readonly string[] StepTexts =
    {
        "Welcome to the quest map!\nHere you can find different quests. The closest one is {distance} away.",
        "Tap the map button below to switch to a top-down view.",
        "Drag to pan around and find more quests.\nTap a quest to see how far away it is and what reward you get!",
        "Now tap the globe button to switch back to the 3D view, then walk up to a quest!",
        "Now you're close enough!\nTap the quest to start a minigame and earn its reward.",
    };

    private static MapTutorialController active;

    private readonly VisualElement card;
    private readonly Label nameTag;
    private readonly VisualElement stepDots;
    private readonly Label text;
    private readonly Button backButton;
    private readonly Button skipButton;
    private readonly Button continueButton;
    // Opens in the same spot as the card, so the card moves below it while it's up.
    private readonly VisualElement questInfoPopup;

    private int index;
    // After the 3D view step: card hidden until a quest is in range.
    private bool waitingForQuestInRange;
    private string lastDistanceText;
    private IVisualElementScheduledItem tracker;

    // Tracked from TutorialEvents. MapUIController switches to the 3D view right before starting the tutorial.
    private bool inTopView;
    private bool questInfoSeen;

    public bool IsRunning { get; private set; }

    public MapTutorialController(VisualElement root)
    {
        VisualElement cardRoot = root.Q<VisualElement>("mapTutorialRoot");
        if (cardRoot == null)
        {
            Debug.LogWarning("MapTutorialController: no mapTutorialRoot in MapUI, map tutorial disabled.");
            return;
        }

        // The <ui:Instance> wrapper must not swallow map taps.
        if (cardRoot.parent != null)
            cardRoot.parent.pickingMode = PickingMode.Ignore;

        card = cardRoot.Q<VisualElement>("mapTutorialCard");
        nameTag = card.Q<Label>("mapTutorialNameTag");
        stepDots = card.Q<VisualElement>("mapTutorialStepDots");
        text = card.Q<Label>("mapTutorialText");
        backButton = card.Q<Button>("mapTutorialBackButton");
        skipButton = card.Q<Button>("mapTutorialSkipButton");
        continueButton = card.Q<Button>("mapTutorialContinueButton");
        questInfoPopup = root.Q<VisualElement>("QuestInfoPopup");

        backButton.clicked += Back;
        skipButton.clicked += Finish;
        continueButton.clicked += Continue;

        card.style.display = DisplayStyle.None;
    }

    // PoiTestScript raycasts go straight through UI Toolkit, so it asks before treating a tap as a quest tap.
    // screenPosition is in Input coordinates (origin bottom-left).
    public static bool IsScreenPointOverCard(Vector2 screenPosition)
    {
        if (active == null || !active.IsRunning) return false;

        VisualElement c = active.card;
        if (c.panel == null || c.style.display.value == DisplayStyle.None) return false;

        Vector2 flipped = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
        Vector2 panelPos = RuntimePanelUtils.ScreenToPanel(c.panel, flipped);
        return c.worldBound.Contains(panelPos);
    }

    public void Start()
    {
        if (IsRunning || card == null) return;

        IsRunning = true;
        active = this;
        waitingForQuestInRange = false;
        inTopView = false;
        questInfoSeen = false;

        string vippetName = LoadAndSaveManager.Instance != null ? LoadAndSaveManager.Instance.vippetName : null;
        nameTag.text = string.IsNullOrWhiteSpace(vippetName) ? "Vippet" : vippetName;

        stepDots.Clear();
        for (int i = 0; i < StepTexts.Length; i++)
        {
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.AddToClassList(DotClass);
            stepDots.Add(dot);
        }

        TutorialEvents.Raised += OnTutorialEvent;
        tracker = card.schedule.Execute(Tick).Every(16);

        ShowStep(WelcomeStepIndex);
    }

    public void Stop()
    {
        if (!IsRunning) return;

        IsRunning = false;
        if (active == this) active = null;
        TutorialEvents.Raised -= OnTutorialEvent;
        tracker?.Pause();
        card.style.display = DisplayStyle.None;
    }

    private void ShowStep(int newIndex)
    {
        index = newIndex;
        waitingForQuestInRange = false;
        lastDistanceText = null;

        UpdateText();

        // No Back on the last step: going back would just hide it and show it again right away.
        // Opacity, not visibility: an explicit Visible on the button would override the card's Hidden in Tick.
        bool showBack = index > 0 && index < CloseStepIndex;
        backButton.style.opacity = showBack ? 1f : 0f;
        backButton.pickingMode = showBack ? PickingMode.Position : PickingMode.Ignore;
        continueButton.text = index == StepTexts.Length - 1 ? "Got it!" : "Continue ›";
        UpdateContinueEnabled();

        for (int i = 0; i < stepDots.childCount; i++)
        {
            stepDots[i].EnableInClassList(DotCurrentClass, i == index);
            stepDots[i].EnableInClassList(DotDoneClass, i < index);
        }

        bool wasHidden = card.style.display.value == DisplayStyle.None;
        card.style.display = DisplayStyle.Flex;
        if (wasHidden)
        {
            // Slide/fade in: start hidden, drop the class next frame so the USS transition runs.
            card.AddToClassList(HiddenClass);
            card.schedule.Execute(() => card.RemoveFromClassList(HiddenClass));
        }
    }

    // Task steps keep Continue faded until their task is done, e.g. when coming back with Back.
    private void UpdateContinueEnabled()
    {
        continueButton.SetEnabled(IsStepTaskDone());
    }

    private bool IsStepTaskDone()
    {
        switch (index)
        {
            case TopViewStepIndex: return inTopView;
            case QuestInfoStepIndex: return questInfoSeen;
            case GoViewStepIndex: return !inTopView;
            default: return true;
        }
    }

    private void Tick()
    {
        if (!IsRunning) return;

        // The quest info popup opens in the card's spot and stays until tapped, so push the card below it.
        bool popupOpen = questInfoPopup != null && questInfoPopup.style.display.value == DisplayStyle.Flex
            && questInfoPopup.worldBound.height > 0f;
        float pushedTop = popupOpen ? card.parent.WorldToLocal(questInfoPopup.worldBound).yMax + PopupGap : 0f;
        // Only ever push down: if the USS position already clears the popup, leave it there.
        if (popupOpen && pushedTop > card.parent.layout.height * DefaultTopPercent)
            card.style.top = pushedTop;
        else
            card.style.top = StyleKeyword.Null;

        if (waitingForQuestInRange)
        {
            if (IsAnyQuestInRange())
                ShowStep(CloseStepIndex);
            return;
        }

        // The distance comes from GPS updates, so keep step 1's text live.
        if (index == WelcomeStepIndex)
            UpdateText();
    }

    private void UpdateText()
    {
        string distance = index == WelcomeStepIndex ? FormatDistance(GetClosestQuestDistance()) : "";
        if (distance == lastDistanceText) return;

        lastDistanceText = distance;
        text.text = StepTexts[index].Replace("{distance}", distance).Replace("{name}", nameTag.text);
    }

    private void OnTutorialEvent(string id)
    {
        switch (id)
        {
            case TutorialEvents.MapTopViewOpened:
                inTopView = true;
                // Switching camera is the whole step, so move on by itself.
                if (index == TopViewStepIndex && !waitingForQuestInRange)
                    Continue();
                break;

            case TutorialEvents.MapGoViewOpened:
                inTopView = false;
                if (index == GoViewStepIndex && !waitingForQuestInRange)
                    Continue();
                break;

            case TutorialEvents.QuestInfoOpened:
                // Don't move on by itself: the player should get to read the popup and tap a few more.
                questInfoSeen = true;
                break;

            case TutorialEvents.QuestDialogOpened:
                // Opening a quest's start dialog is what the last step asks for, so it also ends the tutorial.
                // A quest in range before that counts too: the player has found how quests work.
                if (index >= QuestInfoStepIndex || waitingForQuestInRange)
                    Finish();
                break;
        }

        if (IsRunning && !waitingForQuestInRange)
            UpdateContinueEnabled();
    }

    private void Continue()
    {
        if (index >= StepTexts.Length - 1)
        {
            Finish();
        }
        else if (index + 1 == CloseStepIndex)
        {
            // Hide and let the player explore; Tick brings the last step up once a quest is in range.
            waitingForQuestInRange = true;
            card.style.display = DisplayStyle.None;
        }
        else
        {
            ShowStep(index + 1);
        }
    }

    private void Back()
    {
        if (index > 0)
            ShowStep(index - 1);
    }

    private void Finish()
    {
        LoadAndSaveManager.Instance?.SetMapTutorialDone(true);
        Stop();
    }

    private static bool IsAnyQuestInRange()
    {
        foreach (PoiTestScript poi in PoiTestScript.All)
        {
            if (!poi.IsDone && poi.IsCloseEnough) return true;
        }
        return false;
    }

    // -1 until a quest is spawned and the first location update has measured it.
    private static float GetClosestQuestDistance()
    {
        float closest = -1f;
        foreach (PoiTestScript poi in PoiTestScript.All)
        {
            if (poi.IsDone || poi.CurrentDistance < 0f) continue;
            if (closest < 0f || poi.CurrentDistance < closest) closest = poi.CurrentDistance;
        }
        return closest;
    }

    private static string FormatDistance(float meters)
    {
        if (meters < 0f) return "...";
        if (meters < 1000f) return $"{meters:F0} m";
        return $"{meters / 1000f:F1} km";
    }
}
