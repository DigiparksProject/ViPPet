using System;
using UnityEngine;
using UnityEngine.UIElements;

// Hex button inside a vippet bubble (chat tab and home-screen bubble). Same hierarchy and classes as
// BottomTabButton.uxml so it matches the bottom nav; .chatAction in each tab's USS shrinks it to fit.
public static class ChatActionButton
{
    // Null for ChatAction.None.
    public static Button Create(ChatAction action)
    {
        string iconPath, text;
        Action onClick;

        switch (action)
        {
            case ChatAction.OpenQuestMap:
                iconPath = "Icons/questmap";
                text = "Quest";
                onClick = () => MainUIController.Instance.GoToMapScene();
                break;
            case ChatAction.OpenPetTab:
                iconPath = "Icons/Paw";
                text = "Pet";
                onClick = () => MainUIController.Instance.ShowAnimalTab();
                break;
            case ChatAction.ShowHelp:
                iconPath = "Icons/Alert-triangle";
                text = "Help";
                onClick = HelpPopup.Show;
                break;
            default:
                return null;
        }

        var button = new Button(onClick);
        button.AddToClassList("newBottomTab");
        button.AddToClassList("chatAction");

        var hexContainer = new VisualElement();
        hexContainer.AddToClassList("hexContainer");

        var background = new VisualElement();
        background.AddToClassList("tabBackground");
        background.style.backgroundImage = new StyleBackground(Resources.Load<VectorImage>("Icons/hexagon-white-border-gray"));
        hexContainer.Add(background);

        var icon = new VisualElement();
        icon.AddToClassList("tabIcon");
        icon.style.backgroundImage = new StyleBackground(Resources.Load<VectorImage>(iconPath));
        hexContainer.Add(icon);

        button.Add(hexContainer);

        var label = new Label(text);
        label.AddToClassList("newTextLabel");
        button.Add(label);

        return button;
    }
}
