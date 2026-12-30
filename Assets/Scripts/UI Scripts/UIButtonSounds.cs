using UnityEngine;
using UnityEngine.UIElements;

// Plays a UI sound for every Button clicked in this UIDocument.
// Other clickable elements (e.g. a VisualElement with a ClickEvent handler) opt in with "sfx-button".
// USS classes on a button: "sfx-back", "sfx-bag" and "sfx-tab" play those sounds, "sfx-none" plays nothing.
[RequireComponent(typeof(UIDocument))]
public class UIButtonSounds : MonoBehaviour
{
    private const string BackClass = "sfx-back";
    private const string BagClass = "sfx-bag";
    private const string TabClass = "sfx-tab";
    private const string NoneClass = "sfx-none";
    private const string ButtonClass = "sfx-button";

    private enum Sound { None, Click, Back, Bag, Tab }

    private VisualElement root;

    // Sound chosen when the press started. A Button's clicked handler runs before ClickEvent
    // and may change its classes (e.g. the header back button turns back into the menu button),
    // so the classes are read on pointer down instead of on click.
    private VisualElement pressedButton;
    private Sound pressedSound;


    private void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        if (root == null) return;

        // TrickleDown so the sound plays even if a button handler stops the event.
        root.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
        root.RegisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
    }

    private void OnDisable()
    {
        if (root != null)
        {
            root.UnregisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            root.UnregisterCallback<ClickEvent>(OnClick, TrickleDown.TrickleDown);
        }
        root = null;
        pressedButton = null;
    }

    private void OnPointerDown(PointerDownEvent evt)
    {
        pressedButton = FindButton(evt.target as VisualElement);
        pressedSound = pressedButton != null ? GetSound(pressedButton) : Sound.None;
    }

    private void OnClick(ClickEvent evt)
    {
        if (AudioManager.Instance == null) return;

        // The target is the deepest element under the pointer, e.g. a Label inside the Button.
        VisualElement button = FindButton(evt.target as VisualElement);
        if (button == null || !button.enabledInHierarchy) return;

        // Fall back to the current classes if the press wasn't seen (e.g. keyboard/gamepad submit).
        Sound sound = button == pressedButton ? pressedSound : GetSound(button);
        pressedButton = null;

        Debug.Log($"[UIButtonSounds] {gameObject.name}: clicked '{button.name}' sound {sound} classes [{string.Join(", ", button.GetClasses())}]");

        if (sound == Sound.Back)
            AudioManager.Instance.PlayBack();
        else if (sound == Sound.Bag)
            AudioManager.Instance.PlayBag();
        else if (sound == Sound.Tab)
            AudioManager.Instance.PlayTab();
        else if (sound == Sound.Click)
            AudioManager.Instance.PlayClick();
    }

    private static Sound GetSound(VisualElement button)
    {
        if (button.ClassListContains(NoneClass)) return Sound.None;
        if (button.ClassListContains(BackClass)) return Sound.Back;
        if (button.ClassListContains(BagClass)) return Sound.Bag;
        if (button.ClassListContains(TabClass)) return Sound.Tab;
        return Sound.Click;
    }

    private static VisualElement FindButton(VisualElement element)
    {
        while (element != null)
        {
            if (element is Button || element.ClassListContains(ButtonClass))
                return element;
            element = element.parent;
        }
        return null;
    }
}
