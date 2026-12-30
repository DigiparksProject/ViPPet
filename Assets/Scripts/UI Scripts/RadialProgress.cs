using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class RadialProgress : VisualElement
{
    // Fixed icon size used when IconScale is not set (preserves the original look
    // for radials that don't opt into proportional sizing).
    const float k_DefaultIconSize = 48f;

    // Unfilled portion of the ring. Dark blue-gray to match the panel border
    // instead of the old washed-out white.
    static readonly Color k_TrackColor = new Color(0.22f, 0.28f, 0.35f, 0.35f);

    float m_Progress;
    Color m_Color = Color.red;
    float m_IconScale;

    [UxmlAttribute]
    public float Progress
    {
        get => m_Progress;
        set
        {
            m_Progress = Mathf.Clamp01(value);
            MarkDirtyRepaint();
        }
    }

    // Icon size as a fraction of the control's shorter side. 0 (default) means keep
    // the fixed k_DefaultIconSize; set it (e.g. 0.6) for a proportionally large icon.
    [UxmlAttribute]
    public float IconScale
    {
        get => m_IconScale;
        set
        {
            m_IconScale = value;
            ResizeIcon();
        }
    }

    [UxmlAttribute]
    public Color Color
    {
        get => m_Color;
        set
        {
            m_Color = value;
            m_Icon.style.unityBackgroundImageTintColor = value;
            MarkDirtyRepaint();
        }
    }

    VisualElement m_Icon;

    public RadialProgress()
    {
        generateVisualContent += Draw;

        m_Icon = new VisualElement();
        m_Icon.style.position = Position.Absolute;
        m_Icon.style.width = k_DefaultIconSize;
        m_Icon.style.height = k_DefaultIconSize;
        m_Icon.style.left = Length.Percent(50);
        m_Icon.style.top = Length.Percent(50);
        m_Icon.style.translate = new StyleTranslate(new Translate(Length.Percent(-50), Length.Percent(-50)));
        Add(m_Icon);

        RegisterCallback<GeometryChangedEvent>(_ => ResizeIcon());
    }

    void ResizeIcon()
    {
        if (m_IconScale <= 0f)
        {
            m_Icon.style.width = k_DefaultIconSize;
            m_Icon.style.height = k_DefaultIconSize;
            return;
        }

        float shorterSide = Mathf.Min(resolvedStyle.width, resolvedStyle.height);

        if (float.IsNaN(shorterSide) || shorterSide <= 0f)
        {
            return;
        }

        float size = shorterSide * m_IconScale;
        m_Icon.style.width = size;
        m_Icon.style.height = size;
    }

    public void SetIcon(string resourcePath)
    {
        var vectorImage = Resources.Load<VectorImage>(resourcePath);

        if (vectorImage != null)
        {
            m_Icon.style.backgroundImage = new StyleBackground(vectorImage);
            m_Icon.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain);
            m_Icon.style.unityBackgroundImageTintColor = m_Color;
        }
    }

    void Draw(MeshGenerationContext ctx)
    {
        float width = resolvedStyle.width;
        float height = resolvedStyle.height;
        var center = new Vector2(width / 2f, height / 2f);
        float radius = Mathf.Min(width, height) / 2f;
        float thickness = radius * 0.18f;

        var painter = ctx.painter2D;

        // Track
        painter.strokeColor = k_TrackColor;
        painter.lineWidth = thickness;
        painter.BeginPath();
        painter.Arc(center, radius - thickness / 2f, 0f, 360f);
        painter.Stroke();

        // Progress arc
        if (m_Progress > 0f)
        {
            painter.strokeColor = m_Color;
            painter.lineWidth = thickness;
            painter.lineCap = LineCap.Round;
            painter.BeginPath();
            painter.Arc(center, radius - thickness / 2f, -90f, -90f + 360f * m_Progress);
            painter.Stroke();
        }
    }
}