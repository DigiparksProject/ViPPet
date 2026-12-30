using System.Collections;
using UnityEngine;

public enum GameState { StartScreen, Playing, GameOver }

public class RunnerGameManager : MonoBehaviour
{
    public static RunnerGameManager Instance;

    [Header("Game State")]
    public GameState state = GameState.StartScreen;

    [Header("Score")]
    public int score = 0;

    [Header("Speed")]
    public float gameSpeed = 10f;
    public float minSpeed = 5f;
    public float maxSpeed = 30f;

    [Header("Abilities")]
    public bool allowDoubleJump = false;
    public bool hasShield = false;

    public RunnerSectionSpawner sectionSpawner;
    public RunnerPlayerMovement player;

    private int activeSpeedModifiers = 0;

    void Awake()
    {
        // Scene-local singleton. Not DontDestroyOnLoad: a surviving instance would keep the
        // previous run's GameOver state (and dead scene references) into the next visit.
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Start()
    {
        state = GameState.StartScreen;
    }

    public void StartGame()
    {
        Debug.Log("Game Started!");

        ResetGameState();

        // Reset world. Guard each step so one failure can't stop the game from
        try
        {
            if (sectionSpawner != null)
            {
                Debug.Log("Resetting sections...");
                sectionSpawner.ResetSections();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"ResetSections() failed: {e}");
        }

        try
        {
            if (player != null)
            {
                Debug.Log("Resetting player...");
                player.ResetPlayer();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"ResetPlayer() failed: {e}");
        }

        state = GameState.Playing;
    }

    public void ResetGameState()
    {
        // Clear any leftover shield/double-jump/speed-buff timers from the previous run.
        StopAllCoroutines();

        score = 0;
        gameSpeed = 10f;
        activeSpeedModifiers = 0;

        allowDoubleJump = false;
        hasShield = false;
    }

    public void AddScore(int points)
    {
        if (state != GameState.Playing) return;

        score += points;
        Debug.Log("Score: " + score);
    }

    // Score submit + leaderboard live in the shared end screen (UIEndGameController), via MinigameSession.
    public void GameOver()
    {
        if (state == GameState.GameOver) return;

        state = GameState.GameOver;
        Debug.Log("GAME OVER!");

        LoadAndSaveManager.Instance?.History?.LogMiniGameCompleted("Runner", true);
    }

    public void IncreaseBaseSpeed(float amount)
    {
        if (activeSpeedModifiers > 0) return;

        gameSpeed = Mathf.Clamp(gameSpeed + amount, minSpeed, maxSpeed);
        Debug.Log("Game Speed: " + gameSpeed);
    }

    //Slowmo effect
    public void ModifySpeed(float amount, float duration = 5f)
    {
        StartCoroutine(ModifySpeedRoutine(amount, duration));
    }

    private IEnumerator ModifySpeedRoutine(float amount, float duration)
    {
        if (duration > 0f) activeSpeedModifiers++;

        gameSpeed = Mathf.Clamp(gameSpeed + amount, minSpeed, maxSpeed);
        Debug.Log("Temporary Game Speed: " + gameSpeed);

        if (duration > 0f)
        {
            yield return new WaitForSeconds(duration);

            gameSpeed = Mathf.Clamp(gameSpeed - amount, minSpeed, maxSpeed);
            activeSpeedModifiers--;
            Debug.Log("Speed restored: " + gameSpeed);
        }
    }

    public void EnableDoubleJump(float duration = 0f)
    {
        allowDoubleJump = true;
        Debug.Log("Double Jump ENABLED");

        if (duration > 0f)
        {
            StartCoroutine(DisableDoubleJumpAfterTime(duration));
        }
    }

    IEnumerator DisableDoubleJumpAfterTime(float duration)
    {
        yield return new WaitForSeconds(duration);
        allowDoubleJump = false;
        Debug.Log("Double Jump DISABLED");
    }

    public void EnableShield(float duration = 5f)
    {
        hasShield = true;
        Debug.Log("Shield ENABLED");

        if (duration > 0f)
        {
            StartCoroutine(DisableShieldAfterTime(duration));
        }
    }

    private IEnumerator DisableShieldAfterTime(float duration)
    {
        yield return new WaitForSeconds(duration);
        hasShield = false;
        Debug.Log("Shield DISABLED");
    }

}