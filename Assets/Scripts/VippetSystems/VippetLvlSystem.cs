using Unity.Collections;
using UnityEngine;
using System;

public enum Vippet { Level, CurrentXP, PointsAvailable };
public enum Attributes { Strength, Speed, Charisma, Stamina };

[CreateAssetMenu(fileName = "VippetLvlSystem", menuName = "Vippet/Level System", order = 1)]
public class VippetLvlSystem : ScriptableObject
{
    public int[] xpThresholds;
    [ReadOnly] public int currentXP;
    [ReadOnly] public int vippetLevel;
    [ReadOnly] public int attributePointsAvailable;

    [ReadOnly] public int vippetStrength;
    [ReadOnly] public int vippetSpeed;
    [ReadOnly] public int vippetCharisma;
    [ReadOnly] public int vippetStamina;

    private int nextLevelThreshold;
    private bool isMaxLevel;

    public event Action OnChanged;

    public AchievementSystem achievementSystem;
    public VippetHistorySystem historySystem;

    public void AddExperience(int xp)
    {
        if (xpThresholds == null || xpThresholds.Length == 0) return;

        // nextLevelThreshold isn't saved, so refresh it from currentXP (it's 0 right after a load).
        CalculateNextLevelThreshold();
        if (isMaxLevel) return;

        currentXP += xp;

        // Loop so a big XP reward can cross several levels.
        while (!isMaxLevel && currentXP >= nextLevelThreshold)
            LevelUp();

        OnChanged?.Invoke();
    }

    public void IncreaseAttribute(Attributes attribute)
    {
        if (attributePointsAvailable <= 0)
        {
            Debug.LogWarning("No attribute points available.");
            return;
        }

        attributePointsAvailable--;

        switch (attribute)
        {
            case Attributes.Strength: vippetStrength++; break;
            case Attributes.Speed: vippetSpeed++; break;
            case Attributes.Charisma: vippetCharisma++; break;
            case Attributes.Stamina: vippetStamina++; break;
        }

        historySystem?.LogAttributePointsUsed(attribute, GetAttributeValue(attribute));

        OnChanged?.Invoke();
    }

    // Applies a batch of attribute points at once, indexed by the Attributes enum.
    // Fires OnChanged a single time after everything is applied.
    public void ApplyAttributePoints(int[] pointsPerAttribute)
    {
        int total = 0;
        foreach (int points in pointsPerAttribute)
            total += points;

        if (total <= 0) return;

        if (total > attributePointsAvailable)
        {
            Debug.LogWarning($"Tried to spend {total} attribute points but only {attributePointsAvailable} available.");
            return;
        }

        for (int i = 0; i < pointsPerAttribute.Length; i++)
        {
            int points = pointsPerAttribute[i];
            if (points <= 0) continue;

            Attributes attribute = (Attributes)i;
            attributePointsAvailable -= points;

            switch (attribute)
            {
                case Attributes.Strength: vippetStrength += points; break;
                case Attributes.Speed: vippetSpeed += points; break;
                case Attributes.Charisma: vippetCharisma += points; break;
                case Attributes.Stamina: vippetStamina += points; break;
            }

            historySystem?.LogAttributePointsUsed(attribute, GetAttributeValue(attribute));
        }

        OnChanged?.Invoke();
    }

    public int GetAttributeValue(Attributes attribute)
    {
        return attribute switch
        {
            Attributes.Strength => vippetStrength,
            Attributes.Speed => vippetSpeed,
            Attributes.Charisma => vippetCharisma,
            Attributes.Stamina => vippetStamina,
            _ => 0
        };
    }

    // XP earned inside the current level and the XP span of that level, e.g. 48 / 100.
    // At max level both are the size of the last span so bars render full.
    public void GetLevelXp(out int xpIntoLevel, out int xpForLevel)
    {
        xpIntoLevel = 0;
        xpForLevel = 0;

        if (xpThresholds == null || xpThresholds.Length == 0)
            return;

        int previousThreshold = 0;

        foreach (int threshold in xpThresholds)
        {
            if (currentXP < threshold)
            {
                xpIntoLevel = currentXP - previousThreshold;
                xpForLevel = threshold - previousThreshold;
                return;
            }

            previousThreshold = threshold;
        }

        int lastSpan = xpThresholds.Length > 1
            ? xpThresholds[xpThresholds.Length - 1] - xpThresholds[xpThresholds.Length - 2]
            : xpThresholds[0];
        xpIntoLevel = lastSpan;
        xpForLevel = lastSpan;
    }

    // 0..1 fill of the current level: how far currentXP sits between the previous
    // and next xpThreshold. Computed straight from xpThresholds so it's valid on a
    // fresh load (nextLevelThreshold is only set on LevelUp/ResetProgress).
    public float GetLevelProgress()
    {
        if (xpThresholds == null || xpThresholds.Length == 0)
            return 0f;

        int previousThreshold = 0;

        foreach (int threshold in xpThresholds)
        {
            if (currentXP < threshold)
            {
                int span = threshold - previousThreshold;
                return span <= 0 ? 0f : Mathf.Clamp01((float)(currentXP - previousThreshold) / span);
            }

            previousThreshold = threshold;
        }

        return 1f;
    }

    private void LevelUp()
    {
        vippetLevel++;
        attributePointsAvailable++;
        achievementSystem?.Unlock("first_level");
        historySystem?.LogLevelUp(vippetLevel);
        AdvanceNextLevelThreshold();
    }

    // Step to the threshold after the one just crossed (not the first one above currentXP),
    // so landing exactly on a threshold still counts as a level-up.
    private void AdvanceNextLevelThreshold()
    {
        foreach (int threshold in xpThresholds)
        {
            if (threshold > nextLevelThreshold)
            {
                nextLevelThreshold = threshold;
                return;
            }
        }

        isMaxLevel = true;
    }

    private void CalculateNextLevelThreshold()
    {
        if (currentXP >= xpThresholds[xpThresholds.Length - 1])
        {
            isMaxLevel = true;
            nextLevelThreshold = currentXP;
            return;
        }

        isMaxLevel = false;

        foreach (int threshold in xpThresholds)
        {
            if (threshold > currentXP)
            {
                nextLevelThreshold = threshold;
                break;
            }
        }
    }

    public void ResetProgress()
    {
        currentXP = 0;
        vippetLevel = 0;
        attributePointsAvailable = 0;

        vippetStrength = 0;
        vippetSpeed = 0;
        vippetCharisma = 0;
        vippetStamina = 0;

        isMaxLevel = false;

        CalculateNextLevelThreshold();

        OnChanged?.Invoke();

        Debug.Log("Vippet level system reset.");
    }

}
