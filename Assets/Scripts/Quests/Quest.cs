using UnityEngine;

public enum QuestType
{
    Needs,
    Money,
    Training,
    Competition, 
}

public enum QuestDifficulty
{
    Easy,
    Medium,
    Hard
}

[CreateAssetMenu(fileName = "Quest", menuName = "Vippet/Quest")]
public class Quest : ScriptableObject
{
    [Header("General Quest Data")]
    public string questName;
    public string questDescription;
    public QuestType questType;
    public QuestDifficulty difficulty;
    public int miniGameSceneIndex = 0;

    [Header("Quest Type Specific Data")]
    [ConditionalHide("displayNeedsTypeValues", true)]
    public Needs affectedNeed;
    [ConditionalHide("displayNeedsTypeValues", true)]
    public int needValue;
    [ConditionalHide("displayMoneyTypeValues", true)]
    public int moneyAwarded;
    [ConditionalHide("displayTrainingTypeValues", true)]
    public int xpAwarded;

    [HideInInspector] public bool displayNeedsTypeValues = false;
    [HideInInspector] public bool displayMoneyTypeValues = false;
    [HideInInspector] public bool displayTrainingTypeValues = false;
    [HideInInspector] public bool displayComeptitionTypeValues = false;

    private void OnValidate()
    {
        switch(questType)
        {
            case QuestType.Needs:
                displayNeedsTypeValues = true;
                displayMoneyTypeValues = false;
                displayTrainingTypeValues = false;
                displayComeptitionTypeValues = false;
                break;
            case QuestType.Money:
                displayNeedsTypeValues = false;
                displayMoneyTypeValues = true;
                displayTrainingTypeValues = false;
                displayComeptitionTypeValues = false;
                break;
            case QuestType.Training:
                displayNeedsTypeValues = false;
                displayMoneyTypeValues = false;
                displayTrainingTypeValues = true;
                displayComeptitionTypeValues = false;
                break;
            case QuestType.Competition:
                displayNeedsTypeValues = false;
                displayMoneyTypeValues = false;
                displayTrainingTypeValues = true; // Competition also rewards xpAwarded.
                displayComeptitionTypeValues = true;
                break;
        }
    }
}