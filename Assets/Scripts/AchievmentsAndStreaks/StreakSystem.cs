using UnityEngine;
using Unity.Collections;
using System;

[CreateAssetMenu(fileName = "StreakSystem", menuName = "Vippet/Streak System", order = 7)]
public class StreakSystem : ScriptableObject
{
    [ReadOnly] public int currentStreak;
    [ReadOnly] public int bestStreak;
    [ReadOnly] public string lastOpenDate;

    public event Action OnChanged;

    public void CheckAndUpdate()
    {
        var today = DateTime.UtcNow.Date;

        if (string.IsNullOrEmpty(lastOpenDate))
        {
            currentStreak = 1;
            bestStreak = 1;
            lastOpenDate = today.ToString("yyyy-MM-dd");
            Debug.Log("First launch - streak initialized");
            OnChanged?.Invoke();
            return;
        }

        var last = DateTime.Parse(lastOpenDate).Date;
        int daysDiff = (today - last).Days;

        if (daysDiff == 0) return;

        if (daysDiff == 1)
        {
            currentStreak++;
            if (currentStreak > bestStreak)
                bestStreak = currentStreak;
        }
        else
        {
            currentStreak = 1;
        }

        lastOpenDate = today.ToString("yyyy-MM-dd");
        Debug.Log($"Streak Updated: Current={currentStreak}, Best={bestStreak}, LastOpen={lastOpenDate}");
        OnChanged?.Invoke();
    }

    public void ResetProgress()
    {
        currentStreak = 0;
        bestStreak = 0;
        lastOpenDate = "";
        OnChanged?.Invoke();
    }
}