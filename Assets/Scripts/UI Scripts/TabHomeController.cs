using UnityEngine;
using UnityEngine.UIElements;

public class TabHomeController
{
    private VisualElement root;
    private StreakSystem streakSystem;
    private AchievementSystem achievementSystem;

    private VisualElement flameRow;
    private Label streakValue;
    private Label streakSubtitle;

    public TabHomeController(VisualElement root, StreakSystem streakSystem, AchievementSystem achievementSystem)
    {
        this.root = root;
        this.streakSystem = streakSystem;
        this.achievementSystem = achievementSystem;
        Initialize();
    }

    private void Initialize()
    {
        flameRow = root.Q<VisualElement>("flame-row");
        streakValue = root.Q<Label>("streak-value");
        streakSubtitle = root.Q<Label>("streak-subtitle");

        streakSystem.OnChanged += UpdateStreakUI;
        UpdateStreakUI();

        BuildAchievements();
        achievementSystem.OnAchievementUnlocked += a => BuildAchievements();
    }

    private void UpdateStreakUI()
    {
        streakValue.text = $"{streakSystem.currentStreak} dagar streak";
        streakSubtitle.text = GetStreakSubtitle(streakSystem.currentStreak);

        var fireImage = Resources.Load<VectorImage>("Icons/fire");

        flameRow.Clear();
        for (int i = 0; i < 7; i++)
        {
            var icon = new VisualElement();
            icon.AddToClassList("flame-icon");
            icon.style.backgroundImage = new StyleBackground(fireImage);

            if (i < streakSystem.currentStreak)
                icon.AddToClassList("flame-active");
            else
                icon.AddToClassList("flame-inactive");

            flameRow.Add(icon);
        }
    }

    private string GetStreakSubtitle(int streak)
    {
        if (streak <= 0) return "Starta din streak idag!";
        if (streak < 3) return "Bra start!";
        if (streak < 7) return "Snyggt!";
        if (streak < 14) return "Imponerande!";
        return "Legendariskt! 🔥";
    }

    private void BuildAchievements()
    {
        var grid = root.Q<VisualElement>("achievement-grid");
        var header = root.Q<Label>("achievement-header");
        grid.Clear();

        int unlocked = 0;

        foreach (var a in achievementSystem.achievements)
        {
            var card = new VisualElement();
            card.AddToClassList("achievement");

            if (a.isUnlocked)
            {
                card.AddToClassList("unlocked");
                unlocked++;
            }
            else
            {
                card.AddToClassList("locked");
            }

            var title = new Label(a.title);
            title.AddToClassList("achievement-title");

            var desc = new Label(a.description);
            desc.AddToClassList("achievement-desc");

            card.Add(title);
            card.Add(desc);
            grid.Add(card);
        }

        header.text = $"Achievements {unlocked}/{achievementSystem.achievements.Count}";
    }
}