using UnityEngine;
using UnityEngine.UIElements;

// Full-screen help pop-up opened by the Help button (ChatAction.ShowHelp) that appears when the
// backend escalates. Built in code like ChatActionButton, so it needs no scene wiring.
// Only the X button dismisses it: a stray tap on the backdrop shouldn't hide a safety screen.
// Every number and website is a button: tel: opens the dialer, sms: the messages app, https: the browser.
public static class HelpPopup
{
    private const string StyleSheetPath = "UI/HelpPopup"; // Assets/Resources/UI/HelpPopup.uss

    // Swedish help lines (checked 2026-12-04). Re-check numbers before release; they rarely change, but hours do.
    private const string Title = "Need help?";
    private const string Intro = "You are not alone. There are adults who want to listen and help.";

    private struct HelpLink
    {
        public string text;
        public string url;
        public HelpLink(string text, string url) { this.text = text; this.url = url; }
    }

    private struct HelpSection
    {
        public string heading;  // rich text
        public string info;     // optional line under the heading
        public HelpLink[] links;
    }

    private static readonly HelpSection[] Sections =
    {
        new HelpSection
        {
            heading = "<b>In danger right now?</b>",
            links = new[]
            {
                new HelpLink("Call 112", "tel:112"),
                new HelpLink("Not urgent? Police 114 14", "tel:11414"),
            },
        },
        new HelpSection
        {
            heading = "<b>Thinking about ending your life?</b>",
            info = "Mind Självmordslinjen, day and night",
            links = new[]
            {
                new HelpLink("Call 90101", "tel:90101"),
                new HelpLink("Chat at mind.se", "https://mind.se/"),
            },
        },
        new HelpSection
        {
            heading = "<b>Bris</b> – for anyone under 18",
            info = "Free and anonymous, day and night",
            links = new[]
            {
                new HelpLink("Call 116 111", "tel:116111"),
                new HelpLink("Text 116 111", "sms:116111"),
                new HelpLink("Chat at bris.se", "https://www.bris.se/"),
            },
        },
        new HelpSection
        {
            heading = "<b>Friends</b> – about bullying",
            links = new[]
            {
                new HelpLink("friends.se", "https://friends.se/"),
            },
        },
    };

    private static VisualElement openPopup;

    public static void Show()
    {
        if (openPopup != null && openPopup.panel != null) return; // already showing

        var mainUI = MainUIController.Instance;
        if (mainUI == null || mainUI.uiDocument == null)
        {
            Debug.LogError("[HelpPopup] No MainUIController, can't show the help pop-up.");
            return;
        }

        // Added to the document root (not the tab) so it also covers the header and bottom nav.
        var root = mainUI.uiDocument.rootVisualElement;

        // The backdrop takes every press, so nothing underneath can be tapped while it's open.
        var backdrop = new VisualElement();
        backdrop.AddToClassList("helpPopup");

        var styleSheet = Resources.Load<StyleSheet>(StyleSheetPath);
        if (styleSheet != null)
            backdrop.styleSheets.Add(styleSheet);
        else
            Debug.LogError($"[HelpPopup] Missing style sheet Assets/Resources/{StyleSheetPath}.uss");

        var panel = new VisualElement();
        panel.AddToClassList("helpPopup__panel");

        var title = new Label(Title);
        title.AddToClassList("helpPopup__title");
        panel.Add(title);

        // Scrolls only if the content doesn't fit (small screens); the title and X stay put.
        var content = new ScrollView(ScrollViewMode.Vertical);
        content.AddToClassList("helpPopup__content");
        panel.Add(content);

        var intro = new Label(Intro);
        intro.AddToClassList("helpPopup__intro");
        content.Add(intro);

        foreach (var section in Sections)
            content.Add(BuildSection(section));

        // X in the panel's top-right corner, same glyph as the map dialog's close button.
        var closeButton = new Button(Hide) { text = "✕" };
        closeButton.AddToClassList("helpPopup__close");
        panel.Add(closeButton);

        backdrop.Add(panel);
        root.Add(backdrop);
        openPopup = backdrop;
    }

    public static void Hide()
    {
        openPopup?.RemoveFromHierarchy();
        openPopup = null;
    }

    private static VisualElement BuildSection(HelpSection section)
    {
        var box = new VisualElement();
        box.AddToClassList("helpPopup__section");

        var heading = new Label(section.heading);
        heading.AddToClassList("helpPopup__heading");
        box.Add(heading);

        if (!string.IsNullOrEmpty(section.info))
        {
            var info = new Label(section.info);
            info.AddToClassList("helpPopup__info");
            box.Add(info);
        }

        var links = new VisualElement();
        links.AddToClassList("helpPopup__links");
        foreach (var link in section.links)
        {
            string url = link.url; // copy for the closure
            var button = new Button(() => Application.OpenURL(url)) { text = link.text };
            button.AddToClassList("helpPopup__link");
            links.Add(button);
        }
        box.Add(links);

        return box;
    }
}
