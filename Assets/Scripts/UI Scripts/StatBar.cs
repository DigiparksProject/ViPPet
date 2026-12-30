using System;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class StatBar : VisualElement
{
    public const int MAX = 10;

    int m_Value;
    string m_StatLabel = "Stat";
    Color m_Color = Color.white;

    [UxmlAttribute]
    public int Value
    {
        get => m_Value;
        set
        {
            m_Value = Mathf.Clamp(value, 0, MAX);
            UpdateDots();
        }
    }

    [UxmlAttribute]
    public string StatLabel
    {
        get => m_StatLabel;
        set
        {
            m_StatLabel = value;

            if (m_Label != null)
                m_Label.text = value;
        }
    }

    [UxmlAttribute]
    public Color Color
    {
        get => m_Color;
        set
        {
            m_Color = value;

            // Color the wrapper/background instead of the icon
            if (m_IconWrapper != null)
                m_IconWrapper.style.backgroundColor = value;

            UpdateDots();
        }
    }

    VisualElement m_IconWrapper;
    VisualElement m_Icon;
    Label m_Label;
    VisualElement m_DotsContainer;
    Button m_Button;
    Button m_MinusButton;

    public event Action OnButtonClicked;
    public event Action OnMinusButtonClicked;

    public StatBar()
    {
        AddToClassList("stat-bar");

        // Left: icon wrapper
        m_IconWrapper = new VisualElement();
        m_IconWrapper.AddToClassList("stat-bar__icon-wrapper");

        // Icon
        m_Icon = new VisualElement();
        m_Icon.AddToClassList("stat-bar__icon");

        m_IconWrapper.Add(m_Icon);

        // Middle: label + track
        var wrapper = new VisualElement();
        wrapper.AddToClassList("stat-bar__wrapper");

        m_Label = new Label(m_StatLabel);
        m_Label.AddToClassList("stat-bar__label");

        var track = new VisualElement();
        track.AddToClassList("stat-bar__track");

        m_DotsContainer = new VisualElement();
        m_DotsContainer.AddToClassList("stat-bar__dots");

        for (int i = 0; i < MAX; i++)
        {
            var dot = new VisualElement();
            dot.AddToClassList("stat-bar__dot");

            if (i < MAX - 1)
                dot.style.marginRight = 4;

            m_DotsContainer.Add(dot);
        }

        track.Add(m_DotsContainer);

        wrapper.Add(m_Label);
        wrapper.Add(track);

        // Right: remove button
        m_MinusButton = new Button();
        m_MinusButton.text = "-";
        m_MinusButton.AddToClassList("stat-bar__button");
        m_MinusButton.AddToClassList("stat-bar__button--minus");
        m_MinusButton.style.display = DisplayStyle.None;

        m_MinusButton.RegisterCallback<ClickEvent>(_ =>
        {
            OnMinusButtonClicked?.Invoke();
        });

        // Right: add button
        m_Button = new Button();
        m_Button.text = "+";
        m_Button.AddToClassList("stat-bar__button");
        m_Button.style.display = DisplayStyle.None;

        m_Button.RegisterCallback<ClickEvent>(_ =>
        {
            OnButtonClicked?.Invoke();
        });

        Add(m_IconWrapper);
        Add(wrapper);
        Add(m_MinusButton);
        Add(m_Button);

        UpdateDots();
    }

    public void SetIcon(string resourcePath)
    {
        var vectorImage = Resources.Load<VectorImage>(resourcePath);

        if (vectorImage != null)
        {
            m_Icon.style.backgroundImage = new StyleBackground(vectorImage);
        }
        else
        {
            Debug.LogWarning($"StatBar icon not found at Resources/{resourcePath}");
        }
    }

    public void SetButtonVisible(bool visible)
    {
        var display = visible
            ? DisplayStyle.Flex
            : DisplayStyle.None;

        m_Button.style.display = display;
        m_MinusButton.style.display = display;
    }

    public void SetButtonsEnabled(bool canIncrease, bool canDecrease)
    {
        m_Button.SetEnabled(canIncrease);
        m_MinusButton.SetEnabled(canDecrease);
    }

    void UpdateDots()
    {
        if (m_DotsContainer == null)
            return;

        for (int i = 0; i < m_DotsContainer.childCount; i++)
        {
            var dot = m_DotsContainer[i];

            dot.style.backgroundColor = m_Color;

            // Visible if active, invisible if inactive
            dot.style.opacity = i < m_Value ? 1f : 0f;
        }
    }
}