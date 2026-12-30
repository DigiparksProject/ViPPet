using System;
using UnityEngine.UIElements;

public class TutorialStep
{
    // "{name}" is replaced with the vippet's name.
    public string text;

    // Element (by name, anywhere under MainUI) to highlight. Null = nothing highlighted, whole screen blocked.
    public string targetName;

    // TutorialEvents id that completes the step: the tutorial moves on by itself when it fires, and
    // Continue is shown disabled until then. Null = info step: Continue is shown, the target is highlighted but not tappable.
    public string waitForEvent;

    // Put the bubble right above the target instead of its usual spot, for targets that sit where the bubble
    // normally goes (the vippet's own speech bubble).
    public bool bubbleAboveTarget;

    // Highlight the target with a circle instead of a rectangle, for round-ish targets (hexagon buttons, bottom nav).
    public bool circleHighlight;

    // The whole target is usable (e.g. the open shop): no dim, no ring, bubble at the top of the target.
    public bool freeInteraction;

    // Wait this long (ms) after waitForEvent fires before moving on, e.g. to see the equipped hat.
    public long advanceDelayMs;

    // Runs each time the step is shown (also when coming back with Back), with MainUI's root.
    public Action<VisualElement> onEnter;
}
