using UnityEngine;
using UnityEngine.UIElements;

internal static class OutlinedTitle
{
    private const float TitleOutlineThickness = 8f;
    private const int TitleOutlineSamples = 16;

    public static Label[] AddOutline(Label title)
    {
        // Offset copies extend the stroke beyond the font's built-in outline range.
        var outline = new Label[TitleOutlineSamples];
        for (int index = 0; index < outline.Length; index++)
        {
            float angle = index * (2f * Mathf.PI / outline.Length);
            var label = new Label(title.text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("shop-title-text");
            label.AddToClassList("shop-title-outline");
            label.style.translate = new Translate(
                Mathf.Cos(angle) * TitleOutlineThickness,
                Mathf.Sin(angle) * TitleOutlineThickness);
            title.parent.Insert(index, label);
            outline[index] = label;
        }
        return outline;
    }
}
