using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// A panel drawn as a slightly crooked four-sided shape (rounded corners, border,
/// soft drop shadow, optional speech-bubble tail). Children lay out in the normal
/// rectangle, so text stays straight.
///
/// Every look setting can come from USS (shared classes, see TiltedBox.uss) or be
/// set on one instance as a UXML attribute / from code. An instance value always
/// wins over the USS value.
///
/// Corner offsets are in px and measured OUTWARD from the layout rect's corner:
/// positive x/y pushes the corner away from the box, negative pulls it in.
///
/// Contain (default on, USS --tilt-contain: 1/0): the whole shape, border included,
/// is pulled in so it stays inside the element's own layout rect. A box that fits
/// on screen then also draws on screen. The slanted corners eat into the box instead,
/// so give the content enough side padding.
/// </summary>
[UxmlElement]
public partial class TiltedBox : VisualElement
{
    public enum TailSide { None, Top, Right, Bottom, Left }

    // ---- Value that can come from USS or be overridden per instance ----

    sealed class FloatValue
    {
        readonly CustomStyleProperty<float> m_Uss;
        readonly float m_Default;
        float m_FromUss, m_Inline;
        bool m_HasUss, m_HasInline;

        public FloatValue(string ussName, float defaultValue)
        {
            m_Uss = new CustomStyleProperty<float>(ussName);
            m_Default = defaultValue;
        }

        public float Value => m_HasInline ? m_Inline : m_HasUss ? m_FromUss : m_Default;
        public void Set(float v) { m_Inline = v; m_HasInline = true; }
        public void Resolve(ICustomStyle s) { m_HasUss = s.TryGetValue(m_Uss, out m_FromUss); }
    }

    sealed class ColorValue
    {
        readonly CustomStyleProperty<Color> m_Uss;
        readonly Color m_Default;
        Color m_FromUss, m_Inline;
        bool m_HasUss, m_HasInline;

        public ColorValue(string ussName, Color defaultValue)
        {
            m_Uss = new CustomStyleProperty<Color>(ussName);
            m_Default = defaultValue;
        }

        public Color Value => m_HasInline ? m_Inline : m_HasUss ? m_FromUss : m_Default;
        public void Set(Color v) { m_Inline = v; m_HasInline = true; }
        public void Resolve(ICustomStyle s) { m_HasUss = s.TryGetValue(m_Uss, out m_FromUss); }
    }

    // ---- Shape ----
    readonly FloatValue m_TlX = new("--tilt-tl-x", 0f), m_TlY = new("--tilt-tl-y", 0f);
    readonly FloatValue m_TrX = new("--tilt-tr-x", 0f), m_TrY = new("--tilt-tr-y", 0f);
    readonly FloatValue m_BrX = new("--tilt-br-x", 0f), m_BrY = new("--tilt-br-y", 0f);
    readonly FloatValue m_BlX = new("--tilt-bl-x", 0f), m_BlY = new("--tilt-bl-y", 0f);
    readonly FloatValue m_Radius = new("--tilt-radius", 8f);
    // Per-corner radius; -1 = use --tilt-radius. Handy for a square corner where a tab attaches.
    readonly FloatValue m_RadiusTl = new("--tilt-radius-tl", -1f), m_RadiusTr = new("--tilt-radius-tr", -1f);
    readonly FloatValue m_RadiusBr = new("--tilt-radius-br", -1f), m_RadiusBl = new("--tilt-radius-bl", -1f);
    // 1 = keep the shape inside the layout rect (default), 0 = let pushed-out corners overhang it.
    readonly FloatValue m_Contain = new("--tilt-contain", 1f);

    // ---- Look ----
    readonly ColorValue m_Fill = new("--tilt-fill", new Color(0.157f, 0.184f, 0.208f)); // #282F35
    readonly ColorValue m_BorderColor = new("--tilt-border-color", new Color(0.47f, 0.78f, 1f, 0.6f));
    readonly FloatValue m_BorderWidth = new("--tilt-border-width", 3f);
    readonly ColorValue m_ShadowColor = new("--tilt-shadow-color", new Color(0f, 0f, 0f, 0.35f));
    readonly FloatValue m_ShadowX = new("--tilt-shadow-x", 0f), m_ShadowY = new("--tilt-shadow-y", 6f);
    readonly FloatValue m_ShadowSoftness = new("--tilt-shadow-softness", 8f);

    // ---- Tail (per instance only: it depends on where the bubble points) ----
    TailSide m_Tail = TailSide.None;
    float m_TailPosition = 0.2f;
    float m_TailWidth = 36f;
    float m_TailLength = 24f;
    float m_TailTipShift = 0f;

    // ---- UXML attributes / code API ----

    [UxmlAttribute] public Vector2 TopLeft { get => new(m_TlX.Value, m_TlY.Value); set { m_TlX.Set(value.x); m_TlY.Set(value.y); MarkDirtyRepaint(); } }
    [UxmlAttribute] public Vector2 TopRight { get => new(m_TrX.Value, m_TrY.Value); set { m_TrX.Set(value.x); m_TrY.Set(value.y); MarkDirtyRepaint(); } }
    [UxmlAttribute] public Vector2 BottomRight { get => new(m_BrX.Value, m_BrY.Value); set { m_BrX.Set(value.x); m_BrY.Set(value.y); MarkDirtyRepaint(); } }
    [UxmlAttribute] public Vector2 BottomLeft { get => new(m_BlX.Value, m_BlY.Value); set { m_BlX.Set(value.x); m_BlY.Set(value.y); MarkDirtyRepaint(); } }

    [UxmlAttribute] public float CornerRadius { get => m_Radius.Value; set { m_Radius.Set(value); MarkDirtyRepaint(); } }
    /// <summary>Per-corner radius; -1 means "use CornerRadius".</summary>
    [UxmlAttribute] public float RadiusTopLeft { get => m_RadiusTl.Value; set { m_RadiusTl.Set(value); MarkDirtyRepaint(); } }
    [UxmlAttribute] public float RadiusTopRight { get => m_RadiusTr.Value; set { m_RadiusTr.Set(value); MarkDirtyRepaint(); } }
    [UxmlAttribute] public float RadiusBottomRight { get => m_RadiusBr.Value; set { m_RadiusBr.Set(value); MarkDirtyRepaint(); } }
    [UxmlAttribute] public float RadiusBottomLeft { get => m_RadiusBl.Value; set { m_RadiusBl.Set(value); MarkDirtyRepaint(); } }
    /// <summary>Keep the whole shape inside the layout rect (true) or let corners overhang it (false).</summary>
    [UxmlAttribute] public bool Contain { get => m_Contain.Value > 0.5f; set { m_Contain.Set(value ? 1f : 0f); MarkDirtyRepaint(); } }
    [UxmlAttribute] public Color Fill { get => m_Fill.Value; set { m_Fill.Set(value); MarkDirtyRepaint(); } }
    [UxmlAttribute] public Color BorderColor { get => m_BorderColor.Value; set { m_BorderColor.Set(value); MarkDirtyRepaint(); } }
    [UxmlAttribute] public float BorderWidth { get => m_BorderWidth.Value; set { m_BorderWidth.Set(value); MarkDirtyRepaint(); } }
    [UxmlAttribute] public Color ShadowColor { get => m_ShadowColor.Value; set { m_ShadowColor.Set(value); MarkDirtyRepaint(); } }
    [UxmlAttribute] public Vector2 ShadowOffset { get => new(m_ShadowX.Value, m_ShadowY.Value); set { m_ShadowX.Set(value.x); m_ShadowY.Set(value.y); MarkDirtyRepaint(); } }
    [UxmlAttribute] public float ShadowSoftness { get => m_ShadowSoftness.Value; set { m_ShadowSoftness.Set(value); MarkDirtyRepaint(); } }

    [UxmlAttribute] public TailSide Tail { get => m_Tail; set { m_Tail = value; MarkDirtyRepaint(); } }
    /// <summary>Where the tail sits along its edge: 0 = left/top end, 1 = right/bottom end.</summary>
    [UxmlAttribute] public float TailPosition { get => m_TailPosition; set { m_TailPosition = Mathf.Clamp01(value); MarkDirtyRepaint(); } }
    [UxmlAttribute] public float TailWidth { get => m_TailWidth; set { m_TailWidth = Mathf.Max(0f, value); MarkDirtyRepaint(); } }
    [UxmlAttribute] public float TailLength { get => m_TailLength; set { m_TailLength = Mathf.Max(0f, value); MarkDirtyRepaint(); } }
    /// <summary>Slides the tail tip along the edge (px, toward right/bottom when positive).</summary>
    [UxmlAttribute] public float TailTipShift { get => m_TailTipShift; set { m_TailTipShift = value; MarkDirtyRepaint(); } }

    public TiltedBox()
    {
        generateVisualContent += Draw;
        RegisterCallback<CustomStyleResolvedEvent>(OnCustomStyleResolved);
        RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
    }

    void OnCustomStyleResolved(CustomStyleResolvedEvent evt)
    {
        var s = evt.customStyle;
        m_TlX.Resolve(s); m_TlY.Resolve(s);
        m_TrX.Resolve(s); m_TrY.Resolve(s);
        m_BrX.Resolve(s); m_BrY.Resolve(s);
        m_BlX.Resolve(s); m_BlY.Resolve(s);
        m_Radius.Resolve(s);
        m_RadiusTl.Resolve(s); m_RadiusTr.Resolve(s);
        m_RadiusBr.Resolve(s); m_RadiusBl.Resolve(s);
        m_Contain.Resolve(s);
        m_Fill.Resolve(s);
        m_BorderColor.Resolve(s);
        m_BorderWidth.Resolve(s);
        m_ShadowColor.Resolve(s);
        m_ShadowX.Resolve(s); m_ShadowY.Resolve(s);
        m_ShadowSoftness.Resolve(s);
        MarkDirtyRepaint();
    }

    // ---- Geometry ----

    /// <summary>Corners in local space, clockwise from top-left.</summary>
    void GetCorners(Vector2[] c)
    {
        var r = new Rect(0f, 0f, layout.width, layout.height);

        if (Contain)
        {
            // Shrink the base rect by how far each side's corners stick out (plus half the
            // border stroke), so the finished shape fits exactly inside the layout rect.
            float edge = Mathf.Max(0f, m_BorderWidth.Value * 0.5f);
            float left = Mathf.Max(0f, m_TlX.Value, m_BlX.Value) + edge;
            float right = Mathf.Max(0f, m_TrX.Value, m_BrX.Value) + edge;
            float top = Mathf.Max(0f, m_TlY.Value, m_TrY.Value) + edge;
            float bottom = Mathf.Max(0f, m_BlY.Value, m_BrY.Value) + edge;
            r = Rect.MinMaxRect(left, top, Mathf.Max(left, r.xMax - right), Mathf.Max(top, r.yMax - bottom));
        }

        c[0] = new Vector2(r.xMin - m_TlX.Value, r.yMin - m_TlY.Value);
        c[1] = new Vector2(r.xMax + m_TrX.Value, r.yMin - m_TrY.Value);
        c[2] = new Vector2(r.xMax + m_BrX.Value, r.yMax + m_BrY.Value);
        c[3] = new Vector2(r.xMin - m_BlX.Value, r.yMax + m_BlY.Value);
    }

    readonly Vector2[] m_Corners = new Vector2[4];
    readonly float[] m_Radii = new float[4];

    /// <summary>Corner i (0 TL, 1 TR, 2 BR, 3 BL): its own radius if set (>= 0), else CornerRadius.</summary>
    float GetCornerRadius(int i)
    {
        float own = i switch
        {
            0 => m_RadiusTl.Value,
            1 => m_RadiusTr.Value,
            2 => m_RadiusBr.Value,
            _ => m_RadiusBl.Value,
        };
        return own >= 0f ? own : m_Radius.Value;
    }

    void BuildPath(Painter2D p, Vector2 offset)
    {
        var c = m_Corners;

        // Radius per corner, kept small enough to fit both edges meeting there.
        for (int i = 0; i < 4; i++)
        {
            float edgeIn = Vector2.Distance(c[(i + 3) % 4], c[i]);
            float edgeOut = Vector2.Distance(c[i], c[(i + 1) % 4]);
            m_Radii[i] = Mathf.Clamp(GetCornerRadius(i), 0f, Mathf.Min(edgeIn, edgeOut) * 0.5f);
        }

        p.BeginPath();
        p.MoveTo((c[3] + c[0]) * 0.5f + offset); // middle of the left edge

        for (int i = 0; i < 4; i++)
        {
            Vector2 a = c[i], b = c[(i + 1) % 4];
            if (m_Radii[i] > 0f)
                p.ArcTo(a + offset, b + offset, m_Radii[i]);
            else
                p.LineTo(a + offset);

            // Edge i runs from c[i] to c[i+1]: 0 top, 1 right, 2 bottom, 3 left.
            if (m_Tail != TailSide.None && (int)m_Tail - 1 == i)
                AddTail(p, a, b, Mathf.Max(m_Radii[i], m_Radii[(i + 1) % 4]), offset);
        }

        p.ClosePath();
    }

    void AddTail(Painter2D p, Vector2 a, Vector2 b, float radius, Vector2 offset)
    {
        float len = Vector2.Distance(a, b);
        if (len <= 0f || m_TailWidth <= 0f)
            return;

        Vector2 dir = (b - a) / len;                 // path direction (clockwise)
        Vector2 outward = new Vector2(dir.y, -dir.x); // clockwise in y-down space
        // Bottom and left edges run "backwards" compared to how users think (left->right, top->bottom).
        bool reversed = m_Tail == TailSide.Bottom || m_Tail == TailSide.Left;
        Vector2 userDir = reversed ? -dir : dir;
        float u = reversed ? 1f - m_TailPosition : m_TailPosition;

        float halfW = Mathf.Min(m_TailWidth * 0.5f, Mathf.Max(0f, len * 0.5f - radius));
        float minU = (radius + halfW) / len, maxU = 1f - minU;
        u = minU <= maxU ? Mathf.Clamp(u, minU, maxU) : 0.5f;

        Vector2 center = a + dir * (u * len);
        p.LineTo(center - dir * halfW + offset);
        p.LineTo(center + outward * m_TailLength + userDir * m_TailTipShift + offset);
        p.LineTo(center + dir * halfW + offset);
    }

    // ---- Drawing ----

    void Draw(MeshGenerationContext ctx)
    {
        if (layout.width <= 0f || layout.height <= 0f)
            return;

        GetCorners(m_Corners);
        var p = ctx.painter2D;
        p.lineJoin = LineJoin.Round;

        // Soft shadow: the shape plus a few faint, widening strokes around it.
        Color shadow = m_ShadowColor.Value;
        if (shadow.a > 0f)
        {
            var off = new Vector2(m_ShadowX.Value, m_ShadowY.Value);
            float soft = m_ShadowSoftness.Value;
            const int steps = 4;

            if (soft > 0f)
            {
                var ring = shadow;
                ring.a = shadow.a / steps;
                p.strokeColor = ring;
                for (int k = steps; k >= 1; k--)
                {
                    p.lineWidth = soft * 2f * k / steps;
                    BuildPath(p, off);
                    p.Stroke();
                }
            }

            p.fillColor = shadow;
            BuildPath(p, off);
            p.Fill();
        }

        // Body
        p.fillColor = m_Fill.Value;
        BuildPath(p, Vector2.zero);
        p.Fill();

        // Border
        float bw = m_BorderWidth.Value;
        if (bw > 0f && m_BorderColor.Value.a > 0f)
        {
            p.strokeColor = m_BorderColor.Value;
            p.lineWidth = bw;
            p.Stroke(); // reuses the body path
        }
    }

    // ---- Picking: taps hit the tilted shape, not the plain rectangle ----

    public override bool ContainsPoint(Vector2 localPoint)
    {
        GetCorners(m_Corners);
        var c = m_Corners;
        bool inside = false;
        for (int i = 0, j = 3; i < 4; j = i++)
        {
            if ((c[i].y > localPoint.y) != (c[j].y > localPoint.y) &&
                localPoint.x < (c[j].x - c[i].x) * (localPoint.y - c[i].y) / (c[j].y - c[i].y) + c[i].x)
                inside = !inside;
        }
        return inside;
    }
}
