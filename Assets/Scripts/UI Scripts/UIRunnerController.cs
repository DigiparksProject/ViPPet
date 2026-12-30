using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;
using System.Collections.Generic;

public class UIRunnerController : MonoBehaviour
{
    private Label scoreLabel;
    private int lastScore;
    private bool gameOverShown = false;

    private Button jumpButton;
    private Label jumpButtonX2Label;

    private Label powerupLabel;

    public RunnerPlayerMovement player;

    public GameObject endOverlayBlurVolume;

    [Tooltip("Seconds between the crash and the end screen, so the crash animation can play.")]
    [SerializeField] private float endScreenDelay = 3f;
    private Coroutine gameOverRoutine;

    private RadialProgress doubleJumpBar;
    private RadialProgress slowMoBar;
    private RadialProgress shieldBar;
    private Coroutine doubleJumpRoutine;
    private Coroutine slowMoRoutine;
    private Coroutine shieldRoutine;
    private VisualElement powerupBars;
    private VisualElement gameUIRoot;
    private VisualElement startOverlay;
    private Button startGameButton;
    private VisualElement tiltPhoneIcon;

    private const float tiltAmplitude = 25f;
    private const float tiltSpeed = 2.5f;

    void Start()
    {
        var root = GetComponent<UIDocument>().rootVisualElement;

        gameUIRoot = root.Q<VisualElement>("gameUIRoot");
        gameUIRoot.style.display = DisplayStyle.None;
        // Get UI elements
        scoreLabel = root.Q<Label>("ScoreLabel");

        powerupLabel = root.Q<Label>("PowerupLabel");
        powerupLabel.style.opacity = 0;

        jumpButton = root.Q<Button>("JumpButton");
        jumpButton.clicked += OnJumpPressed;

        jumpButtonX2Label = root.Q<Label>("JumpButtonX2Label");
        jumpButtonX2Label.style.display = DisplayStyle.None;

        doubleJumpBar = root.Q<RadialProgress>("DoubleJumpBar");
        doubleJumpBar.style.display = DisplayStyle.None;

        slowMoBar = root.Q<RadialProgress>("SlowMoBar");
        slowMoBar.style.display = DisplayStyle.None;

        shieldBar = root.Q<RadialProgress>("ShieldBar");
        shieldBar.style.display = DisplayStyle.None;

        powerupBars = root.Q<VisualElement>("powerup-bars");

        startOverlay = root.Q<VisualElement>("startOverlay");
        startGameButton = root.Q<Button>("StartGameButton");
        tiltPhoneIcon = root.Q<VisualElement>("TiltPhoneIcon");

        startOverlay.style.display = DisplayStyle.Flex;

        startGameButton.clicked += OnStartGameClicked;
    }

    void Update()
    {
        // Update score UI continuously
        if (RunnerGameManager.Instance != null)
        {
            int score = RunnerGameManager.Instance.score;
            scoreLabel.text = score.ToString();

            if (score > lastScore)
            {
                AnimateScoreLabel();
            }
            lastScore = score;

            // Show game over UI
            if (RunnerGameManager.Instance.state == GameState.GameOver)
            {
                ShowGameOver(score);
            }
        }

        if (startOverlay.style.display == DisplayStyle.Flex)
        {
            float angle = Mathf.Sin(Time.time * tiltSpeed) * tiltAmplitude;
            tiltPhoneIcon.style.rotate = new Rotate(new Angle(angle, AngleUnit.Degree));
        }
    }

    void OnStartGameClicked()
    {
        gameOverShown = false;

        if (gameOverRoutine != null)
        {
            StopCoroutine(gameOverRoutine);
            gameOverRoutine = null;
        }

        // Swap UI state first so a failure inside StartGame() can't strand the
        // player on the tutorial overlay with a still-clickable button.
        startOverlay.style.display = DisplayStyle.None;

        if (endOverlayBlurVolume != null)
            endOverlayBlurVolume.SetActive(false);

        gameUIRoot.style.display = DisplayStyle.Flex;
        jumpButton.style.display = DisplayStyle.Flex;
        jumpButtonX2Label.style.display = DisplayStyle.None;
        scoreLabel.style.display = DisplayStyle.Flex;
        ResetPowerupUI(visible: true);

        try
        {
            RunnerGameManager.Instance.StartGame();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"RunnerGameManager.StartGame() failed: {e}");
        }

        lastScore = RunnerGameManager.Instance.score;
        AnimateScoreLabel();
    }

    private void AnimateScoreLabel()
    {
        // Snap back to the hidden/small state instantly (0 duration) so the
        // pop-in below always animates from a true 0, even if a transition
        // to the visible state was already in flight.
        scoreLabel.style.transitionDuration = new StyleList<TimeValue>(new List<TimeValue> { new TimeValue(0f) });
        scoreLabel.style.opacity = 0;
        scoreLabel.style.scale = new StyleScale(new Scale(new Vector3(0.5f, 0.5f, 1f)));

        scoreLabel.schedule.Execute(() =>
        {
            scoreLabel.style.transitionDuration = new StyleList<TimeValue>(new List<TimeValue> { new TimeValue(350, TimeUnit.Millisecond) });
            scoreLabel.style.opacity = 1;
            scoreLabel.style.scale = new StyleScale(new Scale(Vector3.one));
        }).ExecuteLater(20);
    }

    void ShowGameOver(int finalScore)
    {
        if (gameOverShown)
            return;

        gameOverShown = true;

        jumpButton.style.display = DisplayStyle.None;
        jumpButtonX2Label.style.display = DisplayStyle.None;
        scoreLabel.style.display = DisplayStyle.None;
        ResetPowerupUI(visible: false);

        gameOverRoutine = StartCoroutine(GameOverRoutine(finalScore));
    }

    // Stops any running powerup timers and clears their bars. Hidden on game over, shown again on start.
    private void ResetPowerupUI(bool visible)
    {
        if (doubleJumpRoutine != null) StopCoroutine(doubleJumpRoutine);
        if (slowMoRoutine != null) StopCoroutine(slowMoRoutine);
        if (shieldRoutine != null) StopCoroutine(shieldRoutine);
        doubleJumpRoutine = null;
        slowMoRoutine = null;
        shieldRoutine = null;

        foreach (RadialProgress bar in new[] { doubleJumpBar, slowMoBar, shieldBar })
        {
            bar.style.display = DisplayStyle.None;
            bar.parent.style.opacity = 0.3f;
        }

        DisplayStyle display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        powerupLabel.style.opacity = 0;
        powerupLabel.style.display = display;
        powerupBars.style.display = display;
    }

    // Let the crash animation play out before the end screen takes over.
    private IEnumerator GameOverRoutine(int finalScore)
    {
        yield return new WaitForSeconds(endScreenDelay);
        gameOverRoutine = null;

        // The shared end screen (EndGameScene) takes over from here: result, leaderboard and play again.
        MinigameSession.End(finalScore, ScoreType.Points, "MiniGame3", OnStartGameClicked);
    }

    public void ShowPowerupText(string text, string type = "")
    {
        StartCoroutine(ShowPowerupRoutine(text, type));
    }

    private IEnumerator ShowPowerupRoutine(string text, string type = "")
    {
        powerupLabel.text = text;
        if (type == "slowMo")
        {
            powerupLabel.style.color = new StyleColor(Color.blue);
        }
        if (type == "doubleJump")
        {
            powerupLabel.style.color = new StyleColor(Color.yellow);
        }
        if (type == "shield")
        {
            powerupLabel.style.color = new StyleColor(Color.purple);
        }

        AnimatePowerupLabel();

        yield return new WaitForSeconds(1f);

        powerupLabel.style.opacity = 0;
    }

    private void AnimatePowerupLabel()
    {
        // Snap back to the hidden/small state instantly (0 duration) so the
        // pop-in below always animates from a true 0, even if a transition
        // to the visible state was already in flight.
        powerupLabel.style.transitionDuration = new StyleList<TimeValue>(new List<TimeValue> { new TimeValue(0f) });
        powerupLabel.style.opacity = 0;
        powerupLabel.style.scale = new StyleScale(new Scale(new Vector3(0.5f, 0.5f, 1f)));

        powerupLabel.schedule.Execute(() =>
        {
            powerupLabel.style.transitionDuration = new StyleList<TimeValue>(new List<TimeValue> { new TimeValue(350, TimeUnit.Millisecond) });
            powerupLabel.style.opacity = 1;
            powerupLabel.style.scale = new StyleScale(new Scale(Vector3.one));
        }).ExecuteLater(20);
    }

    void OnJumpPressed()
    {
        Debug.Log("Jump button pressed!");

        if (RunnerGameManager.Instance.state != GameState.Playing)
            return;

        player.Jump();
    }

    public void ShowDoubleJumpTimer(float duration)
    {
        if (doubleJumpRoutine != null)
            StopCoroutine(doubleJumpRoutine);

        doubleJumpRoutine = StartCoroutine(DoubleJumpTimerRoutine(duration));
    }

    public void ShowSlowMoTimer(float duration)
    {
        if (slowMoRoutine != null)
            StopCoroutine(slowMoRoutine);

        slowMoRoutine = StartCoroutine(SlowMoTimerRoutine(duration));
    }

    public void ShowShieldTimer(float duration)
    {
        if (shieldRoutine != null)
            StopCoroutine(shieldRoutine);

        shieldRoutine = StartCoroutine(ShieldTimerRoutine(duration));
    }

    private IEnumerator ShieldTimerRoutine(float duration)
    {
        shieldBar.style.display = DisplayStyle.Flex;
        shieldBar.parent.style.opacity = 1f;

        float t = duration;

        while (t > 0)
        {
            t -= Time.deltaTime;

            float normalized = t / duration;
            shieldBar.Progress = normalized;

            yield return null;
        }

        shieldBar.style.display = DisplayStyle.None;
        shieldBar.parent.style.opacity = 0.3f;

    }

    private IEnumerator SlowMoTimerRoutine(float duration)
    {
        slowMoBar.style.display = DisplayStyle.Flex;
        slowMoBar.parent.style.opacity = 1f;

        float t = duration;

        while (t > 0)
        {
            t -= Time.deltaTime;

            float normalized = t / duration;
            slowMoBar.Progress = normalized;

            yield return null;
        }

        slowMoBar.style.display = DisplayStyle.None;
        slowMoBar.parent.style.opacity = 0.3f;
    }

    private IEnumerator DoubleJumpTimerRoutine(float duration)
    {
        doubleJumpBar.style.display = DisplayStyle.Flex;
        doubleJumpBar.parent.style.opacity = 1f;
        jumpButtonX2Label.style.display = DisplayStyle.Flex;

        float t = duration;

        while (t > 0)
        {
            t -= Time.deltaTime;

            float normalized = t / duration;
            doubleJumpBar.Progress = normalized;

            yield return null;
        }

        doubleJumpBar.style.display = DisplayStyle.None;
        doubleJumpBar.parent.style.opacity = 0.3f;
        jumpButtonX2Label.style.display = DisplayStyle.None;

    }
}