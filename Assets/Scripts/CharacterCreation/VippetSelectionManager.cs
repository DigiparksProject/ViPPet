using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class VippetSelectionManager : MonoBehaviour
{
    private const int MinNameLength = 3;

    //USS classes, see CharacterSelectionStyle.uss.
    private const string HiddenClass = "hidden";
    private const string PanelOutClass = "stage-panel--out";
    private const string FadedClass = "fade--out";
    private const string ConfirmHiddenClass = "confirm-button--hidden";
    //Length of the panel fade transition in the USS.
    private const long PanelFadeMs = 350;

    public UIDocument document;

    [Header("Camera")]
    [Tooltip("Renders the stage straight to the screen. The UI is drawn on top of it.")]
    public Camera sceneCamera;
    [Tooltip("Where the camera cuts to for the naming stage, while the hatch flash has the screen white. Leave empty to keep the selection view.")]
    public Transform namingCameraPoint;
    [Tooltip("Field of view of the naming view (0 = keep the current one).")]
    public float namingCameraFieldOfView = 62f;

    public VippetVariant[] vippetVariantAssets;
    public SilhouetteShadowController silhouetteShadow;
    [Tooltip("Tapping the egg cracks it until it hatches. Without it, tapping the egg goes straight to naming.")]
    public EggHatchSequence hatchSequence;

    [Header("Egg carousel")]
    [Tooltip("Parent of all eggs. It slides sideways so the selected egg sits in front of the camera.")]
    public Transform eggCarousel;
    [Tooltip("Distance between eggs on the carousel.")]
    public float eggSpacing = 2f;
    [Tooltip("Local offset of the selected egg relative to the carousel's resting position.")]
    public Vector3 eggSpawnOffset = new Vector3(0f, 0.5f, -0.23f);
    public float eggSlideSmoothTime = 0.25f;

    private float carouselVelocity;

    [HideInInspector] public string activeVariantName;
    [HideInInspector] public string vippetName;

    private readonly List<GameObject> spawnedEggs = new List<GameObject>();
    private int selectedVariantIndex;
    //Unwrapped carousel position. Keeps counting past the ends so the carousel always slides in the pressed direction.
    private int carouselSlot;
    private bool hatchStarted;
    private bool nameConfirmed;

    //UI Panels
    private VisualElement selectEggPanel;
    private VisualElement nameVippetPanel;
    private VisualElement flashOverlay;

    private VisualElement eggRenderTextureContainer;
    private VisualElement cycleButtons;
    private VisualElement hintText;
    private Button nextButton;
    private Button prevButton;
    private TextField nameField;
    private Button vippetNameConfirm;

    private void Awake()
    {
        document.rootVisualElement.dataSource = this;

        SetUpUIPanels();
        SetUpUIButtons();

        selectedVariantIndex = 0;
        SpawnEggs();

        if (silhouetteShadow != null)
        {
            silhouetteShadow.Initialize(vippetVariantAssets, selectedVariantIndex);
        }

        vippetName = "";
    }

    private void Start()
    {
        UpdateSelectedVariant();
    }

    private void Update()
    {
        //Slide the carousel so the selected egg ends up in front of the camera.
        Vector3 carouselPos = eggCarousel.localPosition;
        float targetX = -carouselSlot * eggSpacing;
        carouselPos.x = Mathf.SmoothDamp(carouselPos.x, targetX, ref carouselVelocity, eggSlideSmoothTime);
        eggCarousel.localPosition = carouselPos;

        PositionEggs(-carouselPos.x / eggSpacing);
    }

    /// <summary>
    /// Places each egg in the copy of its slot nearest to the viewed slot, so the eggs wrap around endlessly.
    /// </summary>
    private void PositionEggs(float centerSlot)
    {
        int count = spawnedEggs.Count;

        for (int i = 0; i < count; i++)
        {
            GameObject egg = spawnedEggs[i];
            if (egg == null)
            {
                continue;
            }

            int lap = Mathf.RoundToInt((centerSlot - i) / count);
            float slot = i + lap * count;
            Vector3 eggPosition = eggSpawnOffset + Vector3.right * (slot * eggSpacing);

            //Floating eggs drive their own position each frame, so move the point they float around instead.
            if (egg.TryGetComponent(out FloatingAnimation floating))
            {
                floating.SetBaseLocalPosition(eggPosition);
            }
            else
            {
                egg.transform.localPosition = eggPosition;
            }
        }
    }

    private void SpawnEggs()
    {
        if (vippetVariantAssets == null)
        {
            return;
        }

        for (int i = 0; i < vippetVariantAssets.Length; i++)
        {
            GameObject eggPrefab = vippetVariantAssets[i].eggPrefab;

            if (eggPrefab == null)
            {
                Debug.LogWarning($"VippetVariant '{vippetVariantAssets[i].name}' has no egg prefab assigned.");
                spawnedEggs.Add(null);
                continue;
            }

            //Line the eggs up side by side on the carousel.
            GameObject egg = Instantiate(eggPrefab, eggCarousel);
            egg.transform.SetLocalPositionAndRotation(
                eggSpawnOffset + Vector3.right * (i * eggSpacing),
                Quaternion.identity);
            spawnedEggs.Add(egg);
        }

        PositionEggs(carouselSlot);
    }

    private void UpdateSelectedVariant()
    {
        activeVariantName = vippetVariantAssets[selectedVariantIndex].variantName;
        UpdateButtonsEnableStatus();
    }

    private void SetUpUIPanels()
    {
        VisualElement root = document.rootVisualElement;
        selectEggPanel = root.Q("SelectEggPanel");
        nameVippetPanel = root.Q("NameVippetPanel");
        flashOverlay = root.Q("FlashOverlay");
    }

    private void SetUpUIButtons()
    {
        nextButton = selectEggPanel.Q<Button>("NextButton");
        prevButton = selectEggPanel.Q<Button>("PreviousButton");
        eggRenderTextureContainer = selectEggPanel.Q("RenderTextureContainer");
        cycleButtons = selectEggPanel.Q("CycleButtonsContainer");
        hintText = selectEggPanel.Q("HintText");
        nameField = nameVippetPanel.Q<TextField>("NameField");
        vippetNameConfirm = nameVippetPanel.Q<Button>("ConfirmButton");

        nextButton.RegisterCallback<ClickEvent>(OnNextButtonClicked);
        prevButton.RegisterCallback<ClickEvent>(OnPreviousButtonClicked);
        //Tapping anywhere but the arrows taps the egg, as often as it takes to hatch it.
        eggRenderTextureContainer.RegisterCallback<ClickEvent>(OnEggClicked);
        vippetNameConfirm.RegisterCallback<ClickEvent>(OnVippetNameConfirmClicked);

        //The confirm button only shows up once the name is long enough. Enter confirms too.
        nameField.RegisterValueChangedCallback(evt => UpdateConfirmButton(evt.newValue));
        nameField.RegisterCallback<KeyDownEvent>(OnNameFieldKeyDown, TrickleDown.TrickleDown);
        UpdateConfirmButton(nameField.value);
    }

    public void OnEggClicked(ClickEvent evt)
    {
        if (!hatchStarted)
        {
            StartHatching();
        }
        else if (hatchSequence != null)
        {
            //Every further tap cracks the egg a bit more.
            hatchSequence.Tap();
            SetFaded(hintText, true);
        }
    }

    private void StartHatching()
    {
        hatchStarted = true;

        //The choice is locked in: the arrows go away, and the hint waits until the egg asks for another tap.
        FadeOutAndHide(cycleButtons);
        SetFaded(hintText, true);

        GameObject egg = spawnedEggs[selectedVariantIndex];
        if (hatchSequence != null && egg != null)
        {
            hatchSequence.Nudged += OnEggNudged;
            hatchSequence.FinalTap += OnFinalTap;
            hatchSequence.WhitedOut += OnWhitedOut;

            if (hatchSequence.Begin(egg, vippetVariantAssets[selectedVariantIndex], flashOverlay, OnVippetHatched))
            {
                HideOtherEggs(egg);
                return;
            }

            hatchSequence.Nudged -= OnEggNudged;
            hatchSequence.FinalTap -= OnFinalTap;
            hatchSequence.WhitedOut -= OnWhitedOut;
        }

        //Nothing to hatch: go straight to naming.
        FadeOutPanel(selectEggPanel);
        CutToNamingView();
        ShowNamingStage();
    }

    //The flash has the screen fully white, so the camera can jump to the naming view unseen.
    private void OnWhitedOut()
    {
        hatchSequence.WhitedOut -= OnWhitedOut;
        CutToNamingView();
    }

    //The egg wobbles by itself to ask for another tap, so the hint comes back.
    private void OnEggNudged()
    {
        SetFaded(hintText, false);
    }

    //The egg has had all its taps and bursts open.
    private void OnFinalTap()
    {
        hatchSequence.Nudged -= OnEggNudged;
        hatchSequence.FinalTap -= OnFinalTap;
        FadeOutPanel(selectEggPanel);
    }

    private void OnVippetHatched(GameObject vippet)
    {
        ShowNamingStage();
    }

    private void HideOtherEggs(GameObject hatchingEgg)
    {
        foreach (GameObject egg in spawnedEggs)
        {
            if (egg != null && egg != hatchingEgg)
            {
                egg.SetActive(false);
            }
        }
    }

    private void ShowNamingStage()
    {
        FadeInPanel(nameVippetPanel);
    }

    private void CutToNamingView()
    {
        if (sceneCamera == null || namingCameraPoint == null)
        {
            return;
        }

        namingCameraPoint.GetPositionAndRotation(out Vector3 position, out Quaternion rotation);
        sceneCamera.transform.SetPositionAndRotation(position, rotation);
        if (namingCameraFieldOfView > 0f)
        {
            sceneCamera.fieldOfView = namingCameraFieldOfView;
        }
    }

    private static void FadeOutPanel(VisualElement panel)
    {
        panel.AddToClassList(PanelOutClass);
        //Take it out of the layout once the fade-out transition is done.
        panel.schedule.Execute(() => panel.AddToClassList(HiddenClass)).StartingIn(PanelFadeMs);
    }

    private static void FadeInPanel(VisualElement panel)
    {
        panel.RemoveFromClassList(HiddenClass);
        //Start fading in a moment later, so the transition runs from the faded-out state.
        panel.schedule.Execute(() => panel.RemoveFromClassList(PanelOutClass)).StartingIn(30);
    }

    private static void SetFaded(VisualElement element, bool faded)
    {
        element.EnableInClassList(FadedClass, faded);
    }

    //Fades out, then takes the element out of the layout so it can't be clicked anymore.
    private static void FadeOutAndHide(VisualElement element)
    {
        element.AddToClassList(FadedClass);
        element.schedule.Execute(() => element.AddToClassList(HiddenClass)).StartingIn(PanelFadeMs);
    }

    public void OnNextButtonClicked(ClickEvent evt)
    {
        StepCarousel(1);
    }

    public void OnPreviousButtonClicked(ClickEvent evt)
    {
        StepCarousel(-1);
    }

    private void StepCarousel(int direction)
    {
        //The choice is locked in once the egg is tapped (the arrows are still fading out).
        int count = vippetVariantAssets.Length;
        if (count <= 1 || hatchStarted)
        {
            return;
        }

        carouselSlot += direction;
        selectedVariantIndex = ((carouselSlot % count) + count) % count;

        if (silhouetteShadow != null)
        {
            silhouetteShadow.ShowVariant(selectedVariantIndex);
        }

        UpdateSelectedVariant();
    }

    private static bool IsValidName(string name)
    {
        return name != null && name.Trim().Length >= MinNameLength;
    }

    private void UpdateConfirmButton(string name)
    {
        bool valid = IsValidName(name);
        vippetNameConfirm.SetEnabled(valid);
        vippetNameConfirm.EnableInClassList(ConfirmHiddenClass, !valid);
    }

    private void OnNameFieldKeyDown(KeyDownEvent evt)
    {
        if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
        {
            ConfirmName();
        }
    }

    public void OnVippetNameConfirmClicked(ClickEvent evt)
    {
        ConfirmName();
    }

    private void ConfirmName()
    {
        string trimmedName = nameField.value != null ? nameField.value.Trim() : "";
        if (nameConfirmed || !IsValidName(trimmedName))
        {
            return;
        }

        if (LoadAndSaveManager.Instance == null || SceneTransitionManager.Instance == null)
        {
            Debug.LogWarning("Can't save the vippet: no LoadAndSaveManager/SceneTransitionManager. Start from the Bootstrap scene.");
            return;
        }

        nameConfirmed = true;
        vippetName = trimmedName;

        string vippetAppearanceID = vippetVariantAssets[selectedVariantIndex].id;
        LoadAndSaveManager.Instance.SaveNewVippetCharacter(vippetAppearanceID, vippetName);

        SceneTransitionManager.Instance.OpenMainScene();
    }

    private void UpdateButtonsEnableStatus()
    {
        //The carousel wraps around, so both buttons stay usable whenever there is more than one egg.
        bool canCycle = vippetVariantAssets.Length > 1;
        nextButton.SetEnabled(canCycle);
        prevButton.SetEnabled(canCycle);
    }
}
