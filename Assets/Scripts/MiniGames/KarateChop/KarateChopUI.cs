using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

public enum KarateChopIcons
{
    tiltUpWarning,
    tiltDownWarning,
    tiltUpPrompt,
}

public class KarateChopUI : MonoBehaviour
{
    public UIDocument playerGuidanceDocument;
    public GameObject endOverlayBlurVolume;

    private VisualElement tutorialContainer;
    private VisualElement tutorialIntroPanel;
    private VisualElement tutorialFirstPagePanel;
    private VisualElement gameStartContainer;
    //private VisualElement gameEndContainer;
    private VisualElement endOverlay;
    private VisualElement HUDContainer;
    private VisualElement gameplayButtonContainer;
    private VisualElement pauseOverlay;
    private VisualElement resultWindow;
    private VisualElement leaderboardWindow;
    private VisualElement tiltUpWarningIcon;
    private VisualElement tiltDownWarningIcon;
    private VisualElement tiltPromtIcon;
    private VisualElement pauseIcon;
    private Label feedbackText;

    private Button skipTutorialButton;
    private Button startTutorialButton;
    private Button tutorialFirstPageNextButton;
    private Button startGameButton;
    private Button quitGameButton;
    private Button chopButton;
    private Button pauseButton;
    private Button resumeButton;
    private Button closeButton;
    private Button playAgainButton;
    private Button leaderboardPlayAgainButton;

    private Label closeButtonText;

    private bool pauseClicked = false;
    private Coroutine flickerWarningRoutine;
    private bool warningShowing = false;

    public void Initialize()
    {
        tutorialContainer = playerGuidanceDocument.rootVisualElement.Q<VisualElement>("TutorialContainer");
        tutorialIntroPanel = playerGuidanceDocument.rootVisualElement.Q<VisualElement>("TutorialIntroPage");
        tutorialFirstPagePanel = playerGuidanceDocument.rootVisualElement.Q<VisualElement>("TutorialFirstPage");
        gameStartContainer = playerGuidanceDocument.rootVisualElement.Q("GameStartContainer");
        //gameEndContainer = playerGuidanceDocument.rootVisualElement.Q("GameEndContainer");
        endOverlay = playerGuidanceDocument.rootVisualElement.Q("EndOverlay");
        HUDContainer = playerGuidanceDocument.rootVisualElement.Q("HUDContainer");
        gameplayButtonContainer = playerGuidanceDocument.rootVisualElement.Q("ButtonContainer");
        pauseOverlay = playerGuidanceDocument.rootVisualElement.Q("PauseOverlay");
        resultWindow = playerGuidanceDocument.rootVisualElement.Q("resultWindow");
        leaderboardWindow = playerGuidanceDocument.rootVisualElement.Q("LeaderBoardWindow");

        skipTutorialButton = playerGuidanceDocument.rootVisualElement.Q<VisualElement>("SkipTutorialButton") as Button;
        skipTutorialButton.RegisterCallback<ClickEvent>(OnSkipTutorialButtonClicked);
        startTutorialButton = playerGuidanceDocument.rootVisualElement.Q<VisualElement>("StartTutorialButton") as Button;
        startTutorialButton.RegisterCallback<ClickEvent>(OnStartTutorialButtonClicked);
        tutorialFirstPageNextButton = playerGuidanceDocument.rootVisualElement.Q<VisualElement>("TutorialFirstPageNextButton") as Button;
        tutorialFirstPageNextButton.RegisterCallback<ClickEvent>(OnTutorialFirstPageNextButtonClicked);
        startGameButton = playerGuidanceDocument.rootVisualElement.Q("StartGame") as Button;
        quitGameButton = playerGuidanceDocument.rootVisualElement.Q("QuitGame") as Button;
        chopButton = playerGuidanceDocument.rootVisualElement.Q("ChopButton") as Button;
        pauseButton = playerGuidanceDocument.rootVisualElement.Q("PauseButton") as Button;
        resumeButton = playerGuidanceDocument.rootVisualElement.Q("ResumeButton") as Button;
        closeButton = playerGuidanceDocument.rootVisualElement.Q("CloseButton") as Button;
        playAgainButton = playerGuidanceDocument.rootVisualElement.Q("PlayAgainButton") as Button;
        leaderboardPlayAgainButton = playerGuidanceDocument.rootVisualElement.Q("LeaderboardPlayAgainButton") as Button;

        closeButtonText = playerGuidanceDocument.rootVisualElement.Q("CloseButtonText") as Label;
        tiltUpWarningIcon = playerGuidanceDocument.rootVisualElement.Q("TiltUpWarningIconContainer");
        tiltDownWarningIcon = playerGuidanceDocument.rootVisualElement.Q("TiltDownWarningIconContainer");
        tiltPromtIcon = playerGuidanceDocument.rootVisualElement.Q("TiltUpPromptIconContainer");
        pauseIcon = playerGuidanceDocument.rootVisualElement.Q("PauseIcon");
        feedbackText = playerGuidanceDocument.rootVisualElement.Q("FeedbackLabel") as Label;

        resultWindow.style.display = DisplayStyle.None;
        leaderboardWindow.style.display = DisplayStyle.None;
        tiltUpWarningIcon.style.display = DisplayStyle.None;
        tiltDownWarningIcon.style.display = DisplayStyle.None;
        tiltPromtIcon.style.display = DisplayStyle.None;

        startGameButton.RegisterCallback<ClickEvent>(OnStartButtonClicked);
        quitGameButton.RegisterCallback<ClickEvent>(OnQuitGameButtonClicked);
        pauseButton.RegisterCallback<ClickEvent>(OnPauseButtonClicked);
        resumeButton.RegisterCallback<ClickEvent>(OnResumeButtonClicked);
        closeButton.RegisterCallback<ClickEvent>(OnCloseButtonClicked);
        playAgainButton.RegisterCallback<ClickEvent>(OnRetryButtonClicked);
        leaderboardPlayAgainButton.RegisterCallback<ClickEvent>(OnRetryButtonClicked);

        chopButton.RegisterCallback<PointerDownEvent>(OnChopButtonClicked, TrickleDown.TrickleDown);
        chopButton.RegisterCallback<PointerUpEvent>(OnChopButtonReleased);
    }

    public void ResetValuesForRestart()
    {
        gameStartContainer.RemoveFromClassList("hidden");

        //Disable camera blur
        if (endOverlayBlurVolume != null)
            endOverlayBlurVolume.SetActive(true);

        startGameButton.RegisterCallback<ClickEvent>(OnStartButtonClicked);
    }

    private void OnStartButtonClicked(ClickEvent evt)
    {
        gameStartContainer.AddToClassList("hidden");
        HUDContainer.RemoveFromClassList("hidden");
        gameplayButtonContainer.RemoveFromClassList("hidden");

        //Setup correct datasource for binding values to UI.
        KarateChopController.Instance.StartGame();
        playerGuidanceDocument.rootVisualElement.dataSource = KarateChopController.Instance;
        endOverlay.dataSource = KarateChopController.Instance;
        endOverlay.style.display = DisplayStyle.None;
        resultWindow.style.display = DisplayStyle.None;
        leaderboardWindow.style.display = DisplayStyle.None;

        //gameEndContainer.dataSource = KarateChopController.Instance;

        //Disable camera blur
        if (endOverlayBlurVolume != null)
            endOverlayBlurVolume.SetActive(false);

        KarateChopController.Instance.gameEnd += StopGameRunning;

        startGameButton.UnregisterCallback<ClickEvent>(OnStartButtonClicked);
    }

    private void OnChopButtonClicked(PointerDownEvent evt)
    {
        KarateChopController.Instance.ChopButtonPressed();
    }

    private void OnChopButtonReleased(PointerUpEvent evt)
    {
        KarateChopController.Instance.ChopButtonReleased();
    }

    private void OnQuitGameButtonClicked(ClickEvent evt)
    {
        //Transition to main scene

        if (SceneTransitionManager.Instance != null)
        {
            SceneTransitionManager.Instance.OpenMainScene();
        }
        else
        {
            Debug.LogWarning("No SceneTransitionManager found!");
        }
    }

    private void OnPauseButtonClicked(ClickEvent evt)
    {
        if(pauseClicked == false)
        {
            pauseClicked = true;
            pauseOverlay.RemoveFromClassList("hidden");
            HUDContainer.AddToClassList("hidden");
            KarateChopController.Instance.PauseGame();

        }
    }

    private void OnResumeButtonClicked(ClickEvent evt)
    {
        if (pauseClicked == true)
        {
            pauseClicked = false;
            pauseOverlay.AddToClassList("hidden");
            HUDContainer.RemoveFromClassList("hidden");
            KarateChopController.Instance.ResumeGame();

        }
    }

    private void OnCloseButtonClicked(ClickEvent evt)
    {
        if (leaderboardWindow.style.display == DisplayStyle.Flex)
        {
            if (SceneTransitionManager.Instance != null)
            {
                SceneTransitionManager.Instance.OpenMainScene();
            }
            else
            {
                Debug.LogWarning("No SceneTransitionManager found!");
            }
        }
        else
        {
            ShowLeaderboard();
        }
    }

    private void OnRetryButtonClicked(ClickEvent evt)
    {
        RestartGame();
    }

    async void ShowLeaderboard()
    {
        resultWindow.style.display = DisplayStyle.None;
        leaderboardWindow.style.display = DisplayStyle.Flex;
    }

    public void StopGameRunning()
    {
        //Call end game reward screen
        FindFirstObjectByType<OnKarateGameStartupManager>().ShowRewardScreen();

        //Hide chop HUD UI
        HUDContainer.AddToClassList("hidden");
        gameplayButtonContainer.AddToClassList("hidden");

        /*
        //gameEndContainer.RemoveFromClassList("hidden");
        endOverlay.style.display = DisplayStyle.Flex;
        resultWindow.style.display = DisplayStyle.Flex;
        closeButton.style.display = DisplayStyle.Flex;
        closeButtonText.style.display = DisplayStyle.Flex;
        HUDContainer.AddToClassList("hidden");
        gameplayButtonContainer.AddToClassList("hidden");

        //Enable camera blur
        if (endOverlayBlurVolume != null)
            endOverlayBlurVolume.SetActive(true);
        */
    }

    public void RestartGame()
    {
        SceneTransitionManager.Instance.RestartScene();
    }

    public void ShowFeedbackText(string text)
    {
        string manipText = text.ToUpper();
        manipText = text + "!";

        feedbackText.text = manipText;
        feedbackText.RemoveFromClassList("feedbackLabelAnimOffScreen");

        StartCoroutine(FeedbackTextResetTimer());
    }

    public void ShowWarningIcon(KarateChopIcons icon)
    {
        flickerWarningRoutine = StartCoroutine(FlickerWarning(icon));
    }

    public void HideWarningIcon()
    {
        if (flickerWarningRoutine != null)
        {
            StopCoroutine(flickerWarningRoutine);
            flickerWarningRoutine = null;
        }

        warningShowing = false;
        tiltUpWarningIcon.style.display = DisplayStyle.None;
        tiltDownWarningIcon.style.display = DisplayStyle.None;
    }

    public void ShowTiltPrompt()
    {
        if(warningShowing == false)
        {
            tiltPromtIcon.style.display = DisplayStyle.Flex;
        }
    }

    public void HideTiltPrompt()
    {
        tiltPromtIcon.style.display = DisplayStyle.None;
    }

    private IEnumerator FlickerWarning(KarateChopIcons icon)
    {
        //Make sure prompt icon is hidden
        tiltPromtIcon.style.display = DisplayStyle.None;

        if (icon == KarateChopIcons.tiltUpWarning)
        {
            tiltUpWarningIcon.style.display = DisplayStyle.Flex;
        }
        else if (icon == KarateChopIcons.tiltDownWarning)
        {
            tiltDownWarningIcon.style.display = DisplayStyle.Flex;
        }



        while (true)
        {
            if (!warningShowing)
            {
                warningShowing = true;

                if (icon == KarateChopIcons.tiltUpWarning)
                {
                    tiltUpWarningIcon.style.visibility = Visibility.Visible;
                }
                else if(icon == KarateChopIcons.tiltDownWarning)
                {
                    tiltDownWarningIcon.style.visibility = Visibility.Visible;
                }
            }
            else if (warningShowing)
            {
                warningShowing = false;

                if (icon == KarateChopIcons.tiltUpWarning)
                {
                    tiltUpWarningIcon.style.visibility = Visibility.Hidden;
                }
                else if (icon == KarateChopIcons.tiltDownWarning)
                {
                    tiltDownWarningIcon.style.visibility = Visibility.Hidden;
                }
            }

            yield return new WaitForSeconds(0.15f);
        }
    }

    private IEnumerator FeedbackTextResetTimer()
    {
        yield return new WaitForSeconds(1f);

        feedbackText.AddToClassList("feedbackLabelAnimOffScreen");
    }

    private void OnStartTutorialButtonClicked(ClickEvent evt)
    {
        tutorialIntroPanel.AddToClassList("hidden");
        tutorialFirstPagePanel.RemoveFromClassList("hidden");
    }

    private void OnSkipTutorialButtonClicked(ClickEvent evt)
    {
        tutorialContainer.AddToClassList("hidden");
        gameStartContainer.RemoveFromClassList("hidden");
    }

    private void OnTutorialFirstPageNextButtonClicked(ClickEvent evt)
    {
        tutorialContainer.AddToClassList("hidden");
        gameStartContainer.RemoveFromClassList("hidden");
    }
}
