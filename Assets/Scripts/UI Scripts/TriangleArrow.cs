using UnityEngine;
using UnityEngine.UIElements;

public enum TriangleArrowDirection
{
    Left,
    Right,
}

/// <summary>
/// Filled triangle with a rounded outline, pointing left or right (the egg carousel arrows).
/// Colors and outline width come from USS: --arrow-fill-color, --arrow-outline-color, --arrow-outline-width.
/// </summary>
[UxmlElement]
public partial class TriangleArrow : VisualElement
{
    static readonly CustomStyleProperty<Color> s_FillColor = new CustomStyleProperty<Color>("--arrow-fill-color");
    static readonly CustomStyleProperty<Color> s_OutlineColor = new CustomStyleProperty<Color>("--arrow-outline-color");
    static readonly CustomStyleProperty<float> s_OutlineWidth = new CustomStyleProperty<float>("--arrow-outline-width");

    TriangleArrowDirection m_Direction = TriangleArrowDirection.Right;
    Color m_FillColor = new Color32(246, 100, 28, 255);
    Color m_OutlineColor = new Color32(30, 50, 60, 255);
    float m_OutlineWidth = 8f;

    [UxmlAttribute]
    public TriangleArrowDirection Direction
    {
        get => m_Direction;
        set
        {
            m_Direction = value;
            MarkDirtyRepaint();
        }
    }

    public TriangleArrow()
    {
        // Purely visual: clicks go to the button it sits in.
        pickingMode = PickingMode.Ignore;
        generateVisualContent += Draw;
        RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
    }

    void OnCustomStyleResolved(CustomStyleResolvedEvent evt)
    {
        if (evt.customStyle.TryGetValue(s_FillColor, out Color fill))
            m_FillColor = fill;
        if (evt.customStyle.TryGetValue(s_OutlineColor, out Color outline))
            m_OutlineColor = outline;
        if (evt.customStyle.TryGetValue(s_OutlineWidth, out float width))
            m_OutlineWidth = width;

        MarkDirtyRepaint();
    }

    void Draw(MeshGenerationContext context)
    {
        // Keep the outline inside the element.
        Rect rect = contentRect;
        float inset = m_OutlineWidth * 0.5f;
        float left = rect.xMin + inset;
        float right = rect.xMax - inset;
        float top = rect.yMin + inset;
        float bottom = rect.yMax - inset;
        if (right <= left || bottom <= top)
            return;

        bool pointsRight = m_Direction == TriangleArrowDirection.Right;
        float tipX = pointsRight ? right : left;
        float baseX = pointsRight ? left : right;

        Painter2D painter = context.painter2D;
        painter.lineJoin = LineJoin.Round;
        painter.lineWidth = m_OutlineWidth;
        painter.fillColor = m_FillColor;
        painter.strokeColor = m_OutlineColor;

        painter.BeginPath();
        painter.MoveTo(new Vector2(baseX, top));
        painter.LineTo(new Vector2(tipX, (top + bottom) * 0.5f));
        painter.LineTo(new Vector2(baseX, bottom));
        painter.ClosePath();
        painter.Fill();
        if (m_OutlineWidth > 0f)
            painter.Stroke();
    }
}
