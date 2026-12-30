using UnityEngine;
using UnityEngine.UIElements;

public class TestButtons : MonoBehaviour
{
    public VippetEmote vippet;
    public VippetLevelSystem levelSystem;
    public DummyQuestSpawner dummyQuestSpawner;
    private UIDocument document;

    private Button buttonAddXP;
    private Button buttonAddStrength;
    private Button buttonAddSpeed;
    private Button buttonAddCharisma;
    private Button buttonAddStamina;
    private Button buttonSaveValues;
    private Button buttonResetValues;
    private Button buttonHappy;
    private Button buttonHungry;
    private Button buttonTired;
    private Button buttonMain;
    private Button buttonMiniGame1;
    private Button buttonMiniGame2;
    private Button buttonMiniGame3;
    private Button buttonSpawnNewQuest;
    private Button buttonCompleteQuest;
    private Button buttonFailQuest;
    private Button buttonResetSavedData;
    private Button buttonSaveData;

    private void Awake()
    {
        document = GetComponent<UIDocument>();

        //Register buttons and click events
        buttonMain = document.rootVisualElement.Q("Main") as Button;
        buttonMiniGame1 = document.rootVisualElement.Q("MiniGame1") as Button;
        buttonMiniGame2 = document.rootVisualElement.Q("MiniGame2") as Button;
        buttonMiniGame3 = document.rootVisualElement.Q("MiniGame3") as Button;

        buttonMain.RegisterCallback<ClickEvent, string>(OnSceneButtonClicked, "Main");
        buttonMiniGame1.RegisterCallback<ClickEvent, string>(OnSceneButtonClicked, "Minigame1");
        buttonMiniGame2.RegisterCallback<ClickEvent, string>(OnSceneButtonClicked, "Minigame2");
        buttonMiniGame3.RegisterCallback<ClickEvent, string>(OnSceneButtonClicked, "Minigame3");

        if (vippet != null)
        {
            buttonHappy = document.rootVisualElement.Q("Happy") as Button;
            buttonHungry = document.rootVisualElement.Q("Hungry") as Button;
            buttonTired = document.rootVisualElement.Q("Tired") as Button;

            buttonHappy.RegisterCallback<ClickEvent, Emote>(OnEmoteButtonClicked, Emote.Happy);
            buttonHungry.RegisterCallback<ClickEvent, Emote>(OnEmoteButtonClicked, Emote.Hungry);
            buttonTired.RegisterCallback<ClickEvent, Emote>(OnEmoteButtonClicked, Emote.Tired);
        }
        //If no Vippet is in scene, hide Emote UI buttons
        else
        {
            document.rootVisualElement.Q("EmoteButtonsPanel").AddToClassList("hidden");
        }

        if (levelSystem != null)
        {
            buttonAddXP = document.rootVisualElement.Q("AddXP") as Button;
            buttonAddStrength = document.rootVisualElement.Q("AddStrength") as Button;
            buttonAddSpeed = document.rootVisualElement.Q("AddSpeed") as Button;
            buttonAddCharisma = document.rootVisualElement.Q("AddCharisma") as Button;
            buttonAddStamina = document.rootVisualElement.Q("AddStamina") as Button;
            buttonSaveValues = document.rootVisualElement.Q("SaveValues") as Button;
            buttonResetValues = document.rootVisualElement.Q("ResetValues") as Button;

            buttonAddXP.RegisterCallback<ClickEvent>(OnAddXPButtonClicked);
            buttonAddStrength.RegisterCallback<ClickEvent, AttributeOld>(OnAttributeButtonClicked, AttributeOld.Strength);
            buttonAddSpeed.RegisterCallback<ClickEvent, AttributeOld>(OnAttributeButtonClicked, AttributeOld.Speed);
            buttonAddCharisma.RegisterCallback<ClickEvent, AttributeOld>(OnAttributeButtonClicked, AttributeOld.Charisma);
            buttonAddStamina.RegisterCallback<ClickEvent, AttributeOld>(OnAttributeButtonClicked, AttributeOld.Stamina);
            buttonSaveValues.RegisterCallback<ClickEvent>(OnSaveValuesButtonClicked);
            buttonResetValues.RegisterCallback<ClickEvent>(OnResetValuesButtonClicked);

            buttonAddStrength.dataSource = levelSystem;
            buttonAddSpeed.dataSource = levelSystem;
            buttonAddCharisma.dataSource = levelSystem;
            buttonAddStamina.dataSource = levelSystem;
        }
        //If no Vippet is in scene, hide level system buttons
        else
        {
            document.rootVisualElement.Q("LevelSystemButtons").AddToClassList("hidden");
        }

        if (dummyQuestSpawner != null)
        {
            buttonSpawnNewQuest = document.rootVisualElement.Q("SpawnNewQuest") as Button;
            buttonCompleteQuest = document.rootVisualElement.Q("CompleteQuest") as Button;
            buttonFailQuest = document.rootVisualElement.Q("FailQuest") as Button;

            buttonSpawnNewQuest.RegisterCallback<ClickEvent>(OnSpawnNewQuestButtonClicked);
            buttonCompleteQuest.RegisterCallback<ClickEvent, bool>(OnCompleteQuestButtonClicked, true);
            buttonFailQuest.RegisterCallback<ClickEvent, bool>(OnCompleteQuestButtonClicked, false);
        }
        else
        {
            document.rootVisualElement.Q("QuestButtons").AddToClassList("hidden");
        }

        if (LoadAndSaveManager.Instance != null)
        {
            buttonResetSavedData = document.rootVisualElement.Q("ResetSavedDataButton") as Button;
            buttonSaveData = document.rootVisualElement.Q("SaveDataButton") as Button;
            buttonResetSavedData.RegisterCallback<ClickEvent>(OnResetSavedDataButtonClicked);
            buttonSaveData.RegisterCallback<ClickEvent>(OnSaveDataButtonClicked);
        }

    }

    private void OnDisable()
    {
        buttonMain.UnregisterCallback<ClickEvent, string>(OnSceneButtonClicked);
        buttonMiniGame1.UnregisterCallback<ClickEvent, string>(OnSceneButtonClicked);
        buttonMiniGame2.UnregisterCallback<ClickEvent, string>(OnSceneButtonClicked);
        buttonMiniGame3.UnregisterCallback<ClickEvent, string>(OnSceneButtonClicked);

        if (vippet != null)
        {
            buttonHappy.UnregisterCallback<ClickEvent, Emote>(OnEmoteButtonClicked);
            buttonHungry.UnregisterCallback<ClickEvent, Emote>(OnEmoteButtonClicked);
            buttonTired.UnregisterCallback<ClickEvent, Emote>(OnEmoteButtonClicked);
        }

        if(levelSystem != null)
        {
            buttonAddXP.UnregisterCallback<ClickEvent>(OnAddXPButtonClicked);
            buttonAddStrength.UnregisterCallback<ClickEvent>(OnAddXPButtonClicked);
            buttonAddSpeed.UnregisterCallback<ClickEvent>(OnAddXPButtonClicked);
            buttonAddCharisma.UnregisterCallback<ClickEvent>(OnAddXPButtonClicked);
            buttonAddStamina.UnregisterCallback<ClickEvent>(OnAddXPButtonClicked);
            buttonSaveValues.UnregisterCallback<ClickEvent>(OnSaveValuesButtonClicked);
            buttonResetValues.UnregisterCallback<ClickEvent>(OnResetValuesButtonClicked);
        }
        if (dummyQuestSpawner != null)
        {
            buttonSpawnNewQuest.UnregisterCallback<ClickEvent>(OnSpawnNewQuestButtonClicked);
            buttonCompleteQuest.UnregisterCallback<ClickEvent, bool>(OnCompleteQuestButtonClicked);
            buttonFailQuest.UnregisterCallback<ClickEvent, bool>(OnCompleteQuestButtonClicked);
        }
    }

    private void OnEmoteButtonClicked(ClickEvent evt, Emote emote)
    {
        if (vippet != null)
        {
            vippet.PlayEmote(emote);
        }
        else
        {
            Debug.LogWarning("No Vippet script found in scene. Possible broken reference!");
        }
    }

    private void OnSceneButtonClicked(ClickEvent evt, string sceneName)
    {
        SceneTransitionManager.Instance.OpenScene(sceneName);
    }

    private void OnAddXPButtonClicked(ClickEvent evt)
    {
        levelSystem.AddExperience(1);
    }

    private void OnAttributeButtonClicked(ClickEvent evt, AttributeOld attribute)
    {
        levelSystem.IncreaseAttribute(attribute);
    }

    private void OnSaveValuesButtonClicked(ClickEvent evt)
    {
        levelSystem.SaveValues();
    }

    private void OnResetValuesButtonClicked(ClickEvent evt)
    {
        levelSystem.ResetValues();
    }

    private void OnSpawnNewQuestButtonClicked(ClickEvent evt)
    {
        dummyQuestSpawner.SpawnNewQuest();
    }

    private void OnCompleteQuestButtonClicked(ClickEvent evt, bool success)
    {
        DummyQuestMarker foundQuest = FindFirstObjectByType<DummyQuestMarker>();
        if (foundQuest != null)
        {

            Quest questData = foundQuest.assignedQuestData;

            QuestManager.instance.CompleteQuest(questData, success);
            Destroy(foundQuest.gameObject);
        }
        else
        {
            Debug.Log("Unable to find any active quests.");
        }
    }

    private void OnResetSavedDataButtonClicked(ClickEvent evt)
    {
        Debug.Log("Reset data in PlayerPrefs");
        LoadAndSaveManager.Instance.ResetVippetCharacter();
    }

    private void OnSaveDataButtonClicked(ClickEvent evt)
    {
        Debug.Log("Saved data to PlayerPrefs");
        LoadAndSaveManager.Instance.SaveAll();
    }
}
