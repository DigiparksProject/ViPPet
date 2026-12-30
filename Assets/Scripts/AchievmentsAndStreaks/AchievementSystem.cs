using System;
using System.Collections.Generic;
using UnityEngine;
using Unity.Collections;

[Serializable]
public class Achievement
{
    public string achievementId;
    public string title;
    public string description;
    [ReadOnly] public bool isUnlocked;
}

// DOCUMENTATION FOR ACHIEVEMENT SYSTEM:
// #1 first_step is located at first start page on init (not implemented yet)
// #2 first_quest is located at mapscene in start quest marker (In MapUIController script, startquest function)
// #3 first_shop is located in shop when adding first item to cart (not implemented yet)
// #4 first_level is located in pet tab when leveling up pet for first time (In lvlsystem script, addlevel function)

[CreateAssetMenu(fileName = "AchievementSystem", menuName = "Vippet/Achievement System", order = 3)]
public class AchievementSystem : ScriptableObject
{
    public List<Achievement> achievements;
    public event Action<Achievement> OnAchievementUnlocked;

    public void Unlock(string achievementId)
    {
        var achievement = achievements.Find(a => a.achievementId == achievementId);
        if (achievement == null || achievement.isUnlocked) return;

        achievement.isUnlocked = true;
        OnAchievementUnlocked?.Invoke(achievement);
    }

    public void ResetProgress()
    {
        foreach (var a in achievements)
            a.isUnlocked = false;
    }
}