using System;

// Game code raises these ids; the tutorial step waiting for one unlocks Continue.
public static class TutorialEvents
{
    public const string NeedsToggled = "NeedsToggled";
    public const string PetTabOpened = "PetTabOpened";
    public const string VippetFed = "VippetFed";

    // Not step goals: the tutorial hides its overlay between these while a snack is dragged.
    // FeedingEnded = the snack was dropped next to the vippet; a successful feed raises VippetFed instead.
    public const string FeedingStarted = "FeedingStarted";
    public const string FeedingEnded = "FeedingEnded";
    public const string MapOpened = "MapOpened";

    public const string ShopOpened = "ShopOpened";
    // Raised when the "Added to your bag!" confirmation of an equipable purchase is tapped away.
    public const string CosmeticBought = "CosmeticBought";
    public const string WardrobeOpened = "WardrobeOpened";
    public const string ItemEquipped = "ItemEquipped";

    // Map tutorial: a quest's start dialog opened (the player tapped a quest in range).
    public const string QuestDialogOpened = "QuestDialogOpened";
    // Map tutorial: the camera switched to the top-down view / back to the 3D (go) view.
    public const string MapTopViewOpened = "MapTopViewOpened";
    public const string MapGoViewOpened = "MapGoViewOpened";
    // Map tutorial: the info popup of a quest that is too far away opened (distance and reward).
    public const string QuestInfoOpened = "QuestInfoOpened";

    public static event Action<string> Raised;

    public static void Raise(string id)
    {
        Raised?.Invoke(id);
    }
}
