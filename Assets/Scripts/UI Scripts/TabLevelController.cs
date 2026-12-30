using UnityEngine;
using UnityEngine.UIElements;

public class TabLevelController
{
    private VisualElement root;
    private VippetLvlSystem lvlSystem;

    private VisualElement levelStatsContainer;

    private VisualElement attributePointsContainer;
    private Label attributePointsLabel;

    private Label levelValue;
    private Label xpValue;

    private Button addXPButton;
    private Button resetProgressButton;

    private VisualElement confirmButtonsContainer;
    private Button confirmButton;
    private Button cancelButton;

    // Points allocated in the UI but not yet confirmed, indexed by Attributes
    private readonly int[] pendingPoints = new int[System.Enum.GetValues(typeof(Attributes)).Length];

    private StatBar strengthStat;
    private StatBar speedStat;
    private StatBar charismaStat;
    private StatBar staminaStat;

    // Animator triggers; the pet's controller decides which clip each one plays.
    private const string HappyTrigger = "Happy";
    private const string SadTrigger = "Sad";
    private const string CelebrateTrigger = "Celebrate";

    // Passed in by the end screen; in Main it's looked up lazily since the pet model spawns at runtime.
    private Animator vippetAnimator;

    // Indexed by Attributes.
    private GameObject[] attributeVfx;
    private const float VfxLifetime = 3f;
    // Nudge the VFX up and toward the camera so it isn't hidden inside the pet.
    private const float VfxHeightOffset = 0.25f;
    private const float VfxCameraOffset = 0.9f;

    public TabLevelController(VisualElement root, VippetLvlSystem lvlSystem, Animator vippetAnimator = null, GameObject[] attributeVfx = null)
    {
        this.root = root;
        this.lvlSystem = lvlSystem;
        this.vippetAnimator = vippetAnimator;
        this.attributeVfx = attributeVfx;

        lvlSystem.OnChanged += UpdateLvlUI;

        Initialize();
    }

    // lvlSystem is a ScriptableObject that outlives this UI, so owners should unsubscribe when the tab goes away.
    public void Dispose()
    {
        lvlSystem.OnChanged -= UpdateLvlUI;
    }

    // nu då?

    private void Initialize()
    {
        levelStatsContainer = root.Q<VisualElement>("levelStatsContainer");

        attributePointsContainer = root.Q<VisualElement>("attributePointsContainer");
        attributePointsLabel = attributePointsContainer.Q<Label>("attributePointsLabel");

        levelValue = levelStatsContainer.Q<Label>("levelValue");
        xpValue = levelStatsContainer.Q<Label>("xpValue");

        addXPButton = levelStatsContainer.Q<Button>("addXPButton");
        addXPButton.RegisterCallback<ClickEvent>(OnAddXPButtonClicked);

        resetProgressButton = levelStatsContainer.Q<Button>("resetProgressButton");
        resetProgressButton.RegisterCallback<ClickEvent>(OnResetProgressButtonClicked);

        strengthStat = levelStatsContainer.Q<StatBar>("strengthStat");
        strengthStat.SetIcon("Icons/flex-bicep");
        strengthStat.OnButtonClicked += () => AddPendingPoint(Attributes.Strength);
        strengthStat.OnMinusButtonClicked += () => RemovePendingPoint(Attributes.Strength);

        speedStat = levelStatsContainer.Q<StatBar>("speedStat");
        speedStat.SetIcon("Icons/lightning");
        speedStat.OnButtonClicked += () => AddPendingPoint(Attributes.Speed);
        speedStat.OnMinusButtonClicked += () => RemovePendingPoint(Attributes.Speed);

        charismaStat = levelStatsContainer.Q<StatBar>("charismaStat");
        charismaStat.SetIcon("Icons/glitter");
        charismaStat.OnButtonClicked += () => AddPendingPoint(Attributes.Charisma);
        charismaStat.OnMinusButtonClicked += () => RemovePendingPoint(Attributes.Charisma);

        staminaStat = levelStatsContainer.Q<StatBar>("staminaStat");
        staminaStat.SetIcon("Icons/infinity");
        staminaStat.OnButtonClicked += () => AddPendingPoint(Attributes.Stamina);
        staminaStat.OnMinusButtonClicked += () => RemovePendingPoint(Attributes.Stamina);

        confirmButtonsContainer = levelStatsContainer.Q<VisualElement>("confirmButtonsContainer");

        confirmButton = levelStatsContainer.Q<Button>("confirmButton");
        confirmButton.clicked += OnConfirmClicked;

        cancelButton = levelStatsContainer.Q<Button>("cancelButton");
        cancelButton.clicked += OnCancelClicked;

        UpdateLvlUI();
    }

    public void UpdateLvlUI()
    {
        // Drop pending points if the system can no longer cover them (e.g. after a reset)
        if (GetPendingTotal() > lvlSystem.attributePointsAvailable)
            ClearPending();

        levelValue.text = lvlSystem.vippetLevel.ToString();
        xpValue.text = Mathf.FloorToInt(lvlSystem.GetLevelProgress() * 100f) + "%";

        UpdateAttributeUI();
    }

    private void UpdateAttributeUI()
    {
        strengthStat.Value = GetPreviewValue(Attributes.Strength);
        speedStat.Value = GetPreviewValue(Attributes.Speed);
        charismaStat.Value = GetPreviewValue(Attributes.Charisma);
        staminaStat.Value = GetPreviewValue(Attributes.Stamina);

        UpdateAttributeButtons();
    }

    private void UpdateAttributeButtons()
    {
        bool canSpend = lvlSystem.attributePointsAvailable > 0;
        int remaining = GetRemainingPoints();

        attributePointsContainer.EnableInClassList("hidden", !canSpend);
        attributePointsLabel.text = remaining == 1 ? "1 point available" : $"{remaining} points available";

        confirmButtonsContainer.EnableInClassList("hidden", !canSpend);
        confirmButton.SetEnabled(GetPendingTotal() > 0);
        cancelButton.SetEnabled(GetPendingTotal() > 0);

        UpdateStatButtons(strengthStat, Attributes.Strength, canSpend, remaining);
        UpdateStatButtons(speedStat, Attributes.Speed, canSpend, remaining);
        UpdateStatButtons(charismaStat, Attributes.Charisma, canSpend, remaining);
        UpdateStatButtons(staminaStat, Attributes.Stamina, canSpend, remaining);
    }

    private void UpdateStatButtons(StatBar stat, Attributes attribute, bool canSpend, int remaining)
    {
        stat.SetButtonVisible(canSpend);

        bool canIncrease = remaining > 0 && GetPreviewValue(attribute) < StatBar.MAX;
        bool canDecrease = pendingPoints[(int)attribute] > 0;
        stat.SetButtonsEnabled(canIncrease, canDecrease);
    }

    private void AddPendingPoint(Attributes attribute)
    {
        if (GetRemainingPoints() <= 0 || GetPreviewValue(attribute) >= StatBar.MAX) return;

        pendingPoints[(int)attribute]++;
        UpdateAttributeUI();
        PlayVippetAnimation(HappyTrigger);
    }

    private void RemovePendingPoint(Attributes attribute)
    {
        if (pendingPoints[(int)attribute] <= 0) return;

        pendingPoints[(int)attribute]--;
        UpdateAttributeUI();
        PlayVippetAnimation(SadTrigger);
    }

    private void OnConfirmClicked()
    {
        // Copy and clear first: ApplyAttributePoints fires OnChanged -> UpdateLvlUI
        int[] toApply = (int[])pendingPoints.Clone();
        ClearPending();
        lvlSystem.ApplyAttributePoints(toApply);
        PlayVippetAnimation(CelebrateTrigger);
        SpawnAttributeVfx(toApply);
    }

    private void SpawnAttributeVfx(int[] points)
    {
        if (attributeVfx == null || vippetAnimator == null) return;

        Vector3 position = vippetAnimator.transform.position + Vector3.up * VfxHeightOffset;
        Camera cam = Camera.main;
        if (cam != null)
            position += (cam.transform.position - position).normalized * VfxCameraOffset;

        for (int i = 0; i < points.Length && i < attributeVfx.Length; i++)
        {
            if (points[i] <= 0 || attributeVfx[i] == null) continue;

            var vfx = Object.Instantiate(attributeVfx[i], position, Quaternion.identity);
            Object.Destroy(vfx, VfxLifetime);
        }
    }

    private void PlayVippetAnimation(string trigger)
    {
        if (vippetAnimator == null)
        {
            var pet = Object.FindFirstObjectByType<VippetItemInteractSystem>();
            if (pet != null)
                vippetAnimator = pet.GetComponentInChildren<Animator>();
        }

        if (vippetAnimator == null || !vippetAnimator.isActiveAndEnabled)
            return;

        // Clear earlier triggers so quick clicks don't queue up animations.
        foreach (AnimatorControllerParameter parameter in vippetAnimator.parameters)
        {
            if (parameter.type == AnimatorControllerParameterType.Trigger)
                vippetAnimator.ResetTrigger(parameter.nameHash);
        }

        vippetAnimator.SetTrigger(trigger);
    }

    private void OnCancelClicked()
    {
        ClearPending();
        UpdateAttributeUI();
    }

    private void ClearPending()
    {
        System.Array.Clear(pendingPoints, 0, pendingPoints.Length);
    }

    private int GetPendingTotal()
    {
        int total = 0;
        foreach (int points in pendingPoints)
            total += points;
        return total;
    }

    private int GetRemainingPoints()
    {
        return lvlSystem.attributePointsAvailable - GetPendingTotal();
    }

    private int GetPreviewValue(Attributes attribute)
    {
        return lvlSystem.GetAttributeValue(attribute) + pendingPoints[(int)attribute];
    }

    private void OnAddXPButtonClicked(ClickEvent evt)
    {
        Debug.Log("Add XP button clicked!");
        lvlSystem.AddExperience(1);
    }

    private void OnResetProgressButtonClicked(ClickEvent evt)
    {
        Debug.Log("Reset Progress button clicked!");
        lvlSystem.ResetProgress();
    }
}
