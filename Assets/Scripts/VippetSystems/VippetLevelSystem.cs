using System.Collections.Generic;
using System.Xml.Serialization;
using UnityEngine;
using UnityEngine.Rendering;

public enum AttributeOld { Strength, Speed, Charisma, Stamina};

public class VippetLevelSystem : MonoBehaviour
{
    [Tooltip("Experience needed to reach next ViPPet level.")]
    public int[] experienceToLevelUp;

    [HideInInspector] public int currentXP;
    [HideInInspector] public int vippetLevel;
    [HideInInspector] public int attributePointsAvailable;
    [HideInInspector] public int vippetStrength;
    [HideInInspector] public int vippetSpeed;
    [HideInInspector] public int vippetCharisma;
    [HideInInspector] public int vippetStamina;

    private int nextLevelThreshold;
    private bool isMaxLevel;

    public void AddExperience(int xp)
    {
        if (!isMaxLevel)
        {
            currentXP += xp;

            if (currentXP >= nextLevelThreshold)
            {
                LevelUp();
            }
        }

        DisplayLevelStatusSummary();
    }

    public void IncreaseAttribute(AttributeOld attribute)
    {
        if (attributePointsAvailable > 0)
        {
            attributePointsAvailable--;

            switch (attribute)
            {
                case AttributeOld.Strength: vippetStrength++; break;
                case AttributeOld.Speed: vippetSpeed++; break;
                case AttributeOld.Charisma: vippetCharisma++; break;
                case AttributeOld.Stamina: vippetStamina++; break;
            }
            DisplayLevelStatusSummary();
        }
        else
        {
            Debug.LogWarning("Trying to increase " + attribute +  "-attribute but no attribute-points avaiable. Nothing will happen.");
        }
    }

    public int GetAttributeValue(AttributeOld attribute)
    {
        int attributeValue = 0;

        switch (attribute)
        {
            case (AttributeOld.Strength):
                attributeValue = vippetStrength;
                break;
            case (AttributeOld.Speed):
                attributeValue = vippetSpeed;
                break;
            case (AttributeOld.Charisma):
                attributeValue = vippetCharisma;
                break;
            case (AttributeOld.Stamina):
                attributeValue = vippetStamina;
                break;
            default:
                attribute = 0;
                break;
        }

        Debug.LogWarning("Unable to return attribute value. GetAttributeValue() will return 0.");
        return attributeValue;
    }

    public void SaveValues()
    {
        PlayerPrefs.SetInt("CurrentXP", currentXP);
        PlayerPrefs.SetInt("VippetLevel", vippetLevel);
        PlayerPrefs.SetInt("AttributePointsAvailable", attributePointsAvailable);
        PlayerPrefs.SetInt("VippetStrength", vippetStrength);
        PlayerPrefs.SetInt("VippetSpeed", vippetSpeed);
        PlayerPrefs.SetInt("VippetCharisma", vippetCharisma);
        PlayerPrefs.SetInt("VippetStamina", vippetStamina);

        Debug.Log("LevelSystem values saved to PlayerPrefs!");
    }

    public void ResetValues()
    {
        PlayerPrefs.DeleteKey("CurrentXP");
        PlayerPrefs.DeleteKey("VippetLevel");
        PlayerPrefs.DeleteKey("AttributePointsAvailable");
        PlayerPrefs.DeleteKey("VippetStrength");
        PlayerPrefs.DeleteKey("VippetSpeed");
        PlayerPrefs.DeleteKey("VippetCharisma");
        PlayerPrefs.DeleteKey("VippetStamina");

        //Initialize again to reset values during runtime.
        Initialize();
        Debug.Log("LevelSystem values in PlayerPrefs are now reset!");
    }

    private void Awake()
    {
        Initialize();
    }

    private void Initialize()
    {
        //Load Values from PlayerPrefs - Values will be initialized to 0 if non-existent.
        currentXP = PlayerPrefs.GetInt("CurrentXP");
        vippetLevel = PlayerPrefs.GetInt("VippetLevel");
        attributePointsAvailable = PlayerPrefs.GetInt("AttributePointsAvailable");
        vippetStrength = PlayerPrefs.GetInt("VippetStrength");
        vippetSpeed = PlayerPrefs.GetInt("VippetSpeed");
        vippetCharisma = PlayerPrefs.GetInt("VippetCharisma");
        vippetStamina = PlayerPrefs.GetInt("VippetStamina");

        isMaxLevel = false;
        CalculateNextLevelThreshold();

        DisplayLevelStatusSummary();
    }

    private void LevelUp()
    {
        vippetLevel++;
        attributePointsAvailable++;
        Debug.Log("Ding!");

        CalculateNextLevelThreshold();
    }

    private void CalculateNextLevelThreshold()
    {
        if(currentXP >= experienceToLevelUp[experienceToLevelUp.Length-1])
        {
            Debug.Log("Vippet max level reached!");
            isMaxLevel = true;
        }
        else
        {
            foreach(int i in experienceToLevelUp)
            {
                if(i > currentXP)
                {
                    nextLevelThreshold = i;
                    break;
                }
            }
        }
    }

    private void DisplayLevelStatusSummary()
    {
        Debug.Log("Level Status Summary: \n " +
            "Level: " + vippetLevel + "\n" +
            " XP: " + currentXP + "\n " +
            "XP to next level: " + (nextLevelThreshold - currentXP) + "\n " +
            "Strength: " + vippetStrength + "\n " +
            "Speed: " + vippetSpeed + "\n Charisma: " + vippetCharisma + "\n " +
            "Stamina: " + vippetStamina + "\n " +
            "Available attribute points: " + attributePointsAvailable + "\n ");
        return;
    }
}
