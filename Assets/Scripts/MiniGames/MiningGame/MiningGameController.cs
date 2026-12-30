using Firebase.Firestore;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public class MiningGameController : MonoBehaviour
{
    public UIDocument document;
    public GameObject lootBoxPrefab;
    public Transform focusedLootboxTransform;
    public int baseUpgradeCost = 100;
    public int collapseMaxTime = 100;
    public int collapseMinTime = 50;
    public int maxUpgradeLvl = 3;
    [HideInInspector] public int totalGoldValue = 0; // Bound in UXML
    [HideInInspector] public int nextUpgradeCost; // Bound in UXML
    [SerializeField] private LootBoxCartMover lootBoxCart;
    [SerializeField] private GameObject blurCameraEffect;
    [SerializeField] private float endGameFadeTime = 1f;

    private MineCartLoadingBar mcLoadingBar;
    private GameObject selectedLootBox;
    private CameraScreenShake camShake;
    private int selectedLootBoxGoldValue = 0;
    private int totalPoints;
    private bool phoneIsShaking = false;
    private int goldBuffer = 0;
    private bool goldTrickleActive = false;
    private int collapseTime;
    private int upgradesBought = 0;
    private float collapseWarningInterval;
    private int warningsGiven = 0;
    private bool lootBoxReady = false;
    private bool lootBoxSpawned = false;
    private bool gamePaused = false;

    private Button skipTutorialButton;
    private Button startTutorialButton;
    private Button tutorialFirstPageNextButton;
    private Button tutorialSecondPageNextButton;
    private Button startGameButton;
    private Button pauseButton;
    private Button resumeButton;
    private VisualElement leaveCaveButton;
    private VisualElement upgradePickaxeButton;
    private Label upgradeLevelLabel;
    private Label addedScoreLabel;
    private VisualElement pickAxeIcon;
    private Image firstIcon;
    private Image secondIcon;
    private Image thirdIcon;
    private VisualElement tutorialContainer;
    private VisualElement tutorialIntroPanel;
    private VisualElement tutorialFirstPagePanel;
    private VisualElement tutorialSecondPagePanel;
    private VisualElement gameStartPanel;
    private VisualElement gameHUDPanel;
    private VisualElement pauseOverlay;
    private VisualElement fadeOverlay;

    //VFX for cave collapsing
    [SerializeField] private ParticleSystem CaveShakeDust1;
    [SerializeField] private ParticleSystem CaveShakeDust2;
    [SerializeField] private ParticleSystem CaveShakeDust3;
    [SerializeField] private ParticleSystem CaveShakeDust4;
    [SerializeField] private ParticleSystem CaveShakeRockDebris;

    //SFX For Cave Collapsing
    [SerializeField] private AudioSource SFXPlayer;
    [SerializeField] private AudioClip[] SFXRockDustFalling;

    public bool LootBoxReady { set => lootBoxReady = value; }

    private void Awake()
    {
        VisualElement root = document.rootVisualElement;
        root.dataSource = this;

        StopCaveShakeVFX();

        //Set up warning icons
        firstIcon = root.Q<VisualElement>("FirstIcon") as Image;
        secondIcon = root.Q<VisualElement>("SecondIcon") as Image;
        thirdIcon = root.Q<VisualElement>("ThirdIcon") as Image;

        //Set up game buttons
        startGameButton = root.Q<VisualElement>("StartGame") as Button;
        startGameButton.RegisterCallbackOnce<ClickEvent>(StartGame);
        pauseButton = root.Q<VisualElement>("PauseButton") as Button;
        pauseButton.RegisterCallback<ClickEvent>(OnPauseButtonClicked);
        resumeButton = root.Q<VisualElement>("ResumeButton") as Button;
        resumeButton.RegisterCallback<ClickEvent>(OnResumeButtonClicked);

        leaveCaveButton = root.Q<VisualElement>("LeaveCaveButton");
        leaveCaveButton.RegisterCallback<ClickEvent>(OnLeaveButtonClicked);
        upgradePickaxeButton = root.Q<VisualElement>("UpgradeButton");
        upgradePickaxeButton.RegisterCallback<ClickEvent>(OnUpgradeButtonClicked);
        upgradeLevelLabel = root.Q<VisualElement>("UpgradeLevelLabel") as Label;
        addedScoreLabel = root.Q<VisualElement>("AddedScoreLabel") as Label;
        pickAxeIcon = root.Q<VisualElement>("PickAxeIcon");

        skipTutorialButton = root.Q<VisualElement>("SkipTutorialButton") as Button;
        skipTutorialButton.RegisterCallback<ClickEvent>(OnSkipTutorialButtonClicked);
        startTutorialButton = root.Q<VisualElement>("StartTutorialButton") as Button;
        startTutorialButton.RegisterCallback<ClickEvent>(OnStartTutorialButtonClicked);
        tutorialFirstPageNextButton = root.Q<VisualElement>("TutorialFirstPageNextButton") as Button;
        tutorialFirstPageNextButton.RegisterCallback<ClickEvent>(OnTutorialFirstPageNextButtonClicked);
        tutorialSecondPageNextButton = root.Q<VisualElement>("TutorialSecondPageNextButton") as Button;
        tutorialSecondPageNextButton.RegisterCallback<ClickEvent>(OnTutorialSecondPageNextButtonClicked);

        //Set up game panels
        tutorialContainer = root.Q<VisualElement>("TutorialContainer");
        tutorialIntroPanel = root.Q<VisualElement>("TutorialIntroPage");
        tutorialFirstPagePanel = root.Q<VisualElement>("TutorialFirstPage");
        tutorialSecondPagePanel = root.Q<VisualElement>("TutorialSecondPage");
        gameStartPanel = root.Q<VisualElement>("GameStartContainer");
        gameHUDPanel = root.Q<VisualElement>("HUDContainer");
        pauseOverlay = root.Q<VisualElement>("PauseOverlay");
        fadeOverlay = root.Q<VisualElement>("FadeOverlay");

        nextUpgradeCost = baseUpgradeCost * (upgradesBought + 1);

        //Find game references
        mcLoadingBar = GetComponent<MineCartLoadingBar>();
        camShake = Camera.main.GetComponent<CameraScreenShake>();
        lootBoxCart.OnReachedEndPosition += ResetValueToDefault;
    }

    private void Update()
    {
        if (lootBoxReady && !lootBoxSpawned)
        {
            lootBoxReady = false;
            lootBoxSpawned = true;

            SpawnNewLootBox();
        }

#if UNITY_EDITOR
        //Debug Button
        if (Keyboard.current.aKey.wasPressedThisFrame)
        {
            ToggleDebugShake();
        }
#endif
    }

    private void StartGame(ClickEvent evt)
    {
        gameStartPanel.AddToClassList("closed");
        gameHUDPanel.RemoveFromClassList("closed");

        if (blurCameraEffect != null)
        {
            blurCameraEffect.SetActive(false);
        }

        //Start ticking systems
        mcLoadingBar.StartLoadingBar();

        //Collapse
        collapseTime = Random.Range(collapseMinTime, collapseMaxTime);
        collapseWarningInterval = collapseTime / 3;
        StartCoroutine(CollapseTimer());
    }

    public void RestartGame()
    {
        gameStartPanel.RemoveFromClassList("closed");

        if (blurCameraEffect != null)
        {
            blurCameraEffect.SetActive(true);
        }

        startGameButton.RegisterCallbackOnce<ClickEvent>(StartGame);
        StopCaveShakeVFX();

        selectedLootBox = null;
        upgradesBought = 0;
        nextUpgradeCost = baseUpgradeCost * (upgradesBought + 1);
        totalGoldValue = 0;
        goldBuffer = 0;
        addedScoreLabel.text = "0";
        warningsGiven = 0;
        lootBoxReady = false;
        lootBoxSpawned = false;
        phoneIsShaking = false;
        fadeOverlay.style.opacity = 0f;

        firstIcon.AddToClassList("alertInactive");
        secondIcon.AddToClassList("alertInactive");
        thirdIcon.AddToClassList("alertInactive");
        UpdatePickAxeUI();

        //Destroy all minecarts
        foreach (MineCartSplineMover m in FindObjectsByType<MineCartSplineMover>(FindObjectsSortMode.None))
        {
            m.gameObject.Destroy();
        }

        foreach (LootBox lb in FindObjectsByType<LootBox>(FindObjectsSortMode.None))
        {
            lb.gameObject.Destroy();
        }

        FindAnyObjectByType<MiningVippet>().ResetAllValues();
        lootBoxCart.ResetValuesForRestart();
        mcLoadingBar.ResetValuesForRestart();

        FindFirstObjectByType<ShakeDetector>().ForceDebugShake(false);
    }

    private void StopCaveShakeVFX()
    {
        CaveShakeDust1.Stop();
        CaveShakeDust2.Stop();
        CaveShakeDust3.Stop();
        CaveShakeDust4.Stop();
        CaveShakeRockDebris.Stop();
    }

    private void OnPauseButtonClicked(ClickEvent evt)
    {
        if (!gamePaused)
        {
            gamePaused = true;
            pauseOverlay.RemoveFromClassList("closed");
            gameHUDPanel.AddToClassList("closed");

            Time.timeScale = 0f;
        }
    }

    private void OnResumeButtonClicked(ClickEvent evt)
    {
        if (gamePaused)
        {
            gamePaused = false;
            gameHUDPanel.RemoveFromClassList("closed");
            pauseOverlay.AddToClassList("closed");

            Time.timeScale = 1f;
        }
    }

    private void FocusSelectedLootBox()
    {
        selectedLootBox.transform.parent = focusedLootboxTransform;
        selectedLootBox.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
    }

    private void HandleLootBoxOpened(int goldReward)
    {
        selectedLootBox.GetComponent<LootBox>().OnLootBoxOpened -= HandleLootBoxOpened;

        goldBuffer += selectedLootBoxGoldValue;
        addedScoreLabel.text = selectedLootBoxGoldValue.ToString();

        if (!goldTrickleActive)
        {
            StartCoroutine(AddTotalGoldValue());
        }

        lootBoxCart.MoveToEnd();
    }

    private void ResetValueToDefault()
    {
        selectedLootBox.GetComponent<LootBox>().DestroyLootBox();
        selectedLootBox = null;
        lootBoxSpawned = false;
    }

    private void SpawnNewLootBox()
    {
        if (selectedLootBox == null)
        {
            selectedLootBox = Instantiate(lootBoxPrefab);
            FocusSelectedLootBox();
            LootBox lootBox = selectedLootBox.GetComponent<LootBox>();
            lootBox.OnLootBoxOpened += HandleLootBoxOpened;
            selectedLootBoxGoldValue = lootBox.goldReward;

            lootBoxCart.MoveToBeVisible();
        }
        else
        {
            Debug.LogWarning("Warning! Trying to instantiate new lootbox when another lootbox is already in focus. No new loot box will spawn.");
        }
    }

    private void CheckWarning(int elapsedTime)
    {
        float nextWarningTime = collapseWarningInterval * (warningsGiven + 1);

        if (elapsedTime < nextWarningTime)
            return;

        switch (warningsGiven)
        {
            case 0:
                firstIcon.RemoveFromClassList("alertInactive");
                camShake.StartContinuousShake();
                CaveShakeDust1.Play();
                CaveShakeRockDebris.Play();
                break;
            case 1:
                secondIcon.RemoveFromClassList("alertInactive");
                camShake.IncreaseContinuousShakeIntensity(0.2f);
                CaveShakeDust2.Play();
                CaveShakeDust3.Play();
                CaveShakeRockDebris.Play();
                break;
            case 2:
                thirdIcon.RemoveFromClassList("alertInactive");
                camShake.IncreaseContinuousShakeIntensity(0.2f);
                CaveShakeDust1.Play();
                CaveShakeDust2.Play();
                CaveShakeDust3.Play();
                CaveShakeDust4.Play();
                CaveShakeRockDebris.Play();
                break;
        }

        if (warningsGiven <= 2)
        {
            PlayRandomRockDustSFX();
        }

        warningsGiven++;
    }

    private void PlayRandomRockDustSFX()
    {
        if (SFXPlayer != null && SFXRockDustFalling.Length > 0)
        {
            SFXPlayer.PlayOneShot(SFXRockDustFalling[Random.Range(0, SFXRockDustFalling.Length)]);
        }
    }

    private async void EndGame(bool success)
    {
        StopAllCoroutines();
        FindAnyObjectByType<MiningVippet>().StopVippetAnimation();
        camShake.StopContinuousShake();
        mcLoadingBar.StopLoadingBar();

        gameHUDPanel.AddToClassList("closed");

        if (success)
        {
            totalPoints = totalGoldValue; //TODO! Implement a fancy gold to points converter for proper resource balancing.

            await LeaderboardService.Instance.SubmitScore(
                "MiniGame2",
                new LeaderboardEntry
                {
                    userId = SystemInfo.deviceUniqueIdentifier,
                    userName = "Ahmed",
                    score = totalPoints,
                    completedAt = Timestamp.GetCurrentTimestamp()
                }
            );
        }
        else
        {
            totalPoints = 0; //Failed quest - no points gained.
        }

        MinigameSession.End(totalPoints, ScoreType.Points, "MiniGame2", RestartGame);
    }

    private IEnumerator AddTotalGoldValue()
    {
        goldTrickleActive = true;
        int totalGoldToAdd = goldBuffer;

        while (goldBuffer > 0)
        {
            goldBuffer--;
            totalGoldValue++;

            float diff = totalGoldToAdd - goldBuffer;
            float f = Mathf.InverseLerp(totalGoldToAdd, goldBuffer, diff);
            float waitTime = Mathf.Lerp(0.2f, 0.01f, f);

            yield return new WaitForSeconds(waitTime);
        }

        goldTrickleActive = false;
    }

    private IEnumerator CollapseTimer()
    {
        Debug.Log("Play session time until collapse: " + collapseTime);
        int elapsedTime = 0;

        while (elapsedTime < collapseTime)
        {
            yield return new WaitForSeconds(1f);
            elapsedTime++;

            CheckWarning(elapsedTime);
        }

        StartCoroutine(FadeToBlackAndEndGame());
    }

    private IEnumerator FadeToBlackAndEndGame()
    {
        float elapsed = 0f;
        Color bg = fadeOverlay.resolvedStyle.backgroundColor;

        while (elapsed < endGameFadeTime)
        {
            elapsed += Time.deltaTime;

            bg.a = Mathf.Clamp01(elapsed / endGameFadeTime);
            fadeOverlay.style.backgroundColor = bg;

            yield return null;
        }

        bg.a = 1;
        fadeOverlay.style.backgroundColor = bg;

        yield return new WaitForSeconds(0.5f);

        EndGame(false);
    }

    private void OnLeaveButtonClicked(ClickEvent evt)
    {
        EndGame(true);
    }

    private void OnUpgradeButtonClicked(ClickEvent evt)
    {
        if (totalGoldValue >= nextUpgradeCost && upgradesBought < maxUpgradeLvl)
        {
            totalGoldValue -= nextUpgradeCost;
            upgradesBought++;
            UpdatePickAxeUI();

            nextUpgradeCost = baseUpgradeCost * (upgradesBought + 1);

            mcLoadingBar.IncreaseTempoAfterUpgrade();
        }
    }

    private void OnStartTutorialButtonClicked(ClickEvent evt)
    {
        tutorialIntroPanel.AddToClassList("closed");
        tutorialFirstPagePanel.RemoveFromClassList("closed");
    }

    private void OnSkipTutorialButtonClicked(ClickEvent evt)
    {
        tutorialContainer.AddToClassList("closed");
        gameStartPanel.RemoveFromClassList("closed");
    }

    private void OnTutorialFirstPageNextButtonClicked(ClickEvent evt)
    {
        tutorialFirstPagePanel.AddToClassList("closed");
        tutorialSecondPagePanel.RemoveFromClassList("closed");
    }

    private void OnTutorialSecondPageNextButtonClicked(ClickEvent evt)
    {
        tutorialContainer.AddToClassList("closed");
        gameStartPanel.RemoveFromClassList("closed");
    }

    private void UpdatePickAxeUI()
    {
        upgradeLevelLabel.text = (upgradesBought + 1).ToString();

        switch (upgradesBought)
        {
            case 1:
                pickAxeIcon.RemoveFromClassList("pickAxeStone");
                pickAxeIcon.AddToClassList("pickAxeIron");
                break;
            case 2:
                pickAxeIcon.RemoveFromClassList("pickAxeIron");
                pickAxeIcon.AddToClassList("pickAxeGold");
                break;
            case 3:
                pickAxeIcon.RemoveFromClassList("pickAxeGold");
                pickAxeIcon.AddToClassList("pickAxeDiamond");
                break;
        }
    }

#if UNITY_EDITOR
    private void ToggleDebugShake()
    {
        phoneIsShaking = !phoneIsShaking;
        FindFirstObjectByType<ShakeDetector>().ForceDebugShake(phoneIsShaking);
    }
#endif
}
